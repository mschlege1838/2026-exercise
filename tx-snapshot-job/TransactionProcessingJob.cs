
using System.Security.Cryptography;
using System.Text;
using TxModel;

namespace TxProcessingJob
{
    /// <summary>
    /// Core business logic for transaction processing.
    /// </summary>
    /// <param name="snapshotService">Snapshot service from which POS snapshots are to be retrieved.</param>
    /// <param name="transactionLedgerService">Ledger service for writing transaction data.</param>
    public class TransactionProcessingJob(ISnapshotService snapshotService, ITransactionLedgerService transactionLedgerService)
    {
        readonly ISnapshotService snapshotService = snapshotService;
        readonly ITransactionLedgerService transactionLedgerService = transactionLedgerService;

        public async Task DoUpdate(DateTime finalizedCutoff)
        {
            // Get current snapshot.
            IDictionary<int, POSTransaction> currentSnapshot;
            using (var snapshotContext = snapshotService.GetContext())
            {
                currentSnapshot = await snapshotContext.GetCurrentSnapshot();
            }


            // Process ledger.
            using var ledgerContext = transactionLedgerService.GetContext();

            // Update transactions past cutoff to finalized.
            await ledgerContext.MarkFinalized(finalizedCutoff);


            // Get non-finalized.
            var nonFinalized = await ledgerContext.GetNonFinalized();

            // Process updates, collect new.
            var revoked = new Dictionary<int, LedgerTransaction>(nonFinalized);
            var newPosTransactions = new Dictionary<int, POSTransaction>();
            foreach (var posTx in currentSnapshot.Values)
            {
                if (posTx.CardNumber.Length < 4)
                {
                    Console.WriteLine($"WARN Transaction has a card number of length < 4. It will be ignored: {posTx.TransactionId}");
                    continue;
                }

                if (nonFinalized.TryGetValue(posTx.TransactionId, out LedgerTransaction? current))
                {
                    if (current.Status == TransactionStatus.Revoked)
                    {
                        Console.WriteLine($"WARN: Previously revoked transaction has appeared in this snapshot. It will not be updated: {posTx.TransactionId}");
                    }
                    else
                    {
                        revoked.Remove(posTx.TransactionId);
                        current.CardHash = SHA256.HashData(Encoding.UTF8.GetBytes(posTx.CardNumber));
                        current.CardLast4 = posTx.CardNumber[^4..];
                        current.LocationCode = posTx.LocationCode;
                        current.ProductName = posTx.ProductName;
                        current.Amount = posTx.Amount;
                        current.Timestamp = posTx.Timestamp;

                    }
                }
                else
                {
                    newPosTransactions[posTx.TransactionId] = posTx;
                }
            }

            // Verify new are not finalized.
            foreach (var finalizedTx in await ledgerContext.GetFinalized((from tx in newPosTransactions.Values select tx.TransactionId)))
            {
                Console.WriteLine($"WARN: Previously finalized transaction has appeared in feed. It will not be updated: {finalizedTx.TransactionId}");
                newPosTransactions.Remove(finalizedTx.TransactionId);
            }
            foreach (var newTx in newPosTransactions.Values)
            {
                if (newTx.Timestamp < finalizedCutoff)
                {
                    Console.WriteLine($"WARN: Unrecorded transaction before finalization cutoff: It will not be processed: {newTx.TransactionId}");
                    continue;
                }

                var ledgerTx = new LedgerTransaction()
                {
                    TransactionId = newTx.TransactionId,
                    CardHash = SHA256.HashData(Encoding.UTF8.GetBytes(newTx.CardNumber)),
                    CardLast4 = newTx.CardNumber.Substring(newTx.CardNumber.Length - 4),
                    LocationCode = newTx.LocationCode,
                    ProductName = newTx.ProductName,
                    Amount = newTx.Amount,
                    Timestamp = newTx.Timestamp,
                    Status = TransactionStatus.Pending
                };

                ledgerContext.Add(ledgerTx);
            }

            // Process Revoked
            foreach (var revokedTx in revoked.Values)
            {
                revokedTx.Status = TransactionStatus.Revoked;
            }

            // Save new/updated
            await ledgerContext.SaveAsync();
        }
    }
}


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

        public async Task DoUpdate()
        {
            var finalizedCutoff = DateTime.Now.AddDays(-1);

            // Get current snapshot.
            var currentSnapshot = new Dictionary<int, POSTransaction>();
            using (var snapshotContext = snapshotService.GetContext())
            {
                foreach (var posTx in await snapshotContext.GetCurrentSnapshot())
                {

                    if (currentSnapshot.ContainsKey(posTx.TransactionId))
                    {
                        Console.WriteLine($"WARN: Duplicate transaction ID in snapshot feed. It will be ignored: {posTx.TransactionId}");
                    }
                    currentSnapshot[posTx.TransactionId] = posTx;
                }
            }


            // Process ledger.
            using var ledgerContext = transactionLedgerService.GetContext();

            // Update transactions past cutoff to finalized.
            await ledgerContext.MarkFinalized(finalizedCutoff);


            // Get non-finalized.
            var nonFinalized = new Dictionary<int, LedgerTransaction>();
            foreach (var ledgerTx in await ledgerContext.GetNonFinalized())
            {
                nonFinalized[ledgerTx.TransactionId] = ledgerTx;
            }

            // Process updates, collect new.
            var revoked = new Dictionary<int, LedgerTransaction>(nonFinalized);
            var newPosTransactions = new Dictionary<int, POSTransaction>();
            foreach (var posTx in currentSnapshot.Values)
            {
                if (nonFinalized.TryGetValue(posTx.TransactionId, out LedgerTransaction? current))
                {
                    if (current.Status == TransactionStatus.Revoked)
                    {
                        Console.WriteLine($"WARN: Previously revoked transaction has appeared in this snapshot. It will not be updated: {posTx.TransactionId}");
                    }
                    else
                    {
                        revoked.Remove(posTx.TransactionId);
                        // TODO Update fields
                        var newHash = SHA256.HashData(Encoding.UTF8.GetBytes(posTx.CardNumber));
                        if (!newHash.Equals(current.CardHash))
                        {
                            current.CardHash = newHash;
                            current.CardLast4 = posTx.CardNumber.Substring(posTx.CardNumber.Length - 4);
                        }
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
            var conflictFinalizedTransactions = ledgerContext.GetFinalized((from tx in newPosTransactions.Values select tx.TransactionId));
            foreach (var finalizedTx in await conflictFinalizedTransactions)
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

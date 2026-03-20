using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using TxProcessingJob.EntityFramework;

namespace TxProcessingJob
{
    public class EFTransactionLedgerService(string connectionString) : ITransactionLedgerService
    {

        readonly string connectionString = connectionString ?? throw new ArgumentException("Connection string cannot be null", "connectionString");

        public ITransactionLedgerServiceContext GetContext()
        {
            return new EFTransactionLedgerServiceContext(new TransactionLedgerContext(connectionString));
        }
    }

    public class EFTransactionLedgerServiceContext(TransactionLedgerContext efContext) : ITransactionLedgerServiceContext
    {
        readonly TransactionLedgerContext efContext = efContext;

        public void Add(LedgerTransaction transaction)
        {
            efContext.Add(transaction);
        }

        public void Dispose()
        {
            efContext.Dispose();
        }

        public async Task<IEnumerable<LedgerTransaction>> GetFinalized(IEnumerable<int> transactionIds)
        {
            var includeSet = new HashSet<int>(transactionIds);
            return await (efContext.LedgerTransactions ?? throw new Exception("DBContext not properly initialized."))
                .Where(e => includeSet.Contains(e.TransactionId))
                .Select(e => e).ToListAsync();
        }

        public async Task<IEnumerable<LedgerTransaction>> GetNonFinalized()
        {
            return await (efContext.LedgerTransactions ?? throw new Exception("DBContext not properly initialized."))
                .Where(e => e.Status != TransactionStatus.Finalized)
                .Select(e => e).ToListAsync();
        }

        public async Task MarkFinalized(DateTime cutoff)
        {
            await (efContext.LedgerTransactions ?? throw new Exception("DBContext not properly initialized."))
                .Where(e => e.Timestamp <= cutoff)
                .ExecuteUpdateAsync(setters => setters.SetProperty(e => e.Status, TransactionStatus.Finalized));
        }

        public async Task SaveAsync()
        {
            await efContext.SaveChangesAsync();
        }
    }
}

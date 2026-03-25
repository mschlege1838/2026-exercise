using Microsoft.EntityFrameworkCore;
using TxProcessingJob.EntityFramework;

namespace TxProcessingJob
{
    /// <summary>
    /// Entity Framework implementation of <c>ITransactionLedgerService</c>.
    /// </summary>
    /// <param name="connectionString">ADO.NET connection string.</param>
    public class EFTransactionLedgerService(string connectionString) : ITransactionLedgerService
    {

        readonly string connectionString = connectionString ?? throw new ArgumentException("Connection string cannot be null", "connectionString");

        public ITransactionLedgerServiceContext GetContext()
        {
            return new EFTransactionLedgerServiceContext(new TransactionLedgerContext(connectionString));
        }
    }

    /// <summary>
    /// Entity Framework implementation of <c>ITransactionLedgerServiceContext</c>
    /// </summary>
    public class EFTransactionLedgerServiceContext : ITransactionLedgerServiceContext
    {
        readonly TransactionLedgerContext efContext;

        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="efContext">Entity Framework <c>DbContext</c></param>
        internal EFTransactionLedgerServiceContext(TransactionLedgerContext efContext)
        {
            this.efContext = efContext;
        }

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
                .Where(e => includeSet.Contains(e.TransactionId) && e.Status == TransactionStatus.Finalized)
                .Select(e => e).ToListAsync();
        }

        public async Task<IDictionary<int, LedgerTransaction>> GetNonFinalized()
        {
            var result = new Dictionary<int, LedgerTransaction>();
            return await (efContext.LedgerTransactions ?? throw new Exception("DBContext not properly initialized."))
                .Where(e => e.Status != TransactionStatus.Finalized)
                .Select(e => e).ToDictionaryAsync(e => e.TransactionId);
        }

        public async Task MarkFinalized(DateTime cutoff)
        {
            await (efContext.LedgerTransactions ?? throw new Exception("DBContext not properly initialized."))
                .Where(e => e.Timestamp <= cutoff && e.Status != TransactionStatus.Finalized)
                .ExecuteUpdateAsync(setters => setters.SetProperty(e => e.Status, TransactionStatus.Finalized));
        }

        public async Task SaveAsync()
        {
            await efContext.SaveChangesAsync();
        }
    }
}

using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace TxProcessingJob
{

    /// <summary>
    /// Service interface for processing POS transactions into the ledger.
    /// </summary>
    public interface ITransactionLedgerService
    {

        /// <summary>
        /// Create new context for processing ledger transactions.
        /// </summary>
        /// <returns>New context.</returns>
        ITransactionLedgerServiceContext GetContext();

    }

    /// <summary>
    /// Utility for tracking unit-of-work state. E.g., databsae transactions. Can implement <c>Dispose</c>
    /// as no-op if not applicable.
    /// </summary>
    public interface ITransactionLedgerServiceContext : IDisposable
    {
        /// <summary>
        /// Retrieve all non-finalized transactions in the ledger.
        /// </summary>
        /// <returns>All non-finalized transactions in the ledger, mapped by <c>TransactionId</c>.</returns>
        Task<IDictionary<int, LedgerTransaction>> GetNonFinalized();

        /// <summary>
        /// Retrieve finalized transactions by TransactionId.
        /// </summary>
        /// <param name="transactionIds">Finalized TransactionIds to check.</param>
        /// <returns>All matching finalized transactions.</returns>
        Task<IEnumerable<LedgerTransaction>> GetFinalized(IEnumerable<int> transactionIds);

        /// <summary>
        /// Mark all transactions as finalized whose Timestamp is before the given <c>cutoff</c>.
        /// </summary>
        /// <param name="cutoff">Finalization cutoff.</param>
        /// <returns><c>void</c></returns>
        Task MarkFinalized(DateTime cutoff);

        /// <summary>
        /// Adds a new <c>LedgerTransaction</c> to the current context.
        /// </summary>
        /// <param name="transaction">Transaction to add.</param>
        void Add(LedgerTransaction transaction);

        /// <summary>
        /// Save all pending changes to the ledger.
        /// </summary>
        /// <returns><c>void</c></returns>
        Task SaveAsync();
    }

    /// <summary>
    /// Base model for a ledger transaction.
    /// </summary>
    public class LedgerTransaction
    {
        [Key]
        public int TransactionId { get; set; }
        public required byte[] CardHash { get; set; }
        [MaxLength(4)]
        public required string CardLast4 { get; set; }
        [MaxLength(20)]
        public required string LocationCode { get; set; }
        [MaxLength(20)]
        public required string ProductName { get; set; }
        [Precision(18, 2)]
        public double Amount { get; set; }
        public DateTime Timestamp { get; set; }
        public TransactionStatus Status { get; set; }

    }

    /// <summary>
    /// Snapshot of an updated (or deleted) <c>LedgerTransaction</c>.
    /// </summary>
    public class LedgerHistoryItem
    {
        [Key]   
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int LedgerHistoryId { get; set; }
        public HistoryAction Action { get; set; }
        public DateTime LogDate { get; set; }
        public int TransactionId { get; set; }
        public required byte[] CardHash { get; set; }
        [MaxLength(4)]
        public required string CardLast4 { get; set; }
        [MaxLength(20)]
        public required string LocationCode { get; set; }
        [MaxLength(20)]
        public required string ProductName { get; set; }
        [Precision(18, 2)]
        public double Amount { get; set; }
        public DateTime Timestamp { get; set; }
        public TransactionStatus Status { get; set; }
    }

    /// <summary>
    /// Transaction status.
    /// </summary>
    public enum TransactionStatus
    {
        Pending,
        Revoked,
        Finalized
    }

    /// <summary>
    /// Audit trail action for recording history.
    /// </summary>
    public enum HistoryAction
    {
        Update,
        Delete
    }
}

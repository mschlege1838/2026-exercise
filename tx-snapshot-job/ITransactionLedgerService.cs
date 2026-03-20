using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace TxProcessingJob
{
    public interface ITransactionLedgerService
    {
        ITransactionLedgerServiceContext GetContext();

    }

    public interface ITransactionLedgerServiceContext : IDisposable
    {
        Task<IEnumerable<LedgerTransaction>> GetNonFinalized();
        Task<IEnumerable<LedgerTransaction>> GetFinalized(IEnumerable<int> transactionIds);

        Task MarkFinalized(DateTime cutoff);

        void Add(LedgerTransaction transaction);
        Task SaveAsync();
    }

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

    public enum TransactionStatus
    {
        Pending,
        Revoked,
        Finalized
    }

    public enum HistoryAction
    {
        Update,
        Delete
    }
}

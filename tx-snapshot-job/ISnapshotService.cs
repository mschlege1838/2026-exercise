
using TxModel;

namespace TxProcessingJob
{ 

    /// <summary>
    /// Service interface for retrieving current snapshot of POS transactions.
    /// </summary>
    public interface ISnapshotService
    {
        /// <summary>
        /// Create new context for retrieving current snapshot.
        /// </summary>
        /// <returns>New context.</returns>
        ISnapshotServiceContext GetContext();
    }

    /// <summary>
    /// Utility for tracking unit-of-work state. E.g., databsae transactions. Can implement <c>Dispose</c>
    /// as no-op if not applicable.
    /// </summary>
    public interface ISnapshotServiceContext : IDisposable
    {

        /// <summary>
        /// Retrieve current snapshot.
        /// </summary>
        /// <returns>Current snapshot of POS transactions, mapped by <c>TransactionId</c>.</returns>
        Task<IDictionary<int, POSTransaction>> GetCurrentSnapshot();
    }

}

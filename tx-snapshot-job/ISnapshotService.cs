
using TxModel;

namespace TxProcessingJob
{ 

    public interface ISnapshotService
    {
        ISnapshotServiceContext GetContext();
    }

    public interface ISnapshotServiceContext : IDisposable
    {
        Task<IEnumerable<POSTransaction>> GetCurrentSnapshot();
    }

}

using System.Text.Json;
using TxModel;

namespace TxProcessingJob
{

    /// <summary>
    /// Mock implementation of <c>ISnapshotService</c>.
    /// </summary>
    /// <param name="filePath">JSON file path.</param>
    internal class MockSnapshotService(string filePath) : ISnapshotService
    {
        readonly string filePath = filePath;

        public ISnapshotServiceContext GetContext()
        {
            return new MockSnapshotServiceContext(filePath);
        }
    }

    /// <summary>
    /// Dummy context implementation. JSON read directly from filesystem; <c>Dispose</c> is a no-op.
    /// </summary>
    internal class MockSnapshotServiceContext : ISnapshotServiceContext
    {

        readonly string filePath;

        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="filePath">JSON file path.</param>
        internal MockSnapshotServiceContext(string filePath)
        {
            this.filePath = filePath;
        }

        

        public void Dispose()
        {
            
        }

        public async Task<IDictionary<int, POSTransaction>> GetCurrentSnapshot()
        {
            await using var stream = File.OpenRead(filePath);
            var snapshot = await JsonSerializer.DeserializeAsync<List<POSTransaction>>(stream) ?? throw new Exception($"Expected POSTransaction data in file: {filePath}");
            var result = new Dictionary<int, POSTransaction>();
            foreach (var transaction in snapshot)
            {
                result[transaction.TransactionId] = transaction;
            }
            return result;
        }
    }
}

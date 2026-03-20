using System.Text.Json;
using TxModel;

namespace TxProcessingJob
{
    internal class MockSnapshotService(string filePath) : ISnapshotService
    {
        readonly string filePath = filePath;

        public ISnapshotServiceContext GetContext()
        {
            return new MockSnapshotServiceContext(filePath);
        }
    }

    internal class MockSnapshotServiceContext(string filePath) : ISnapshotServiceContext
    {

        readonly string filePath = filePath;

        public void Dispose()
        {
            
        }

        public async Task<IEnumerable<POSTransaction>> GetCurrentSnapshot()
        {
            await using var stream = File.OpenRead(filePath);
            return await JsonSerializer.DeserializeAsync<List<POSTransaction>>(stream) ?? throw new Exception($"Expected POSTransaction data in file: {filePath}");
        }
    }
}

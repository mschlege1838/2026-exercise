using Microsoft.EntityFrameworkCore;
using System.Net.Http.Json;
using TxModel;

namespace TxProcessingJob
{
    public class HTTPSnapshotService(string snapshotUrl, HttpClient? httpClient = null) : ISnapshotService
    {
        readonly string snapshotUrl = snapshotUrl;
        readonly HttpClient httpClient = httpClient ?? new HttpClient();

        public ISnapshotServiceContext GetContext()
        {
            return new HTTPSnapshotServiceContext(snapshotUrl, httpClient);
        }
        
    }

    public class HTTPSnapshotServiceContext : ISnapshotServiceContext
    {

        readonly string snapshotUrl;
        readonly HttpClient httpClient;

        internal HTTPSnapshotServiceContext(string snapshotUrl, HttpClient httpClient)
        {
            this.snapshotUrl = snapshotUrl;
            this.httpClient = httpClient;
        }

        public void Dispose()
        {

        }

        public async Task<IEnumerable<POSTransaction>> GetCurrentSnapshot()
        {
            return await httpClient.GetFromJsonAsync<List<POSTransaction>>(snapshotUrl) ?? throw new Exception("Unexpected null response from snapshot server");
        }
    }
}

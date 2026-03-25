using System.Net.Http.Json;
using System.Text.Json;
using TxModel;

namespace TxProcessingJob
{
    /// <summary>
    /// HTTP implementation of <c>ISnapshotService</c>. NOTE the <c>httpClient</c> is NOT closed
    /// by this implementation; it is the caller's responsiblity to manage its lifecycle.
    /// </summary>
    /// <param name="snapshotUrl">API endpoint for retrieving snapshots.</param>
    /// <param name="httpClient"><c>HttpClient</c> for making API call.</param>
    public class HTTPSnapshotService(string snapshotUrl, HttpClient? httpClient = null) : ISnapshotService
    {
        readonly string snapshotUrl = snapshotUrl;
        readonly HttpClient httpClient = httpClient ?? new HttpClient();

        public ISnapshotServiceContext GetContext()
        {
            return new HTTPSnapshotServiceContext(snapshotUrl, httpClient);
        }
        
    }

    /// <summary>
    /// Dummy context implementation; all calls made directly on <c>HttpClient</c>; <c>Dispose</c>
    /// is a no-op.
    /// </summary>
    public class HTTPSnapshotServiceContext : ISnapshotServiceContext
    {

        readonly string snapshotUrl;
        readonly HttpClient httpClient;

        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="snapshotUrl">API endpoint for retrieving snapshots.</param>
        /// <param name="httpClient"><c>HttpClient</c> for making API call.</param>
        internal HTTPSnapshotServiceContext(string snapshotUrl, HttpClient httpClient)
        {
            this.snapshotUrl = snapshotUrl;
            this.httpClient = httpClient;
        }

        public void Dispose()
        {

        }

        public async Task<IDictionary<int, POSTransaction>> GetCurrentSnapshot()
        {
            var result = new Dictionary<int, POSTransaction>();
            foreach (var posTx in await httpClient.GetFromJsonAsync<List<POSTransaction>>(snapshotUrl) ?? throw new Exception("Unexpected null response from snapshot server"))
            {
                if (result.ContainsKey(posTx.TransactionId))
                {
                    Console.WriteLine($"WARN: Duplicate transaction ID in snapshot feed. Subsequent value will be taken: {posTx.TransactionId}");
                }
                result[posTx.TransactionId] = posTx;
            }
            return result;
        }
    }
}

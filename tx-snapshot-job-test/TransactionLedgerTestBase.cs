using TxProcessingJob.EntityFramework;

namespace tx_snapshot_job_test
{
    public class TransactionLedgerTestBase : IAsyncDisposable
    {
        private string connectionString;
        public string ConnectionString => connectionString;

        public TransactionLedgerTestBase(TestContext testContext)
        {
            connectionString = $"Data Source={testContext.FullyQualifiedTestClassName}_{testContext.TestName}.db";

            using var ctx = CreateContext();
            ctx.Database.EnsureCreated();


        }

        [TestCleanup]
        public async ValueTask DisposeAsync()
        {
            using var ctx = CreateContext();
            ctx.Database.EnsureDeleted();
        }

        internal TransactionLedgerContext CreateContext() => new(ConnectionString);
    }
}

using TxProcessingJob;

var config = ApplicationConfigurationProvider.GetConfiguration();

using var httpClient = new HttpClient();

var transactionLedgerService = new EFTransactionLedgerService(config["ConnectionString"] ?? throw new NullReferenceException("ConnectionString is required in appsettings."));

ISnapshotService snapshotService;
if (args.Length > 0)
{
    snapshotService = new MockSnapshotService(args[0]);
}
else
{
    snapshotService = new HTTPSnapshotService(config["SnapshotAPIUrl"] ?? throw new NullReferenceException("SnapshotAPIUrl is required in appsettings."));
}

var job = new TransactionProcessingJob(snapshotService, transactionLedgerService);
await job.DoUpdate(DateTime.Now.AddDays(-1));
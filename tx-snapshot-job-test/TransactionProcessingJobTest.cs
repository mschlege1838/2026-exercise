using Moq;
using System.Security.Cryptography;
using System.Text;
using TxModel;
using TxProcessingJob;

namespace tx_snapshot_job_test;

[TestClass]
public sealed class TransactionProcessingJobTest
{
    readonly Mock<ISnapshotService> snapshotServiceMock;
    readonly Mock<ISnapshotServiceContext> snapshotContextMock;
    readonly Mock<ITransactionLedgerService> transactionLedgerServiceMock;
    readonly Mock<ITransactionLedgerServiceContext> transactionLedgerContextMock;

    readonly TransactionProcessingJob job;

    public TransactionProcessingJobTest()
    {
        snapshotServiceMock = new Mock<ISnapshotService>();
        snapshotContextMock = new Mock<ISnapshotServiceContext>();
        transactionLedgerServiceMock = new Mock<ITransactionLedgerService>();
        transactionLedgerContextMock = new Mock<ITransactionLedgerServiceContext>();

        snapshotServiceMock.Setup(snapshotService => snapshotService.GetContext()).Returns(snapshotContextMock.Object);
        transactionLedgerServiceMock.Setup(transactionLedgerService => transactionLedgerService.GetContext()).Returns(transactionLedgerContextMock.Object);

        job = new TransactionProcessingJob(snapshotServiceMock.Object, transactionLedgerServiceMock.Object);
    }

    [TestMethod]
    public async Task DoUpdate_CardNumberTooShort()
    {
        var txId = 1234;
        var cutoff = DateTime.Now;

        var posTx = new POSTransaction()
        {
            TransactionId = txId,
            CardNumber = "654",
            LocationCode = "testLocation",
            ProductName = "testProduct",
            Amount = 12.34,
            Timestamp = DateTime.Now
        };

        snapshotContextMock.Setup(snapshotContext => snapshotContext.GetCurrentSnapshot()).ReturnsAsync(new Dictionary<int, POSTransaction>()
        {
            [txId] = posTx,
        });
        transactionLedgerContextMock.Setup(ledgerContext => ledgerContext.GetNonFinalized()).ReturnsAsync(new Dictionary<int, LedgerTransaction>());

        await job.DoUpdate(cutoff);

        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.MarkFinalized(cutoff));
        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.Add(It.IsAny<LedgerTransaction>()), Times.Never);
    }

    [TestMethod]
    public async Task DoUpdate_PreviouslyRevoked()
    {
        var txId = 1234;
        var cutoff = DateTime.Now;

        var posTx = new POSTransaction()
        {
            TransactionId = txId,
            CardNumber = "6543",
            LocationCode = "testLocation",
            ProductName = "testProduct",
            Amount = 12.34,
            Timestamp = DateTime.Now
        };

        var oldTimestamp = DateTime.Now.AddDays(-1);
        var ledgerTx = new LedgerTransaction()
        {
            TransactionId = txId,
            CardHash = SHA256.HashData(Encoding.UTF8.GetBytes("12345678")),
            CardLast4 = "5678",
            LocationCode = "oldLocation",
            ProductName = "oldProduct",
            Amount = 22.34,
            Timestamp = oldTimestamp,
            Status = TransactionStatus.Revoked
        };

        snapshotContextMock.Setup(snapshotContext => snapshotContext.GetCurrentSnapshot()).ReturnsAsync(new Dictionary<int, POSTransaction>()
        {
            [txId] = posTx,
        });
        transactionLedgerContextMock.Setup(ledgerContext => ledgerContext.GetNonFinalized()).ReturnsAsync(new Dictionary<int, LedgerTransaction>()
        {
            [txId] = ledgerTx
        });

        await job.DoUpdate(cutoff);

        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.MarkFinalized(cutoff));
        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.Add(It.IsAny<LedgerTransaction>()), Times.Never);

        CollectionAssert.AreEquivalent(SHA256.HashData(Encoding.UTF8.GetBytes("12345678")), ledgerTx.CardHash);
        Assert.AreEqual("5678", ledgerTx.CardLast4);
        Assert.AreEqual("oldLocation", ledgerTx.LocationCode);
        Assert.AreEqual("oldProduct", ledgerTx.ProductName);
        Assert.AreEqual(22.34, ledgerTx.Amount);
        Assert.AreEqual(oldTimestamp, ledgerTx.Timestamp);
        Assert.AreEqual(TransactionStatus.Revoked, ledgerTx.Status);
    }

    [TestMethod]
    public async Task DoUpdate_UpdateExisting()
    {
        var txId = 1234;
        var cutoff = DateTime.Now;

        var posTx = new POSTransaction()
        {
            TransactionId = txId,
            CardNumber = "23456543",
            LocationCode = "testLocation",
            ProductName = "testProduct",
            Amount = 12.34,
            Timestamp = DateTime.Now
        };

        var ledgerTx = new LedgerTransaction()
        {
            TransactionId = txId,
            CardHash = SHA256.HashData(Encoding.UTF8.GetBytes("12345678")),
            CardLast4 = "5678",
            LocationCode = "oldLocation",
            ProductName = "oldProduct",
            Amount = 22.34,
            Timestamp = DateTime.Now.AddDays(-1),
            Status = TransactionStatus.Pending,
        };

        snapshotContextMock.Setup(snapshotContext => snapshotContext.GetCurrentSnapshot()).ReturnsAsync(new Dictionary<int, POSTransaction>()
        {
            [txId] = posTx,
        });
        transactionLedgerContextMock.Setup(ledgerContext => ledgerContext.GetNonFinalized()).ReturnsAsync(new Dictionary<int, LedgerTransaction>()
        {
            [txId] = ledgerTx
        });

        await job.DoUpdate(cutoff);

        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.MarkFinalized(cutoff));
        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.Add(It.IsAny<LedgerTransaction>()), Times.Never);
        transactionLedgerContextMock.Verify(transactionLedgerContext => transactionLedgerContext.SaveAsync());

        CollectionAssert.AreEquivalent(SHA256.HashData(Encoding.UTF8.GetBytes(posTx.CardNumber)), ledgerTx.CardHash);
        Assert.AreEqual(posTx.CardNumber.Substring(posTx.CardNumber.Length - 4), ledgerTx.CardLast4);
        Assert.AreEqual(posTx.LocationCode, ledgerTx.LocationCode);
        Assert.AreEqual(posTx.ProductName, ledgerTx.ProductName);
        Assert.AreEqual(posTx.Amount, ledgerTx.Amount);
        Assert.AreEqual(posTx.Timestamp, ledgerTx.Timestamp);
        Assert.AreEqual(TransactionStatus.Pending, ledgerTx.Status);
    }

    [TestMethod]
    public async Task DoUpdate_PreviouslyFinalized()
    {
        var txId = 1234;
        var cutoff = DateTime.Now;

        var posTx = new POSTransaction()
        {
            TransactionId = txId,
            CardNumber = "6543",
            LocationCode = "testLocation",
            ProductName = "testProduct",
            Amount = 12.34,
            Timestamp = DateTime.Now
        };

        var oldTimestamp = DateTime.Now.AddDays(-1);
        var ledgerTx = new LedgerTransaction()
        {
            TransactionId = txId,
            CardHash = SHA256.HashData(Encoding.UTF8.GetBytes("12345678")),
            CardLast4 = "5678",
            LocationCode = "oldLocation",
            ProductName = "oldProduct",
            Amount = 22.34,
            Timestamp = oldTimestamp,
            Status = TransactionStatus.Finalized,
        };

        snapshotContextMock.Setup(snapshotContext => snapshotContext.GetCurrentSnapshot()).ReturnsAsync(new Dictionary<int, POSTransaction>()
        {
            [txId] = posTx,
        });
        transactionLedgerContextMock.Setup(ledgerContext => ledgerContext.GetNonFinalized()).ReturnsAsync(new Dictionary<int, LedgerTransaction>());
        transactionLedgerContextMock.Setup(ledgerContext => ledgerContext.GetFinalized(It.Is<IEnumerable<int>>(v => v.SequenceEqual(new[] { txId }))))
            .ReturnsAsync([ledgerTx]);

        await job.DoUpdate(cutoff);

        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.MarkFinalized(cutoff));
        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.Add(It.IsAny<LedgerTransaction>()), Times.Never);

        CollectionAssert.AreEquivalent(SHA256.HashData(Encoding.UTF8.GetBytes("12345678")), ledgerTx.CardHash);
        Assert.AreEqual("5678", ledgerTx.CardLast4);
        Assert.AreEqual("oldLocation", ledgerTx.LocationCode);
        Assert.AreEqual("oldProduct", ledgerTx.ProductName);
        Assert.AreEqual(22.34, ledgerTx.Amount);
        Assert.AreEqual(oldTimestamp, ledgerTx.Timestamp);
        Assert.AreEqual(TransactionStatus.Finalized, ledgerTx.Status);
    }

    [TestMethod]
    public async Task DoUpdate_BeforeCutoff()
    {
        var txId = 1234;
        var cutoff = DateTime.Now;

        var posTx = new POSTransaction()
        {
            TransactionId = txId,
            CardNumber = "6543",
            LocationCode = "testLocation",
            ProductName = "testProduct",
            Amount = 12.34,
            Timestamp = cutoff.AddDays(-1)
        };

        snapshotContextMock.Setup(snapshotContext => snapshotContext.GetCurrentSnapshot()).ReturnsAsync(new Dictionary<int, POSTransaction>()
        {
            [txId] = posTx,
        });
        transactionLedgerContextMock.Setup(ledgerContext => ledgerContext.GetNonFinalized()).ReturnsAsync(new Dictionary<int, LedgerTransaction>());

        await job.DoUpdate(cutoff);

        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.MarkFinalized(cutoff));
        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.Add(It.IsAny<LedgerTransaction>()), Times.Never);
    }

    [TestMethod]
    public async Task DoUpdate_New()
    {
        var txId = 1234;
        var cutoff = DateTime.Now;

        var posTx = new POSTransaction()
        {
            TransactionId = txId,
            CardNumber = "6543",
            LocationCode = "testLocation",
            ProductName = "testProduct",
            Amount = 12.34,
            Timestamp = DateTime.Now
        };

        snapshotContextMock.Setup(snapshotContext => snapshotContext.GetCurrentSnapshot()).ReturnsAsync(new Dictionary<int, POSTransaction>()
        {
            [txId] = posTx,
        });
        transactionLedgerContextMock.Setup(ledgerContext => ledgerContext.GetNonFinalized()).ReturnsAsync(new Dictionary<int, LedgerTransaction>());

        await job.DoUpdate(cutoff);

        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.MarkFinalized(cutoff));
        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.Add(It.Is<LedgerTransaction>(ledgerTx =>
            ledgerTx.TransactionId == txId &&
            ledgerTx.CardHash.SequenceEqual(SHA256.HashData(Encoding.UTF8.GetBytes(posTx.CardNumber))) &&
            ledgerTx.CardLast4 == posTx.CardNumber.Substring(posTx.CardNumber.Length - 4) &&
            ledgerTx.LocationCode == posTx.LocationCode &&
            ledgerTx.ProductName == posTx.ProductName &&
            ledgerTx.Amount == posTx.Amount &&
            ledgerTx.Timestamp == posTx.Timestamp &&
            ledgerTx.Status == TransactionStatus.Pending
        )));
        transactionLedgerContextMock.Verify(transactionLedgerContext => transactionLedgerContext.SaveAsync());
    }

    [TestMethod]
    public async Task DoUpdate_Revoke()
    {
        var txId = 1234;
        var cutoff = DateTime.Now;

        var ledgerTx = new LedgerTransaction()
        {
            TransactionId = txId,
            CardHash = [],
            CardLast4 = "6543",
            LocationCode = "testLocation",
            ProductName = "testProduct",
            Amount = 12.34,
            Timestamp = DateTime.Now,
            Status = TransactionStatus.Pending,
        };

        snapshotContextMock.Setup(snapshotContext => snapshotContext.GetCurrentSnapshot()).ReturnsAsync(new Dictionary<int, POSTransaction>());
        transactionLedgerContextMock.Setup(ledgerContext => ledgerContext.GetNonFinalized()).ReturnsAsync(new Dictionary<int, LedgerTransaction>()
        {
            [txId] = ledgerTx
        });

        await job.DoUpdate(cutoff);

        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.MarkFinalized(cutoff));
        transactionLedgerContextMock.Verify(ledgerContext => ledgerContext.Add(It.IsAny<LedgerTransaction>()), Times.Never);
        transactionLedgerContextMock.Verify(transactionLedgerContext => transactionLedgerContext.SaveAsync());

        Assert.AreEqual(TransactionStatus.Revoked, ledgerTx.Status);
    }
}


using Moq;
using System.Security.Cryptography;
using System.Text;
using TxProcessingJob;
using TxProcessingJob.EntityFramework;

namespace tx_snapshot_job_test
{
    [TestClass]
    public class EFTransactionLedgerServiceTest(TestContext testContext) : TransactionLedgerTestBase(testContext)
    {
        [TestMethod]
        public void GetContext()
        {
            var service = new EFTransactionLedgerService(ConnectionString);
            using var context = service.GetContext();

            Assert.IsExactInstanceOfType<TransactionLedgerContext>(context.GetPrivate("efContext"));
        }
    }

    [TestClass]
    public class EFTransactionLedgerServiceContextTest(TestContext testContext) : TransactionLedgerTestBase(testContext)
    {
        const int TestTransactionId1 = 2345;
        const int TestTransactionId2 = 3456;

        EFTransactionLedgerServiceContext NewLedgerContext()
        {
            return new EFTransactionLedgerServiceContext(CreateContext());
        }

        [TestMethod]
        public void Add()
        {
            var ledgerTx = new LedgerTransaction()
            {
                TransactionId = TestTransactionId1,
                CardHash = SHA256.HashData(Encoding.UTF8.GetBytes("12345678")),
                CardLast4 = "5678",
                LocationCode = "oldLocation",
                ProductName = "oldProduct",
                Amount = 22.34,
                Timestamp = DateTime.Now,
                Status = TransactionStatus.Revoked,
            };

            var ctxMock = new Mock<TransactionLedgerContext>(ConnectionString);
            using (var ctx = new EFTransactionLedgerServiceContext(ctxMock.Object))
            {
                ctx.Add(ledgerTx);
            }

            ctxMock.Verify(efContext => efContext.Add(ledgerTx));
            ctxMock.Verify(efContext => efContext.Dispose());
        }

        [TestMethod]
        public async Task SaveAsync()
        {
            var ctxMock = new Mock<TransactionLedgerContext>(ConnectionString);
            using (var ctx = new EFTransactionLedgerServiceContext(ctxMock.Object))
            {
                await ctx.SaveAsync();
            }

            ctxMock.Verify(efContext => efContext.SaveChangesAsync(default));
            ctxMock.Verify(efContext => efContext.Dispose());
        }

        [TestMethod]
        public async Task GetFinalized()
        {
            var ledgerTx1 = new LedgerTransaction()
            {
                TransactionId = TestTransactionId1,
                CardHash = SHA256.HashData(Encoding.UTF8.GetBytes("12345678")),
                CardLast4 = "5678",
                LocationCode = "oldLocation",
                ProductName = "oldProduct",
                Amount = 22.34,
                Timestamp = DateTime.Now,
                Status = TransactionStatus.Revoked,
            };
            var ledgerTx2 = new LedgerTransaction()
            {
                TransactionId = TestTransactionId2,
                CardHash = SHA256.HashData(Encoding.UTF8.GetBytes("12345678")),
                CardLast4 = "5678",
                LocationCode = "oldLocation",
                ProductName = "oldProduct",
                Amount = 22.34,
                Timestamp = DateTime.Now,
                Status = TransactionStatus.Finalized,
            };

            using var ctx = NewLedgerContext();
            ctx.Add(ledgerTx1);
            ctx.Add(ledgerTx2);
            await ctx.SaveAsync();

            var finalized = new List<LedgerTransaction>(await ctx.GetFinalized([TestTransactionId1, TestTransactionId2, 4567]));
            Assert.HasCount(1, finalized);
            Assert.AreEqual(TestTransactionId2, finalized[0].TransactionId);
        }

        [TestMethod]
        public async Task GetNonFinalized()
        {
            var ledgerTx1 = new LedgerTransaction()
            {
                TransactionId = TestTransactionId1,
                CardHash = SHA256.HashData(Encoding.UTF8.GetBytes("12345678")),
                CardLast4 = "5678",
                LocationCode = "oldLocation",
                ProductName = "oldProduct",
                Amount = 22.34,
                Timestamp = DateTime.Now,
                Status = TransactionStatus.Pending,
            };
            var ledgerTx2 = new LedgerTransaction()
            {
                TransactionId = TestTransactionId2,
                CardHash = SHA256.HashData(Encoding.UTF8.GetBytes("12345678")),
                CardLast4 = "5678",
                LocationCode = "oldLocation",
                ProductName = "oldProduct",
                Amount = 22.34,
                Timestamp = DateTime.Now,
                Status = TransactionStatus.Finalized,
            };

            using var ctx = NewLedgerContext();
            ctx.Add(ledgerTx1);
            ctx.Add(ledgerTx2);
            await ctx.SaveAsync();

            var nonFinalized = await ctx.GetNonFinalized();
            Assert.HasCount(1, nonFinalized);
            Assert.AreEqual(TestTransactionId1, nonFinalized[TestTransactionId1].TransactionId);
        }

        [TestMethod]
        public async Task MarkFinalized()
        {
            var cutoff = DateTime.Now.AddDays(-2);

            var ledgerTx1 = new LedgerTransaction()
            {
                TransactionId = TestTransactionId1,
                CardHash = SHA256.HashData(Encoding.UTF8.GetBytes("12345678")),
                CardLast4 = "5678",
                LocationCode = "oldLocation",
                ProductName = "oldProduct",
                Amount = 22.34,
                Timestamp = cutoff.AddDays(1),
                Status = TransactionStatus.Pending,
            };
            var ledgerTx2 = new LedgerTransaction()
            {
                TransactionId = TestTransactionId2,
                CardHash = SHA256.HashData(Encoding.UTF8.GetBytes("12345678")),
                CardLast4 = "5678",
                LocationCode = "oldLocation",
                ProductName = "oldProduct",
                Amount = 22.34,
                Timestamp = cutoff.AddDays(-1),
                Status = TransactionStatus.Pending,
            };

            using (var ctx = NewLedgerContext())
            {
                ctx.Add(ledgerTx1);
                ctx.Add(ledgerTx2);
                await ctx.SaveAsync();

                await ctx.MarkFinalized(cutoff);
            }

            using var dbCtx = CreateContext();
            Assert.AreEqual(TransactionStatus.Pending, (await (dbCtx.LedgerTransactions ?? throw new NullReferenceException()).FindAsync(TestTransactionId1) ?? throw new NullReferenceException()).Status);
            Assert.AreEqual(TransactionStatus.Finalized, (await (dbCtx.LedgerTransactions ?? throw new NullReferenceException()).FindAsync(TestTransactionId2) ?? throw new NullReferenceException()).Status);


        }
    }
}

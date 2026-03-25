using Microsoft.Data.Sqlite;
using System.Text;
using System.Security.Cryptography;
using TxProcessingJob;
using System.Data;
using Microsoft.EntityFrameworkCore;

namespace tx_snapshot_job_test
{
    [TestClass]
    public class TransactionLedgerContextTest(TestContext testContext) : TransactionLedgerTestBase(testContext)
    {

        const int TestTransactionId = 1234;

        [TestMethod]
        public async Task VerifyLedgerTransactions()
        {
            var timestamp = DateTime.Now;

            var initialAmount = 22.34;
            var ledgerTx = new LedgerTransaction()
            {
                TransactionId = TestTransactionId,
                CardHash = SHA256.HashData(Encoding.UTF8.GetBytes("12345678")),
                CardLast4 = "5678",
                LocationCode = "oldLocation",
                ProductName = "oldProduct",
                Amount = initialAmount,
                Timestamp = timestamp,
                Status = TransactionStatus.Pending
            };

            // Create
            using (var ctx = CreateContext())
            {
                Assert.IsNotNull(ctx.LedgerTransactions);
                ctx.LedgerTransactions.Add(ledgerTx);
                await ctx.SaveChangesAsync();
            }

            using (var con = new SqliteConnection(ConnectionString))
            {
                con.Open();
                using var cmd = con.CreateCommand();
                cmd.CommandText = @"
                SELECT
                  Cardhash,
                  CardLast4,
                  LocationCode,
                  ProductName,
                  Amount,
                  Timestamp,
                  Status
                FROM LedgerTransactions
                WHERE TransactionId = $id
                ";
                cmd.Parameters.AddWithValue("$id", TestTransactionId);

                using var reader = cmd.ExecuteReader();
                Assert.IsTrue(reader.Read());

                var paramIndex = 0;

                var hashStream = reader.GetStream(0);
                var hashData = new byte[hashStream.Length];
                hashStream.ReadExactly(hashData, paramIndex++, hashData.Length);
                CollectionAssert.AreEquivalent(ledgerTx.CardHash, hashData);

                Assert.AreEqual(ledgerTx.CardLast4, reader.GetString(paramIndex++));
                Assert.AreEqual(ledgerTx.LocationCode, reader.GetString(paramIndex++));
                Assert.AreEqual(ledgerTx.ProductName, reader.GetString(paramIndex++));
                Assert.AreEqual(ledgerTx.Amount, reader.GetDouble(paramIndex++));
                Assert.AreEqual(ledgerTx.Timestamp, reader.GetDateTime(paramIndex++));
                Assert.AreEqual(ledgerTx.Status, Enum.Parse<TransactionStatus>(reader.GetString(paramIndex++)));
            }


            // Read/Update
            var updatedAmount = 45.23;
            using (var ctx = CreateContext())
            {
                Assert.IsNotNull(ctx.LedgerTransactions);

                var foundTx = await ctx.LedgerTransactions.Where(e => e.TransactionId == TestTransactionId)
                    .Select(e => e).FirstAsync();

                Assert.IsNotNull(foundTx);
                Assert.AreEqual(ledgerTx.TransactionId, foundTx.TransactionId);
                CollectionAssert.AreEquivalent(ledgerTx.CardHash, foundTx.CardHash);
                Assert.AreEqual(ledgerTx.CardLast4, foundTx.CardLast4);
                Assert.AreEqual(ledgerTx.LocationCode, foundTx.LocationCode);
                Assert.AreEqual(ledgerTx.ProductName, foundTx.ProductName);
                Assert.AreEqual(ledgerTx.Amount, foundTx.Amount);
                Assert.AreEqual(ledgerTx.Timestamp, foundTx.Timestamp);
                Assert.AreEqual(ledgerTx.Status, foundTx.Status);

                foundTx.Amount = updatedAmount;

                await ctx.SaveChangesAsync();
            }

            using (var con = new SqliteConnection(ConnectionString))
            {
                con.Open();
                using var cmd = con.CreateCommand();
                cmd.CommandText = "SELECT Amount FROM LedgerTransactions WHERE TransactionId = $id";
                cmd.Parameters.AddWithValue("$id", TestTransactionId);

                using var reader = cmd.ExecuteReader();
                Assert.IsTrue(reader.Read());
                Assert.AreEqual(updatedAmount, reader.GetDouble(0));
            }
        }
    }
}

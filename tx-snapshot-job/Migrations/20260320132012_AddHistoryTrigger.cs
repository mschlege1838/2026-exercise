using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TxProcessingJob.Migrations
{
    /// <inheritdoc />
    public partial class AddHistoryTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
            CREATE TRIGGER trg_LedgerTransactions_hist_u
              AFTER UPDATE
              ON LedgerTransactions
              FOR EACH ROW
              BEGIN
                INSERT INTO TransactionHistory
                  (
                    Action,
                    TransactionId,
                    CardHash,
                    CardLast4,
                    LocationCode,
                    ProductName,
                    Amount,
                    TIMESTAMP,
                    Status
                  )
                  VALUES (
                    'U',
                    OLD.TransactionId,
                    OLD.CardHash,
                    OLD.CardLast4,
                    OLD.LocationCode,
                    OLD.ProductName,
                    OLD.Amount,
                    OLD.Timestamp,
                    OLD.Status
                  );
              END;
            ");

            migrationBuilder.Sql(@"
            CREATE TRIGGER trg_LedgerTransactions_hist_d
              AFTER DELETE
              ON LedgerTransactions
              FOR EACH ROW
              BEGIN
                INSERT INTO TransactionHistory
                  (
                    Action,
                    TransactionId,
                    CardHash,
                    CardLast4,
                    LocationCode,
                    ProductName,
                    Amount,
                    TIMESTAMP,
                    Status
                  )
                  VALUES (
                    'D',
                    OLD.TransactionId,
                    OLD.CardHash,
                    OLD.CardLast4,
                    OLD.LocationCode,
                    OLD.ProductName,
                    OLD.Amount,
                    OLD.Timestamp,
                    OLD.Status
                  );
              END;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER trg_LedgerTransactions_hist_u");
            migrationBuilder.Sql("DROP TRIGGER trg_LedgerTransactions_hist_d");
        }
    }
}

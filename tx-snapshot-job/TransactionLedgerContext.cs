
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;


namespace TxProcessingJob.EntityFramework
{
 
    /// <summary>
    /// Entity Framework context for transaction processing.
    /// </summary>
    /// <param name="connectionString">ADO.NET connection string.</param>
    public class TransactionLedgerContext(string connectionString) : DbContext
    {
        readonly string connectionString = connectionString;

        public DbSet<LedgerTransaction>? LedgerTransactions { get; set; }
        public DbSet<LedgerHistoryItem>? TransactionHistory { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite(connectionString);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LedgerTransaction>().Property(e => e.Status).HasConversion(
                v => v.ToString(),
                v => Enum.Parse<TransactionStatus>(v)
            );

            
            modelBuilder.Entity<LedgerHistoryItem>().Property(e => e.Action).HasConversion(
               v => v.ToString(),
               v => Enum.Parse<HistoryAction>(v)
            );
            modelBuilder.Entity<LedgerHistoryItem>().Property(e => e.LogDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");
            modelBuilder.Entity<LedgerHistoryItem>().Property(e => e.Status).HasConversion(
               v => v.ToString(),
               v => Enum.Parse<TransactionStatus>(v)
            );
        }
    }

    /// <summary>
    /// Design-time factory.
    /// </summary>
    public class TransactionLedgerContextFactory : IDesignTimeDbContextFactory<TransactionLedgerContext>
    {
        public TransactionLedgerContext CreateDbContext(string[] args)
        {
            return new TransactionLedgerContext(ApplicationConfigurationProvider.GetConfiguration()["ConnectionString"] ?? throw new NullReferenceException("ConnectionString is required in appsetttings."));
        }
    }

   
}

using FinanceService.Models;
using Microsoft.EntityFrameworkCore;

namespace FinanceService.Data
{
    /// <summary>
    /// EF Core DbContext for FinanceDB. Owns Invoices, Payments, Scholarships.
    /// Cross-service references (StudentID, IssuedBy/RecordedBy/AwardedBy
    /// UserIDs) are stored as plain ints — no SQL FK constraint, validation
    /// happens at the service boundary via HTTP calls.
    /// </summary>
    public class FinanceDbContext : DbContext
    {
        public FinanceDbContext(DbContextOptions<FinanceDbContext> options)
            : base(options) { }

        public DbSet<Invoice>     Invoices     => Set<Invoice>();
        public DbSet<Payment>     Payments     => Set<Payment>();
        public DbSet<Scholarship> Scholarships => Set<Scholarship>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Invoice — indexed for common query patterns
            modelBuilder.Entity<Invoice>(entity =>
            {
                entity.ToTable("Invoices");
                entity.HasIndex(i => i.StudentID);
                entity.HasIndex(i => i.Status);
                entity.HasIndex(i => new { i.StudentID, i.Status });
                entity.HasIndex(i => i.DueDate);
            });

            // Payment — has a real intra-DB FK to Invoice
            modelBuilder.Entity<Payment>(entity =>
            {
                entity.ToTable("Payments");
                entity.HasIndex(p => p.InvoiceID);
                entity.HasIndex(p => p.StudentID);
                entity.HasIndex(p => p.Status);
                entity.HasIndex(p => p.PaidAt);

                entity.HasOne(p => p.Invoice)
                      .WithMany()
                      .HasForeignKey(p => p.InvoiceID)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Scholarship
            modelBuilder.Entity<Scholarship>(entity =>
            {
                entity.ToTable("Scholarships");
                entity.HasIndex(s => s.StudentID);
                entity.HasIndex(s => s.Status);
                entity.HasIndex(s => new { s.StudentID, s.Status });
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}

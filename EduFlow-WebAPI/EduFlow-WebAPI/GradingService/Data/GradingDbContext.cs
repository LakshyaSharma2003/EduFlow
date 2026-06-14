using GradingService.Models;
using Microsoft.EntityFrameworkCore;

namespace GradingService.Data
{
    public class GradingDbContext : DbContext
    {
        public GradingDbContext(DbContextOptions<GradingDbContext> options)
            : base(options)
        {
        }

        public DbSet<Grade> Grades { get; set; }
        public DbSet<Transcript> Transcripts { get; set; }
        public DbSet<GradeChangeRequest> GradeChangeRequests { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ── Grade ──
            // One grade per enrolment — no duplicates allowed.
            modelBuilder.Entity<Grade>(entity =>
            {
                entity.HasIndex(g => g.EnrollmentID).IsUnique();
                entity.Property(g => g.MarksObtained).HasColumnType("decimal(5,2)");
                entity.Property(g => g.RecordedAt).HasDefaultValueSql("GETUTCDATE()");
            });

            // ── Transcript ──
            // (StudentID, Version) is unique — versioning per student.
            modelBuilder.Entity<Transcript>(entity =>
            {
                entity.HasIndex(t => new { t.StudentID, t.Version }).IsUnique();
                entity.Property(t => t.GPA).HasColumnType("decimal(4,2)");
                entity.Property(t => t.IssuedAt).HasDefaultValueSql("GETUTCDATE()");
            });

            // ── GradeChangeRequest ──
            modelBuilder.Entity<GradeChangeRequest>(entity =>
            {
                entity.HasIndex(r => r.GradeID);
                entity.HasIndex(r => r.Status);
                entity.Property(r => r.OldMarks).HasColumnType("decimal(5,2)");
                entity.Property(r => r.NewMarks).HasColumnType("decimal(5,2)");
                entity.Property(r => r.RequestedAt).HasDefaultValueSql("GETUTCDATE()");
            });
        }
    }
}

using Microsoft.EntityFrameworkCore;
using StudentService.Models;

namespace StudentService.Data
{
    public class StudentDbContext : DbContext
    {
        public StudentDbContext(DbContextOptions<StudentDbContext> options) : base(options) { }

        public DbSet<Student> Students { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ── Student table ──
            modelBuilder.Entity<Student>(entity =>
            {
                entity.HasKey(e => e.StudentID);

                // RollNumber must be unique across all students
                entity.HasIndex(e => e.RollNumber).IsUnique();

                // UserID must be unique — one User can only have one Student profile
                entity.HasIndex(e => e.UserID).IsUnique();

                entity.Property(e => e.Status)
                      .HasDefaultValue("Active");

                entity.Property(e => e.CreatedAt)
                      .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(e => e.ContactInfoJSON)
                      .HasColumnType("text");

                entity.Property(e => e.AddressJSON)
                      .HasColumnType("text");
            });

            // ── Enrollment table ──
            modelBuilder.Entity<Enrollment>(entity =>
            {
                entity.HasKey(e => e.EnrollID);

                // A student can only be enrolled in a given course once per semester
                entity.HasIndex(e => new { e.StudentID, e.CourseID, e.Semester })
                      .IsUnique();

                entity.Property(e => e.Status)
                      .HasDefaultValue("Active");

                entity.Property(e => e.EnrolledAt)
                      .HasDefaultValueSql("GETUTCDATE()");

                // GradeID is nullable — set by GradingService (M6) after the course ends
                entity.Property(e => e.GradeID)
                      .IsRequired(false);

                // Many Enrollments → one Student
                // Restrict delete: keep enrollment history even if student is deactivated
                entity.HasOne(e => e.Student)
                      .WithMany(s => s.Enrollments)
                      .HasForeignKey(e => e.StudentID)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}

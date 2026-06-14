using CourseCatalogService.Models;
using Microsoft.EntityFrameworkCore;

namespace CourseCatalogService.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Course> Courses { get; set; }
        public DbSet<Curriculum> Curricula { get; set; }
        public DbSet<Department> Departments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Department>(entity =>
            {
                entity.HasKey(d => d.DeptID);
                entity.HasIndex(d => d.Code).IsUnique();
            });

            modelBuilder.Entity<Course>(entity =>
            {
                entity.HasKey(c => c.CourseID);
                entity.HasIndex(c => c.Code).IsUnique();
                entity.HasOne(c => c.Department)
                      .WithMany(d => d.Courses)
                      .HasForeignKey(c => c.DepartmentID)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Curriculum>(entity =>
            {
                entity.HasKey(c => c.CurriculumID);
                entity.HasOne(c => c.Department)
                      .WithMany(d => d.Curricula)
                      .HasForeignKey(c => c.DepartmentID)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}

using Microsoft.EntityFrameworkCore;
using TimetableSchedulingService.Models;

namespace TimetableSchedulingService.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Timetable> Timetables { get; set; }
        public DbSet<Room> Rooms { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Room>(entity =>
            {
                entity.HasKey(r => r.RoomID);
                entity.HasIndex(r => new { r.Building, r.Name }).IsUnique();
            });

            modelBuilder.Entity<Timetable>(entity =>
            {
                entity.HasKey(t => t.TimetableID);

                entity.HasOne(t => t.Room)
                      .WithMany(r => r.Timetables)
                      .HasForeignKey(t => t.RoomID)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(t => new { t.CourseID, t.Semester });
                entity.HasIndex(t => new { t.FacultyID, t.Semester });
                entity.HasIndex(t => new { t.RoomID, t.DayOfWeek, t.Semester });
            });
        }
    }
}

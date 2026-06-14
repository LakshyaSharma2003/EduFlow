using Microsoft.EntityFrameworkCore;
using NotificationService.Models;

namespace NotificationService.Data
{
    public class NotificationDbContext : DbContext
    {
        public NotificationDbContext(DbContextOptions<NotificationDbContext> options)
            : base(options) { }

        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<TaskItem>     Tasks         => Set<TaskItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Notification — indexed for common query patterns
            modelBuilder.Entity<Notification>(entity =>
            {
                entity.ToTable("Notifications");
                entity.HasIndex(n => n.UserID);
                entity.HasIndex(n => new { n.UserID, n.Status });
                entity.HasIndex(n => n.CreatedAt);
            });

            // TaskItem — note table name is "Tasks" even though class is TaskItem
            modelBuilder.Entity<TaskItem>(entity =>
            {
                entity.ToTable("Tasks");
                entity.HasIndex(t => t.AssignedToUserID);
                entity.HasIndex(t => new { t.AssignedToUserID, t.Status });
                entity.HasIndex(t => t.DueDate);
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}

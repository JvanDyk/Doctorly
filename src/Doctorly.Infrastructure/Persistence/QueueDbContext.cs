using Doctorly.Domain.Entities.Queue;
using Microsoft.EntityFrameworkCore;

namespace Doctorly.Infrastructure.Persistence
{
    public class QueueDbContext : DbContext
    {
        public QueueDbContext(DbContextOptions<QueueDbContext> options)
            : base(options)
        {
        }

        public DbSet<QueueMessage> QueueMessages { get; set; }
        public DbSet<QueueHistory> QueueHistory { get; set; }
        public DbSet<FailedNotification> FailedNotifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<QueueMessage>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.MessageType)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Payload)
                    .IsRequired();

                entity.Property(e => e.Status)
                    .IsRequired();

                entity.Property(e => e.ErrorMessage)
                    .HasMaxLength(2000);

                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.ScheduledAt);
            });

            modelBuilder.Entity<QueueHistory>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.MessageType)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Payload)
                    .IsRequired();

                entity.HasIndex(e => e.QueueMessageId);
                entity.HasIndex(e => e.ProcessedAt);
                entity.HasIndex(e => e.Status);
            });

            modelBuilder.Entity<FailedNotification>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.RecipientEmail)
                    .IsRequired()
                    .HasMaxLength(320);

                entity.Property(e => e.NotificationType)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.LastErrorMessage)
                    .HasMaxLength(2000);

                entity.HasIndex(e => e.EventId);
                entity.HasIndex(e => e.RecipientEmail);
                entity.HasIndex(e => e.CanRetry);
            });
        }
    }
}

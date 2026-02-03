using Doctorly.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Doctorly.Infrastructure.Persistence
{
    public class DoctorlyDbContext : DbContext
    {
        public DoctorlyDbContext(DbContextOptions<DoctorlyDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<CalendarEvent> CalendarEvents { get; set; }
        public DbSet<EventAttendee> EventAttendees { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.FullName)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(e => e.Email)
                    .IsRequired()
                    .HasMaxLength(320);

                entity.Property(e => e.PhoneNumber)
                    .HasMaxLength(20);

                entity.HasIndex(e => e.Email)
                    .IsUnique();

                entity.HasMany(u => u.OrganizedEvents)
                    .WithOne(e => e.Organizer)
                    .HasForeignKey(e => e.OrganizerId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<CalendarEvent>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Title)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(e => e.Description)
                    .HasMaxLength(2000);

                entity.Property(e => e.Location)
                    .HasMaxLength(500);

                entity.Property(e => e.StartTime)
                    .IsRequired();

                entity.Property(e => e.EndTime)
                    .IsRequired();

                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                entity.Property(e => e.UpdatedAt)
                    .IsRequired();

                entity.HasIndex(e => e.StartTime);
                entity.HasIndex(e => e.OrganizerId);
            });

            modelBuilder.Entity<EventAttendee>(entity =>
            {
                entity.HasKey(ea => new { ea.CalendarEventId, ea.UserId });

                entity.Property(ea => ea.Status)
                    .IsRequired();

                entity.HasOne(ea => ea.CalendarEvent)
                    .WithMany(e => e.Attendees)
                    .HasForeignKey(ea => ea.CalendarEventId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(ea => ea.User)
                    .WithMany(u => u.AttendingEvents)
                    .HasForeignKey(ea => ea.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(ea => ea.UserId);
                entity.HasIndex(ea => ea.CalendarEventId);
            });
        }
    }
}

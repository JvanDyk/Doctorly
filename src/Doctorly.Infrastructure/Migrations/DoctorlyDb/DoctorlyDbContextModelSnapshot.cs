using System;
using Doctorly.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Doctorly.Infrastructure.Migrations.DoctorlyDb
{
    [DbContext(typeof(DoctorlyDbContext))]
    partial class DoctorlyDbContextModelSnapshot : ModelSnapshot
    {
        protected override void BuildModel(ModelBuilder modelBuilder)
        {
            modelBuilder.HasAnnotation("ProductVersion", "5.0.17");

            modelBuilder.Entity("Doctorly.Domain.Entities.User", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("TEXT");

                b.Property<DateTime>("CreatedAt")
                    .HasColumnType("TEXT");

                b.Property<string>("Email")
                    .IsRequired()
                    .HasMaxLength(320)
                    .HasColumnType("TEXT");

                b.Property<string>("FullName")
                    .IsRequired()
                    .HasMaxLength(200)
                    .HasColumnType("TEXT");

                b.Property<string>("PhoneNumber")
                    .HasMaxLength(20)
                    .HasColumnType("TEXT");

                b.Property<DateTime>("UpdatedAt")
                    .HasColumnType("TEXT");

                b.HasKey("Id");

                b.HasIndex("Email")
                    .IsUnique();

                b.ToTable("Users");
            });

            modelBuilder.Entity("Doctorly.Domain.Entities.CalendarEvent", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("TEXT");

                b.Property<DateTime>("CreatedAt")
                    .HasColumnType("TEXT");

                b.Property<string>("Description")
                    .HasMaxLength(2000)
                    .HasColumnType("TEXT");

                b.Property<DateTime>("EndTime")
                    .HasColumnType("TEXT");

                b.Property<bool>("IsCancelled")
                    .HasColumnType("INTEGER");

                b.Property<string>("Location")
                    .HasMaxLength(500)
                    .HasColumnType("TEXT");

                b.Property<Guid>("OrganizerId")
                    .HasColumnType("TEXT");

                b.Property<DateTime>("StartTime")
                    .HasColumnType("TEXT");

                b.Property<string>("Title")
                    .IsRequired()
                    .HasMaxLength(200)
                    .HasColumnType("TEXT");

                b.Property<DateTime>("UpdatedAt")
                    .HasColumnType("TEXT");

                b.HasKey("Id");

                b.HasIndex("OrganizerId");

                b.HasIndex("StartTime");

                b.ToTable("CalendarEvents");
            });

            modelBuilder.Entity("Doctorly.Domain.Entities.EventAttendee", b =>
            {
                b.Property<Guid>("CalendarEventId")
                    .HasColumnType("TEXT");

                b.Property<Guid>("UserId")
                    .HasColumnType("TEXT");

                b.Property<int>("Status")
                    .HasColumnType("INTEGER");

                b.HasKey("CalendarEventId", "UserId");

                b.HasIndex("CalendarEventId");

                b.HasIndex("UserId");

                b.ToTable("EventAttendees");
            });

            modelBuilder.Entity("Doctorly.Domain.Entities.CalendarEvent", b =>
            {
                b.HasOne("Doctorly.Domain.Entities.User", "Organizer")
                    .WithMany("OrganizedEvents")
                    .HasForeignKey("OrganizerId")
                    .OnDelete(DeleteBehavior.Restrict)
                    .IsRequired();

                b.Navigation("Organizer");
            });

            modelBuilder.Entity("Doctorly.Domain.Entities.EventAttendee", b =>
            {
                b.HasOne("Doctorly.Domain.Entities.CalendarEvent", "CalendarEvent")
                    .WithMany("Attendees")
                    .HasForeignKey("CalendarEventId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();

                b.HasOne("Doctorly.Domain.Entities.User", "User")
                    .WithMany("AttendingEvents")
                    .HasForeignKey("UserId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();

                b.Navigation("CalendarEvent");

                b.Navigation("User");
            });

            modelBuilder.Entity("Doctorly.Domain.Entities.User", b =>
            {
                b.Navigation("AttendingEvents");

                b.Navigation("OrganizedEvents");
            });

            modelBuilder.Entity("Doctorly.Domain.Entities.CalendarEvent", b =>
            {
                b.Navigation("Attendees");
            });
        }
    }
}

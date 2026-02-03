using System;
using Doctorly.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Doctorly.Infrastructure.Migrations.QueueDb
{
    [DbContext(typeof(QueueDbContext))]
    partial class QueueDbContextModelSnapshot : ModelSnapshot
    {
        protected override void BuildModel(ModelBuilder modelBuilder)
        {
            modelBuilder.HasAnnotation("ProductVersion", "5.0.17");

            modelBuilder.Entity("Doctorly.Domain.Entities.Queue.QueueMessage", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("TEXT");

                b.Property<DateTime>("CreatedAt")
                    .HasColumnType("TEXT");

                b.Property<string>("ErrorMessage")
                    .HasMaxLength(2000)
                    .HasColumnType("TEXT");

                b.Property<int>("MaxRetries")
                    .HasColumnType("INTEGER");

                b.Property<string>("MessageType")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("TEXT");

                b.Property<string>("Payload")
                    .IsRequired()
                    .HasColumnType("TEXT");

                b.Property<DateTime?>("ProcessedAt")
                    .HasColumnType("TEXT");

                b.Property<int>("RetryCount")
                    .HasColumnType("INTEGER");

                b.Property<DateTime>("ScheduledAt")
                    .HasColumnType("TEXT");

                b.Property<int>("Status")
                    .HasColumnType("INTEGER");

                b.HasKey("Id");

                b.HasIndex("Status");

                b.HasIndex("ScheduledAt");

                b.ToTable("QueueMessages");
            });

            modelBuilder.Entity("Doctorly.Domain.Entities.Queue.QueueHistory", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("TEXT");

                b.Property<string>("ErrorMessage")
                    .HasColumnType("TEXT");

                b.Property<string>("MessageType")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("TEXT");

                b.Property<string>("Payload")
                    .IsRequired()
                    .HasColumnType("TEXT");

                b.Property<DateTime>("ProcessedAt")
                    .HasColumnType("TEXT");

                b.Property<Guid>("QueueMessageId")
                    .HasColumnType("TEXT");

                b.Property<int>("Status")
                    .HasColumnType("INTEGER");

                b.HasKey("Id");

                b.HasIndex("QueueMessageId");

                b.HasIndex("ProcessedAt");

                b.HasIndex("Status");

                b.ToTable("QueueHistory");
            });

            modelBuilder.Entity("Doctorly.Domain.Entities.Queue.FailedNotification", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("TEXT");

                b.Property<bool>("CanRetry")
                    .HasColumnType("INTEGER");

                b.Property<DateTime>("CreatedAt")
                    .HasColumnType("TEXT");

                b.Property<Guid>("EventId")
                    .HasColumnType("TEXT");

                b.Property<int>("FailureCount")
                    .HasColumnType("INTEGER");

                b.Property<DateTime>("LastAttemptAt")
                    .HasColumnType("TEXT");

                b.Property<string>("LastErrorMessage")
                    .HasMaxLength(2000)
                    .HasColumnType("TEXT");

                b.Property<string>("NotificationType")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("TEXT");

                b.Property<string>("RecipientEmail")
                    .IsRequired()
                    .HasMaxLength(320)
                    .HasColumnType("TEXT");

                b.Property<string>("RecipientName")
                    .HasColumnType("TEXT");

                b.HasKey("Id");

                b.HasIndex("EventId");

                b.HasIndex("RecipientEmail");

                b.HasIndex("CanRetry");

                b.ToTable("FailedNotifications");
            });
        }
    }
}

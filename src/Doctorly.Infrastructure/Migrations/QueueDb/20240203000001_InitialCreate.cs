using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Doctorly.Infrastructure.Migrations.QueueDb
{
    public partial class InitialCreate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QueueMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    MessageType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Payload = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    RetryCount = table.Column<int>(type: "INTEGER", nullable: false),
                    MaxRetries = table.Column<int>(type: "INTEGER", nullable: false),
                    ErrorMessage = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ScheduledAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QueueMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "QueueHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    QueueMessageId = table.Column<Guid>(type: "TEXT", nullable: false),
                    MessageType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Payload = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ErrorMessage = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QueueHistory", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FailedNotifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    EventId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RecipientEmail = table.Column<string>(type: "TEXT", maxLength: 320, nullable: false),
                    RecipientName = table.Column<string>(type: "TEXT", nullable: true),
                    NotificationType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    FailureCount = table.Column<int>(type: "INTEGER", nullable: false),
                    LastAttemptAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastErrorMessage = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    CanRetry = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FailedNotifications", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QueueMessages_Status",
                table: "QueueMessages",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_QueueMessages_ScheduledAt",
                table: "QueueMessages",
                column: "ScheduledAt");

            migrationBuilder.CreateIndex(
                name: "IX_QueueHistory_QueueMessageId",
                table: "QueueHistory",
                column: "QueueMessageId");

            migrationBuilder.CreateIndex(
                name: "IX_QueueHistory_ProcessedAt",
                table: "QueueHistory",
                column: "ProcessedAt");

            migrationBuilder.CreateIndex(
                name: "IX_QueueHistory_Status",
                table: "QueueHistory",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_FailedNotifications_EventId",
                table: "FailedNotifications",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_FailedNotifications_RecipientEmail",
                table: "FailedNotifications",
                column: "RecipientEmail");

            migrationBuilder.CreateIndex(
                name: "IX_FailedNotifications_CanRetry",
                table: "FailedNotifications",
                column: "CanRetry");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QueueMessages");

            migrationBuilder.DropTable(
                name: "QueueHistory");

            migrationBuilder.DropTable(
                name: "FailedNotifications");
        }
    }
}

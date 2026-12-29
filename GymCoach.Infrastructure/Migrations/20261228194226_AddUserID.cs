using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymCoach.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserID : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_workout_sessions_PerformedAt",
                table: "workout_sessions");

            migrationBuilder.DropIndex(
                name: "IX_routines_CreatedAt",
                table: "routines");

            migrationBuilder.AddColumn<Guid>(
                name: "UserId",
                table: "workout_sessions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "UserId",
                table: "routines",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_workout_sessions_UserId_PerformedAt",
                table: "workout_sessions",
                columns: new[] { "UserId", "PerformedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_routines_UserId_CreatedAt",
                table: "routines",
                columns: new[] { "UserId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_workout_sessions_UserId_PerformedAt",
                table: "workout_sessions");

            migrationBuilder.DropIndex(
                name: "IX_routines_UserId_CreatedAt",
                table: "routines");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "workout_sessions");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "routines");

            migrationBuilder.CreateIndex(
                name: "IX_workout_sessions_PerformedAt",
                table: "workout_sessions",
                column: "PerformedAt");

            migrationBuilder.CreateIndex(
                name: "IX_routines_CreatedAt",
                table: "routines",
                column: "CreatedAt");
        }
    }
}

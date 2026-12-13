using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymCoach.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkoutSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "workout_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PerformedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RoutineId = table.Column<Guid>(type: "uuid", nullable: true),
                    DayNumber = table.Column<int>(type: "integer", nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workout_sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_workout_sessions_routines_RoutineId",
                        column: x => x.RoutineId,
                        principalTable: "routines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "logged_sets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    ExerciseSlug = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SetNumber = table.Column<int>(type: "integer", nullable: false),
                    Reps = table.Column<int>(type: "integer", nullable: true),
                    DurationSeconds = table.Column<int>(type: "integer", nullable: true),
                    WeightKg = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_logged_sets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_logged_sets_workout_sessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "workout_sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_logged_sets_ExerciseSlug",
                table: "logged_sets",
                column: "ExerciseSlug");

            migrationBuilder.CreateIndex(
                name: "IX_logged_sets_SessionId",
                table: "logged_sets",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_workout_sessions_PerformedAt",
                table: "workout_sessions",
                column: "PerformedAt");

            migrationBuilder.CreateIndex(
                name: "IX_workout_sessions_RoutineId",
                table: "workout_sessions",
                column: "RoutineId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "logged_sets");

            migrationBuilder.DropTable(
                name: "workout_sessions");
        }
    }
}

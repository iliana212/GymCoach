using Microsoft.EntityFrameworkCore;

namespace GymCoach.Infrastructure.Persistence
{
	public sealed class RoutineEntity
	{
		public Guid Id { get; set; }
		public Guid UserId { get; set; }   // "sub" of the Keycloak user; there is no users table
		public DateTimeOffset CreatedAt { get; set; }
		public string Name { get; set; } = "";
		public string Content { get; set; } = "{}";   // la rutina serializada, columna jsonb
	}

	public sealed class SessionEntity
	{
		public Guid Id { get; set; }
		public Guid UserId { get; set; }
		public DateTimeOffset PerformedAt { get; set; }
		public Guid? RoutineId { get; set; }
		public int? DayNumber { get; set; }
		public string? Notes { get; set; }
		public List<LoggedSetEntity> Sets { get; set; } = [];
	}

	public sealed class LoggedSetEntity
	{
		public Guid Id { get; set; }
		public Guid SessionId { get; set; }
		public int Position { get; set; }
		public string ExerciseSlug { get; set; } = "";
		public int SetNumber { get; set; }
		public int? Reps { get; set; }
		public int? DurationSeconds { get; set; }
		public decimal? WeightKg { get; set; }
	}

	public sealed class GymCoachDbContext(DbContextOptions<GymCoachDbContext> options) : DbContext(options)
	{
		public DbSet<RoutineEntity> Routines => Set<RoutineEntity>();
		public DbSet<SessionEntity> Sessions => Set<SessionEntity>();
		public DbSet<LoggedSetEntity> LoggedSets => Set<LoggedSetEntity>();

		protected override void OnModelCreating(ModelBuilder b)
		{
			b.Entity<RoutineEntity>(e =>
			{
				e.ToTable("routines");
				e.HasKey(x => x.Id);
				e.Property(x => x.Name).HasMaxLength(200).IsRequired();
				e.Property(x => x.Content).HasColumnType("jsonb").IsRequired();
				e.HasIndex(x => new { x.UserId, x.CreatedAt });
			});

			b.Entity<SessionEntity>(e =>
			{
				e.ToTable("workout_sessions");
				e.HasKey(x => x.Id);
				e.Property(x => x.Notes).HasMaxLength(500);
				e.HasIndex(x => new { x.UserId, x.PerformedAt });
				e.HasOne<RoutineEntity>().WithMany().HasForeignKey(x => x.RoutineId).OnDelete(DeleteBehavior.SetNull);
				e.HasMany(x => x.Sets).WithOne().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
			});

			b.Entity<LoggedSetEntity>(e =>
			{
				e.ToTable("logged_sets");
				e.HasKey(x => x.Id);
				e.Property(x => x.ExerciseSlug).HasMaxLength(200).IsRequired();
				e.Property(x => x.WeightKg).HasPrecision(6, 2);
				e.HasIndex(x => x.ExerciseSlug);
			});
		}
	}
}

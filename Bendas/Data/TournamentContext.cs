using Bendas.Models;
using Microsoft.EntityFrameworkCore;

namespace Bendas.Data
{
	public class TournamentContext : DbContext
	{
		public TournamentContext(DbContextOptions<TournamentContext> options)
			: base(options) { }

		public DbSet<Player> Players => Set<Player>();
		public DbSet<TournamentInfo> TournamentInfos => Set<TournamentInfo>();
		public DbSet<Match> Matches => Set<Match>();
		public DbSet<MatchPlayer> MatchPlayers => Set<MatchPlayer>();

		public DbSet<ArchivedTournament> ArchivedTournaments => Set<ArchivedTournament>();
		public DbSet<ArchivedPlayer> ArchivedPlayers => Set<ArchivedPlayer>();
		public DbSet<ArchivedMatch> ArchivedMatches => Set<ArchivedMatch>();

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<MatchPlayer>()
				.HasKey(mp => new { mp.MatchId, mp.PlayerId });

			modelBuilder.Entity<MatchPlayer>()
				.HasOne(mp => mp.Match)
				.WithMany()
				.HasForeignKey(mp => mp.MatchId);

			modelBuilder.Entity<MatchPlayer>()
				.HasOne(mp => mp.Player)
				.WithMany(p => p.MatchPlayers)
				.HasForeignKey(mp => mp.PlayerId);
		}

		public static class DbSeeder
		{
			public static void Seed(TournamentContext _db)
			{
				if (!_db.TournamentInfos.Any())
				{
					_db.TournamentInfos.Add(new TournamentInfo
					{
						Courts = 4,
					});

					_db.SaveChanges();
				}

			}
		}
	}
}

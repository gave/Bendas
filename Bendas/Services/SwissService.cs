using Bendas.Controllers;
using Bendas.Data;
using Bendas.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using System.Globalization;

namespace Bendas.Services
{
	public class SwissService
	{
		const int FLOAT_WARNING_THRESHOLD = 7;

		private readonly TournamentContext _db;
		private readonly IStringLocalizer<SwissService> _localizer;

		public SwissService(TournamentContext db, IStringLocalizer<SwissService> localizer)
		{
			_db = db;
			_localizer = localizer;
		}

		public async Task<List<Match>> GeneratePairingsAsync(int round)
		{
			var players = await _db.Players
				.Include(p => p.MatchPlayers)
					.ThenInclude(mp => mp.Match)
				.OrderByDescending(p => p.Score)
				.ThenByDescending(p => p.Buchholz)
				.ToListAsync();

			var courtNumber = _db.TournamentInfos.Any() ? _db.TournamentInfos.First().Courts : 4;

			var matches = new List<Match>();
			var isRepeat = false;

			// ===== BYE =====
			if (players.Count % 2 == 1)
			{
				var bye = players
					.Where(p => !p.HadBye)
					.OrderBy(p => p.Score)
					.ThenBy(p => p.Buchholz)
					.FirstOrDefault();

				if (bye == null)
				{
					foreach (var p in players)
						p.HadBye = false;

					bye = players.OrderBy(p => p.Score).ThenBy(p => p.Buchholz).First();
				}

				bye.Score += 3;
				bye.HadBye = true;

				var byeMatch = new Match
				{
					Round = round,
					PlayerAId = bye.Id,
					Warnings = new() { "Received BYE" },
				};

				matches.Add(byeMatch);
				bye.MatchPlayers.Add(new MatchPlayer { Match = byeMatch });

				players.Remove(bye);
			}

			// ===== BACKTRACKING PAIRING =====
			var pairings = new List<(Player A, Player B)>();

			if (!BacktrackPair(players, pairings))
			{
				_db.MatchPlayers.RemoveRange(_db.MatchPlayers);
				players.ForEach(p => p.MatchPlayers.Clear());
				BacktrackPair(players, pairings);
				isRepeat = true;
			}

			int court = 1;

			// ===== CREATE MATCHES =====
			foreach (var (a, b) in pairings)
			{
				if (court > courtNumber)
					court = 1;

				var match = new Match
				{
					Round = round,
					PlayerAId = a.Id,
					PlayerBId = b.Id,
					IsRepeat = isRepeat,
					IsScoreFloat = Math.Abs(a.Score - b.Score) > FLOAT_WARNING_THRESHOLD,
					Court = court++
				};

				if (match.IsScoreFloat)
					match.Warnings.Add("Large score difference");

				if (match.IsRepeat)
					match.Warnings.Add("Repeat opponent");

				a.MatchPlayers.Add(new MatchPlayer { Match = match });
				b.MatchPlayers.Add(new MatchPlayer { Match = match });

				matches.Add(match);
			}

			_db.Matches.AddRange(matches);
			await _db.SaveChangesAsync();

			return matches;
		}

		private bool BacktrackPair(
			List<Player> remaining,
			List<(Player A, Player B)> result)
		{
			if (!remaining.Any())
				return true;

			var player = remaining[0];

			var opponents = remaining
				.Skip(1)
				.Where(p => !AlreadyPlayed(player, p))
				.OrderBy(p => Math.Abs(p.Score - player.Score))
				.ThenBy(p => p.Buchholz)
				.ToList();

			foreach (var opponent in opponents)
			{
				result.Add((player, opponent));

				var next = new List<Player>(remaining);
				next.Remove(player);
				next.Remove(opponent);

				if (BacktrackPair(next, result))
					return true;

				result.RemoveAt(result.Count - 1);
			}

			return false;
		}

		private bool AlreadyPlayed(Player a, Player b)
		{
			return a.MatchPlayers.Any(mp =>
				mp.Match.PlayerAId == b.Id ||
				mp.Match.PlayerBId == b.Id);
		}

	}
}


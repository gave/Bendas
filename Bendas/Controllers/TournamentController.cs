using Bendas.Data;
using Bendas.Hubs;
using Bendas.Models;
using Bendas.Services;
using Bendas.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using System.Text;

namespace Bendas.Controllers
{
	[Authorize]
	public class TournamentController : Controller
	{
		private readonly TournamentContext _db;
		private readonly SwissService _swiss;
		private readonly IHubContext<TournamentHub> _hub;
		private readonly IStringLocalizer<TournamentController> _localizer;

		public TournamentController(TournamentContext db, SwissService swiss, IHubContext<TournamentHub> hub, IStringLocalizer<TournamentController> localizer)
		{
			_db = db;
			_swiss = swiss;
			_hub = hub;
			_localizer = localizer;
		}

		public async Task<IActionResult> Index()
		{
			var model = new TournamentViewModel {
				Courts = _db.TournamentInfos.Any() ? _db.TournamentInfos.First().Courts : 4,
				Players = await _db.Players
				.OrderByDescending(p => p.Score)
				.ThenByDescending(p => p.Buchholz)
				.AsAsyncEnumerable()
				.ToListAsync()
			};

			return View(model);
		}

		public async Task<IActionResult> Pairings(int round)
		{
			var matches = await _swiss.GeneratePairingsAsync(round);
			await _hub.Clients.All.SendAsync("TournamentUpdated");
			return RedirectToAction(nameof(Rounds));
		}


		// Show form
		[HttpGet]
		public IActionResult AddPlayer()
		{
			return View();
		}

		// Handle submit
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> AddPlayer(Player player)
		{
			if (!ModelState.IsValid)
				return View(player);

			_db.Players.Add(player);
			await _db.SaveChangesAsync();
			await _hub.Clients.All.SendAsync("TournamentUpdated");
			return RedirectToAction("Index");
		}

		// Show edit form
		[HttpGet]
		public async Task<IActionResult> EditPlayer(int id)
		{
			var player = await _db.Players.FindAsync(id);
			if (player == null)
				return NotFound();

			return View(player);
		}

		// Handle edit submit
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> EditPlayer(Player player)
		{
			if (!ModelState.IsValid)
				return View(player);

			var dbPlayer = await _db.Players.FindAsync(player.Id);
			if (dbPlayer == null)
				return NotFound();

			dbPlayer.Name = player.Name;

			await _db.SaveChangesAsync();
			await _hub.Clients.All.SendAsync("TournamentUpdated");
			return RedirectToAction("Index");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> DeletePlayer(int id)
		{
			var player = await _db.Players.FindAsync(id);
			if (player == null)
				return NotFound();

			_db.Players.Remove(player);
			await _db.SaveChangesAsync();
			await _hub.Clients.All.SendAsync("TournamentUpdated");

			return RedirectToAction("Index");
		}


		// Show set-points form
		[HttpGet]
		public async Task<IActionResult> SetPoints(int id)
		{
			var player = await _db.Players.FindAsync(id);
			if (player == null)
				return NotFound();

			return View(player);
		}

		// Save points
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> SetPoints(int id, int score, int buchholz)
		{
			if (score < 0)
			{
				ModelState.AddModelError("", "Score cannot be negative.");
			}

			var player = await _db.Players.FindAsync(id);
			if (player == null)
				return NotFound();

			if (!ModelState.IsValid)
				return View(player);

			player.Score = score;
			player.Buchholz = buchholz;
			await _db.SaveChangesAsync();

			await _hub.Clients.All.SendAsync("TournamentUpdated");

			return RedirectToAction("Index");
		}

		// Show result form
		[HttpGet]
		public async Task<IActionResult> EnterResult(int matchId)
		{
			var match = await _db.Matches
				.Include(m => m.PlayerA)
				.Include(m => m.PlayerB)
				.FirstOrDefaultAsync(m => m.Id == matchId);

			if (match == null)
				return NotFound();

			return View(match);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> EnterResult(int matchId, int scoreA, int points1A, int points1B, int points2A, int points2B, int scoreB)
		{
			var match = await _db.Matches
				.Include(m => m.PlayerA)
				.Include(m => m.PlayerB)
				.FirstOrDefaultAsync(m => m.Id == matchId);

			if (match == null)
				return NotFound();

			if (!ModelState.IsValid)
				return View(match);

			// Save match result
			match.ScoreA = scoreA;
			match.Points1A = points1A;
			match.Points1B = points1B;
			match.Points2A = points2A;
			match.Points2B = points2B;
			match.ScoreB = scoreB;

			// Apply points
			match.PlayerA.Score += scoreA;
			match.PlayerA.PointsA += points1A + points2A;
			match.PlayerA.PointsB += points1B + points2B;
			if (match.PlayerB != null)
			{
				match.PlayerB.Score += scoreB;
				match.PlayerB.PointsA += points1B + points2B;
				match.PlayerB.PointsB += points1A + points2A;
			}

			await _db.SaveChangesAsync();

			// Recalculate tie-breaks
			await RecalculateBuchholzAsync();

			await _hub.Clients.All.SendAsync("TournamentUpdated");

			return RedirectToAction(nameof(Rounds));
		}

		private async Task RecalculateBuchholzAsync()
		{
			var players = await _db.Players.ToListAsync();
			var matches = await _db.Matches
				.Include(m => m.PlayerA)
				.Include(m => m.PlayerB)
				.Where(m => m.ScoreA != null)
				.ToListAsync();

			foreach (var player in players)
			{
				int buchholz = 0;

				var opponents = matches
					.Where(m => m.PlayerAId == player.Id || m.PlayerBId == player.Id)
					.Select(m =>
						m.PlayerAId == player.Id ? m.PlayerB : m.PlayerA)
					.Where(p => p != null)
					.Distinct();

				foreach (var opp in opponents!)
				{
					buchholz += opp.Score;
				}

				player.Buchholz = buchholz;
			}

			await _db.SaveChangesAsync();
		}

		public async Task<IActionResult> Rounds()
		{
			var rounds = await _db.Matches
				.Include(m => m.PlayerA)
				.Include(m => m.PlayerB)
				.OrderBy(m => m.Round)
				.ToListAsync();

			// Group matches by round number
			var grouped = rounds
				.GroupBy(m => m.Round)
				.OrderBy(g => g.Key)
				.ToList();

			return View(grouped);
		}

		[AllowAnonymous]
		public IActionResult Projector()
		{
			ViewData["Title"] = _localizer["LiveTournament"];
			ViewData["Heading"] = _localizer["LiveTournament"]; //_localizer["LiveStandings"];
			ViewData["Standings"] = _localizer["Standings"]; 
			ViewData["LatestResults"] = _localizer["LatestResults"];

			return View();
		}

		[AllowAnonymous]
		public async Task<IActionResult> ProjectorPartial()
		{
			ViewData["Standings"] = _localizer["Standings"];
			ViewData["LatestResults"] = _localizer["LatestResults"];
			ViewData["Player"] = _localizer["Player"];
			ViewData["Score"] = _localizer["Score"];
			ViewData["Points"] = _localizer["Points"];

			var model = new LiveViewModel
			{
				Players = await _db.Players
					.OrderByDescending(p => p.Score)
					.ThenByDescending(p => p.Buchholz)
					.ToListAsync()
			};

			if (_db.Matches.Any())
			{
				var lastRound = await _db.Matches.MaxAsync(m => m.Round);

				model.RecentMatches = await _db.Matches
						.Include(m => m.PlayerA)
						.Include(m => m.PlayerB)
						.Where(m => m.Round == lastRound)
						.ToListAsync();
			}

			return PartialView(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Clear()
		{
			_db.Matches.RemoveRange(_db.Matches);

			// Reset
			var players = await _db.Players.ToListAsync();
			foreach (var p in players)
			{
				p.Score = 0;
				p.Buchholz = 0;
				p.HadBye = false;
			}

			await _db.SaveChangesAsync();

			return RedirectToAction("Index");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> DeleteLastRound()
		{
			var lastRound = await _db.Matches.MaxAsync(m => m.Round);
			_db.Matches.RemoveRange(_db.Matches.Where(m => m.Round == lastRound));

			//TODO clear points for players in match... 

			await _db.SaveChangesAsync();

			return RedirectToAction("Index");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> SetCourts(int courtCount)
		{
			if (_db.TournamentInfos.Any())
				_db.TournamentInfos.First().Courts = courtCount;
			else
				_db.TournamentInfos.Add(new TournamentInfo { Courts = courtCount });

			await _db.SaveChangesAsync();

			return RedirectToAction("Index");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[Authorize]
		public async Task<IActionResult> Archive(string name)
		{
			var tournament = new ArchivedTournament
			{
				Name = string.IsNullOrWhiteSpace(name)
					? "Tournament"
					: name,
				ArchivedAt = DateTime.Now
			};

			var players = await _db.Players.ToListAsync();
			foreach (var p in players)
			{
				tournament.Players.Add(new ArchivedPlayer
				{
					Name = p.Name,
					Score = p.Score,
					Buchholz = p.Buchholz
				});
			}

			var matches = await _db.Matches
				.Include(m => m.PlayerA)
				.Include(m => m.PlayerB)
				.Where(m => m.ScoreA != null)
				.ToListAsync();

			foreach (var m in matches)
			{
				tournament.Matches.Add(new ArchivedMatch
				{
					Round = m.Round,
					PlayerA = m.PlayerA.Name,
					PlayerB = m.PlayerB?.Name ?? "BYE",
					ScoreA = m.ScoreA!.Value,
					ScoreB = m.ScoreB!.Value
				});
			}

			_db.ArchivedTournaments.Add(tournament);
			await _db.SaveChangesAsync();

			return RedirectToAction("ArchiveList");
		}

		public async Task<IActionResult> ArchiveList()
		{
			var tournaments = await _db.ArchivedTournaments
				.OrderByDescending(t => t.ArchivedAt)
				.ToListAsync();

			return View(tournaments);
		}

		public async Task<IActionResult> ArchiveDetail(int id)
		{
			var tournament = await _db.ArchivedTournaments
				.Include(t => t.Players)
				.Include(t => t.Matches)
				.FirstOrDefaultAsync(t => t.Id == id);

			if (tournament == null)
				return NotFound();

			return View(tournament);
		}


		[Authorize]
		public async Task<IActionResult> ExportArchiveCsv(int id)
		{
			var t = await _db.ArchivedTournaments
				.Include(x => x.Players)
				.Include(x => x.Matches)
				.FirstOrDefaultAsync(x => x.Id == id);

			if (t == null)
				return NotFound();

			var sb = new StringBuilder();

			sb.AppendLine($"Tournament;{t.Name}");
			sb.AppendLine($"Archived at;{t.ArchivedAt}");
			sb.AppendLine();

			sb.AppendLine("Final standings");
			sb.AppendLine("Rank;Player;Score;Buchholz");

			var ordered = t.Players
				.OrderByDescending(p => p.Score)
				.ThenByDescending(p => p.Buchholz)
				.ToList();

			for (int i = 0; i < ordered.Count; i++)
			{
				sb.AppendLine($"{i + 1};{ordered[i].Name};{ordered[i].Score};{ordered[i].Buchholz}");
			}

			sb.AppendLine();
			sb.AppendLine("Matches");
			sb.AppendLine("Round;Player A;Player B;Score A;Score B");

			foreach (var m in t.Matches.OrderBy(m => m.Round))
			{
				sb.AppendLine($"{m.Round};{m.PlayerA};{m.PlayerB};{m.ScoreA};{m.ScoreB}");
			}

			var bytes = Encoding.UTF8.GetBytes(sb.ToString());

			return File(bytes, "text/csv",
				$"tournament_{t.Id}.csv");
		}

		public IActionResult PrintRanking()
		{
			var players = _db.Players
				.Select(p => new PlayerViewModel
				{
					Id = p.Id,
					Name = p.Name,
					Score = p.Score,
					PointsA = p.PointsA,
					PointsB = p.PointsB,
					Buchholz = p.Buchholz,
					HadBye = p.HadBye
				})
				.ToList();

			return View(players);
		}

		public async Task<IActionResult> PrintRounds(int page = 1, int pageSize = 1)
		{
			var rounds = await _db.Matches
				.Select(m => m.Round)
				.Distinct()
				.OrderBy(r => r)
				.ToListAsync();

			int totalRounds = rounds.Count;
			int totalPages = (int)Math.Ceiling(totalRounds / (double)pageSize);

			var roundsPage = rounds.Skip((page - 1) * pageSize)
								   .Take(pageSize)
								   .ToList();

			var matches = await _db.Matches
				.Include(m => m.PlayerA)
				.Include(m => m.PlayerB)
				.Where(m => roundsPage.Contains(m.Round))
				.OrderBy(m => m.Round)
				.ThenBy(m => m.Court)
				.ToListAsync();

			var model = matches.Select(m => new MatchViewModel
			{
				Round = m.Round,
				Court = m.Court ?? 0,
				PlayerA = m.PlayerA,
				PlayerB = m.PlayerB,
				ScoreA = m.ScoreA,
				ScoreB = m.ScoreB,
				Points1A = m.Points1A ?? 0,
				Points1B = m.Points1B ?? 0,
				Points2A = m.Points2A ?? 0,
				Points2B = m.Points2B ?? 0
			}).ToList();

			ViewBag.CurrentPage = page;
			ViewBag.TotalPages = totalPages;

			return View(model);
		}

	}
}

using System.ComponentModel.DataAnnotations;

namespace Bendas.Models
{
	public class ArchivedMatch
	{
		public int Id { get; set; }

		public int ArchivedTournamentId { get; set; }
		public ArchivedTournament Tournament { get; set; } = null!;

		public int Round { get; set; }

		public string PlayerA { get; set; } = "";
		public string PlayerB { get; set; } = "";

		public int ScoreA { get; set; }
		public int ScoreB { get; set; }
	}

}

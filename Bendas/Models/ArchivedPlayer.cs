using System.ComponentModel.DataAnnotations;

namespace Bendas.Models
{
	public class ArchivedPlayer
	{
		public int Id { get; set; }

		public int ArchivedTournamentId { get; set; }
		public ArchivedTournament Tournament { get; set; } = null!;

		public string Name { get; set; } = "";
		public int Score { get; set; }
		public int Buchholz { get; set; }
	}

}

using System.ComponentModel.DataAnnotations;

namespace Bendas.Models
{
	public class ArchivedTournament
	{
		public int Id { get; set; }

		public string Name { get; set; } = "Tournament";
		public DateTime ArchivedAt { get; set; }

		public List<ArchivedPlayer> Players { get; set; } = new();
		public List<ArchivedMatch> Matches { get; set; } = new();
	}
}

using System.ComponentModel.DataAnnotations;

namespace Bendas.Models
{
	public class Player
	{
		public int Id { get; set; }
		[Required]
		[StringLength(50)]
		public string Name { get; set; } = "";
		public int Score { get; set; } = 0;

		public int PointsA { get; set; } = 0;
		public int PointsB { get; set; } = 0;

		public ICollection<MatchPlayer> MatchPlayers { get; set; } = new List<MatchPlayer>();

		public bool HadBye { get; set; } = false;

		// Buchholz tie-break
		public int Buchholz { get; set; } = 0;
	}
}

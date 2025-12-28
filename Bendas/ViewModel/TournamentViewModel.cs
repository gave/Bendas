using Bendas.Models;

namespace Bendas.ViewModel
{
	public class TournamentViewModel
	{
		public List<Player> Players { get; set; } = new();
		public int Courts { get; set; }
	}
}

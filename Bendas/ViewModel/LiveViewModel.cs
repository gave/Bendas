using Bendas.Models;

namespace Bendas.ViewModel
{
	public class LiveViewModel
	{
		public List<Player> Players { get; set; } = new();
		public List<Match> RecentMatches { get; set; } = new();
		public int Round { get { return RecentMatches.FirstOrDefault()?.Round ?? 1; } }
	}
}

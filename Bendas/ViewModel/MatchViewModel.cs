using Bendas.Models;

namespace Bendas.ViewModel
{
	public class MatchViewModel
	{
		public int Round { get; set; }
		public int Court { get; set; }
		public Player PlayerA { get; set; } = new Player();
		public Player? PlayerB { get; set; }
		public int? ScoreA { get; set; }
		public int? ScoreB { get; set; }
		public int Points1A { get; set; }
		public int Points1B { get; set; }
		public int Points2A { get; set; }
		public int Points2B { get; set; }
	}

}

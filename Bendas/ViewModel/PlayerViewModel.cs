using Bendas.Models;

namespace Bendas.ViewModel
{
	public class PlayerViewModel
	{
		public int Id { get; set; }
		public string Name { get; set; } = "";
		public int Score { get; set; } = 0;
		public int PointsA { get; set; } = 0;
		public int PointsB { get; set; } = 0;
		public int Buchholz { get; set; } = 0;
		public bool HadBye { get; set; } = false;
	}
}

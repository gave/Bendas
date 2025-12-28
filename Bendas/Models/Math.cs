namespace Bendas.Models
{
	public class Match
	{
		public int Id { get; set; }
		public int Round { get; set; }
		public int? Court { get; set; }
		public int PlayerAId { get; set; }
		public Player PlayerA { get; set; } = null!;
		public int? PlayerBId { get; set; }   // null = BYE
		public Player? PlayerB { get; set; }
		public int? WinnerId { get; set; }
		// Pairing warnings
		public bool IsRepeat { get; set; }
		public bool IsScoreFloat { get; set; }
		public bool IsForced { get; set; }
		public List<string> Warnings { get; set; } = new();
		// Results
		public int? ScoreA { get; set; }
		public int? ScoreB { get; set; }

		public int? Points1A { get; set; }
		public int? Points1B { get; set; }

		public int? Points2A { get; set; }
		public int? Points2B { get; set; }

		public bool IsFinished => ScoreA.HasValue;
	}
}

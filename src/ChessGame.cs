using System;
using System.Globalization;

namespace Chess
{
	public class ChessGame
	{
		public const string Prefix = "CHESS|1|";

		public string Fen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

		public uint White;

		public uint Black;

		public string WhiteName = "";

		public string BlackName = "";

		public string Last = "";

		public string LastSan = "";

		public char Captured = '-';

		public string Status = "";

		public char DrawOffer = '-';

		public ulong Knocked;

		public int KnockDir;

		public int Seq;

		public bool Free;

		public ushort ClockPart;

		[NonSerialized]
		public Func<ClockState> ClockSource;

		public ClockState Clock
		{
			get
			{
				if (ClockPart == 0 || ClockSource == null)
				{
					return null;
				}
				return ClockSource();
			}
		}

		public bool Paused => Clock?.Paused ?? false;

		public char Pause => Clock?.Pause ?? '-';

		public bool Timed => ClockPart != 0;

		public bool WhiteToMove
		{
			get
			{
				int num = Fen.IndexOf(' ');
				if (num >= 0 && num + 1 < Fen.Length)
				{
					return Fen[num + 1] != 'b';
				}
				return true;
			}
		}

		public bool ClockRunning
		{
			get
			{
				if (!Timed || Over || Free)
				{
					return false;
				}
				return Clock?.Running ?? false;
			}
		}

		public char ClockSide
		{
			get
			{
				if (!ClockRunning)
				{
					return '-';
				}
				ClockState clock = Clock;
				return clock.ColourOf(clock.Run);
			}
		}

		public char Flagged
		{
			get
			{
				if (!(Status == "T1"))
				{
					if (!(Status == "T0"))
					{
						if (!Status.StartsWith("TD") || Status.Length != 3)
						{
							return '-';
						}
						return Status[2];
					}
					return 'w';
				}
				return 'b';
			}
		}

		public bool Over => Status.Length > 0;

		public Position Pos()
		{
			return Position.FromFen(Fen);
		}

		public string Encode()
		{
			return "CHESS|1|" + string.Join("|", Fen, White + ":" + Clean(WhiteName), Black + ":" + Clean(BlackName), Last + ":" + LastSan + ":" + Captured, Status, DrawOffer.ToString(), Knocked.ToString("x", CultureInfo.InvariantCulture), KnockDir.ToString(CultureInfo.InvariantCulture), Seq.ToString(CultureInfo.InvariantCulture), Free ? "F" : "-", Timed ? ClockPart.ToString(CultureInfo.InvariantCulture) : "-");
		}

		public static bool IsChess(string s)
		{
			return s?.StartsWith("CHESS|1|", StringComparison.Ordinal) ?? false;
		}

		public static bool TryDecode(string s, out ChessGame g)
		{
			g = null;
			if (!IsChess(s))
			{
				return false;
			}
			try
			{
				string[] array = s.Substring("CHESS|1|".Length).Split('|');
				if (array.Length < 9)
				{
					return false;
				}
				g = new ChessGame
				{
					Fen = array[0]
				};
				Seat(array[1], out g.White, out g.WhiteName);
				Seat(array[2], out g.Black, out g.BlackName);
				string[] array2 = array[3].Split(':');
				g.Last = ((array2.Length != 0) ? array2[0] : "");
				g.LastSan = ((array2.Length > 1) ? array2[1] : "");
				g.Captured = ((array2.Length > 2 && array2[2].Length > 0) ? array2[2][0] : '-');
				g.Status = array[4];
				g.DrawOffer = ((array[5].Length > 0) ? array[5][0] : '-');
				g.Knocked = ulong.Parse(array[6], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
				g.KnockDir = int.Parse(array[7], CultureInfo.InvariantCulture);
				g.Seq = int.Parse(array[8], CultureInfo.InvariantCulture);
				g.Free = array.Length > 9 && array[9] == "F";
				if (array.Length > 10 && array[10].Length > 0 && array[10] != "-" && ushort.TryParse(array[10].Split(':')[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
				{
					g.ClockPart = result;
				}
				Position.FromFen(g.Fen);
				return true;
			}
			catch
			{
				g = null;
				return false;
			}
		}

		private static void Seat(string s, out uint id, out string name)
		{
			int num = s.IndexOf(':');
			id = uint.Parse((num < 0) ? s : s.Substring(0, num), CultureInfo.InvariantCulture);
			name = ((num < 0) ? "" : s.Substring(num + 1));
		}

		public static string Clean(string s)
		{
			s = (s ?? "").Replace("|", "/").Replace(":", ";");
			if (s.Length <= 24)
			{
				return s;
			}
			return s.Substring(0, 24);
		}

		public string StatusText()
		{
			switch (Status)
			{
			case "M1":
				return "Checkmate - White wins.";
			case "M0":
				return "Checkmate - Black wins.";
			case "R1":
				return "Black resigned - White wins.";
			case "R0":
				return "White resigned - Black wins.";
			case "S":
				return "Stalemate - a draw.";
			case "F":
				return "Fifty moves without a capture or pawn move - a draw.";
			case "D":
				return "Neither side can mate - a draw.";
			case "A":
				return "Draw agreed.";
			case "T1":
				return "Black ran out of time - White wins.";
			case "T0":
				return "White ran out of time - Black wins.";
			case "TDw":
				return "White ran out of time, but Black can't mate - a draw.";
			case "TDb":
				return "Black ran out of time, but White can't mate - a draw.";
			default:
			{
				if (Free)
				{
					return "Free play - no rules: move any piece anywhere.";
				}
				Position position = Pos();
				return (position.WhiteToMove ? "White" : "Black") + " to move" + (position.InCheck(position.WhiteToMove) ? " - check!" : ".");
			}
			}
		}

		public string Headline(out string detail)
		{
			detail = "";
			switch (Status)
			{
			case "M1":
				detail = "White wins";
				return "Checkmate";
			case "M0":
				detail = "Black wins";
				return "Checkmate";
			case "R1":
				detail = "Black resigned - White wins";
				return "White wins";
			case "R0":
				detail = "White resigned - Black wins";
				return "Black wins";
			case "S":
				detail = "No legal move - a draw";
				return "Stalemate";
			case "F":
				detail = "Fifty moves without a capture or pawn move";
				return "Draw";
			case "D":
				detail = "Neither side can mate";
				return "Draw";
			case "A":
				detail = "Agreed by both players";
				return "Draw";
			case "T1":
				detail = "Black ran out of time";
				return "White wins";
			case "T0":
				detail = "White ran out of time";
				return "Black wins";
			case "TDw":
				detail = "White ran out of time; Black can't mate";
				return "Draw";
			case "TDb":
				detail = "Black ran out of time; White can't mate";
				return "Draw";
			default:
			{
				if (Free)
				{
					detail = "No rules: move any piece anywhere";
					return "Free play";
				}
				Position position = Pos();
				if (position.InCheck(position.WhiteToMove))
				{
					detail = "Check!";
				}
				return (position.WhiteToMove ? "White" : "Black") + " to move";
			}
			}
		}

		public static string OutcomeCode(Position.Outcome o)
		{
			return o switch
			{
				Position.Outcome.WhiteWins => "M1", 
				Position.Outcome.BlackWins => "M0", 
				Position.Outcome.Stalemate => "S", 
				Position.Outcome.FiftyMoves => "F", 
				Position.Outcome.DeadPosition => "D", 
				_ => "", 
			};
		}
	}
}

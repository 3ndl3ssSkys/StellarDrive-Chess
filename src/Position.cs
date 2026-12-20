using System;
using System.Collections.Generic;
using System.Text;

namespace Chess
{
	public class Position
	{
		public enum Outcome
		{
			Playing,
			WhiteWins,
			BlackWins,
			Stalemate,
			FiftyMoves,
			DeadPosition
		}

		public const sbyte P = 1;

		public const sbyte N = 2;

		public const sbyte B = 3;

		public const sbyte R = 4;

		public const sbyte Q = 5;

		public const sbyte K = 6;

		public sbyte[] Sq = new sbyte[64];

		public bool WhiteToMove = true;

		public int Castling = 15;

		public int EnPassant = -1;

		public int Halfmove;

		public int Fullmove = 1;

		public const string StartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

		private static readonly int[][] KnightD = new int[8][]
		{
			new int[2] { 1, 2 },
			new int[2] { 2, 1 },
			new int[2] { 2, -1 },
			new int[2] { 1, -2 },
			new int[2] { -1, -2 },
			new int[2] { -2, -1 },
			new int[2] { -2, 1 },
			new int[2] { -1, 2 }
		};

		private static readonly int[][] KingD = new int[8][]
		{
			new int[2] { 1, 0 },
			new int[2] { 1, 1 },
			new int[2] { 0, 1 },
			new int[2] { -1, 1 },
			new int[2] { -1, 0 },
			new int[2] { -1, -1 },
			new int[2] { 0, -1 },
			new int[2] { 1, -1 }
		};

		private static readonly int[][] RookD = new int[4][]
		{
			new int[2] { 1, 0 },
			new int[2] { -1, 0 },
			new int[2] { 0, 1 },
			new int[2] { 0, -1 }
		};

		private static readonly int[][] BishopD = new int[4][]
		{
			new int[2] { 1, 1 },
			new int[2] { 1, -1 },
			new int[2] { -1, 1 },
			new int[2] { -1, -1 }
		};

		public static int File(int s)
		{
			return s & 7;
		}

		public static int Rank(int s)
		{
			return s >> 3;
		}

		public static string SquareName(int s)
		{
			return ((char)(97 + File(s))).ToString() + (char)(49 + Rank(s));
		}

		public static int SquareOf(string n)
		{
			return n[0] - 97 + 8 * (n[1] - 49);
		}

		public Position Clone()
		{
			Position obj = (Position)MemberwiseClone();
			obj.Sq = (sbyte[])Sq.Clone();
			return obj;
		}

		public static Position FromFen(string fen)
		{
			Position position = new Position();
			string[] array = fen.Trim().Split(' ');
			int num = 7;
			int num2 = 0;
			string text = array[0];
			for (int i = 0; i < text.Length; i++)
			{
				char c = text[i];
				if (c == '/')
				{
					num--;
					num2 = 0;
					continue;
				}
				if (char.IsDigit(c))
				{
					num2 += c - 48;
					continue;
				}
				int num3 = "pnbrqk".IndexOf(char.ToLowerInvariant(c)) + 1;
				if (num3 <= 0)
				{
					throw new FormatException("bad piece '" + c + "'");
				}
				position.Sq[num2 + 8 * num] = (sbyte)(char.IsUpper(c) ? num3 : (-num3));
				num2++;
			}
			position.WhiteToMove = array.Length < 2 || array[1] == "w";
			position.Castling = 0;
			if (array.Length > 2)
			{
				text = array[2];
				for (int i = 0; i < text.Length; i++)
				{
					position.Castling |= text[i] switch
					{
						'q' => 8, 
						'k' => 4, 
						'Q' => 2, 
						'K' => 1, 
						_ => 0, 
					};
				}
			}
			position.EnPassant = ((array.Length > 3 && array[3] != "-") ? SquareOf(array[3]) : (-1));
			position.Halfmove = ((array.Length > 4) ? int.Parse(array[4]) : 0);
			position.Fullmove = ((array.Length <= 5) ? 1 : int.Parse(array[5]));
			return position;
		}

		public string ToFen()
		{
			StringBuilder stringBuilder = new StringBuilder();
			for (int num = 7; num >= 0; num--)
			{
				int num2 = 0;
				for (int i = 0; i < 8; i++)
				{
					sbyte b = Sq[i + 8 * num];
					if (b == 0)
					{
						num2++;
						continue;
					}
					if (num2 > 0)
					{
						stringBuilder.Append(num2);
						num2 = 0;
					}
					char c = "pnbrqk"[Math.Abs(b) - 1];
					stringBuilder.Append((b > 0) ? char.ToUpperInvariant(c) : c);
				}
				if (num2 > 0)
				{
					stringBuilder.Append(num2);
				}
				if (num > 0)
				{
					stringBuilder.Append('/');
				}
			}
			stringBuilder.Append(WhiteToMove ? " w " : " b ");
			string text = (((Castling & 1) != 0) ? "K" : "");
			text += (((Castling & 2) != 0) ? "Q" : "");
			text += (((Castling & 4) != 0) ? "k" : "");
			text += (((Castling & 8) != 0) ? "q" : "");
			stringBuilder.Append((text.Length > 0) ? text : "-");
			stringBuilder.Append(' ').Append((EnPassant >= 0) ? SquareName(EnPassant) : "-");
			stringBuilder.Append(' ').Append(Halfmove).Append(' ')
				.Append(Fullmove);
			return stringBuilder.ToString();
		}

		private static bool On(int f, int r)
		{
			if (f >= 0 && f < 8 && r >= 0)
			{
				return r < 8;
			}
			return false;
		}

		public bool Attacked(int s, bool byWhite)
		{
			int num = File(s);
			int num2 = Rank(s);
			int num3 = (byWhite ? 1 : (-1));
			int num4 = num2 - num3;
			if (On(num - 1, num4) && Sq[num - 1 + 8 * num4] == num3)
			{
				return true;
			}
			if (On(num + 1, num4) && Sq[num + 1 + 8 * num4] == num3)
			{
				return true;
			}
			int[][] knightD = KnightD;
			foreach (int[] array in knightD)
			{
				if (On(num + array[0], num2 + array[1]) && Sq[num + array[0] + 8 * (num2 + array[1])] == num3 * 2)
				{
					return true;
				}
			}
			knightD = KingD;
			foreach (int[] array2 in knightD)
			{
				if (On(num + array2[0], num2 + array2[1]) && Sq[num + array2[0] + 8 * (num2 + array2[1])] == num3 * 6)
				{
					return true;
				}
			}
			knightD = RookD;
			foreach (int[] array3 in knightD)
			{
				int num5 = num + array3[0];
				for (int j = num2 + array3[1]; On(num5, j); j += array3[1])
				{
					sbyte b = Sq[num5 + 8 * j];
					if (b != 0)
					{
						if (b != num3 * 4 && b != num3 * 5)
						{
							break;
						}
						return true;
					}
					num5 += array3[0];
				}
			}
			knightD = BishopD;
			foreach (int[] array4 in knightD)
			{
				int num6 = num + array4[0];
				for (int k = num2 + array4[1]; On(num6, k); k += array4[1])
				{
					sbyte b2 = Sq[num6 + 8 * k];
					if (b2 != 0)
					{
						if (b2 != num3 * 3 && b2 != num3 * 5)
						{
							break;
						}
						return true;
					}
					num6 += array4[0];
				}
			}
			return false;
		}

		public int KingSquare(bool white)
		{
			sbyte b = (sbyte)(white ? 6 : (-6));
			for (int i = 0; i < 64; i++)
			{
				if (Sq[i] == b)
				{
					return i;
				}
			}
			return -1;
		}

		public bool InCheck(bool white)
		{
			int num = KingSquare(white);
			if (num >= 0)
			{
				return Attacked(num, !white);
			}
			return false;
		}

		private void Add(List<Move> l, int from, int to, byte flags)
		{
			l.Add(new Move
			{
				From = (byte)from,
				To = (byte)to,
				Flags = flags
			});
		}

		public List<Move> PseudoLegal()
		{
			List<Move> list = new List<Move>(48);
			int num = (WhiteToMove ? 1 : (-1));
			for (int i = 0; i < 64; i++)
			{
				sbyte b = Sq[i];
				if (b == 0 || Math.Sign(b) != num)
				{
					continue;
				}
				int num2 = File(i);
				int num3 = Rank(i);
				switch (Math.Abs(b))
				{
				case 1:
				{
					int num4 = num3 + num;
					int num5 = (WhiteToMove ? 1 : 6);
					int num6 = (WhiteToMove ? 7 : 0);
					if (On(num2, num4) && Sq[num2 + 8 * num4] == 0)
					{
						Pawn(list, i, num2 + 8 * num4, 0, num4 == num6, num);
						int num7 = num3 + 2 * num;
						if (num3 == num5 && Sq[num2 + 8 * num7] == 0)
						{
							Add(list, i, num2 + 8 * num7, 8);
						}
					}
					int[] array = new int[2] { -1, 1 };
					foreach (int num8 in array)
					{
						if (On(num2 + num8, num4))
						{
							int num9 = num2 + num8 + 8 * num4;
							if (Sq[num9] != 0 && Math.Sign(Sq[num9]) == -num)
							{
								Pawn(list, i, num9, 1, num4 == num6, num);
							}
							else if (num9 == EnPassant)
							{
								Add(list, i, num9, 3);
							}
						}
					}
					break;
				}
				case 2:
					Steps(list, i, KnightD, num);
					break;
				case 6:
					Steps(list, i, KingD, num);
					Castles(list, i, num);
					break;
				case 3:
					Slides(list, i, BishopD, num);
					break;
				case 4:
					Slides(list, i, RookD, num);
					break;
				case 5:
					Slides(list, i, BishopD, num);
					Slides(list, i, RookD, num);
					break;
				}
			}
			return list;
		}

		private void Pawn(List<Move> l, int from, int to, byte flags, bool promo, int sign)
		{
			if (!promo)
			{
				Add(l, from, to, flags);
				return;
			}
			sbyte[] array = new sbyte[4] { 5, 4, 3, 2 };
			foreach (sbyte b in array)
			{
				l.Add(new Move
				{
					From = (byte)from,
					To = (byte)to,
					Flags = flags,
					Promo = (sbyte)(b * sign)
				});
			}
		}

		private void Steps(List<Move> l, int s, int[][] ds, int sign)
		{
			int num = File(s);
			int num2 = Rank(s);
			foreach (int[] array in ds)
			{
				int num3 = num + array[0];
				int num4 = num2 + array[1];
				if (On(num3, num4))
				{
					sbyte b = Sq[num3 + 8 * num4];
					if (b == 0)
					{
						Add(l, s, num3 + 8 * num4, 0);
					}
					else if (Math.Sign(b) == -sign)
					{
						Add(l, s, num3 + 8 * num4, 1);
					}
				}
			}
		}

		private void Slides(List<Move> l, int s, int[][] ds, int sign)
		{
			int num = File(s);
			int num2 = Rank(s);
			foreach (int[] array in ds)
			{
				int num3 = num + array[0];
				for (int j = num2 + array[1]; On(num3, j); j += array[1])
				{
					sbyte b = Sq[num3 + 8 * j];
					if (b == 0)
					{
						Add(l, s, num3 + 8 * j, 0);
						num3 += array[0];
						continue;
					}
					if (Math.Sign(b) == -sign)
					{
						Add(l, s, num3 + 8 * j, 1);
					}
					break;
				}
			}
		}

		private void Castles(List<Move> l, int s, int sign)
		{
			bool flag = sign > 0;
			int num = (flag ? 4 : 60);
			if (s == num && !InCheck(flag))
			{
				int num2 = (flag ? 1 : 4);
				int num3 = (flag ? 2 : 8);
				if ((Castling & num2) != 0 && Sq[num + 1] == 0 && Sq[num + 2] == 0 && Sq[num + 3] == sign * 4 && !Attacked(num + 1, !flag) && !Attacked(num + 2, !flag))
				{
					Add(l, num, num + 2, 4);
				}
				if ((Castling & num3) != 0 && Sq[num - 1] == 0 && Sq[num - 2] == 0 && Sq[num - 3] == 0 && Sq[num - 4] == sign * 4 && !Attacked(num - 1, !flag) && !Attacked(num - 2, !flag))
				{
					Add(l, num, num - 2, 4);
				}
			}
		}

		public List<Move> Legal()
		{
			List<Move> list = PseudoLegal();
			List<Move> list2 = new List<Move>(list.Count);
			foreach (Move item in list)
			{
				Position position = Clone();
				position.Apply(item);
				if (!position.InCheck(WhiteToMove))
				{
					list2.Add(item);
				}
			}
			return list2;
		}

		public void Apply(Move m)
		{
			sbyte b = Sq[m.From];
			int num = Math.Sign(b);
			bool flag = Sq[m.To] != 0 || (m.Flags & 2) != 0;
			int[] array = new int[2] { m.From, m.To };
			foreach (int num2 in array)
			{
				if (num2 == 4)
				{
					Castling &= -4;
				}
				if (num2 == 60)
				{
					Castling &= -13;
				}
				if (num2 == 7)
				{
					Castling &= -2;
				}
				if (num2 == 0)
				{
					Castling &= -3;
				}
				if (num2 == 63)
				{
					Castling &= -5;
				}
				if (num2 == 56)
				{
					Castling &= -9;
				}
			}
			if ((m.Flags & 2) != 0)
			{
				Sq[m.To - 8 * num] = 0;
			}
			if ((m.Flags & 4) != 0)
			{
				bool num3 = m.To > m.From;
				int num4 = (num3 ? (m.From + 3) : (m.From - 4));
				int num5 = (num3 ? (m.From + 1) : (m.From - 1));
				Sq[num5] = Sq[num4];
				Sq[num4] = 0;
			}
			Sq[m.To] = ((m.Promo != 0) ? m.Promo : b);
			Sq[m.From] = 0;
			EnPassant = (((m.Flags & 8) != 0) ? ((m.From + m.To) / 2) : (-1));
			Halfmove = ((!(Math.Abs(b) == 1 || flag)) ? (Halfmove + 1) : 0);
			if (!WhiteToMove)
			{
				Fullmove++;
			}
			WhiteToMove = !WhiteToMove;
		}

		public Outcome Result()
		{
			if (Legal().Count == 0)
			{
				if (!InCheck(WhiteToMove))
				{
					return Outcome.Stalemate;
				}
				if (!WhiteToMove)
				{
					return Outcome.WhiteWins;
				}
				return Outcome.BlackWins;
			}
			if (Halfmove >= 100)
			{
				return Outcome.FiftyMoves;
			}
			if (Dead())
			{
				return Outcome.DeadPosition;
			}
			return Outcome.Playing;
		}

		public bool Dead()
		{
			List<int> list = new List<int>();
			for (int i = 0; i < 64; i++)
			{
				switch (Math.Abs(Sq[i]))
				{
				case 1:
				case 4:
				case 5:
					return false;
				case 0:
				case 6:
					continue;
				}
				list.Add(i);
			}
			if (list.Count <= 1)
			{
				return true;
			}
			bool result = true;
			int num = -1;
			foreach (int item in list)
			{
				if (Math.Abs(Sq[item]) != 3)
				{
					result = false;
					break;
				}
				int num2 = (File(item) + Rank(item)) & 1;
				if (num < 0)
				{
					num = num2;
				}
				else if (num2 != num)
				{
					result = false;
					break;
				}
			}
			return result;
		}

		public bool CanMate(bool white)
		{
			int num = 0;
			for (int i = 0; i < 64; i++)
			{
				int num2 = Sq[i];
				if (num2 != 0 && num2 > 0 == white)
				{
					switch (Math.Abs(num2))
					{
					case 1:
					case 4:
					case 5:
						return true;
					case 6:
						continue;
					}
					num++;
				}
			}
			return num >= 2;
		}

		public string San(Move m)
		{
			int num = Math.Abs(Sq[m.From]);
			string text;
			if ((m.Flags & 4) != 0)
			{
				text = ((m.To > m.From) ? "O-O" : "O-O-O");
			}
			else
			{
				bool flag = (m.Flags & 1) != 0;
				if (num == 1)
				{
					text = (flag ? ((char)(97 + File(m.From)) + "x") : "") + SquareName(m.To);
				}
				else
				{
					text = "NBRQK"[num - 2].ToString();
					bool flag2 = false;
					bool flag3 = false;
					bool flag4 = false;
					foreach (Move item in Legal())
					{
						if (item.To == m.To && item.From != m.From && Sq[item.From] == Sq[m.From])
						{
							flag4 = true;
							if (File(item.From) == File(m.From))
							{
								flag2 = true;
							}
							if (Rank(item.From) == Rank(m.From))
							{
								flag3 = true;
							}
						}
					}
					if (flag4)
					{
						text = ((!flag2) ? (text + (char)(97 + File(m.From))) : (flag3 ? (text + SquareName(m.From)) : (text + (char)(49 + Rank(m.From)))));
					}
					text = text + (flag ? "x" : "") + SquareName(m.To);
				}
				if (m.Promo != 0)
				{
					text = text + "=" + "NBRQ"[Math.Abs(m.Promo) - 2];
				}
			}
			Position position = Clone();
			position.Apply(m);
			if (position.InCheck(position.WhiteToMove))
			{
				text += ((position.Legal().Count == 0) ? "#" : "+");
			}
			return text;
		}

		public long Perft(int depth)
		{
			if (depth == 0)
			{
				return 1L;
			}
			List<Move> list = Legal();
			if (depth == 1)
			{
				return list.Count;
			}
			long num = 0L;
			foreach (Move item in list)
			{
				Position position = Clone();
				position.Apply(item);
				num += position.Perft(depth - 1);
			}
			return num;
		}
	}
}

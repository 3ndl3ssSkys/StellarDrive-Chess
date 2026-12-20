using System;

namespace Chess
{
	public struct Move : IEquatable<Move>
	{
		public byte From;

		public byte To;

		public sbyte Promo;

		public byte Flags;

		public const byte Capture = 1;

		public const byte EnPassant = 2;

		public const byte Castle = 4;

		public const byte DoublePush = 8;

		public bool Equals(Move o)
		{
			if (From == o.From && To == o.To)
			{
				return Promo == o.Promo;
			}
			return false;
		}

		public override bool Equals(object o)
		{
			if (o is Move)
			{
				return Equals((Move)o);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return From | (To << 8) | (Promo << 16);
		}

		public string Uci()
		{
			string text = Position.SquareName(From) + Position.SquareName(To);
			if (Promo != 0)
			{
				text += "nbrq"[Math.Abs(Promo) - 2];
			}
			return text;
		}
	}
}

using System;
using System.Linq;

namespace Chess
{
	public static class ClockSetting
	{
		public static readonly int[] Minutes = new int[5] { 1, 3, 5, 10, 15 };

		public static readonly int[] Increments = new int[3] { 0, 2, 5 };

		public const int DefaultBase = 300;

		public const int DefaultInc = 0;

		public static bool IsClock(string s)
		{
			return ClockState.Is(s);
		}

		public static bool Valid(int baseSec, int incSec)
		{
			if (Minutes.Contains(baseSec / 60) && baseSec % 60 == 0)
			{
				return Increments.Contains(incSec);
			}
			return false;
		}

		public static string Label(int baseSec, int incSec)
		{
			return baseSec / 60 + " min" + ((incSec > 0) ? (" + " + incSec + " s") : "");
		}

		public static int NextMinutes(int baseSec)
		{
			int num = Array.IndexOf(Minutes, baseSec / 60);
			return Minutes[(num + 1) % Minutes.Length] * 60;
		}

		public static int NextIncrement(int incSec)
		{
			int num = Array.IndexOf(Increments, incSec);
			return Increments[(num + 1) % Increments.Length];
		}

		public static void Decode(string s, out int baseSec, out int incSec)
		{
			ClockState clockState = ClockState.Decode(s);
			baseSec = clockState.BaseSec;
			incSec = clockState.IncSec;
		}
	}
}

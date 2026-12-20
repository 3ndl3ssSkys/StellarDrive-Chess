using System;
using System.Globalization;
using UnityEngine;

namespace Chess
{
	public class ClockState
	{
		public const string Prefix = "CHESSCLOCK|";

		public int BaseSec = 300;

		public int IncSec;

		public int AMs = 300000;

		public int BMs = 300000;

		public char Run = '-';

		public char Pause = '-';

		public char Flag = '-';

		public long Tick = -1L;

		public char WhiteEnd = 'a';

		public bool Linked;

		public bool Paused => Pause == 'P';

		public bool Running
		{
			get
			{
				if (Run != '-' && Pause != 'P')
				{
					return Flag == '-';
				}
				return false;
			}
		}

		public bool Fresh
		{
			get
			{
				if (Run == '-' && Flag == '-' && Pause != 'P' && AMs == BaseSec * 1000)
				{
					return BMs == BaseSec * 1000;
				}
				return false;
			}
		}

		public static bool Is(string s)
		{
			return s?.StartsWith("CHESSCLOCK|", StringComparison.Ordinal) ?? false;
		}

		public static char Other(char end)
		{
			if (end != 'a')
			{
				return 'a';
			}
			return 'b';
		}

		public int Raw(char end)
		{
			if (end != 'a')
			{
				return BMs;
			}
			return AMs;
		}

		public void SetRaw(char end, int ms)
		{
			if (end == 'a')
			{
				AMs = ms;
			}
			else
			{
				BMs = ms;
			}
		}

		public int Left(char end)
		{
			int num = Raw(end);
			if (Running && Run == end)
			{
				num -= NetClock.MsSince(Tick);
			}
			return Math.Max(0, num);
		}

		public char EndOf(bool white)
		{
			if (!white)
			{
				return Other(WhiteEnd);
			}
			return WhiteEnd;
		}

		public char ColourOf(char end)
		{
			if (end == 'a' || end == 'b')
			{
				if (end != WhiteEnd)
				{
					return 'b';
				}
				return 'w';
			}
			return '-';
		}

		public int LeftOf(bool white)
		{
			return Left(EndOf(white));
		}

		public void Reset()
		{
			AMs = (BMs = BaseSec * 1000);
			Run = '-';
			Tick = -1L;
			Pause = '-';
			Flag = '-';
		}

		public void Commit(long now)
		{
			if (Running)
			{
				SetRaw(Run, Math.Max(0, Raw(Run) - NetClock.MsSince(Tick)));
				Tick = now;
			}
		}

		public void Stop(long now)
		{
			Commit(now);
			Run = '-';
			Tick = -1L;
			Pause = '-';
		}

		public string Encode()
		{
			CultureInfo invariantCulture = CultureInfo.InvariantCulture;
			return "CHESSCLOCK|2|" + string.Join("|", BaseSec.ToString(invariantCulture), IncSec.ToString(invariantCulture), AMs.ToString(invariantCulture), BMs.ToString(invariantCulture), Run.ToString(), Tick.ToString(invariantCulture), Pause.ToString(), Flag.ToString());
		}

		public static ClockState Decode(string s)
		{
			ClockState clockState = new ClockState();
			if (!Is(s))
			{
				return clockState;
			}
			try
			{
				string[] array = s.Substring("CHESSCLOCK|".Length).Split('|');
				CultureInfo invariantCulture = CultureInfo.InvariantCulture;
				if (array.Length > 1 && int.TryParse(array[1], NumberStyles.Integer, invariantCulture, out var result) && result >= 10 && result <= 3600)
				{
					clockState.BaseSec = result;
				}
				if (array.Length > 2 && int.TryParse(array[2], NumberStyles.Integer, invariantCulture, out var result2) && result2 >= 0 && result2 <= 60)
				{
					clockState.IncSec = result2;
				}
				clockState.AMs = (clockState.BMs = clockState.BaseSec * 1000);
				if (array[0] != "2" || array.Length < 9)
				{
					return clockState;
				}
				if (int.TryParse(array[3], NumberStyles.Integer, invariantCulture, out var result3))
				{
					clockState.AMs = Mathf.Clamp(result3, 0, 7200000);
				}
				if (int.TryParse(array[4], NumberStyles.Integer, invariantCulture, out var result4))
				{
					clockState.BMs = Mathf.Clamp(result4, 0, 7200000);
				}
				clockState.Run = ((array[5] == "a" || array[5] == "b") ? array[5][0] : '-');
				if (long.TryParse(array[6], NumberStyles.Integer, invariantCulture, out var result5))
				{
					clockState.Tick = result5;
				}
				clockState.Pause = ((array[7] == "P" || array[7] == "w" || array[7] == "b") ? array[7][0] : '-');
				clockState.Flag = ((array[8] == "a" || array[8] == "b") ? array[8][0] : '-');
				if (clockState.Run != '-' && clockState.Tick < 0 && clockState.Pause != 'P')
				{
					clockState.Run = '-';
				}
			}
			catch
			{
			}
			return clockState;
		}
	}
}

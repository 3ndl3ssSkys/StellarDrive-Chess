using System;
using FishNet;
using FishNet.Managing.Timing;

namespace Chess
{
	public static class NetClock
	{
		public static bool Ready
		{
			get
			{
				try
				{
					return InstanceFinder.TimeManager != null;
				}
				catch
				{
					return false;
				}
			}
		}

		public static long Tick
		{
			get
			{
				try
				{
					TimeManager timeManager = InstanceFinder.TimeManager;
					return (timeManager != null) ? timeManager.Tick : 0;
				}
				catch
				{
					return 0L;
				}
			}
		}

		public static double TickDelta
		{
			get
			{
				try
				{
					TimeManager timeManager = InstanceFinder.TimeManager;
					return (timeManager != null && timeManager.TickDelta > 0.0) ? timeManager.TickDelta : (1.0 / 30.0);
				}
				catch
				{
					return 1.0 / 30.0;
				}
			}
		}

		public static int MsSince(long tick)
		{
			if (tick < 0)
			{
				return 0;
			}
			long num = Tick - tick;
			if (num > 0)
			{
				return (int)Math.Min(2147483647.0, (double)num * TickDelta * 1000.0);
			}
			return 0;
		}

		public static int Left(ChessGame g, bool white)
		{
			return g.Clock?.LeftOf(white) ?? 0;
		}

		public static int Shown(int ms)
		{
			if (ms >= 10000)
			{
				return 100000 + (ms + 999) / 1000;
			}
			return ms / 100;
		}

		public static string Format(int ms)
		{
			if (ms < 0)
			{
				ms = 0;
			}
			if (ms < 10000)
			{
				return ms / 1000 + "." + ms / 100 % 10;
			}
			int num = (ms + 999) / 1000;
			return num / 60 + ":" + (num % 60).ToString("00");
		}
	}
}

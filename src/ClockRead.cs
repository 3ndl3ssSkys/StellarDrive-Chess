using System.Collections.Generic;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.State;

namespace Chess
{
	public static class ClockRead
	{
		private class Entry
		{
			public string Name;

			public ClockState State;
		}

		private static readonly Dictionary<long, Entry> _cache = new Dictionary<long, Entry>();

		public static ClockState Of(uint shipId, StatefulPart clock, StatefulPart board)
		{
			BeaconState beaconState = clock.State as BeaconState;
			string text = ((beaconState != null) ? beaconState.Name : null);
			long key = (long)(((ulong)shipId << 16) | clock.Id);
			if (!_cache.TryGetValue(key, out var value) || value.Name != text)
			{
				if (_cache.Count > 256)
				{
					_cache.Clear();
				}
				value = (_cache[key] = new Entry
				{
					Name = text,
					State = ClockState.Decode(text)
				});
			}
			value.State.Linked = board != null;
			value.State.WhiteEnd = ((board != null) ? ChessLink.WhiteEnd(clock, board) : 'a');
			return value.State;
		}

		public static void Attach(ChessGame g, IShipStateRead ship, uint shipId, ushort boardId)
		{
			if (g != null && ship != null)
			{
				g.ClockSource = () => (g.ClockPart == 0 || !ship.TryGetStatefulPart(boardId, out var part) || !ship.TryGetStatefulPart(g.ClockPart, out var part2) || part2.Settings == null || part2.Settings.id != 9403) ? null : Of(shipId, part2, part);
			}
		}

		public static void Forget()
		{
			_cache.Clear();
		}
	}
}

using System;
using Chess.Common;
using Ships;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.State;
using Ships.Services;
using UnityEngine;

namespace Chess
{
	public static class ChessLink
	{
		public const float Reach = 2f;

		public static float Distance(StatefulPart board, Vector3 point)
		{
			Vector3 vector = Quaternion.Inverse(board.LocalRotation) * (point - board.LocalPosition);
			ChessDims chessDims = ChessParts.DimsOf(board.Settings.id);
			float num = Mathf.Max(0f, Mathf.Abs(vector.x) - chessDims.Extent);
			float num2 = Mathf.Max(0f, Mathf.Abs(vector.z) - chessDims.Extent);
			float num3 = ((vector.y >= -0.05f && vector.y <= chessDims.BoardY + 0.05f) ? 0f : vector.y);
			return Mathf.Sqrt(num * num + num2 * num2 + num3 * num3);
		}

		public static StatefulPart BoardFor(IShipStateRead ship, StatefulPart clock)
		{
			StatefulPart result = null;
			float num = 2f;
			foreach (StatefulPart statefulPart in ship.StatefulParts)
			{
				if (!(statefulPart.Settings == null) && ChessParts.IsBoard(statefulPart.Settings.id))
				{
					float num2 = Distance(statefulPart, clock.LocalPosition);
					if (num2 <= num)
					{
						num = num2;
						result = statefulPart;
					}
				}
			}
			return result;
		}

		public static StatefulPart ClockFor(IShipStateRead ship, StatefulPart board)
		{
			StatefulPart result = null;
			float num = float.MaxValue;
			foreach (StatefulPart statefulPart2 in ship.StatefulParts)
			{
				if (statefulPart2.Settings == null || statefulPart2.Settings.id != 9403)
				{
					continue;
				}
				float num2 = Distance(board, statefulPart2.LocalPosition);
				if (!(num2 > 2f) && !(num2 >= num))
				{
					StatefulPart statefulPart = BoardFor(ship, statefulPart2);
					if (statefulPart != null && statefulPart.Id == board.Id)
					{
						num = num2;
						result = statefulPart2;
					}
				}
			}
			return result;
		}

		public static char WhiteEnd(StatefulPart clock, StatefulPart board)
		{
			Quaternion quaternion = Quaternion.Inverse(board.LocalRotation);
			Vector3 vector = new Vector3(0.35f, 0f, 0f);
			Vector3 vector2 = quaternion * (clock.LocalPosition + clock.LocalRotation * vector - board.LocalPosition);
			Vector3 vector3 = quaternion * (clock.LocalPosition - clock.LocalRotation * vector - board.LocalPosition);
			if (Mathf.Abs(vector2.z - vector3.z) > 0.1f)
			{
				if (!(vector2.z < vector3.z))
				{
					return 'b';
				}
				return 'a';
			}
			if (!((quaternion * (clock.LocalRotation * Vector3.forward)).z < 0f))
			{
				return 'b';
			}
			return 'a';
		}

		public static bool Locate(Component visual, Func<ushort, bool> kind, out uint shipId, out IShipStateRead ship, out StatefulPart part)
		{
			shipId = 0u;
			ship = null;
			part = null;
			ShipsClientTracker shipsClientTracker = Svc.Get<ShipsClientTracker>();
			if (shipsClientTracker == null || visual == null)
			{
				return false;
			}
			foreach (TrackedShipClient ship3 in shipsClientTracker.Ships)
			{
				if (!shipsClientTracker.TryGetShipVisuals(ship3.Id, out var shipVisuals) || shipVisuals == null || !visual.transform.IsChildOf(shipVisuals.transform) || !shipsClientTracker.TryGetShip(ship3.Id, out IShipStateRead ship2) || ship2 == null)
				{
					continue;
				}
				foreach (StatefulPart statefulPart in ship2.StatefulParts)
				{
					if (!(statefulPart.Settings == null) && kind(statefulPart.Settings.id) && shipVisuals.TryGetFloatingPartVisual(statefulPart.Id, out var partVisual) && partVisual != null && !(partVisual.GameObject == null) && visual.transform.IsChildOf(partVisual.GameObject.transform))
					{
						shipId = ship3.Id;
						ship = ship2;
						part = statefulPart;
						return true;
					}
				}
			}
			return false;
		}
	}
}

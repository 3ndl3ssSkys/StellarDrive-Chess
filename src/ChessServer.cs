using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Common;
using Players;
using Players.Interface.Model;
using Players.Services;
using Ships;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.State;
using Ships.Services;
using UnityEngine;
using WorldTracking.Interface.Services;

namespace Chess
{
	public static class ChessServer
	{
		private class Watch
		{
			public Vector3 V;

			public Vector3 ASmooth;

			public float T;

			public float Seen;

			public float Tick;

			public uint Space;

			public bool Has;

			public float Cooldown;
		}

		public const byte KindSit = 1;

		public const byte KindLeave = 2;

		public const byte KindMove = 3;

		public const byte KindResign = 4;

		public const byte KindDraw = 5;

		public const byte KindNewGame = 6;

		public const byte KindStandUp = 7;

		public const byte KindWatch = 8;

		public const byte KindFree = 9;

		public const byte KindClock = 10;

		public const byte KindPause = 11;

		public const byte KindClockAct = 12;

		public static float Reach = 4f;

		public static float KnockAt = 30f;

		private static readonly Dictionary<uint, Watch> _ships = new Dictionary<uint, Watch>();

		private static readonly List<KeyValuePair<TrackedShipServer, StatefulPart>> _tables = new List<KeyValuePair<TrackedShipServer, StatefulPart>>();

		private static readonly List<KeyValuePair<TrackedShipServer, StatefulPart>> _clocks = new List<KeyValuePair<TrackedShipServer, StatefulPart>>();

		private static float _nextScan;

		private static float _nextSeats;

		public static int KnockEvents;

		public static string LastKnock = "";

		public static int LastDominoes;

		public static int ClockPresses;

		public static int Flags;

		private static readonly Dictionary<StatefulPart, KeyValuePair<string, ChessGame>> _decoded = new Dictionary<StatefulPart, KeyValuePair<string, ChessGame>>();

		public static int ClockStops;

		public static int ClockPauses;

		private static bool _sessionFresh = true;

		private static bool Load(uint shipId, ushort partId, out TrackedShipServer ship, out StatefulPart part, out ChessGame g)
		{
			g = null;
			part = null;
			ship = Svc.Get<ShipsServerTracker>()?.GetShip(shipId);
			if (ship == null || !ship.TryGetStatefulPart(partId, out part) || part.Settings == null || !ChessParts.IsBoard(part.Settings.id))
			{
				return false;
			}
			BeaconState beaconState = part.State as BeaconState;
			if (beaconState == null)
			{
				return false;
			}
			if (!ChessGame.TryDecode(beaconState.Name, out g))
			{
				g = new ChessGame();
			}
			ClockRead.Attach(g, ship, ship.Id, part.Id);
			return true;
		}

		public static void Save(TrackedShipServer ship, StatefulPart part, ChessGame g)
		{
			g.Seq++;
			ship.UpdatePartState(part.Id, Rec.With((BeaconState)part.State, "Name", g.Encode()));
			if (g.Over && g.ClockPart != 0 && ClockPart(ship, g.ClockPart, out var clock, out var cs) && (cs.Run != '-' || cs.Pause != '-'))
			{
				cs.Stop(NetClock.Tick);
				SaveClock(ship, clock, cs);
			}
		}

		public static Vector3 WorldPos(TrackedShipServer ship, StatefulPart part, uint space)
		{
			return Svc.Get<IWorldTransposeServer>().Position(ship.RelativeSpaceId, space, part.LocalPosition + part.LocalRotation * new Vector3(0f, ChessParts.DimsOf(part.Settings.id).BoardY, 0f));
		}

		public static string Handle(TrackedPlayerServer player, ChessMsg m)
		{
			if (m.Kind == 12)
			{
				return HandleClock(player, m);
			}
			if (!Load(m.Ship, m.Part, out var ship, out var part, out var g))
			{
				return "That table is gone.";
			}
			if ((WorldPos(ship, part, player.SpaceId) - player.Position).magnitude > Reach + 1.5f)
			{
				return "Too far from the table.";
			}
			bool flag = AtTable(player, ship, part);
			if (!flag && m.Kind != 1 && m.Kind != 8)
			{
				return "Sit down at the table first.";
			}
			bool flag2 = flag && g.White == player.Id;
			bool flag3 = flag && g.Black == player.Id;
			switch (m.Kind)
			{
			case 8:
				if (!SitDown(player, ship, part))
				{
					return "You can't use the table right now.";
				}
				return null;
			case 1:
			{
				bool flag4 = m.Text == "w";
				uint num = (flag4 ? g.White : g.Black);
				if (num != 0 && num != player.Id && StillSeated(num, ship, part))
				{
					SitDown(player, ship, part);
					return (flag4 ? "White" : "Black") + "'s seat is taken. You are watching.";
				}
				if (!SitDown(player, ship, part))
				{
					return "You can't use the table right now.";
				}
				if (flag4)
				{
					g.White = player.Id;
					g.WhiteName = player.Name;
				}
				else
				{
					g.Black = player.Id;
					g.BlackName = player.Name;
				}
				Save(ship, part, g);
				return null;
			}
			case 2:
				if (!flag2 && !flag3)
				{
					return null;
				}
				if (flag2)
				{
					g.White = 0u;
				}
				if (flag3)
				{
					g.Black = 0u;
				}
				Save(ship, part, g);
				return null;
			case 3:
			{
				if (g.Free)
				{
					return FreeMove(g, ship, part, flag2 || flag3, m.Text);
				}
				if (g.Over)
				{
					return "The game is over - start a new one.";
				}
				if (g.Knocked != 0L)
				{
					return "Stand the pieces back up first.";
				}
				Position position = g.Pos();
				if ((position.WhiteToMove && !flag2) || (!position.WhiteToMove && !flag3))
				{
					return "It is not your move.";
				}
				Move m2 = position.Legal().FirstOrDefault((Move x) => x.Uci() == m.Text);
				if (m2.From == m2.To)
				{
					return "That move is not allowed.";
				}
				bool whiteToMove = position.WhiteToMove;
				if (g.Timed)
				{
					ClockState clock = g.Clock;
					if (clock != null)
					{
						if (clock.Paused)
						{
							return "The clock is paused. Resume it to play on.";
						}
						char c = (whiteToMove ? 'w' : 'b');
						if (clock.Running && clock.ColourOf(clock.Run) != c)
						{
							return (whiteToMove ? "Black" : "White") + "'s clock is still running: they press it after their move.";
						}
						if (clock.Running && clock.Left(clock.Run) <= 0)
						{
							return "Out of time.";
						}
						if ((clock.Pause == 'w' || clock.Pause == 'b') && ClockPart(ship, g.ClockPart, out var clock2, out var cs))
						{
							cs.Pause = '-';
							SaveClock(ship, clock2, cs);
						}
					}
				}
				else if (g.Last.Length == 0)
				{
					BindClock(ship, part, g);
				}
				g.LastSan = position.San(m2);
				g.Captured = ((position.Sq[m2.To] != 0) ? Fen(position.Sq[m2.To]) : (((m2.Flags & 2) == 0) ? '-' : (position.WhiteToMove ? 'p' : 'P')));
				position.Apply(m2);
				g.Fen = position.ToFen();
				g.Last = m2.Uci();
				g.DrawOffer = '-';
				g.Status = ChessGame.OutcomeCode(position.Result());
				Save(ship, part, g);
				return null;
			}
			case 4:
			{
				if (g.Over || (!flag2 && !flag3))
				{
					return null;
				}
				bool flag6 = flag2 && (!flag3 || g.Pos().WhiteToMove);
				g.Status = (flag6 ? "R0" : "R1");
				Save(ship, part, g);
				return null;
			}
			case 5:
			{
				if (g.Over || (!flag2 && !flag3))
				{
					return null;
				}
				char c2 = ((!(flag2 && flag3)) ? (flag2 ? 'w' : 'b') : (g.Pos().WhiteToMove ? 'w' : 'b'));
				if (g.DrawOffer != '-' && g.DrawOffer != c2)
				{
					g.Status = "A";
					g.DrawOffer = '-';
				}
				else
				{
					g.DrawOffer = c2;
				}
				Save(ship, part, g);
				return null;
			}
			case 9:
			{
				if (!flag2 && !flag3)
				{
					return "Sit at the table first.";
				}
				bool flag5 = m.Text == "1";
				if (flag5 == g.Free)
				{
					return null;
				}
				g.Free = flag5;
				if (!flag5)
				{
					g.Fen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
					g.Last = "";
					g.LastSan = "";
					g.Captured = '-';
					g.Status = "";
					g.DrawOffer = '-';
					g.Knocked = 0uL;
				}
				StopClock(ship, g);
				Unclock(g);
				Save(ship, part, g);
				if (!flag5)
				{
					return "Rules are back on - a new game.";
				}
				return null;
			}
			case 6:
			{
				if (!flag2 && !flag3)
				{
					return "Sit at the table first.";
				}
				if (!g.Free && !g.Over && g.Last.Length > 0 && !(flag2 && flag3))
				{
					return "Finish (or resign) this game first.";
				}
				g.Fen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
				g.Last = "";
				g.LastSan = "";
				g.Captured = '-';
				g.Status = "";
				g.DrawOffer = '-';
				g.Knocked = 0uL;
				StatefulPart statefulPart2 = ((g.ClockPart != 0 && ship.TryGetStatefulPart(g.ClockPart, out statefulPart2) && IsClock(statefulPart2)) ? statefulPart2 : ChessLink.ClockFor(ship, part));
				if (statefulPart2 != null && !ClockHeld(ship, statefulPart2.Id))
				{
					ClockState clockState = ClockState.Decode(((BeaconState)statefulPart2.State).Name);
					clockState.Reset();
					SaveClock(ship, statefulPart2, clockState);
				}
				Unclock(g);
				Save(ship, part, g);
				return null;
			}
			case 10:
			case 11:
			{
				if (!flag2 && !flag3)
				{
					return "Sit at the board first.";
				}
				StatefulPart statefulPart = ((g.ClockPart != 0 && ship.TryGetStatefulPart(g.ClockPart, out statefulPart) && IsClock(statefulPart)) ? statefulPart : ChessLink.ClockFor(ship, part));
				if (statefulPart == null)
				{
					return "There is no chess clock by this board.";
				}
				ClockState cs2 = ClockState.Decode(((BeaconState)statefulPart.State).Name);
				return ClockAction(player, ship, statefulPart, cs2, (m.Kind == 10) ? ("set:" + m.Text) : ((m.Text == "resume") ? "resume" : "pause"));
			}
			case 7:
				if (g.Knocked == 0L)
				{
					return null;
				}
				g.Knocked = 0uL;
				Save(ship, part, g);
				return null;
			default:
				return null;
			}
		}

		private static string FreeMove(ChessGame g, TrackedShipServer ship, StatefulPart part, bool seated, string uci)
		{
			if (!seated)
			{
				return "Sit at the table first.";
			}
			if (g.Knocked != 0L)
			{
				return "Stand the pieces back up first.";
			}
			if (uci == null || uci.Length < 4)
			{
				return "That move is not allowed.";
			}
			int num = Position.SquareOf(uci.Substring(0, 2));
			int num2 = Position.SquareOf(uci.Substring(2, 2));
			if (num < 0 || num > 63 || num2 < 0 || num2 > 63 || num == num2)
			{
				return "That move is not allowed.";
			}
			Position position = g.Pos();
			sbyte b = position.Sq[num];
			if (b == 0)
			{
				return "There is no piece there.";
			}
			g.Captured = ((position.Sq[num2] != 0) ? Fen(position.Sq[num2]) : '-');
			position.Sq[num2] = b;
			position.Sq[num] = 0;
			position.EnPassant = -1;
			position.Castling = 0;
			position.WhiteToMove = b < 0;
			g.Fen = position.ToFen();
			g.Last = uci.Substring(0, 4);
			g.LastSan = char.ToUpperInvariant(Fen(b)) + ((g.Captured != '-') ? "x" : "") + uci.Substring(2, 2);
			g.Status = "";
			g.DrawOffer = '-';
			Save(ship, part, g);
			return null;
		}

		private static char Fen(sbyte v)
		{
			char c = "pnbrqk"[Math.Abs(v) - 1];
			if (v <= 0)
			{
				return c;
			}
			return char.ToUpperInvariant(c);
		}

		public static bool SitDown(TrackedPlayerServer player, TrackedShipServer ship, StatefulPart part)
		{
			if (AtTable(player, ship, part))
			{
				return true;
			}
			if (player.StateVal != PlayerStateType.Walking)
			{
				return false;
			}
			player.SetState(new PlayerState
			{
				Type = PlayerStateType.InteractingWithGenericPart,
				EntityId = ship.Id,
				PartId = part.Id
			});
			return true;
		}

		public static bool AtTable(TrackedPlayerServer p, TrackedShipServer ship, StatefulPart part)
		{
			PlayerState state = p.State;
			if (state.Type == PlayerStateType.InteractingWithGenericPart && state.EntityId == ship.Id)
			{
				return state.PartId == part.Id;
			}
			return false;
		}

		private static bool StillSeated(uint playerId, TrackedShipServer ship, StatefulPart part)
		{
			TrackedPlayerServer trackedPlayerServer = Svc.Get<PlayersServerTracker>()?.ActivePlayers.FirstOrDefault((TrackedPlayerServer x) => x.Id == playerId);
			if (trackedPlayerServer != null)
			{
				return AtTable(trackedPlayerServer, ship, part);
			}
			return false;
		}

		public static void Update()
		{
			if (!Net.IsServer)
			{
				return;
			}
			ShipsServerTracker shipsServerTracker = Svc.Get<ShipsServerTracker>();
			if (shipsServerTracker == null)
			{
				return;
			}
			if (Time.unscaledTime >= _nextScan)
			{
				_nextScan = Time.unscaledTime + 2f;
				_tables.Clear();
				_clocks.Clear();
				foreach (TrackedShipServer ship in shipsServerTracker.Ships)
				{
					foreach (StatefulPart allStatefulPart in ship.GetAllStatefulParts<BeaconState>())
					{
						if (!(allStatefulPart.Settings == null))
						{
							if (ChessParts.IsBoard(allStatefulPart.Settings.id))
							{
								_tables.Add(new KeyValuePair<TrackedShipServer, StatefulPart>(ship, allStatefulPart));
							}
							else if (allStatefulPart.Settings.id == 9403)
							{
								_clocks.Add(new KeyValuePair<TrackedShipServer, StatefulPart>(ship, allStatefulPart));
							}
						}
					}
				}
				if (_decoded.Count > 4 * _tables.Count + 16)
				{
					_decoded.Clear();
				}
				if (_sessionFresh)
				{
					_sessionFresh = false;
					foreach (KeyValuePair<TrackedShipServer, StatefulPart> clock in _clocks)
					{
						ClockState clockState = ClockState.Decode(((BeaconState)clock.Value.State).Name);
						if (clockState.Running)
						{
							clockState.Pause = 'P';
							clockState.Tick = -1L;
							SaveClock(clock.Key, clock.Value, clockState);
						}
					}
				}
			}
			if (_clocks.Count > 0)
			{
				CheckFlags();
			}
			if (_tables.Count == 0)
			{
				return;
			}
			float time = Time.time;
			foreach (KeyValuePair<TrackedShipServer, StatefulPart> table in _tables)
			{
				TrackedShipServer key = table.Key;
				if (key == null || key.IsShipDestroyed)
				{
					continue;
				}
				if (!_ships.TryGetValue(key.Id, out var value))
				{
					value = (_ships[key.Id] = new Watch());
				}
				Vector3 velocity = key.PhysicsState.Velocity;
				uint spaceId = key.SpaceId;
				if (!value.Has || value.Space != spaceId)
				{
					value.V = velocity;
					value.T = time;
					value.Seen = time;
					value.Tick = Mathf.Max(Time.fixedDeltaTime, 0.01f);
					value.Space = spaceId;
					value.Has = true;
					value.ASmooth = Vector3.zero;
					continue;
				}
				float a = time - value.Seen;
				value.Seen = time;
				if (!(velocity == value.V))
				{
					float num = time - value.T;
					if (num < 0.25f)
					{
						value.Tick = Mathf.Lerp(value.Tick, num, 0.1f);
					}
					float num2 = Mathf.Clamp(num, 0.004f, Mathf.Max(a, value.Tick));
					if (num > num2)
					{
						value.ASmooth *= Mathf.Exp((0f - (num - num2)) / 0.5f);
					}
					Vector3 vector = (velocity - value.V) / num2;
					Vector3 a2 = vector - value.ASmooth;
					value.ASmooth = Vector3.Lerp(value.ASmooth, vector, 1f - Mathf.Exp((0f - num2) / 0.5f));
					value.V = velocity;
					value.T = time;
					if (a2.magnitude > KnockAt && time >= value.Cooldown)
					{
						Jolt(key, table.Value, a2);
						value.Cooldown = time + 0.4f;
					}
				}
			}
			if (!(Time.unscaledTime >= _nextSeats))
			{
				return;
			}
			_nextSeats = Time.unscaledTime + 0.25f;
			foreach (KeyValuePair<TrackedShipServer, StatefulPart> table2 in _tables)
			{
				FreeEmptySeats(table2.Key, table2.Value);
				CheckClocks(table2.Key, table2.Value);
			}
		}

		private static void FreeEmptySeats(TrackedShipServer ship, StatefulPart part)
		{
			BeaconState beaconState = part.State as BeaconState;
			if (!(beaconState == null) && ChessGame.TryDecode(beaconState.Name, out var g))
			{
				bool flag = false;
				if (g.White != 0 && !StillSeated(g.White, ship, part))
				{
					g.White = 0u;
					flag = true;
				}
				if (g.Black != 0 && !StillSeated(g.Black, ship, part))
				{
					g.Black = 0u;
					flag = true;
				}
				if (flag)
				{
					Save(ship, part, g);
				}
			}
		}

		public static void Jolt(TrackedShipServer ship, StatefulPart part, Vector3 a)
		{
			BeaconState beaconState = part.State as BeaconState;
			if (beaconState == null)
			{
				return;
			}
			if (!ChessGame.TryDecode(beaconState.Name, out var g))
			{
				g = new ChessGame();
			}
			Vector3 vector = Quaternion.Inverse(ship.Rotation * part.LocalRotation) * a;
			Vector3 vector2 = new Vector3(vector.x, 0f, vector.z);
			float magnitude = vector2.magnitude;
			float num = Mathf.Abs(vector.y);
			float num2 = Mathf.Max(magnitude, num * 0.5f);
			if (num2 < KnockAt)
			{
				return;
			}
			Vector3 vector3 = ((magnitude > 1f) ? (-vector2.normalized) : Vector3.forward);
			int num3 = Mathf.RoundToInt(Mathf.Atan2(vector3.x, vector3.z) * 57.29578f);
			if (num3 < 0)
			{
				num3 += 360;
			}
			System.Random random = new System.Random((int)(part.Id * 7919 + g.Seq * 31 + ship.Id));
			Position position = g.Pos();
			float num4 = Mathf.Clamp01((num2 - KnockAt) / (KnockAt * 3f));
			ulong knocked = g.Knocked;
			for (int i = 0; i < 64; i++)
			{
				if (position.Sq[i] != 0 && (g.Knocked & (ulong)(1L << i)) == 0L)
				{
					float num5 = ChessModels.MeshHeight(position.Sq[i]) / 0.078f;
					float num6 = Mathf.Clamp01(num4 * (0.35f + 0.9f * num5) + ((num4 > 0.02f) ? (0.08f * num5) : 0f));
					if (random.NextDouble() < (double)num6)
					{
						g.Knocked |= (ulong)(1L << i);
					}
				}
			}
			if (g.Knocked != knocked)
			{
				g.KnockDir = num3;
				int num7 = CountBits(g.Knocked & ~knocked);
				int num8 = Dominoes(g, position, ChessParts.DimsOf(part.Settings.id), knocked, num4, random);
				KnockEvents++;
				LastDominoes = num8;
				LastKnock = "jolt " + num2.ToString("0") + " m/s2 towards " + num3 + " deg: " + num7 + " piece(s) over" + ((num8 > 0) ? (", and " + num8 + " more knocked down by them") : "");
				Save(ship, part, g);
			}
		}

		private static int Dominoes(ChessGame g, Position pos, ChessDims d, ulong before, float over, System.Random rng)
		{
			Queue<int> queue = new Queue<int>();
			for (int i = 0; i < 64; i++)
			{
				if ((g.Knocked & ~before & (ulong)(1L << i)) != 0L)
				{
					queue.Enqueue(i);
				}
			}
			int num = 0;
			while (queue.Count > 0)
			{
				int num2 = queue.Dequeue();
				float high;
				float angle;
				int num3 = ChessPhysics.FirstHit(d, pos.Sq, g.Knocked, num2, ChessPhysics.FallDir(g.KnockDir, num2), out high, out angle);
				if (num3 >= 0)
				{
					float num4 = ChessPhysics.Mass(pos.Sq[num2]) / ChessPhysics.Mass(pos.Sq[num3]);
					float num5 = Mathf.Clamp01(0.2f + 0.45f * num4 * (0.3f + high) + 0.4f * over);
					if (!(rng.NextDouble() >= (double)num5))
					{
						g.Knocked |= (ulong)(1L << num3);
						queue.Enqueue(num3);
						num++;
					}
				}
			}
			return num;
		}

		public static int CountBits(ulong v)
		{
			int num = 0;
			while (v != 0L)
			{
				v &= v - 1;
				num++;
			}
			return num;
		}

		private static bool IsClock(StatefulPart c)
		{
			if (c != null && c.Settings != null && c.Settings.id == 9403)
			{
				return c.State is BeaconState;
			}
			return false;
		}

		private static bool ClockPart(TrackedShipServer ship, ushort id, out StatefulPart clock, out ClockState cs)
		{
			cs = null;
			if (!ship.TryGetStatefulPart(id, out clock) || !IsClock(clock))
			{
				return false;
			}
			cs = ClockState.Decode(((BeaconState)clock.State).Name);
			return true;
		}

		public static void SaveClock(TrackedShipServer ship, StatefulPart clock, ClockState cs)
		{
			ship.UpdatePartState(clock.Id, Rec.With((BeaconState)clock.State, "Name", cs.Encode()));
		}

		private static void BindClock(TrackedShipServer ship, StatefulPart board, ChessGame g)
		{
			if (g.Free)
			{
				return;
			}
			StatefulPart statefulPart = ChessLink.ClockFor(ship, board);
			if (statefulPart != null && !ClockHeld(ship, statefulPart.Id))
			{
				g.ClockPart = statefulPart.Id;
				ClockState clockState = ClockState.Decode(((BeaconState)statefulPart.State).Name);
				if (!clockState.Running)
				{
					clockState.Reset();
					SaveClock(ship, statefulPart, clockState);
				}
			}
		}

		public static void Unclock(ChessGame g)
		{
			g.ClockPart = 0;
		}

		private static void StopClock(TrackedShipServer ship, ChessGame g)
		{
			if (g.ClockPart != 0 && ClockPart(ship, g.ClockPart, out var clock, out var cs) && (cs.Run != '-' || cs.Pause != '-'))
			{
				cs.Stop(NetClock.Tick);
				SaveClock(ship, clock, cs);
			}
		}

		public static void Flag(ChessGame g, Position pos, bool whiteFlagged)
		{
			bool flag = pos.CanMate(!whiteFlagged);
			g.Status = ((!flag) ? (whiteFlagged ? "TDw" : "TDb") : (whiteFlagged ? "T0" : "T1"));
			g.DrawOffer = '-';
		}

		private static bool SideOf(TrackedPlayerServer p, ChessGame g, bool white)
		{
			uint num = (white ? g.White : g.Black);
			if (num == p.Id)
			{
				return true;
			}
			if (num != 0)
			{
				return false;
			}
			string text = (white ? g.WhiteName : g.BlackName);
			if (text.Length > 0)
			{
				return text == ChessGame.Clean(p.Name);
			}
			return false;
		}

		private static string HandleClock(TrackedPlayerServer player, ChessMsg m)
		{
			TrackedShipServer trackedShipServer = Svc.Get<ShipsServerTracker>()?.GetShip(m.Ship);
			if (trackedShipServer == null || !ClockPart(trackedShipServer, m.Part, out var clock, out var cs))
			{
				return "That clock is gone.";
			}
			if ((Svc.Get<IWorldTransposeServer>().Position(trackedShipServer.RelativeSpaceId, player.SpaceId, clock.LocalPosition) - player.Position).magnitude > Reach + 1.5f)
			{
				return "Too far from the clock.";
			}
			return ClockAction(player, trackedShipServer, clock, cs, m.Text ?? "");
		}

		public static string ClockAction(TrackedPlayerServer player, TrackedShipServer ship, StatefulPart clock, ClockState cs, string act)
		{
			if (ClockHeld(ship, clock.Id))
			{
				return null;
			}
			long tick = NetClock.Tick;
			StatefulPart statefulPart = ChessLink.BoardFor(ship, clock);
			ChessGame g = null;
			if (statefulPart != null && statefulPart.State is BeaconState && !ChessGame.TryDecode(((BeaconState)statefulPart.State).Name, out g))
			{
				g = new ChessGame();
			}
			if (statefulPart != null)
			{
				cs.WhiteEnd = ChessLink.WhiteEnd(clock, statefulPart);
				cs.Linked = true;
			}
			bool flag = g != null && !g.Free;
			bool flag2 = flag && g.ClockPart == clock.Id;
			bool flag3 = flag2 && !g.Over && g.Last.Length > 0;
			switch (act)
			{
			case "a":
			case "b":
			{
				char c2 = act[0];
				if (cs.Flag != '-')
				{
					return "Time is up. Press II, or set the time, to start the clock again.";
				}
				if (cs.Paused)
				{
					return "The clock is paused. Press II to go on.";
				}
				if (cs.Run != '-' && cs.Run != c2)
				{
					return null;
				}
				if (flag && (flag2 || (g.Last.Length == 0 && !g.Over)))
				{
					if (g.Over)
					{
						return "The game is over - start a new one.";
					}
					bool flag6 = cs.EndOf(white: true) == c2;
					if (g.WhiteToMove == flag6)
					{
						return (flag6 ? "White" : "Black") + " moves first, then presses the clock.";
					}
					if (!flag2)
					{
						g.ClockPart = clock.Id;
						if (!cs.Running)
						{
							cs.Reset();
						}
						Save(ship, statefulPart, g);
					}
				}
				if (cs.Run == c2)
				{
					int num = cs.Raw(c2) - NetClock.MsSince(cs.Tick);
					if (num <= 0)
					{
						return null;
					}
					cs.SetRaw(c2, num + cs.IncSec * 1000);
				}
				cs.Run = ClockState.Other(c2);
				cs.Tick = tick;
				if (cs.Pause == 'w' || cs.Pause == 'b')
				{
					cs.Pause = '-';
				}
				SaveClock(ship, clock, cs);
				ClockPresses++;
				return null;
			}
			case "pause":
			case "resume":
				if (flag3)
				{
					bool flag4 = SideOf(player, g, white: true);
					bool flag5 = SideOf(player, g, white: false);
					if (!flag4 && !flag5)
					{
						return "Only the players can pause this game.";
					}
					if (cs.Paused)
					{
						cs.Pause = '-';
						if (cs.Run != '-')
						{
							cs.Tick = tick;
						}
						SaveClock(ship, clock, cs);
						return null;
					}
					if (act == "resume" || !cs.Running)
					{
						return null;
					}
					char c = ((flag4 && flag5) ? '*' : (flag4 ? 'w' : 'b'));
					if (c == '*' || (cs.Pause != '-' && cs.Pause != c))
					{
						cs.Commit(tick);
						cs.Pause = 'P';
						ClockPauses++;
					}
					else
					{
						cs.Pause = c;
					}
					SaveClock(ship, clock, cs);
					return null;
				}
				if (cs.Paused)
				{
					cs.Pause = '-';
					if (cs.Run != '-')
					{
						cs.Tick = tick;
					}
					SaveClock(ship, clock, cs);
					return null;
				}
				if (act == "resume")
				{
					return null;
				}
				if (cs.Running)
				{
					cs.Commit(tick);
					cs.Pause = 'P';
					ClockPauses++;
					SaveClock(ship, clock, cs);
					return null;
				}
				if (cs.Fresh)
				{
					return null;
				}
				cs.Reset();
				SaveClock(ship, clock, cs);
				return null;
			default:
			{
				if (flag3)
				{
					return "The time is set between games.";
				}
				int result = cs.BaseSec;
				int result2 = cs.IncSec;
				if (act == "min")
				{
					result = ClockSetting.NextMinutes(result);
				}
				else if (act == "inc")
				{
					result2 = ClockSetting.NextIncrement(result2);
				}
				else
				{
					if (!act.StartsWith("set:", StringComparison.Ordinal))
					{
						return null;
					}
					string[] array = act.Substring(4).Split(':');
					if (array.Length != 2 || !int.TryParse(array[0], out result) || !int.TryParse(array[1], out result2) || !ClockSetting.Valid(result, result2))
					{
						return null;
					}
				}
				cs.BaseSec = result;
				cs.IncSec = result2;
				cs.Reset();
				SaveClock(ship, clock, cs);
				return null;
			}
			}
		}

		private static bool ClockHeld(TrackedShipServer ship, ushort clockId)
		{
			PlayersServerTracker playersServerTracker = Svc.Get<PlayersServerTracker>();
			if (playersServerTracker == null)
			{
				return false;
			}
			foreach (TrackedPlayerServer activePlayer in playersServerTracker.ActivePlayers)
			{
				PlayerState state = activePlayer.State;
				if ((state.Type == PlayerStateType.WalkingHoldingShipPart || state.Type == PlayerStateType.CheatFlyingHoldingShipPart) && state.EntityId == ship.Id && state.PartId == clockId)
				{
					return true;
				}
			}
			return false;
		}

		private static ChessGame Decoded(StatefulPart part)
		{
			BeaconState beaconState = part.State as BeaconState;
			if (beaconState == null)
			{
				return null;
			}
			if (_decoded.TryGetValue(part, out var value) && (object)value.Key == beaconState.Name)
			{
				return value.Value;
			}
			if (!ChessGame.TryDecode(beaconState.Name, out var g))
			{
				g = null;
			}
			_decoded[part] = new KeyValuePair<string, ChessGame>(beaconState.Name, g);
			return g;
		}

		private static void CheckFlags()
		{
			foreach (KeyValuePair<TrackedShipServer, StatefulPart> clock in _clocks)
			{
				TrackedShipServer key = clock.Key;
				StatefulPart value = clock.Value;
				if (key == null || !IsClock(value))
				{
					continue;
				}
				ClockState clockState = ClockRead.Of(key.Id, value, null);
				if (!clockState.Running || clockState.Left(clockState.Run) > 0)
				{
					continue;
				}
				ClockState clockState2 = ClockState.Decode(((BeaconState)value.State).Name);
				char run = clockState2.Run;
				if (run != '-')
				{
					clockState2.SetRaw(run, 0);
					clockState2.Flag = run;
					clockState2.Run = '-';
					clockState2.Tick = -1L;
					clockState2.Pause = '-';
					SaveClock(key, value, clockState2);
					Flags++;
					StatefulPart statefulPart = ChessLink.BoardFor(key, value);
					if (statefulPart != null && statefulPart.State is BeaconState && ChessGame.TryDecode(((BeaconState)statefulPart.State).Name, out var g) && !g.Free && !g.Over && g.ClockPart == value.Id)
					{
						Flag(g, g.Pos(), ChessLink.WhiteEnd(value, statefulPart) == run);
						Save(key, statefulPart, g);
					}
				}
			}
		}

		private static void CheckClocks(TrackedShipServer ship, StatefulPart board)
		{
			ChessGame chessGame = Decoded(board);
			if (chessGame != null && chessGame.Timed && !chessGame.Over && (!ship.TryGetStatefulPart(chessGame.ClockPart, out var part) || part.Settings == null || part.Settings.id != 9403 || ClockHeld(ship, chessGame.ClockPart) || ChessLink.ClockFor(ship, board)?.Id != chessGame.ClockPart) && ChessGame.TryDecode(((BeaconState)board.State).Name, out var g))
			{
				Unclock(g);
				ClockStops++;
				Save(ship, board, g);
			}
		}

		public static void SavePrefix()
		{
			try
			{
				if (!Net.IsServer)
				{
					return;
				}
				ShipsServerTracker shipsServerTracker = Svc.Get<ShipsServerTracker>();
				if (shipsServerTracker == null)
				{
					return;
				}
				long tick = NetClock.Tick;
				foreach (TrackedShipServer ship in shipsServerTracker.Ships)
				{
					foreach (StatefulPart allStatefulPart in ship.GetAllStatefulParts<BeaconState>())
					{
						if (IsClock(allStatefulPart))
						{
							ClockState clockState = ClockState.Decode(((BeaconState)allStatefulPart.State).Name);
							if (clockState.Running)
							{
								clockState.Commit(tick);
								SaveClock(ship, allStatefulPart, clockState);
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				Log.Once("chess-save-clock", "chess clocks before saving: " + ex.Message);
			}
		}

		public static void Reset()
		{
			_sessionFresh = true;
			_ships.Clear();
			_tables.Clear();
			_clocks.Clear();
			_decoded.Clear();
			_nextScan = 0f;
			ClockRead.Forget();
		}
	}
}

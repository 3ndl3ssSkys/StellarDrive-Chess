using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Chess.Common;
using FishNet;
using FishNet.Connection;
using FishNet.Transporting;
using HarmonyLib;
using Managers.Interface.Model;
using Managers.Interface.Services;
using MelonLoader;
using Players;
using Players.Interface.Model;
using Players.Inventory;
using Players.Network.Services;
using Players.Services;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Placement;
using Ships.Interface.Model.State;
using Ships.Interface.Settings;
using Ships.Services;
using UnityEngine;
using UnityEngine.InputSystem;
using WorldTracking.Interface.Model;
using WorldTracking.Interface.Model.Spaces;
using WorldTracking.Interface.Services;

namespace Chess
{
	public static class ChessMpTest
	{
		private static float _nextPoll;

		private static bool _busy;

		private static TestBench _bench;

		private static ushort _board;

		private static ushort _clock;

		private static int _seq;

		private static bool HostTest => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NF_TEST_HOST_PORT"));

		private static PartContext Ctx => new PartContext
		{
			ShipId = ((_bench != null) ? _bench.Ship.Id : 0u),
			PartId = _board
		};

		private static string Chan(string gameDir)
		{
			return Path.Combine(gameDir, "UserData", "Chess-test");
		}

		public static void HostUpdate()
		{
			if (!HostTest || _busy || Time.realtimeSinceStartup < _nextPoll)
			{
				return;
			}
			_nextPoll = Time.realtimeSinceStartup + 0.1f;
			if (!Net.IsServer)
			{
				return;
			}
			string chan = Chan(Path.GetDirectoryName(Application.dataPath));
			if (!Directory.Exists(chan))
			{
				return;
			}
			string text = (from x in Directory.GetFiles(chan, "cmd-*.txt")
				orderby x
				select x).FirstOrDefault();
			if (text != null)
			{
				string n = Path.GetFileNameWithoutExtension(text).Substring(4);
				string cmd = File.ReadAllText(text).Trim();
				File.Delete(text);
				_busy = true;
				MelonCoroutines.Start(Run(cmd, delegate(string answer)
				{
					File.WriteAllText(Path.Combine(chan, "reply-" + n + ".tmp"), answer);
					File.Move(Path.Combine(chan, "reply-" + n + ".tmp"), Path.Combine(chan, "reply-" + n + ".txt"));
					_busy = false;
				}));
			}
		}

		private static IEnumerator Secs(float s)
		{
			float until = Time.realtimeSinceStartup + s;
			while (Time.realtimeSinceStartup < until)
			{
				yield return null;
			}
		}

		private static IEnumerator Run(string cmd, Action<string> answer)
		{
			string[] a = cmd.Split(' ');
			string r = "ok";
			IEnumerator inner = null;
			try
			{
				switch (a[0])
				{
				case "setup":
					inner = Setup(delegate(string x)
					{
						r = x;
					});
					break;
				case "sit":
					ChessView.Table = Ctx;
					ChessView.Send(1, a[1]);
					inner = Secs(0.8f);
					break;
				case "move":
					ChessMod.LastReply = null;
					ChessView.Table = Ctx;
					ChessView.Send(3, a[1]);
					inner = Secs(0.5f);
					break;
				case "new":
					ChessView.Table = Ctx;
					ChessView.Send(6, "");
					inner = Secs(0.5f);
					break;
				case "pause":
					ChessView.Table = Ctx;
					ChessView.Send(11, (a.Length > 1) ? a[1] : "");
					inner = Secs(0.6f);
					break;
				case "press":
					ChessMod.LastReply = null;
					ChessView.ClockAct(new PartContext
					{
						ShipId = _bench.Ship.Id,
						PartId = _clock
					}, EndOf(a[1] == "w"));
					inner = Secs(0.6f);
					break;
				case "leave":
					ChessView.Leave();
					inner = Secs(0.8f);
					break;
				case "pick":
					inner = Pick(delegate(string x)
					{
						r = x;
					});
					break;
				case "put":
					inner = Put(delegate(string x)
					{
						r = x;
					});
					break;
				case "shot":
					inner = TestBench.Screen(a[1]);
					break;
				default:
					r = "unknown command " + a[0];
					break;
				case "state":
					break;
				}
			}
			catch (Exception ex)
			{
				r = "error: " + ex.Message;
			}
			if (inner != null)
			{
				while (true)
				{
					bool flag;
					try
					{
						flag = inner.MoveNext();
					}
					catch (Exception ex2)
					{
						r = "error: " + ex2.Message;
						break;
					}
					if (!flag)
					{
						break;
					}
					yield return inner.Current;
				}
			}
			if (a[0] == "move" || a[0] == "sit" || a[0] == "new" || a[0] == "state" || a[0] == "pause" || a[0] == "leave" || a[0] == "press")
			{
				r = State() + ((ChessMod.LastReply != null) ? ("|reply=" + ChessMod.LastReply) : "");
			}
			answer(r);
		}

		private static string EndOf(bool white)
		{
			if (_bench == null || !_bench.Ship.TryGetStatefulPart(_clock, out var part) || !_bench.Ship.TryGetStatefulPart(_board, out var part2))
			{
				return "a";
			}
			char c = ChessLink.WhiteEnd(part, part2);
			return (white ? c : ClockState.Other(c)).ToString();
		}

		private static string State()
		{
			if (_bench == null)
			{
				return "no board yet";
			}
			if (!_bench.Ship.TryGetStatefulPart(_board, out var part) || !ChessGame.TryDecode(((BeaconState)part.State).Name, out var g))
			{
				g = new ChessGame();
			}
			ClockRead.Attach(g, _bench.Ship, _bench.Ship.Id, _board);
			int num = 0;
			int num2 = 0;
			ClockState clockState = new ClockState();
			if (_bench.Ship.TryGetStatefulPart(_clock, out var part2))
			{
				clockState = ClockState.Decode(((BeaconState)part2.State).Name);
				num = clockState.BaseSec;
				num2 = clockState.IncSec;
				if (_bench.Ship.TryGetStatefulPart(_board, out var part3))
				{
					clockState.WhiteEnd = ChessLink.WhiteEnd(part2, part3);
				}
			}
			ChessClockVisual chessClockVisual = ChessClockVisual.All.FirstOrDefault((ChessClockVisual c) => c != null && c.ShipId == _bench.Ship.Id && c.PartId == _clock);
			ChessHud instance = ChessHud.Instance;
			return string.Join("|", "status=" + g.Status, "fen=" + g.Fen, "last=" + g.Last, "white=" + g.White, "black=" + g.Black, "whiteName=" + g.WhiteName, "blackName=" + g.BlackName, "timed=" + g.Timed, "wms=" + clockState.Raw(clockState.EndOf(white: true)), "bms=" + clockState.Raw(clockState.EndOf(white: false)), "tick=" + (clockState.Running ? clockState.Tick : (-1)), "pause=" + clockState.Pause, "run=" + clockState.ColourOf(clockState.Running ? clockState.Run : '-'), "nowtick=" + NetClock.Tick, "leftw=" + NetClock.Left(g, white: true), "leftb=" + NetClock.Left(g, white: false), "setting=" + num + "+" + num2, "facew=" + ((chessClockVisual != null) ? chessClockVisual.ShownWhite : "-"), "faceb=" + ((chessClockVisual != null) ? chessClockVisual.ShownBlack : "-"), "facerun=" + ((chessClockVisual != null) ? chessClockVisual.ShownRunning : '?'), "faceflag=" + ((chessClockVisual != null) ? chessClockVisual.ShownFlag : '?'), "view=" + ChessView.Current, "crown=" + ((ChessView.VisualOf(Ctx) != null) ? (ChessView.VisualOf(Ctx).WinShown + ":" + ChessView.VisualOf(Ctx).WinText) : "-"), "hud=" + ((instance != null && ChessHud.Shown) ? instance.Headline : "-"));
		}

		public static Dictionary<string, string> Parse(string state)
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			string[] array = (state ?? "").Split('|');
			foreach (string text in array)
			{
				int num = text.IndexOf('=');
				if (num > 0)
				{
					dictionary[text.Substring(0, num)] = text.Substring(num + 1);
				}
			}
			return dictionary;
		}

		private static TrackedPlayerServer Guest()
		{
			return Svc.Get<PlayersServerTracker>().ActivePlayers.FirstOrDefault((TrackedPlayerServer p) => !p.IsHost);
		}

		private static IEnumerator Setup(Action<string> done)
		{
			yield return TestBench.Create(5, delegate(TestBench x)
			{
				_bench = x;
			});
			Vector3 at = new Vector3(2f, -0.46f, 2f);
			_board = _bench.Place(TestBench.Part((PartSettings p) => p.id == 9401), at);
			_clock = _bench.Place(TestBench.Part((PartSettings p) => p.id == 9403), at + new Vector3(1.4f, 0f, 0f));
			yield return Secs(0.6f);
			_bench.Look(new Vector3(2f, -0.46f, 0.54999995f), at + new Vector3(0f, 0.05f, 0.3f));
			TrackedPlayerServer guest = Guest();
			string moved = "no guest";
			if (guest != null)
			{
				Vector3 vector = new Vector3(2f, -0.46f, 3.45f);
				Vector3 pos = _bench.World(vector + Vector3.up * 0.825f);
				Quaternion rot = Svc.Get<IWorldTransposeServer>().Rotation(_bench.Ship.RelativeSpaceId, _bench.Ship.SpaceId, Quaternion.LookRotation(Vector3.back, Vector3.up));
				moved = Place(guest, _bench.Ship.SpaceId, pos, rot);
			}
			yield return Secs(1f);
			done("ship=" + _bench.Ship.Id + "|board=" + _board + "|clock=" + _clock + "|host=" + TestBench.Me().Id + "|guest=" + ((guest != null) ? guest.Id.ToString() : "-") + "|moved=" + moved);
		}

		private static string Place(TrackedPlayerServer p, uint spaceId, Vector3 pos, Quaternion rot)
		{
			ISpacesServerProvider spacesServerProvider = Svc.Get<ISpacesServerProvider>();
			spacesServerProvider.SetWorldObjectPhysics(p, spaceId, new LocalPhysicsState
			{
				Position = pos,
				Rotation = rot,
				Velocity = Vector3.zero
			});
			PlayerRespawnService playerRespawnService = UnityEngine.Object.FindFirstObjectByType<PlayerRespawnService>();
			NetworkConnection networkConnection = null;
			foreach (NetworkConnection value in InstanceFinder.ServerManager.Clients.Values)
			{
				if (value.ClientId == p.ConnectionId)
				{
					networkConnection = value;
				}
			}
			if (playerRespawnService == null || networkConnection == null)
			{
				return "no respawn service or connection";
			}
			PlanetSurfaceSpace planetSurfaceSpace = spacesServerProvider.GetSpace(p.SpaceId) as PlanetSurfaceSpace;
			if (planetSurfaceSpace != null)
			{
				AccessTools.Method(typeof(PlayerRespawnService), "NotifyRespawnAtSurface").Invoke(playerRespawnService, new object[5]
				{
					networkConnection,
					planetSurfaceSpace,
					p.PhysicsState,
					rot,
					Channel.Reliable
				});
			}
			else
			{
				AccessTools.Method(typeof(PlayerRespawnService), "NotifyRespawnAtShip").Invoke(playerRespawnService, new object[4]
				{
					networkConnection,
					p.PhysicsState,
					rot,
					Channel.Reliable
				});
			}
			return "guest put at Black's end (space " + spaceId + ")";
		}

		private static IEnumerator Pick(Action<string> done)
		{
			ChessView.Leave();
			yield return Secs(0.6f);
			UnityEngine.Object.FindFirstObjectByType<ToolBelt>()?.ClearSelection();
			yield return Secs(0.2f);
			Svc.Get<IShipInteractionNetworkService>().PickUpPart(new PartInteractNetworkRequest
			{
				ShipId = _bench.Ship.Id,
				PartId = _clock
			});
			yield return Secs(0.8f);
			done("host " + TestBench.Me().State.Type.ToString() + "|" + State());
		}

		private static IEnumerator Put(Action<string> done)
		{
			Svc.Get<IShipInteractionNetworkService>().PlaceHeldPart(new PlaceHeldPartNetworkRequest
			{
				ShipId = _bench.Ship.Id,
				Placement = new FloatingPartPlacement(new Vector3(3.4f, -0.46f, 2.3f), PartOrientation.Forward)
			});
			yield return Secs(0.8f);
			StatefulPart statefulPart = _bench.Ship.StatefulParts.FirstOrDefault((StatefulPart p) => p.Settings != null && p.Settings.id == 9403);
			if (statefulPart != null)
			{
				_clock = statefulPart.Id;
			}
			done("host " + TestBench.Me().State.Type.ToString() + "|" + State());
		}

		private static IEnumerator Ask(string cmd, Action<string> answer, float timeout = 30f)
		{
			string text = Chan(Environment.GetEnvironmentVariable("NF_TEST_HOST_DIR") ?? "");
			Directory.CreateDirectory(text);
			int num = ++_seq;
			string text2 = Path.Combine(text, "cmd-" + num.ToString("000") + ".tmp");
			string destFileName = Path.Combine(text, "cmd-" + num.ToString("000") + ".txt");
			string reply = Path.Combine(text, "reply-" + num.ToString("000") + ".txt");
			File.WriteAllText(text2, cmd);
			File.Move(text2, destFileName);
			float until = Time.realtimeSinceStartup + timeout;
			while (Time.realtimeSinceStartup < until && !File.Exists(reply))
			{
				yield return null;
			}
			string r = null;
			for (int i = 0; i < 5; i++)
			{
				if (r != null)
				{
					break;
				}
				try
				{
					r = (File.Exists(reply) ? File.ReadAllText(reply) : null);
				}
				catch (IOException)
				{
				}
				if (r == null)
				{
					yield return null;
				}
			}
			answer(r ?? ("(no answer in " + timeout + " s)"));
		}

		private static StatefulPart ClockPart(uint ship, ushort id)
		{
			ShipsClientTracker shipsClientTracker = Svc.Get<ShipsClientTracker>();
			if (!(shipsClientTracker != null) || !shipsClientTracker.TryGetShip(ship, out IShipStateRead ship2) || ship2 == null || !ship2.TryGetStatefulPart(id, out var part))
			{
				return null;
			}
			return part;
		}

		private static ChessGame Seen(PartContext ctx)
		{
			ChessTableVisual chessTableVisual = ChessView.VisualOf(ctx);
			if (!(chessTableVisual != null))
			{
				return null;
			}
			return chessTableVisual.Game;
		}

		private static PlayerStateType MyState()
		{
			PlayersClientTracker playersClientTracker = Svc.Get<PlayersClientTracker>();
			if (!(playersClientTracker != null) || playersClientTracker.LocalPlayer == null)
			{
				return PlayerStateType.Unset;
			}
			return playersClientTracker.LocalPlayer.State.Type;
		}

		public static IEnumerator Guest(Action<string, bool, string> check, Action<string> note)
		{
			string environmentVariable = Environment.GetEnvironmentVariable("NF_TEST_HOST_DIR");
			check("this game is the guest of a host game", !string.IsNullOrEmpty(environmentVariable) && !Net.IsServer && Net.IsClient, "host copy " + environmentVariable + ", server " + Net.IsServer + ", client " + Net.IsClient);
			if (string.IsNullOrEmpty(environmentVariable))
			{
				yield break;
			}
			try
			{
				string[] files = Directory.GetFiles(Chan(environmentVariable));
				for (int i = 0; i < files.Length; i++)
				{
					File.Delete(files[i]);
				}
			}
			catch
			{
			}
			yield return Secs(3f);
			string setup = null;
			yield return Ask("setup", delegate(string x)
			{
				setup = x;
			}, 60f);
			Dictionary<string, string> dictionary = Parse(setup);
			uint ship;
			ushort board;
			ushort clock;
			uint hostId;
			bool flag = uint.TryParse(dictionary.ContainsKey("ship") ? dictionary["ship"] : "", out ship) & ushort.TryParse(dictionary.ContainsKey("board") ? dictionary["board"] : "", out board) & ushort.TryParse(dictionary.ContainsKey("clock") ? dictionary["clock"] : "", out clock) & uint.TryParse(dictionary.ContainsKey("host") ? dictionary["host"] : "", out hostId);
			check("the host builds a board with a clock beside it and puts us at Black's end", flag, setup);
			if (!flag)
			{
				yield break;
			}
			PartContext ctx = new PartContext
			{
				ShipId = ship,
				PartId = board
			};
			ChessClockVisual cv = null;
			float until = Time.realtimeSinceStartup + 20f;
			while (Time.realtimeSinceStartup < until)
			{
				if (Seen(ctx) != null)
				{
					ChessClockVisual chessClockVisual;
					cv = (chessClockVisual = ChessClockVisual.All.FirstOrDefault((ChessClockVisual c) => c != null && c.ShipId == ship && c.PartId == clock));
					if (!(chessClockVisual == null) && cv.Linked)
					{
						break;
					}
				}
				yield return null;
			}
			check("the guest's game shows the host's board and its clock, the clock tied to the board", Seen(ctx) != null && cv != null && cv.Linked && cv.BoardPart == board, "board visual " + (Seen(ctx) != null) + ", clock visual " + (cv != null) + ((cv != null) ? (", linked to " + cv.BoardPart + ", showing " + cv.ShownWhite + " | " + cv.ShownBlack) : ""));
			if (Seen(ctx) == null || cv == null)
			{
				yield break;
			}
			uint me = ChessView.MyId();
			ChessView.Table = ctx;
			ChessView.Send(1, "b");
			until = Time.realtimeSinceStartup + 6f;
			while (Time.realtimeSinceStartup < until && (ChessView.Current != ChessView.Mode.Black || Seen(ctx).Black != me))
			{
				yield return null;
			}
			check("the guest sits down as Black: in the game's 'using a part' state, the chess view and HUD up", ChessView.Current == ChessView.Mode.Black && Seen(ctx).Black == me && MyState() == PlayerStateType.InteractingWithGenericPart && ChessHud.Shown, "view " + ChessView.Current.ToString() + ", black seat " + Seen(ctx).Black + " (me " + me + "), state " + MyState().ToString() + ", HUD " + ChessHud.Shown);
			string r = null;
			yield return Ask("sit w", delegate(string x)
			{
				r = x;
			});
			until = Time.realtimeSinceStartup + 4f;
			while (Time.realtimeSinceStartup < until && Seen(ctx).White != hostId)
			{
				yield return null;
			}
			ChessHud hud = ChessHud.Instance;
			check("the host sits as White; both games see both players", Seen(ctx).White == hostId && Parse(r)["black"] == me.ToString() && hud.TopCard.Name.text.Length > 0 && hud.BottomCard.Name.text.Contains("(you)"), "guest sees white " + Seen(ctx).White + " '" + Seen(ctx).WhiteName + "', black " + Seen(ctx).Black + " '" + Seen(ctx).BlackName + "'; host sees black " + Parse(r)["black"] + "; HUD top '" + hud.TopCard.Name.text + "', bottom '" + hud.BottomCard.Name.text + "'");
			hud.Find("1 min")?.Button.onClick.Invoke();
			yield return Secs(1f);
			yield return Ask("state", delegate(string x)
			{
				r = x;
			});
			check("the guest sets the clock to 1 minute with its HUD; the host's clock has it", Parse(r)["setting"] == "60+0" && cv.ShownWhite == "1:00", "host's clock setting " + Parse(r)["setting"] + ", guest's clock face " + cv.ShownWhite + " | " + cv.ShownBlack);
			yield return Ask("move e2e4", delegate(string x)
			{
				r = x;
			});
			yield return Ask("press w", delegate(string x)
			{
				r = x;
			});
			until = Time.realtimeSinceStartup + 4f;
			while (Time.realtimeSinceStartup < until && (!(Seen(ctx).Last == "e2e4") || Seen(ctx).ClockSide != 'b'))
			{
				yield return null;
			}
			ChessGame chessGame = Seen(ctx);
			check("the host moves and presses its clock: the guest sees Black's time running", chessGame.Last == "e2e4" && chessGame.ClockRunning && chessGame.ClockSide == 'b' && NetClock.Left(chessGame, white: false) > 58000 && Parse(r)["run"] == "b", "last " + chessGame.Last + ", running " + chessGame.ClockSide + ", black " + NetClock.Left(chessGame, white: false) + " ms; host runs " + Parse(r)["run"]);
			List<string> shown = new List<string>();
			float t0 = Time.realtimeSinceStartup;
			int l0 = NetClock.Left(Seen(ctx), white: false);
			while (Time.realtimeSinceStartup - t0 < 2.5f)
			{
				string text = hud.BottomCard.Clock.text;
				if (shown.Count == 0 || shown[shown.Count - 1] != text)
				{
					shown.Add(text);
				}
				yield return null;
			}
			int num = NetClock.Left(Seen(ctx), white: false);
			float num2 = Time.realtimeSinceStartup - t0;
			check("the guest's HUD counts Black's time down by itself, a second at a time", shown.Count >= 2 && Mathf.Abs((float)(l0 - num) / 1000f - num2) < 0.3f, "over " + num2.ToString("0.00") + " s it showed " + string.Join(", ", shown.ToArray()) + "; its count went " + l0 + " -> " + num + " ms");
			int before = NetClock.Left(Seen(ctx), white: false);
			float ask0 = Time.realtimeSinceStartup;
			yield return Ask("state", delegate(string x)
			{
				r = x;
			});
			float num3 = Time.realtimeSinceStartup - ask0;
			int num4 = NetClock.Left(Seen(ctx), white: false);
			int num5 = int.Parse(Parse(r)["leftb"], CultureInfo.InvariantCulture);
			check("... in step with the host's own count (the host keeps the time)", num5 <= before + 150 && num5 >= num4 - 150, "host " + num5 + " ms, guest " + before + " ms before asking and " + num4 + " ms after (" + (num3 * 1000f).ToString("0") + " ms round trip)");
			yield return TestBench.Screen("chess-mp-guest-running");
			yield return Ask("shot chess-mp-host-running", delegate
			{
			});
			ChessView.Click(Position.SquareOf("e7"));
			ChessView.Click(Position.SquareOf("e5"));
			yield return Secs(1f);
			yield return Ask("move g1f3", delegate(string x)
			{
				r = x;
			});
			Dictionary<string, string> dictionary2 = Parse(r);
			check("the guest moved but hasn't pressed: the host won't let White move yet", dictionary2["last"] == "e7e5" && dictionary2["run"] == "b" && dictionary2["reply"].Contains("still running"), "host: last " + dictionary2["last"] + ", running " + dictionary2["run"] + ", reply '" + (dictionary2.ContainsKey("reply") ? dictionary2["reply"] : "") + "'");
			ChessView.ClockAct(new PartContext
			{
				ShipId = ship,
				PartId = clock
			}, (ChessLink.WhiteEnd(ClockPart(ship, clock), ClockPart(ship, board)) == 'a') ? "b" : "a");
			yield return Secs(1f);
			yield return Ask("state", delegate(string x)
			{
				r = x;
			});
			dictionary2 = Parse(r);
			int num6 = int.Parse(dictionary2["bms"]);
			check("the guest presses its clock: the host takes Black's thinking time off and White's time runs", dictionary2["last"] == "e7e5" && num6 < 58000 && num6 > 53000 && dictionary2["run"] == "w" && dictionary2["facerun"] == "w", "host: last " + dictionary2["last"] + ", black " + num6 + " ms, white " + dictionary2["wms"] + " ms, running " + dictionary2["run"] + ", its clock face running " + dictionary2["facerun"]);
			yield return Ask("move g1f3", delegate(string x)
			{
				r = x;
			});
			yield return Ask("press w", delegate(string x)
			{
				r = x;
			});
			yield return Secs(0.5f);
			HudButton ask1 = hud.Find("Ask to pause");
			ask1?.Button.onClick.Invoke();
			yield return Secs(1f);
			yield return Ask("state", delegate(string x)
			{
				r = x;
			});
			dictionary2 = Parse(r);
			check("the guest asks to pause: the host sees the request, and the clock still runs", ask1 != null && dictionary2["pause"] == "b" && dictionary2["tick"] != "-1", "button " + (ask1 != null) + ", host pause '" + dictionary2["pause"] + "', tick " + dictionary2["tick"]);
			yield return Ask("pause", delegate(string x)
			{
				r = x;
			});
			until = Time.realtimeSinceStartup + 4f;
			while (Time.realtimeSinceStartup < until && !Seen(ctx).Paused)
			{
				yield return null;
			}
			int pb0 = NetClock.Left(Seen(ctx), white: false);
			yield return Secs(1.5f);
			int num7 = NetClock.Left(Seen(ctx), white: false);
			check("... the host agrees: paused on both games, Black's time stays put", Seen(ctx).Paused && Parse(r)["pause"] == "P" && pb0 == num7 && hud.Detail == "Clock paused", "guest paused " + Seen(ctx).Paused + ", host '" + Parse(r)["pause"] + "', Black " + pb0 + " -> " + num7 + " ms, guest HUD '" + hud.Detail + "'");
			HudButton res = hud.Find("Resume clock");
			res?.Button.onClick.Invoke();
			until = Time.realtimeSinceStartup + 4f;
			while (Time.realtimeSinceStartup < until && Seen(ctx).Paused)
			{
				yield return null;
			}
			check("... the guest resumes it", res != null && !Seen(ctx).Paused && Seen(ctx).ClockRunning, "paused " + Seen(ctx).Paused + ", running " + Seen(ctx).ClockRunning);
			yield return Ask("leave", delegate(string x)
			{
				r = x;
			});
			yield return Secs(1.5f);
			yield return Ask("state", delegate(string x)
			{
				r = x;
			});
			dictionary2 = Parse(r);
			check("the host gets up and leaves the board: the clock keeps running", dictionary2["white"] == "0" && dictionary2["tick"] != "-1" && Seen(ctx).ClockRunning, "host seat " + dictionary2["white"] + ", tick " + dictionary2["tick"] + ", guest sees running " + Seen(ctx).ClockRunning);
			until = Time.realtimeSinceStartup + 75f;
			while (Time.realtimeSinceStartup < until && Seen(ctx).Status != "T1")
			{
				yield return null;
			}
			yield return Secs(0.5f);
			yield return Ask("state", delegate(string x)
			{
				r = x;
			});
			dictionary2 = Parse(r);
			chessGame = Seen(ctx);
			check("Black (the guest) runs out of time: White wins, on both games", chessGame.Status == "T1" && dictionary2["status"] == "T1", "guest " + chessGame.StatusText() + "; host status " + dictionary2["status"] + ", host HUD '" + dictionary2["hud"] + "'");
			check("... shown clearly on both: HUD headline, the out-of-time note, the clock face's flag", hud.Headline == "White wins" && hud.Detail.Contains("Black ran out of time") && hud.BottomCard.Note.text == "Out of time" && cv.ShownFlag == 'b' && dictionary2["faceflag"] == "b" && dictionary2["crown"].StartsWith("w:"), "guest HUD '" + hud.Headline + "' / '" + hud.Detail + "', note '" + hud.BottomCard.Note.text + "', guest clock flag " + cv.ShownFlag + "; host clock flag " + dictionary2["faceflag"] + ", host's board '" + dictionary2["crown"] + "' (the host walked away, so no HUD there)");
			ChessTableVisual chessTableVisual = ChessView.VisualOf(ctx);
			check("... and the board shows the winner: White's crown and \"<host> won!\" in its middle", chessTableVisual != null && chessTableVisual.WinShown == 'w' && chessTableVisual.WinText == (string.IsNullOrEmpty(chessGame.WhiteName) ? "White" : chessGame.WhiteName) + " won!", (chessTableVisual == null) ? "no visual" : ("crown " + chessTableVisual.WinShown + ", '" + chessTableVisual.WinText + "'"));
			yield return TestBench.Screen("chess-mp-guest-flag");
			yield return Ask("shot chess-mp-host-flag", delegate
			{
			});
			yield return Ask("sit w", delegate(string x)
			{
				r = x;
			});
			yield return Ask("new", delegate(string x)
			{
				r = x;
			});
			yield return Ask("move d2d4", delegate(string x)
			{
				r = x;
			});
			until = Time.realtimeSinceStartup + 4f;
			while (Time.realtimeSinceStartup < until && Seen(ctx).Last != "d2d4")
			{
				yield return null;
			}
			bool timedAgain = Seen(ctx).Timed;
			yield return Ask("pick", delegate(string x)
			{
				r = x;
			});
			until = Time.realtimeSinceStartup + 4f;
			while (Time.realtimeSinceStartup < until && Seen(ctx).Timed)
			{
				yield return null;
			}
			check("the host picks the clock up during the next timed game: the guest's game goes on untimed", timedAgain && !Seen(ctx).Timed && r.StartsWith("host WalkingHoldingShipPart"), "timed at first " + timedAgain + ", now " + Seen(ctx).Timed + "; host: " + r.Split('|')[0]);
			ChessView.Click(Position.SquareOf("d7"));
			ChessView.Click(Position.SquareOf("d5"));
			yield return Secs(1f);
			check("... and the guest can still move", Seen(ctx).Last == "d7d5" && !Seen(ctx).Timed, "last " + Seen(ctx).Last);
			yield return Ask("put", delegate(string x)
			{
				r = x;
			});
			TestBench.ListenUnfocused();
			yield return TestBench.Tap(Key.Escape);
			yield return Secs(1.2f);
			check("ESC gets the guest up from the board (on a client too)", MyState() == PlayerStateType.Walking && !ChessView.Active && !ChessHud.Shown, "state " + MyState().ToString() + ", view " + ChessView.Current.ToString() + ", HUD " + ChessHud.Shown);
			TestBench.RestoreInput();
		}
	}
}

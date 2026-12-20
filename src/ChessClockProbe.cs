using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Chess.Common;
using HarmonyLib;
using Items.Model;
using Managers.Interface;
using Managers.Interface.Model;
using Managers.Interface.Services;
using Players;
using Players.Interface.Model;
using Players.Inventory;
using Research;
using Research.Interface.Model;
using Research.Interface.Values;
using Ships;
using Ships.Interface.Model;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Placement;
using Ships.Interface.Settings;
using Ships.Services;
using TMPro;
using Tools.Build;
using Tools.Build.Model;
using UI.BuildMenu;
using UI.Research;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using WorldTracking.Interface.Values;

namespace Chess
{
	public static class ChessClockProbe
	{
		private static uint _keepShip;

		private static ushort _keepBoard;

		private static int _keepWhite;

		private static int _keepBlack;

		private static IEnumerator Secs(float s)
		{
			float until = Time.realtimeSinceStartup + s;
			while (Time.realtimeSinceStartup < until)
			{
				yield return null;
			}
		}

		private static ChessGame Game(TrackedShipServer ship, ushort id)
		{
			if (ship == null || !ship.TryGetStatefulPart(id, out var part))
			{
				return null;
			}
			if (!ChessGame.TryDecode(((BeaconState)part.State).Name, out var g))
			{
				g = new ChessGame();
			}
			ClockRead.Attach(g, ship, ship.Id, id);
			return g;
		}

		private static IEnumerator Ask(TrackedShipServer ship, ushort table, byte kind, string text, float wait = 0.35f)
		{
			ChessMod.LastReply = null;
			ChessMod.Net.ToServer(new ChessMsg
			{
				Kind = kind,
				Ship = ship.Id,
				Part = table,
				Text = text
			});
			yield return Secs(wait);
		}

		private static void Write(TrackedShipServer ship, ushort board, ChessGame g)
		{
			if (ship.TryGetStatefulPart(board, out var part))
			{
				ChessServer.Save(ship, part, g);
			}
		}

		private static IEnumerator PressF(Action<string, bool, string> check, string where)
		{
			for (int i = 0; i < 25; i++)
			{
				if (TestBench.Hovered() is ChessInteraction)
				{
					break;
				}
				yield return null;
			}
			bool flag = TestBench.Hovered() is ChessInteraction;
			bool flag2 = flag && TestBench.PressInteract();
			check("F on the board (" + where + "): the game's crosshair finds it and F interacts", flag && flag2, "crosshair on " + TestBench.Describe(TestBench.Hovered()) + ", pressed " + flag2);
		}

		private static ChessClockVisual ClockVisual(TrackedShipServer ship, ushort clock)
		{
			return ChessClockVisual.All.FirstOrDefault((ChessClockVisual c) => c != null && c.ShipId == ship.Id && c.PartId == clock);
		}

		private static string Ms(int ms)
		{
			return ((float)ms / 1000f).ToString("0.00") + " s";
		}

		private static ClockState ClockOf(TrackedShipServer ship, ushort clock)
		{
			if (ship == null || !ship.TryGetStatefulPart(clock, out var part))
			{
				return null;
			}
			return ClockState.Decode(((BeaconState)part.State).Name);
		}

		private static void WriteClock(TrackedShipServer ship, ushort clock, ClockState cs)
		{
			if (ship.TryGetStatefulPart(clock, out var part))
			{
				ChessServer.SaveClock(ship, part, cs);
			}
		}

		private static IEnumerator Key(TrackedShipServer ship, ushort clock, string act, float wait = 0.4f)
		{
			ChessMod.LastReply = null;
			ChessView.ClockAct(new PartContext
			{
				ShipId = ship.Id,
				PartId = clock
			}, act);
			yield return Secs(wait);
		}

		private static string ButtonOf(TrackedShipServer ship, ushort clock, ushort board, bool white)
		{
			if (!ship.TryGetStatefulPart(clock, out var part) || !ship.TryGetStatefulPart(board, out var part2))
			{
				return "a";
			}
			char c = ChessLink.WhiteEnd(part, part2);
			return (white ? c : ClockState.Other(c)).ToString();
		}

		private static IEnumerator ClickAt(Vector2 sp)
		{
			InputState.Change(Mouse.current.position, sp);
			for (int i = 0; i < 5; i++)
			{
				yield return null;
			}
			TestBench.MouseDown(MouseButton.Left);
			for (int i = 0; i < 3; i++)
			{
				yield return null;
			}
			TestBench.KeysUp();
			yield return Secs(0.6f);
		}

		public static IEnumerator Clock(Action<string, bool, string> check, Action<string> note)
		{
			PartSettings boardS = TestBench.Part((PartSettings partSettings) => partSettings.id == 9401);
			PartSettings clockS = TestBench.Part((PartSettings partSettings) => partSettings.id == 9403);
			check("the chess clock part exists, with its own id", clockS != null && clockS.part != null && clockS.id == 9403, (clockS != null) ? (clockS.id + " '" + clockS.fullLabel + "', research " + (PartKit.ResearchFor(PartKit.Get(9403))?.techName ?? "none")) : "missing");
			if (boardS == null || clockS == null)
			{
				yield break;
			}
			TestBench b = null;
			yield return TestBench.Create(7, delegate(TestBench x)
			{
				b = x;
			});
			Vector3 at = new Vector3(3f, -0.46f, 3f);
			ushort board = b.Place(boardS, at);
			ushort clock = b.Place(clockS, at + new Vector3(1.4f, 0f, 0f));
			ushort far = b.Place(clockS, at + new Vector3(0f, 0f, 3.43f));
			yield return Secs(0.8f);
			b.Ship.TryGetStatefulPart(board, out var part);
			b.Ship.TryGetStatefulPart(clock, out var part2);
			b.Ship.TryGetStatefulPart(far, out var part3);
			StatefulPart statefulPart = ChessLink.ClockFor(b.Ship, part);
			check("a clock within 2 m of a board belongs to it; one 2.5 m away does not", statefulPart != null && statefulPart.Id == clock && ChessLink.BoardFor(b.Ship, part3) == null, "board's clock " + ((statefulPart != null) ? statefulPart.Id.ToString() : "none") + " (near one " + clock + ", " + ChessLink.Distance(part, part2.LocalPosition).ToString("F2") + " m from the edge; far one " + ChessLink.Distance(part, part3.LocalPosition).ToString("F2") + " m)");
			ChessClockVisual cv = ClockVisual(b.Ship, clock);
			check("... the clock knows its board, and before a game it shows the time it will start with", cv != null && cv.Linked && cv.BoardPart == board && cv.ShownWhite == "5:00" && cv.ShownBlack == "5:00" && cv.ShownStatus == "5 MIN", (cv == null) ? "no clock visual" : ("linked " + cv.Linked + " to " + cv.BoardPart + ", showing " + cv.ShownWhite + " | " + cv.ShownBlack + " '" + cv.ShownStatus + "'"));
			string wb = ButtonOf(b.Ship, clock, board, white: true);
			string bb = ButtonOf(b.Ship, clock, board, white: false);
			b.Look(at + new Vector3(0f, 0f, 2.33f), at + new Vector3(0f, 0.1f, 3.43f));
			yield return Secs(0.5f);
			yield return Key(b.Ship, far, "min");
			if (ChessMod.LastReply != null)
			{
				note("lone clock: " + ChessMod.LastReply);
			}
			yield return Key(b.Ship, far, "inc");
			ClockState clockState = ClockOf(b.Ship, far);
			check("a clock away from any board: MIN and +SEC step through the presets (5 -> 10 min, +0 -> +2 s)", clockState.BaseSec == 600 && clockState.IncSec == 2 && clockState.Fresh, "now " + ClockSetting.Label(clockState.BaseSec, clockState.IncSec) + ", fresh " + clockState.Fresh);
			yield return Key(b.Ship, far, "a");
			clockState = ClockOf(b.Ship, far);
			check("... pressing one button starts the other side's time", clockState.Running && clockState.Run == 'b', "running " + clockState.Running + " (" + clockState.Run + ")");
			yield return Secs(1.2f);
			int fb0 = ClockOf(b.Ship, far).Left('b');
			yield return Key(b.Ship, far, "b");
			clockState = ClockOf(b.Ship, far);
			check("... and the other press stops it, adds 2 s, and starts the first side's", clockState.Run == 'a' && Mathf.Abs(clockState.BMs - (fb0 + 2000)) < 300 && clockState.BMs < 602000, "b has " + Ms(clockState.BMs) + " (had " + Ms(fb0) + " just before), running " + clockState.Run);
			yield return Key(b.Ship, far, "pause");
			int fa0 = ClockOf(b.Ship, far).AMs;
			yield return Secs(1f);
			clockState = ClockOf(b.Ship, far);
			check("... II pauses it at once (no players to agree on a lone clock)", clockState.Paused && clockState.AMs == fa0 && clockState.Left('a') == fa0, "paused " + clockState.Paused + ", a " + Ms(fa0) + " -> " + Ms(clockState.Left('a')));
			yield return Key(b.Ship, far, "pause");
			yield return Secs(0.6f);
			clockState = ClockOf(b.Ship, far);
			check("... II again goes on", clockState.Running && clockState.Run == 'a' && clockState.Left('a') < fa0, "running " + clockState.Running + ", a " + Ms(clockState.Left('a')));
			yield return Key(b.Ship, far, "min");
			clockState = ClockOf(b.Ship, far);
			check("... and its time can be set any time: running, it starts again from the new preset", clockState.BaseSec == 900 && clockState.Fresh, ClockSetting.Label(clockState.BaseSec, clockState.IncSec) + ", fresh " + clockState.Fresh);
			ChessDims d = ChessDims.Floor;
			yield return b.HoverAt(new Vector3(3f, -0.46f, 3f - d.Extent - 0.45f), at + new Vector3(0f, d.BoardY, (0f - d.Half) * 0.3f), 30);
			yield return PressF(check, "with a clock beside it");
			yield return Secs(1f);
			yield return Ask(b.Ship, board, 1, "b");
			ChessHud hud = ChessHud.Instance;
			check("seated, the HUD offers the clock's time for this game (before the first move)", hud?.ClockChoiceShown ?? false, "HUD " + (hud != null) + ", clock choice " + (hud?.ClockChoiceShown ?? false));
			(hud?.Find("3 min"))?.Button.onClick.Invoke();
			yield return Secs(0.6f);
			(hud?.Find("+2 s"))?.Button.onClick.Invoke();
			yield return Secs(0.6f);
			ClockState clockState2 = ClockOf(b.Ship, clock);
			check("the choice is kept on the clock (3 min + 2 s)", clockState2.BaseSec == 180 && clockState2.IncSec == 2 && hud.Find("3 min") != null, "clock " + ClockSetting.Label(clockState2.BaseSec, clockState2.IncSec));
			yield return TestBench.Screen("chess-clock-choose");
			yield return Key(b.Ship, clock, wb);
			check("White's button before White has moved: refused", !ClockOf(b.Ship, clock).Running && ChessMod.LastReply != null && ChessMod.LastReply.Contains("moves first"), "reply: " + ChessMod.LastReply);
			ChessView.Click(Position.SquareOf("e2"));
			ChessView.Click(Position.SquareOf("e4"));
			yield return Secs(0.6f);
			ChessGame chessGame = Game(b.Ship, board);
			clockState2 = ClockOf(b.Ship, clock);
			check("the first move ties the clock to the game; nothing runs until White presses", chessGame.Timed && chessGame.ClockPart == clock && !clockState2.Running && clockState2.Fresh, "timed " + chessGame.Timed + " by " + chessGame.ClockPart + ", clock running " + clockState2.Running + ", fresh " + clockState2.Fresh);
			yield return Key(b.Ship, clock, wb);
			chessGame = Game(b.Ship, board);
			clockState2 = ClockOf(b.Ship, clock);
			check("White presses: Black's time runs", chessGame.ClockRunning && chessGame.ClockSide == 'b' && clockState2.Run.ToString() == bb, "running " + chessGame.ClockSide + ", end " + clockState2.Run);
			yield return Secs(1.5f);
			yield return Ask(b.Ship, board, 3, "e7e5", 0.4f);
			chessGame = Game(b.Ship, board);
			check("Black moves; Black's time still runs (not pressed yet), and the HUD says so", chessGame.Last == "e7e5" && chessGame.ClockSide == 'b' && hud.TopCard.Note.text == "Press your clock", "last " + chessGame.Last + ", running " + chessGame.ClockSide + ", Black's card: '" + hud.TopCard.Note.text + "'");
			yield return Ask(b.Ship, board, 3, "g1f3");
			check("... White can't move while Black's time still runs", Game(b.Ship, board).Last == "e7e5" && ChessMod.LastReply != null && ChessMod.LastReply.Contains("still running"), "reply: " + ChessMod.LastReply);
			int leftNow = NetClock.Left(Game(b.Ship, board), white: false);
			yield return Key(b.Ship, clock, bb);
			chessGame = Game(b.Ship, board);
			clockState2 = ClockOf(b.Ship, clock);
			int blackMs = clockState2.Raw(bb[0]);
			check("Black presses: the time it took is off, 2 s added, and White's time runs", chessGame.ClockSide == 'w' && Mathf.Abs(blackMs - (leftNow + 2000)) < 300 && blackMs < 180000 && clockState2.Raw(wb[0]) == 180000, "black " + Ms(blackMs) + " (had " + Ms(leftNow) + " just before the press, + 2 s), white " + Ms(clockState2.Raw(wb[0])) + ", running " + chessGame.ClockSide);
			yield return Secs(1.2f);
			cv = ClockVisual(b.Ship, clock) ?? cv;
			check("... the clock face shows both times and which is running", cv != null && cv.ShownRunning == 'w' && cv.ShownBlack == NetClock.Format(blackMs) && cv.ShownWhite != "3:00", (cv == null) ? "no visual" : ("white " + cv.ShownWhite + ", black " + cv.ShownBlack + ", running " + cv.ShownRunning));
			ChessHud.Card mine = hud.BottomCard;
			check("... and the HUD shows them too (your time at the bottom)", mine.Clock.text == cv.ShownWhite && hud.TopCard.Clock.text == cv.ShownBlack, "HUD bottom " + mine.Clock.text + ", top " + hud.TopCard.Clock.text + "; face " + cv.ShownWhite + " | " + cv.ShownBlack);
			yield return TestBench.Screen("chess-clock-running");
			bool[] array = new bool[2] { true, false };
			foreach (bool whiteEnd in array)
			{
				Vector3 feet = new Vector3(3f, -0.46f, 3f + (whiteEnd ? (-1f) : 1f) * (d.Extent + 0.5f));
				ChessView.Leave();
				yield return Secs(0.5f);
				b.Look(feet, at + new Vector3(0.9f, 0f, 0f));
				yield return Secs(0.6f);
				Camera main = Camera.main;
				float num2 = 0f;
				string text = "";
				cv = ClockVisual(b.Ship, clock) ?? cv;
				TextMeshPro[] componentsInChildren = cv.GetComponentsInChildren<TextMeshPro>();
				foreach (TextMeshPro textMeshPro in componentsInChildren)
				{
					if (textMeshPro.gameObject.activeInHierarchy && textMeshPro.text.Length != 0 && (textMeshPro.name.StartsWith("ClockTime") || textMeshPro.name.StartsWith("ClockEndTime")) && !(Vector3.Dot(-textMeshPro.transform.forward, (main.transform.position - textMeshPro.transform.position).normalized) < 0.25f))
					{
						Bounds bounds = GlyphBounds(textMeshPro);
						Vector3 vector = main.WorldToScreenPoint(textMeshPro.transform.TransformPoint(new Vector3(bounds.center.x, bounds.min.y, 0f)));
						float num4 = Mathf.Abs(main.WorldToScreenPoint(textMeshPro.transform.TransformPoint(new Vector3(bounds.center.x, bounds.max.y, 0f))).y - vector.y) * 1080f / (float)Screen.height;
						if (num4 > num2)
						{
							num2 = num4;
							text = textMeshPro.text;
						}
					}
				}
				check("the clock face can be read standing at " + (whiteEnd ? "White's" : "Black's") + " end: digits at least 14 px tall at 1080p", num2 >= 14f, "tallest facing time '" + text + "' " + num2.ToString("0") + " px (at 1080p); clock linked " + cv.Linked + " to " + cv.BoardPart + ", showing " + cv.ShownWhite + " | " + cv.ShownBlack);
				yield return TestBench.Screen("chess-clock-from-" + (whiteEnd ? "white" : "black"));
			}
			yield return b.Shot("chess-clock-closeup", b.Look(new Vector3(4.4f, -0.46f, 1.9f), at + new Vector3(1.4f, 0.05f, 0f)));
			float num5 = ((wb == "a") ? 0.142f : (-0.142f));
			Vector3 targetLocal = at + new Vector3(1.4f + num5, 0.155f, 0f);
			yield return b.HoverAt(at + new Vector3(1.4f + num5, 0f, -0.75f), targetLocal, 40);
			IInteractableObject interactableObject = TestBench.Hovered();
			ChessClockControl chessClockControl = interactableObject as ChessClockControl;
			check("standing at the clock, the crosshair on White's button finds that key ('" + ChessClockControl.LabelOf(wb) + "')", chessClockControl != null && chessClockControl.Action == wb, "crosshair on " + TestBench.Describe(interactableObject));
			cv = ClockVisual(b.Ship, clock) ?? cv;
			chessGame = Game(b.Ship, board);
			int w0 = NetClock.Left(chessGame, white: true);
			yield return Secs(1.5f);
			chessGame = Game(b.Ship, board);
			int num6 = NetClock.Left(chessGame, white: true);
			check("with both players up and away from the board, the clock keeps running", chessGame.ClockRunning && chessGame.White == 0 && chessGame.Black == 0 && w0 - num6 > 1200, "running " + chessGame.ClockRunning + ", White's time " + Ms(w0) + " -> " + Ms(num6) + " in 1.5 s, seats " + chessGame.White + "/" + chessGame.Black);
			yield return b.HoverAt(new Vector3(3f, -0.46f, 3f - d.Extent - 0.45f), at + new Vector3(0f, d.BoardY, (0f - d.Half) * 0.3f), 30);
			yield return PressF(check, "back at the clock game");
			yield return Secs(1f);
			yield return Ask(b.Ship, board, 1, "b");
			HudButton pb = hud.Find("Pause clock");
			pb?.Button.onClick.Invoke();
			yield return Secs(0.6f);
			int p0 = ClockOf(b.Ship, clock).Raw(wb[0]);
			yield return Secs(1.2f);
			chessGame = Game(b.Ship, board);
			clockState2 = ClockOf(b.Ship, clock);
			check("'Pause clock' (both players agreeing) stops it: the time stays put", pb != null && chessGame.Paused && !chessGame.ClockRunning && clockState2.Raw(wb[0]) == p0 && clockState2.Left(wb[0]) == p0 && hud.Detail == "Clock paused", "button " + (pb != null) + ", paused " + chessGame.Paused + ", White " + Ms(p0) + " -> " + Ms(clockState2.Left(wb[0])) + ", HUD '" + hud.Detail + "'");
			yield return Ask(b.Ship, board, 3, "g1f3");
			check("... no move while paused", Game(b.Ship, board).Last == "e7e5" && ChessMod.LastReply != null && ChessMod.LastReply.Contains("paused"), "reply: " + ChessMod.LastReply);
			yield return Key(b.Ship, clock, wb);
			check("... no press either", ClockOf(b.Ship, clock).Paused && ChessMod.LastReply != null && ChessMod.LastReply.Contains("paused"), "reply: " + ChessMod.LastReply);
			yield return Key(b.Ship, clock, "min");
			check("... and no new time in the middle of a game", ClockOf(b.Ship, clock).BaseSec == 180 && ChessMod.LastReply != null && ChessMod.LastReply.Contains("between games"), "reply: " + ChessMod.LastReply);
			HudButton rb = hud.Find("Resume clock");
			rb?.Button.onClick.Invoke();
			yield return Secs(0.6f);
			chessGame = Game(b.Ship, board);
			check("'Resume clock' starts it again", rb != null && !chessGame.Paused && chessGame.ClockRunning && chessGame.ClockSide == 'w', "paused " + chessGame.Paused + ", running " + chessGame.ClockSide);
			clockState2 = ClockOf(b.Ship, clock);
			clockState2.SetRaw(wb[0], 600);
			clockState2.Run = wb[0];
			clockState2.Tick = NetClock.Tick;
			WriteClock(b.Ship, clock, clockState2);
			yield return Secs(1.3f);
			chessGame = Game(b.Ship, board);
			clockState2 = ClockOf(b.Ship, clock);
			check("White's time runs out: Black wins on time", chessGame.Status == "T0" && clockState2.Raw(wb[0]) == 0 && clockState2.Flag.ToString() == wb && chessGame.Flagged == 'w' && !chessGame.ClockRunning, chessGame.StatusText() + " (" + chessGame.Status + "), white " + Ms(clockState2.Raw(wb[0])) + ", flag " + clockState2.Flag);
			yield return Secs(0.5f);
			cv = ClockVisual(b.Ship, clock) ?? cv;
			string detail = hud.Detail;
			check("... shown clearly: the HUD's headline and the clock face's flag", hud.Headline == "Black wins" && detail.Contains("ran out of time") && cv.ShownFlag == 'w' && cv.ShownStatus == "TIME UP" && mine.Note.text == "Out of time", "HUD '" + hud.Headline + "' / '" + detail + "', your card's note '" + mine.Note.text + "', clock flag " + cv.ShownFlag + " '" + cv.ShownStatus + "'");
			yield return TestBench.Screen("chess-clock-flag");
			yield return Ask(b.Ship, board, 6, "");
			chessGame = Game(b.Ship, board);
			clockState2 = ClockOf(b.Ship, clock);
			check("a new game starts untimed until its first move, the clock full again (and it can be set)", !chessGame.Timed && chessGame.Last == "" && clockState2.Fresh && clockState2.BaseSec == 180 && hud.ClockChoiceShown, "timed " + chessGame.Timed + ", clock fresh " + clockState2.Fresh + ", clock choice " + hud.ClockChoiceShown);
			yield return Key(b.Ship, clock, bb);
			chessGame = Game(b.Ship, board);
			check("Black's press before the first move starts White's time (and ties the clock to the game)", chessGame.Timed && chessGame.ClockSide == 'w', "timed " + chessGame.Timed + ", running " + chessGame.ClockSide);
			yield return Ask(b.Ship, board, 6, "");
			chessGame = Game(b.Ship, board);
			chessGame.Fen = "4k3/8/8/2n5/8/8/8/R3K3 w - - 0 1";
			chessGame.Last = "a2a1";
			chessGame.LastSan = "Ra1";
			chessGame.ClockPart = clock;
			Write(b.Ship, board, chessGame);
			clockState2 = ClockOf(b.Ship, clock);
			clockState2.SetRaw(wb[0], 500);
			clockState2.SetRaw(bb[0], 30000);
			clockState2.Run = wb[0];
			clockState2.Tick = NetClock.Tick;
			WriteClock(b.Ship, clock, clockState2);
			yield return Secs(1.2f);
			chessGame = Game(b.Ship, board);
			check("White's time runs out but Black has only a king and knight: a draw", chessGame.Status == "TDw" && chessGame.Flagged == 'w', chessGame.StatusText() + " (" + chessGame.Status + ")");
			yield return Ask(b.Ship, board, 6, "");
			ChessView.Click(Position.SquareOf("d2"));
			ChessView.Click(Position.SquareOf("d4"));
			yield return Secs(0.6f);
			chessGame = Game(b.Ship, board);
			bool timedBefore = chessGame.Timed;
			ChessView.Leave();
			yield return Secs(0.6f);
			UnityEngine.Object.FindFirstObjectByType<ToolBelt>()?.ClearSelection();
			yield return Secs(0.3f);
			Svc.Get<IShipInteractionNetworkService>().PickUpPart(new PartInteractNetworkRequest
			{
				ShipId = b.Ship.Id,
				PartId = clock
			});
			yield return Secs(0.8f);
			TrackedPlayerServer trackedPlayerServer = TestBench.Me();
			chessGame = Game(b.Ship, board);
			check("picking the clock up during a game stops the timing; the game goes on untimed", timedBefore && trackedPlayerServer.State.Type == PlayerStateType.WalkingHoldingShipPart && !chessGame.Timed && chessGame.Last == "d2d4" && !chessGame.Over, "timed before " + timedBefore + ", player " + trackedPlayerServer.State.Type.ToString() + ", timed now " + chessGame.Timed + ", last " + chessGame.Last);
			Svc.Get<IShipInteractionNetworkService>().PlaceHeldPart(new PlaceHeldPartNetworkRequest
			{
				ShipId = b.Ship.Id,
				Placement = new FloatingPartPlacement(at + new Vector3(1.4f, 0f, 0.4f), PartOrientation.Forward)
			});
			yield return Secs(0.8f);
			yield return b.HoverAt(new Vector3(3f, -0.46f, 3f - d.Extent - 0.45f), at + new Vector3(0f, d.BoardY, (0f - d.Half) * 0.3f), 30);
			yield return PressF(check, "after the clock was moved");
			yield return Secs(1f);
			yield return Ask(b.Ship, board, 1, "b");
			yield return Ask(b.Ship, board, 3, "d7d5");
			chessGame = Game(b.Ship, board);
			check("... put back down beside the board, it doesn't take over the game in progress", chessGame.Last == "d7d5" && !chessGame.Timed, "last " + chessGame.Last + ", timed " + chessGame.Timed);
			ChessView.Leave();
			yield return Secs(0.5f);
			yield return b.Dispose();
		}

		private static Bounds GlyphBounds(TextMeshPro t)
		{
			t.ForceMeshUpdate();
			bool flag = false;
			Bounds result = default(Bounds);
			for (int i = 0; i < t.textInfo.characterCount; i++)
			{
				TMP_CharacterInfo tMP_CharacterInfo = t.textInfo.characterInfo[i];
				if (tMP_CharacterInfo.isVisible)
				{
					if (!flag)
					{
						result = new Bounds(tMP_CharacterInfo.bottomLeft, Vector3.zero);
						flag = true;
					}
					result.Encapsulate(tMP_CharacterInfo.bottomLeft);
					result.Encapsulate(tMP_CharacterInfo.topRight);
				}
			}
			return result;
		}

		private static string Covered(ChessClockVisual v, out int looked)
		{
			looked = 0;
			if (v == null)
			{
				return "no clock";
			}
			List<string> list = new List<string>();
			List<KeyValuePair<string, Vector3[]>> list2 = new List<KeyValuePair<string, Vector3[]>>();
			string[] array = new string[3] { "ClockBody", "ClockGlass", "ClockEnds" };
			foreach (string text in array)
			{
				Transform m = v.transform.Find(text);
				if (m == null)
				{
					return "no " + text;
				}
				Mesh sharedMesh = m.GetComponent<MeshFilter>().sharedMesh;
				Vector3[] vs = sharedMesh.vertices;
				list2.Add(new KeyValuePair<string, Vector3[]>(text, sharedMesh.triangles.Select((int num6) => v.transform.InverseTransformPoint(m.TransformPoint(vs[num6]))).ToArray()));
			}
			TextMeshPro[] componentsInChildren = v.GetComponentsInChildren<TextMeshPro>();
			foreach (TextMeshPro textMeshPro in componentsInChildren)
			{
				if (!textMeshPro.name.StartsWith("ClockTime") && !textMeshPro.name.StartsWith("ClockEndTime") && !textMeshPro.name.StartsWith("ClockStatus"))
				{
					continue;
				}
				looked++;
				textMeshPro.ForceMeshUpdate();
				Bounds bounds = GlyphBounds(textMeshPro);
				Vector3 outw = v.transform.InverseTransformDirection(-textMeshPro.transform.forward).normalized;
				int num = 0;
				int num2 = 0;
				int num3 = 0;
				for (int num4 = 0; num4 <= 8; num4++)
				{
					for (int num5 = 0; num5 <= 4; num5++)
					{
						Vector3 p = v.transform.InverseTransformPoint(textMeshPro.transform.TransformPoint(new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, (float)num4 / 8f), Mathf.Lerp(bounds.min.y, bounds.max.y, (float)num5 / 4f), 0f)));
						num3++;
						if (list2.Any((KeyValuePair<string, Vector3[]> k) => Hits(k.Value, p, outw, 0.05f)))
						{
							num++;
						}
						if (!Hits(list2[1].Value, p, -outw, 0.004f))
						{
							num2++;
						}
					}
				}
				if (num > 0 || num2 > 0)
				{
					list.Add(textMeshPro.name + " '" + textMeshPro.text + "' " + num + " covered, " + num2 + " off the glass of " + num3);
				}
			}
			return string.Join("; ", list.ToArray());
		}

		private static bool Hits(Vector3[] tri, Vector3 o, Vector3 d, float far)
		{
			for (int i = 0; i + 2 < tri.Length; i += 3)
			{
				Vector3 vector = tri[i + 1] - tri[i];
				Vector3 vector2 = tri[i + 2] - tri[i];
				Vector3 rhs = Vector3.Cross(d, vector2);
				float num = Vector3.Dot(vector, rhs);
				if (!(Mathf.Abs(num) < 1E-10f))
				{
					Vector3 lhs = o - tri[i];
					Vector3 rhs2 = Vector3.Cross(lhs, vector);
					float num2 = Vector3.Dot(lhs, rhs) / num;
					float num3 = Vector3.Dot(d, rhs2) / num;
					float num4 = Vector3.Dot(vector2, rhs2) / num;
					if (num2 >= 0f && num3 >= 0f && num2 + num3 <= 1f && num4 > 0f && num4 < far)
					{
						return true;
					}
				}
			}
			return false;
		}

		public static IEnumerator ClockKeys(Action<string, bool, string> check, Action<string> note)
		{
			PartSettings tableS = TestBench.Part((PartSettings p) => p.id == 9400);
			PartSettings clockS = TestBench.Part((PartSettings p) => p.id == 9403);
			TestBench b = null;
			yield return TestBench.Create(7, delegate(TestBench x)
			{
				b = x;
			});
			Vector3 at = new Vector3(3f, -0.46f, 3f);
			ushort table = b.Place(tableS, at);
			ushort clock = b.Place(clockS, at + new Vector3(2.4f, 0f, -1.5f));
			yield return Secs(1f);
			ChessDims table2 = ChessDims.Table;
			b.Ship.TryGetStatefulPart(table, out var tp);
			Transform transform = b.Ship.RigidbodyObject.transform;
			Vector3 vector = at + new Vector3(0.815f, 0f, 0.1f);
			Vector3 vector2 = transform.TransformPoint(vector + new Vector3(-0.3f, 1.6f, -0.4f));
			Vector3 vector3 = transform.TransformPoint(vector + new Vector3(0f, table2.TopY, 0f));
			RaycastHit[] array = new RaycastHit[16];
			int count = ClientScene.PhysicsScene.Raycast(vector2, (vector3 - vector2).normalized, array, 5f, -1, QueryTriggerInteraction.Ignore);
			RaycastHit raycastHit = (from raycastHit2 in array.Take(count)
				where raycastHit2.collider != null && raycastHit2.collider.CompareTag("ShipFloatingPart")
				orderby raycastHit2.distance
				select raycastHit2).FirstOrDefault();
			PartPreviewDetection partPreviewDetection = UnityEngine.Object.FindFirstObjectByType<PartPreviewDetection>(FindObjectsInactive.Include);
			object obj = null;
			bool flag = false;
			if (partPreviewDetection != null && raycastHit.collider != null)
			{
				SnapDetectionState snapDetectionState = new SnapDetectionState
				{
					PartSettings = clockS,
					PartRotation = transform.rotation * Quaternion.Euler(0f, 90f, 0f)
				};
				object[] array2 = new object[4] { snapDetectionState, raycastHit, null, null };
				flag = (bool)AccessTools.Method(typeof(PartPreviewDetection), "TryFindSnapInRayHit").Invoke(partPreviewDetection, array2);
				obj = array2[3];
			}
			else
			{
				note("no build preview detector (" + (partPreviewDetection != null) + ") or no hit on the table (" + count + " hits)");
			}
			FloatingPartPlacement? pl = ((obj is FloatingPartPlacement) ? new FloatingPartPlacement?((FloatingPartPlacement)obj) : ((FloatingPartPlacement?)null));
			Vector3 vector4 = (pl.HasValue ? (pl.Value.Coord - tp.LocalPosition) : Vector3.zero);
			Vector3 vector5 = (pl.HasValue ? (pl.Value.Rotation * Vector3.right) : Vector3.zero);
			check("the build preview over the table's wood: the clock snaps onto the table top, its length along the board's side", flag && pl.HasValue && Mathf.Abs(vector4.y - table2.TopY) < 0.002f && Mathf.Abs(vector4.x) + 0.105f <= table2.Extent + 0.001f && Mathf.Abs(vector5.z) > 0.99f, "hit " + ((raycastHit.collider != null) ? (raycastHit.collider.name + " (" + raycastHit.collider.tag + ")") : "nothing") + ", snapped " + flag + (pl.HasValue ? (" at " + vector4.ToString("F3") + " from the table, its x " + vector5.ToString("F2")) : "") + "; " + ChessClockSnap.LastWhy);
			int allowed0 = ChessClockSnap.HostAllowed;
			UnityEngine.Object.FindFirstObjectByType<ToolBelt>()?.ClearSelection();
			b.Look(at + new Vector3(2.4f, 0f, -2.3f), at + new Vector3(2.4f, 0.05f, -1.5f));
			yield return Secs(0.5f);
			Svc.Get<IShipInteractionNetworkService>().PickUpPart(new PartInteractNetworkRequest
			{
				ShipId = b.Ship.Id,
				PartId = clock
			});
			yield return Secs(0.8f);
			if (pl.HasValue)
			{
				Svc.Get<IShipInteractionNetworkService>().PlaceHeldPart(new PlaceHeldPartNetworkRequest
				{
					ShipId = b.Ship.Id,
					Placement = pl.Value
				});
			}
			yield return Secs(1f);
			StatefulPart cp = b.Ship.StatefulParts.FirstOrDefault((StatefulPart p) => p.Settings != null && p.Settings.id == 9403);
			Vector3 vector6 = ((cp != null) ? (cp.LocalPosition - tp.LocalPosition) : Vector3.zero);
			check("... and the host lets it stand there (the table's own box doesn't count as in the way)", cp != null && pl.HasValue && (cp.LocalPosition - pl.Value.Coord).magnitude < 0.01f && TestBench.Me().State.Type != PlayerStateType.WalkingHoldingShipPart, (cp == null) ? "no clock" : ("clock at " + vector6.ToString("F3") + " from the table, host checks passed for it " + (ChessClockSnap.HostAllowed - allowed0) + ", player " + TestBench.Me().State.Type));
			if (cp == null)
			{
				yield return b.Dispose();
				yield break;
			}
			bool flag2 = b.Ship.IsFloatingPartPlacementFree(new FloatingPartPlacement(cp.LocalPosition, PartOrientation.Forward), clockS.Bounds);
			check("... but not on top of another clock (only the chess parts it stands on are looked past)", !flag2, "free " + flag2);
			clock = cp.Id;
			yield return Secs(1f);
			ChessClockVisual cv = ClockVisual(b.Ship, clock);
			char we = ChessLink.WhiteEnd(cp, tp);
			Vector3 vector7 = Quaternion.Inverse(tp.LocalRotation) * (cp.LocalRotation * new Vector3(0.35f, 0f, 0f));
			check("on the table it belongs to the table; White's button is the end towards White", cv != null && cv.Linked && cv.BoardPart == table && we == 'a' == vector7.z < 0f, "linked " + (cv != null && cv.Linked) + ", white end " + we + " (end a points " + vector7.ToString("F2") + ")");
			string wb = we.ToString();
			string bb = ClockState.Other(we).ToString();
			b.Look(new Vector3(3f, -0.46f, 1.55f), at + new Vector3(0f, 0.8f, 0.3f));
			yield return Secs(0.4f);
			yield return PressF(check, "with the clock on the table");
			yield return Secs(1.2f);
			yield return Ask(b.Ship, table, 1, "b");
			yield return Secs(0.8f);
			Camera main = Camera.main;
			Transform transform2 = null;
			ChessClockControl[] array3 = UnityEngine.Object.FindObjectsByType<ChessClockControl>(FindObjectsSortMode.None);
			foreach (ChessClockControl chessClockControl in array3)
			{
				if (chessClockControl.Context.ShipId == b.Ship.Id && chessClockControl.Context.PartId == clock)
				{
					transform2 = chessClockControl.transform.parent;
					break;
				}
			}
			Dictionary<string, Vector2> at2d = new Dictionary<string, Vector2>();
			string[] array4 = new string[5] { "ClockButton0", "ClockButton1", "ClockPause", "ClockMin", "ClockInc" };
			foreach (string text in array4)
			{
				Transform transform3 = ((transform2 != null) ? transform2.Find(text) : null);
				if (transform3 == null)
				{
					check("seated, the clock key " + text + " is there", arg2: false, "missing");
					continue;
				}
				BoxCollider component = transform3.GetComponent<BoxCollider>();
				Vector3 position = transform3.TransformPoint(component.center + new Vector3(0f, component.size.y * 0.5f - 0.002f, 0f));
				Vector3 vector8 = main.WorldToScreenPoint(position);
				bool flag3 = vector8.z > 0f && vector8.x > ChessView.PanelRight && vector8.x < ChessView.PanelLeft && vector8.y > 0f && vector8.y < (float)Screen.height;
				ChessClockControl chessClockControl2 = ChessView.KeyAlong(main.ScreenPointToRay(vector8));
				at2d[text] = vector8;
				check("seated, the clock key " + text + " is in view and the mouse on it finds it", flag3 && chessClockControl2 != null && chessClockControl2.name == text, "at " + ((Vector2)vector8).ToString("F0") + (flag3 ? "" : " (off screen or under a panel)") + " -> " + ((chessClockControl2 != null) ? chessClockControl2.name : "nothing"));
			}
			float num2 = 0f;
			float num3 = 9999f;
			string text2 = "";
			int num4 = 0;
			TextMeshPro[] componentsInChildren = cv.GetComponentsInChildren<TextMeshPro>();
			foreach (TextMeshPro textMeshPro in componentsInChildren)
			{
				if (textMeshPro.gameObject.activeInHierarchy && textMeshPro.text.Length != 0 && textMeshPro.name.StartsWith("ClockEndTime") && !(Vector3.Dot(-textMeshPro.transform.forward, (main.transform.position - textMeshPro.transform.position).normalized) < 0.3f))
				{
					textMeshPro.ForceMeshUpdate();
					Bounds bounds = GlyphBounds(textMeshPro);
					Vector3 vector9 = main.WorldToScreenPoint(textMeshPro.transform.TransformPoint(new Vector3(bounds.center.x, bounds.min.y, 0f)));
					float num5 = Mathf.Abs(main.WorldToScreenPoint(textMeshPro.transform.TransformPoint(new Vector3(bounds.center.x, bounds.max.y, 0f))).y - vector9.y) * 1080f / (float)Screen.height;
					num4++;
					if (num5 > num2)
					{
						num2 = num5;
					}
					if (num5 < num3)
					{
						num3 = num5;
						text2 = textMeshPro.name + " '" + textMeshPro.text + "'";
					}
				}
			}
			check("seated, the clock's end display faces this player and its digits are at least 22 px tall at 1080p", num4 >= 2 && num3 >= 22f, num4 + " facing, smallest " + text2 + " " + ((num4 > 0) ? num3 : 0f).ToString("0") + " px, largest " + num2.ToString("0") + " px");
			yield return TestBench.Screen("chess-clock-on-table-seated");
			int w1 = Screen.width;
			int h1 = Screen.height;
			Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
			yield return Secs(1f);
			yield return TestBench.Screen("chess-clock-seated-1080p");
			Screen.SetResolution(w1, h1, FullScreenMode.Windowed);
			yield return Secs(1f);
			if (Environment.GetEnvironmentVariable("CHESS_FONTS") == "1")
			{
				h1 = Screen.width;
				w1 = Screen.height;
				Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
				yield return Secs(1f);
				TMP_FontAsset[] fonts = (from f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>()
					where f != null
					group f by f.name into x
					select x.First()).ToArray();
				note("fonts: " + string.Join(", ", fonts.Select((TMP_FontAsset f) => f.name).ToArray()));
				TextMeshPro[] ends = (from t in cv.GetComponentsInChildren<TextMeshPro>(includeInactive: true)
					where t.name.StartsWith("ClockEndTime")
					select t).ToArray();
				TMP_FontAsset was = ((ends.Length != 0) ? ends[0].font : null);
				for (int i = 0; i < fonts.Length && i < 10; i++)
				{
					componentsInChildren = ends;
					for (int num = 0; num < componentsInChildren.Length; num++)
					{
						componentsInChildren[num].font = fonts[i];
					}
					yield return Secs(0.3f);
					yield return TestBench.Screen("chess-clock-font-" + i + "-" + fonts[i].name.Replace(' ', '_'));
				}
				componentsInChildren = ends;
				for (int num = 0; num < componentsInChildren.Length; num++)
				{
					componentsInChildren[num].font = was;
				}
				Screen.SetResolution(h1, w1, FullScreenMode.Windowed);
				yield return Secs(1f);
			}
			TestBench.ListenUnfocused();
			string key = ((bb == "a") ? "ClockButton0" : "ClockButton1");
			string wName = ((wb == "a") ? "ClockButton0" : "ClockButton1");
			int presses0 = ChessServer.ClockPresses;
			if (at2d.ContainsKey(key))
			{
				yield return ClickAt(at2d[key]);
			}
			ChessGame chessGame = Game(b.Ship, table);
			check("a mouse click on Black's button from the seat presses it (no getting up): White's time runs", ChessServer.ClockPresses == presses0 + 1 && chessGame.Timed && chessGame.ClockSide == 'w' && ChessView.Selected < 0, "presses " + (ChessServer.ClockPresses - presses0) + ", last key " + ChessView.LastClockAct + ", timed " + chessGame.Timed + ", running " + chessGame.ClockSide + ", square selected " + ChessView.Selected);
			ChessView.Click(Position.SquareOf("e2"));
			ChessView.Click(Position.SquareOf("e4"));
			yield return Secs(0.6f);
			if (at2d.ContainsKey(wName))
			{
				yield return ClickAt(at2d[wName]);
			}
			chessGame = Game(b.Ship, table);
			check("... White moves and clicks White's button: Black's time runs", chessGame.Last == "e2e4" && chessGame.ClockSide == 'b', "last " + chessGame.Last + ", running " + chessGame.ClockSide);
			if (at2d.ContainsKey("ClockPause"))
			{
				yield return ClickAt(at2d["ClockPause"]);
			}
			chessGame = Game(b.Ship, table);
			check("... a click on II pauses it (both seats yours: agreed at once)", chessGame.Paused, "paused " + chessGame.Paused + ", reply " + ChessMod.LastReply);
			yield return TestBench.Screen("chess-clock-on-table-paused");
			if (at2d.ContainsKey("ClockPause"))
			{
				yield return ClickAt(at2d["ClockPause"]);
			}
			chessGame = Game(b.Ship, table);
			check("... and again resumes it", !chessGame.Paused && chessGame.ClockSide == 'b', "paused " + chessGame.Paused + ", running " + chessGame.ClockSide);
			TestBench.RestoreInput();
			ChessView.Leave();
			yield return Secs(0.6f);
			yield return b.Shot("chess-clock-on-table", b.Look(new Vector3(3.3f, -0.46f, 1.6f), at + new Vector3(0.81f, 0.8f, 0.1f)));
			Vector3 vector10 = at + (cp.LocalPosition - tp.LocalPosition);
			Vector3 vector11 = cp.LocalRotation * Vector3.right * 0.35f;
			Vector3 wEnd = vector10 + ((we == 'a') ? vector11 : (-vector11));
			Vector3 bEnd = vector10 + ((we == 'a') ? (-vector11) : vector11);
			Vector3 wDir = (wEnd - vector10).normalized;
			Vector3 bDir = (bEnd - vector10).normalized;
			ChessClockVisual chessClockVisual = ClockVisual(b.Ship, clock);
			int num6 = ((chessClockVisual != null) ? chessClockVisual.GetComponentsInChildren<TextMeshPro>(includeInactive: true).Count((TextMeshPro t) => t.name.StartsWith("ClockEndTime")) : (-1));
			int num7 = ((chessClockVisual != null) ? chessClockVisual.GetComponentsInChildren<TextMeshPro>(includeInactive: true).Count((TextMeshPro t) => t.name.StartsWith("ClockTime")) : (-1));
			check("the placed clock has one set of times (none frozen from the copied template drawn over them)", num6 == 4 && num7 == 4, num6 + " end texts, " + num7 + " side texts (4 and 4 wanted)");
			int looked;
			string text3 = Covered(ClockVisual(b.Ship, clock), out looked);
			check("every time and setting on the clock is whole: nothing of the clock covers it, dark glass behind all of it", looked >= 10 && text3.Length == 0, looked + " texts" + ((text3.Length > 0) ? (": " + text3) : ""));
			yield return ChessProbe.Close(b, "chess-clock-middle", new Vector3(at.x - 1.5f, -0.46f, vector10.z), vector10 + Vector3.up * 0.08f, 16f);
			yield return ChessProbe.Close(b, "chess-clock-end-white", new Vector3(wEnd.x + wDir.x * 1.2f - 0.5f, -0.46f, wEnd.z + wDir.z * 1.2f), wEnd + Vector3.up * 0.07f, 16f);
			yield return ChessProbe.Close(b, "chess-clock-end-black", new Vector3(bEnd.x + bDir.x * 1.2f - 0.5f, -0.46f, bEnd.z + bDir.z * 1.2f), bEnd + Vector3.up * 0.07f, 16f);
			yield return b.Dispose();
		}

		public static IEnumerator Tree(Action<string, bool, string> check, Action<string> note)
		{
			yield return Secs(2f);
			GamesResearch.Ensure();
			GamesResearch.Place();
			ResearchSettingsList[] lists = (from l in Resources.FindObjectsOfTypeAll<ResearchSettingsList>()
				where l != null && l.list != null && l.list.Count > 0
				select l).ToArray();
			List<ResearchSettings> list = (from r in (from r in lists.SelectMany((ResearchSettingsList l) => l.list)
					where r != null && !r.hideFromTechTree && r.availableInDemo
					select r).Distinct()
				orderby r.positionInTechTree.x, r.positionInTechTree.y descending
				select r).ToList();
			note("tech tree (x, y; y up): " + string.Join(" | ", list.Select((ResearchSettings r) => r.techName + " " + r.positionInTechTree.ToString() + ((r.requirements != null && r.requirements.Length != 0) ? (" <- " + string.Join("+", (from q in r.requirements
				where q != null
				select q.techName).ToArray())) : "")).ToArray()));
			ResearchSettings games = list.FirstOrDefault((ResearchSettings r) => r.id == 9400);
			string text = ((games == null) ? "no Games" : string.Join(", ", (from r in list
				where r != games && r.positionInTechTree == games.positionInTechTree
				select r.techName).ToArray()));
			check("Games has a tech tree cell of its own", games != null && text.Length == 0, (games == null) ? "no Games node" : ("Games at " + games.positionInTechTree.ToString() + ((text.Length > 0) ? (", shared with " + text) : "")));
			if (games != null && games.requirements.Length != 0)
			{
				Vector2 a = Cell(games.requirements[0].positionInTechTree) + new Vector2(200f, 0f);
				Vector2 b = Cell(games.positionInTechTree) - new Vector2(200f, 0f);
				List<string> list2 = new List<string>();
				foreach (ResearchSettings item in list)
				{
					if (item == games || item == games.requirements[0])
					{
						continue;
					}
					Rect rect = new Rect(Cell(item.positionInTechTree) - new Vector2(200f, 80f), new Vector2(400f, 160f));
					for (int num = 1; num < 20; num++)
					{
						if (rect.Contains(Vector2.Lerp(a, b, (float)num / 20f)))
						{
							list2.Add(item.techName);
							break;
						}
					}
				}
				check("its line from " + games.requirements[0].techName + " runs left to right and through no other node", b.x > a.x && list2.Count == 0, games.requirements[0].techName + " " + games.requirements[0].positionInTechTree.ToString() + " -> Games " + games.positionInTechTree.ToString() + ((list2.Count > 0) ? (", crosses " + string.Join(", ", list2.ToArray())) : ""));
			}
			ResearchSettings intruder = null;
			if (games != null)
			{
				Vector2Int positionInTechTree = games.positionInTechTree;
				intruder = ScriptableObject.CreateInstance<ResearchSettings>();
				intruder.id = 65010;
				intruder.techName = "Other Mod's Node";
				intruder.name = "ProbeIntruder";
				intruder.unlockedParts = new PartSettings[0];
				intruder.unlockedFeatures = new ResearchUnlockableFeature[0];
				intruder.unlockedGuideEntriesIds = new uint[0];
				intruder.requirements = games.requirements;
				intruder.resourceCost = games.resourceCost;
				intruder.positionInTechTree = positionInTechTree;
				intruder.availableInDemo = true;
				ResearchSettingsList[] array = lists;
				for (int num2 = 0; num2 < array.Length; num2++)
				{
					array[num2].list.Add(intruder);
				}
				GamesResearch.DrawPrefix();
				Vector2Int moved = games.positionInTechTree;
				List<ResearchSettings> list3 = (from r in lists.SelectMany((ResearchSettingsList l) => l.list)
					where r != null && !r.hideFromTechTree && r.availableInDemo
					select r).Distinct().ToList();
				bool flag = list3.Count((ResearchSettings r) => r.positionInTechTree == moved) == 1;
				Vector2 a2 = Cell(games.requirements[0].positionInTechTree) + new Vector2(200f, 0f);
				Vector2 b2 = Cell(moved) - new Vector2(200f, 0f);
				List<string> list4 = new List<string>();
				foreach (ResearchSettings item2 in list3)
				{
					if (item2 == games || item2 == games.requirements[0])
					{
						continue;
					}
					Rect rect2 = new Rect(Cell(item2.positionInTechTree) - new Vector2(200f, 80f), new Vector2(400f, 160f));
					for (int num3 = 1; num3 < 20; num3++)
					{
						if (rect2.Contains(Vector2.Lerp(a2, b2, (float)num3 / 20f)))
						{
							list4.Add(item2.techName);
							break;
						}
					}
				}
				check("another mod's node on Games' cell: Games moves to a free cell in the tree, its line still clear", moved != positionInTechTree && flag && list4.Count == 0 && moved.y >= 0 && b2.x > a2.x, "intruder at " + positionInTechTree.ToString() + ", Games now at " + moved.ToString() + ((list4.Count > 0) ? (", line crosses " + string.Join(", ", list4.ToArray())) : ""));
			}
			ResearchNetworkedState researchNetworkedState = UnityEngine.Object.FindFirstObjectByType<ResearchNetworkedState>();
			if (researchNetworkedState != null)
			{
				foreach (ResearchSettings item3 in list)
				{
					if (!researchNetworkedState.IsResearched(item3.id))
					{
						researchNetworkedState.ServerMarkResearchAsDone(item3.id);
					}
				}
			}
			yield return Secs(1f);
			GenericPartOpenableMenuActivator genericPartOpenableMenuActivator = UnityEngine.Object.FindFirstObjectByType<GenericPartOpenableMenuActivator>(FindObjectsInactive.Include);
			GameObject gameObject = ((genericPartOpenableMenuActivator != null) ? (Refl.Get(genericPartOpenableMenuActivator, "researchMenuPrefab") as GameObject) : null);
			if (gameObject == null)
			{
				note("no research menu to open");
				yield break;
			}
			GameObject menu = UnityEngine.Object.Instantiate(gameObject, genericPartOpenableMenuActivator.transform);
			for (int i = 0; i < 10; i++)
			{
				yield return null;
			}
			ResearchCanvas componentInChildren = menu.GetComponentInChildren<ResearchCanvas>(includeInactive: true);
			if (componentInChildren != null && games != null)
			{
				componentInChildren.SelectResearch(games);
			}
			yield return Secs(0.5f);
			yield return TestBench.Screen("chess-tech-tree");
			ScrollRect componentInChildren2 = menu.GetComponentInChildren<ScrollRect>(includeInactive: true);
			if (componentInChildren2 != null)
			{
				componentInChildren2.horizontalNormalizedPosition = 1f;
				yield return Secs(0.3f);
				yield return TestBench.Screen("chess-tech-tree-right");
			}
			UnityEngine.Object.Destroy(menu);
			if (intruder != null)
			{
				ResearchSettingsList[] array = lists;
				for (int num2 = 0; num2 < array.Length; num2++)
				{
					array[num2].list.Remove(intruder);
				}
				GamesResearch.DrawPrefix();
				ResearchSettings researchSettings = lists.SelectMany((ResearchSettingsList l) => l.list).FirstOrDefault((ResearchSettings r) => r != null && r.techName == "Beacons");
				check("... and with it gone, Games goes back just below Beacons", researchSettings != null && games.positionInTechTree == researchSettings.positionInTechTree + new Vector2Int(0, -1), "Games at " + games.positionInTechTree);
				UnityEngine.Object.Destroy(intruder);
			}
		}

		private static Vector2 Cell(Vector2Int p)
		{
			return new Vector2(330f + 500f * (float)p.x, -810f + 260f * (float)p.y);
		}

		public static IEnumerator Crown(Action<string, bool, string> check, Action<string> note)
		{
			TestBench b = null;
			yield return TestBench.Create(6, delegate(TestBench testBench)
			{
				b = testBench;
			});
			Vector3 at = new Vector3(3f, -0.46f, 3f);
			ushort table = b.Place(TestBench.Part((PartSettings p) => p.id == 9400), at);
			yield return Secs(0.6f);
			b.Look(new Vector3(3f, -0.46f, 1.55f), at + new Vector3(0f, 0.8f, 0.3f));
			yield return Secs(0.4f);
			yield return PressF(check, "for the crown");
			yield return Secs(1f);
			yield return Ask(b.Ship, table, 1, "b");
			yield return Ask(b.Ship, table, 3, "e2e4");
			ChessTableVisual vis = ChessView.VisualOf(new PartContext
			{
				ShipId = b.Ship.Id,
				PartId = table
			});
			check("no crown during a game", vis != null && vis.WinShown == '-', (vis == null) ? "no visual" : ("crown " + vis.WinShown));
			yield return Ask(b.Ship, table, 4, "", 0.8f);
			ChessGame chessGame = Game(b.Ship, table);
			Transform transform = vis.transform.Find("WinMark/CrownWhite");
			Transform transform2 = vis.transform.Find("WinMark/WinText");
			string text = (string.IsNullOrEmpty(chessGame.WhiteName) ? "White" : chessGame.WhiteName);
			check("Black resigns: a big white crown lies flat in the middle of the board, with \"" + text + " won!\"", chessGame.Status == "R1" && vis.WinShown == 'w' && vis.WinText == text + " won!" && transform != null && transform.gameObject.activeInHierarchy && transform2 != null && transform2.gameObject.activeInHierarchy && !vis.transform.Find("WinMark/CrownBlack").gameObject.activeSelf, "status " + chessGame.Status + ", crown " + vis.WinShown + ", text '" + vis.WinText + "'");
			Camera main = Camera.main;
			Mesh sharedMesh = transform.Find("Fill").GetComponent<MeshFilter>().sharedMesh;
			float num = float.MaxValue;
			float num2 = float.MinValue;
			Vector3 zero = Vector3.zero;
			Vector3[] vertices = sharedMesh.vertices;
			foreach (Vector3 position in vertices)
			{
				Vector3 vector = vis.transform.InverseTransformPoint(transform.Find("Fill").TransformPoint(position));
				num = Mathf.Min(num, vector.x);
				num2 = Mathf.Max(num2, vector.x);
				zero += vector;
			}
			Vector3 vector2 = zero / sharedMesh.vertexCount;
			float num4 = 1.28f;
			float x = main.WorldToViewportPoint(vis.transform.TransformPoint(new Vector3(num, vector2.y, vector2.z))).x;
			float x2 = main.WorldToViewportPoint(vis.transform.TransformPoint(new Vector3(num2, vector2.y, vector2.z))).x;
			check("... large: about 40% of the board across, in its middle", (num2 - num) / num4 > 0.35f && Mathf.Abs(vector2.x) < 0.02f && Mathf.Abs(vector2.z) < 0.24f, "crown " + (num2 - num).ToString("0.00") + " m wide on a " + num4.ToString("0.00") + " m board (" + Mathf.Abs(x2 - x).ToString("0.00") + " of the screen's width); middle at x " + vector2.x.ToString("0.00") + ", z " + vector2.z.ToString("0.00") + " m from the board's centre");
			yield return TestBench.Screen("chess-crown-white");
			yield return Ask(b.Ship, table, 6, "", 0.6f);
			check("a new game takes the crown away", vis.WinShown == '-', "crown " + vis.WinShown);
			string[] array = new string[4] { "f2f3", "e7e5", "g2g4", "d8h4" };
			foreach (string text2 in array)
			{
				yield return Ask(b.Ship, table, 3, text2);
			}
			yield return Secs(0.6f);
			chessGame = Game(b.Ship, table);
			string text3 = (string.IsNullOrEmpty(chessGame.BlackName) ? "Black" : chessGame.BlackName);
			check("fool's mate: Black wins, a black crown and \"" + text3 + " won!\"", chessGame.Status == "M0" && vis.WinShown == 'b' && vis.transform.Find("WinMark/CrownBlack").gameObject.activeSelf && vis.WinText == text3 + " won!", "status " + chessGame.Status + ", crown " + vis.WinShown + ", '" + vis.WinText + "'");
			yield return TestBench.Screen("chess-crown-black");
			yield return b.Shot("chess-crown-closeup", b.Look(new Vector3(3f, -0.46f, 1.4f), at + new Vector3(0f, 0.83f, 0f)));
			ChessView.Leave();
			yield return Secs(0.5f);
			yield return b.Dispose();
		}

		public static IEnumerator ClockSaveSet(Action<string, bool, string> check, Action<string> note)
		{
			if (ChessView.Active)
			{
				ChessView.Leave();
				yield return Secs(0.8f);
			}
			TestBench b = null;
			yield return TestBench.Create(5, delegate(TestBench x)
			{
				b = x;
			}, 9f);
			Vector3 at = new Vector3(2f, -0.46f, 2f);
			ushort board = b.Place(TestBench.Part((PartSettings p) => p.id == 9401), at);
			ushort clock = b.Place(TestBench.Part((PartSettings p) => p.id == 9403), at + new Vector3(1.4f, 0f, 0f));
			yield return Secs(0.8f);
			ChessDims floor = ChessDims.Floor;
			b.Look(new Vector3(2f, -0.46f, 2f - floor.Extent - 0.45f), at + new Vector3(0f, floor.BoardY, (0f - floor.Half) * 0.3f));
			yield return Secs(0.5f);
			yield return Ask(b.Ship, board, 1, "w", 0.8f);
			yield return Ask(b.Ship, board, 1, "b");
			yield return Ask(b.Ship, board, 10, "60:0");
			yield return Ask(b.Ship, board, 3, "e2e4");
			for (int i = 0; i < 60; i++)
			{
				if (!(Game(b.Ship, board).Last != "e2e4"))
				{
					break;
				}
				yield return Secs(0.1f);
			}
			yield return Key(b.Ship, clock, ButtonOf(b.Ship, clock, board, white: true));
			for (int i = 0; i < 60; i++)
			{
				if (Game(b.Ship, board).ClockRunning)
				{
					break;
				}
				yield return Secs(0.1f);
			}
			yield return Secs(2f);
			ChessGame chessGame = Game(b.Ship, board);
			_keepShip = b.Ship.Id;
			_keepBoard = board;
			_keepWhite = NetClock.Left(chessGame, white: true);
			_keepBlack = NetClock.Left(chessGame, white: false);
			b.Ship.TryGetStatefulPart(clock, out var part);
			BeaconState beaconState = ((part != null) ? (part.State as BeaconState) : null);
			note("clock-save: game clock part " + chessGame.ClockPart + ", clock id " + clock + ", state '" + ((beaconState != null) ? beaconState.Name : "?") + "', last " + chessGame.Last + ", reply " + ChessMod.LastReply + ", presses " + ChessServer.ClockPresses);
			check("before saving: a timed game with Black's clock running", chessGame.ClockRunning && chessGame.ClockSide == 'b', "black has " + Ms(_keepBlack) + ", white " + Ms(_keepWhite));
			ChessView.Leave();
			yield return Secs(0.6f);
			chessGame = Game(b.Ship, board);
			_keepWhite = NetClock.Left(chessGame, white: true);
			_keepBlack = NetClock.Left(chessGame, white: false);
		}

		public static IEnumerator ClockSaveCheck(Action<string, bool, string> check, Action<string> note)
		{
			yield return Secs(3f);
			ShipsServerTracker shipsServerTracker = Svc.Get<ShipsServerTracker>();
			TrackedShipServer ship = null;
			StatefulPart part = null;
			foreach (TrackedShipServer ship2 in shipsServerTracker.Ships)
			{
				foreach (StatefulPart allStatefulPart in ship2.GetAllStatefulParts<BeaconState>())
				{
					if (allStatefulPart.Settings != null && allStatefulPart.Settings.id == 9401)
					{
						ship = ship2;
						part = allStatefulPart;
					}
				}
			}
			if (part == null)
			{
				check("after the restart the board with the timed game is there", arg2: false, "no board");
				yield break;
			}
			ChessGame g = Game(ship, part.Id);
			int b0 = NetClock.Left(g, white: false);
			yield return Secs(1.5f);
			g = Game(ship, part.Id);
			ClockState clock = g.Clock;
			check("after saving and loading again, the game's clock is paused, with the time it had when saved", g.Timed && clock != null && clock.Paused && NetClock.Left(g, white: false) == b0 && b0 <= _keepBlack + 100 && b0 > _keepBlack - 30000 && NetClock.Left(g, white: true) == _keepWhite, "paused " + (clock?.Paused ?? false) + ", black " + Ms(NetClock.Left(g, white: false)) + " (had " + Ms(_keepBlack) + " just before the save), white " + Ms(NetClock.Left(g, white: true)) + " (" + Ms(_keepWhite) + ")");
			foreach (ushort item in ship.StatefulParts.Select((StatefulPart p) => p.Id).ToList())
			{
				ship.RemoveStatefulPart(item);
			}
			foreach (HullPartPosition item2 in ship.GetHullParts().Keys.ToList())
			{
				ship.RemoveHullPart(item2);
			}
		}

		public static IEnumerator Menu(Action<string, bool, string> check, Action<string> note)
		{
			yield return Secs(1f);
			BuildMenu[] array = Resources.FindObjectsOfTypeAll<BuildMenu>();
			check("the game has a build menu to check", array.Length != 0, array.Length + " build menu(s)");
			ushort[] array2 = new ushort[4] { 9400, 9401, 9402, 9403 };
			BuildMenu[] array3 = array;
			foreach (BuildMenu obj in array3)
			{
				ChessParts.PlaceInMenu(obj);
				BuildMenuTabConfig[] array4 = Refl.Get(obj, "tabsConfig") as BuildMenuTabConfig[];
				int num = ChessParts.FindWoodTab(array4);
				if (num < 0)
				{
					check("a tab lists the wooden hull pieces", arg2: false, "none of " + string.Join(", ", array4.Select((BuildMenuTabConfig t) => t.name).ToArray()));
					continue;
				}
				BuildMenuTabConfig buildMenuTabConfig = array4[num];
				List<HullPartSettings> list = buildMenuTabConfig.rows.SelectMany((BuildMenuTabConfig.BuildMenuRow r) => r.parts).OfType<HullPartSettings>().ToList();
				BuildMenuTabConfig.BuildMenuRow buildMenuRow = buildMenuTabConfig.rows[buildMenuTabConfig.rows.Length - 1];
				bool flag = buildMenuRow.parts.Select((PartSettings p) => p.id).SequenceEqual(array2);
				List<string> list2 = new List<string>();
				for (int num2 = 0; num2 < array4.Length; num2++)
				{
					BuildMenuTabConfig.BuildMenuRow[] rows = array4[num2].rows;
					foreach (BuildMenuTabConfig.BuildMenuRow buildMenuRow2 in rows)
					{
						if (buildMenuRow2 == buildMenuRow)
						{
							continue;
						}
						PartSettings[] parts = buildMenuRow2.parts;
						foreach (PartSettings partSettings in parts)
						{
							if (partSettings != null && ChessParts.IsChess(partSettings.id))
							{
								list2.Add(array4[num2].name + ": " + partSettings.fullLabel);
							}
						}
					}
				}
				check("the chess parts are a row of their own at the end of the wood hull tab, and in no other tab", flag && list2.Count == 0, "tab " + num + " '" + buildMenuTabConfig.name + "' (found by what it holds: " + list.Count((HullPartSettings h) => h.hullMaterialType == HullMaterialType.Wood) + " of its " + list.Count + " hull pieces are wood), last row: " + string.Join(", ", buildMenuRow.parts.Select((PartSettings p) => p.fullLabel).ToArray()) + ((list2.Count > 0) ? ("; also in " + string.Join("; ", list2.ToArray())) : "") + " | tabs: " + string.Join(", ", array4.Select((BuildMenuTabConfig t) => t.name + " (" + t.rows.Length + " rows)").ToArray()));
			}
			GamesResearch.Ensure();
			GamesResearch.Place();
			PartKit.PlaceResearch();
			List<ResearchSettings> source = (from r in (from l in Resources.FindObjectsOfTypeAll<ResearchSettingsList>()
					where l != null && l.list != null && l.list.Count > 0
					select l).ToArray().SelectMany((ResearchSettingsList l) => l.list)
				where r != null
				select r).Distinct().ToList();
			ResearchSettings games = source.FirstOrDefault((ResearchSettings r) => r.id == 9400);
			ResearchSettings researchSettings = source.FirstOrDefault((ResearchSettings r) => r.techName == "Beacons");
			check("a 'Games' research sits just below Beacons in the tech tree, hanging off Storage", games != null && games.techName == "Games" && researchSettings != null && games.positionInTechTree.x == researchSettings.positionInTechTree.x && games.positionInTechTree.y < researchSettings.positionInTechTree.y && games.requirements.Length == 1 && games.requirements[0].techName == "Storage" && games.availableInDemo && !games.hideFromTechTree && source.Count((ResearchSettings r) => !r.hideFromTechTree && r.availableInDemo && r.positionInTechTree == games.positionInTechTree) == 1, (games == null) ? "no node" : ("Games #" + games.id + " at " + games.positionInTechTree.ToString() + " (Beacons at " + ((researchSettings != null) ? researchSettings.positionInTechTree.ToString() : "?") + "), after " + string.Join(", ", games.requirements.Select((ResearchSettings r) => r.techName).ToArray()) + ", cost " + string.Join(", ", (games.resourceCost ?? new ItemInstance[0]).Select((ItemInstance c) => c.ToString()).ToArray()) + "; " + GamesResearch.LastNote));
			ushort[] array5 = array2;
			foreach (ushort id in array5)
			{
				PartDef d = PartKit.Get(id);
				List<string> list3 = (from r in source
					where r.unlockedParts != null && r.unlockedParts.Contains(d.Settings)
					select r.techName).ToList();
				check(d.Label + ": researched in Games, and only there", list3.Count == 1 && list3[0] == "Games", "in " + string.Join(", ", list3.ToArray()) + "; researched in this world: " + PartKit.IsUnlocked(d.Settings));
			}
			PartSettings byName = ScriptableObject.CreateInstance<PartSettings>();
			byName.name = "Games_ProbeDummy";
			byName.id = 65001;
			byName.fullLabel = "probe dummy";
			PartSettings byCall = ScriptableObject.CreateInstance<PartSettings>();
			byCall.name = "OtherModGame";
			byCall.id = 65002;
			byCall.fullLabel = "probe dummy 2";
			Type type = Type.GetType("Chess.GamesResearch, Chess");
			type?.GetMethod("AddPart", new Type[1] { typeof(PartSettings) })?.Invoke(null, new object[1] { byCall });
			GamesResearch.Place();
			bool flag2 = games != null && games.unlockedParts.Contains(byName) && games.unlockedParts.Contains(byCall);
			check("other mods' parts join Games without Chess's source: by a 'Games_' name, or by calling Chess.GamesResearch.AddPart found by reflection", type != null && flag2, "type found " + (type != null) + ", by name " + (games != null && games.unlockedParts.Contains(byName)) + ", by call " + (games != null && games.unlockedParts.Contains(byCall)));
			if (games != null)
			{
				games.unlockedParts = games.unlockedParts.Where((PartSettings p) => p != byName && p != byCall).ToArray();
			}
			UnityEngine.Object.Destroy(byName);
			UnityEngine.Object.Destroy(byCall);
		}

		private static float Lum(Color c)
		{
			Func<float, float> func = (float v) => (!(v <= 0.03928f)) ? Mathf.Pow((v + 0.055f) / 1.055f, 2.4f) : (v / 12.92f);
			return 0.2126f * func(c.r) + 0.7152f * func(c.g) + 0.0722f * func(c.b);
		}

		private static float Contrast(Color a, Color b)
		{
			float a2 = Lum(a);
			float b2 = Lum(b);
			return (Mathf.Max(a2, b2) + 0.05f) / (Mathf.Min(a2, b2) + 0.05f);
		}

		private static Color Over(Color top, Color under)
		{
			return new Color(top.r * top.a + under.r * (1f - top.a), top.g * top.a + under.g * (1f - top.a), top.b * top.a + under.b * (1f - top.a), 1f);
		}

		public static IEnumerator Hud(Action<string, bool, string> check, Action<string> note)
		{
			int w0 = Screen.width;
			int h0 = Screen.height;
			TestBench b = null;
			yield return TestBench.Create(6, delegate(TestBench testBench)
			{
				b = testBench;
			});
			Vector3 at = new Vector3(3f, -0.46f, 3f);
			ushort table = b.Place(TestBench.Part((PartSettings p) => p.id == 9400), at);
			b.Place(TestBench.Part((PartSettings p) => p.id == 9403), at + new Vector3(1.4f, 0f, 0f));
			yield return Secs(0.8f);
			b.Look(new Vector3(3f, -0.46f, 1.55f), at + new Vector3(0f, 0.8f, 0.3f));
			yield return Secs(0.4f);
			yield return PressF(check, "for the HUD");
			yield return Secs(1f);
			yield return Ask(b.Ship, table, 1, "b");
			yield return Ask(b.Ship, table, 10, "300:2");
			string[] array = new string[8] { "e2e4", "d7d5", "e4d5", "g8f6", "d1f3", "f6d5", "f1c4", "c8g4" };
			foreach (string text in array)
			{
				yield return Ask(b.Ship, table, 3, text);
			}
			yield return Ask(b.Ship, table, 5, "");
			yield return Secs(0.8f);
			ChessHud hud = ChessHud.Instance;
			ChessTableVisual vis = ChessView.VisualOf(new PartContext
			{
				ShipId = b.Ship.Id,
				PartId = table
			});
			check("the HUD is up beside the board: both players, the clock, whose turn, the last move, what each has taken", hud != null && ChessHud.Shown && hud.Headline == "White to move" && hud.BottomCard.Clock.text.Contains(":") && hud.BottomCard.Icons.Count((RawImage rawImage) => rawImage.gameObject.activeSelf) == 1 && hud.TopCard.Icons.Count((RawImage rawImage) => rawImage.gameObject.activeSelf) == 1, (hud == null) ? "no HUD" : ("'" + hud.Headline + "', bottom '" + hud.BottomCard.Name.text + "' " + hud.BottomCard.Clock.text + " took " + hud.BottomCard.Icons.Count((RawImage rawImage) => rawImage.gameObject.activeSelf) + ", top '" + hud.TopCard.Name.text + "' " + hud.TopCard.Clock.text + " took " + hud.TopCard.Icons.Count((RawImage rawImage) => rawImage.gameObject.activeSelf)));
			Vector2Int[] array2 = new Vector2Int[2]
			{
				new Vector2Int(1920, 1080),
				new Vector2Int(2560, 1440)
			};
			for (int num = 0; num < array2.Length; num++)
			{
				Vector2Int res = array2[num];
				Screen.SetResolution(res.x, res.y, FullScreenMode.Windowed);
				for (int i = 0; i < 40; i++)
				{
					yield return null;
				}
				yield return Secs(0.3f);
				string text2 = Screen.width + "x" + Screen.height;
				if (Screen.width != res.x || Screen.height != res.y)
				{
					note("asked for " + res.x + "x" + res.y + ", the window is " + text2 + " (the screen may be smaller)");
				}
				Canvas.ForceUpdateCanvases();
				float scaleFactor = hud.Canvas.scaleFactor;
				List<string> list = new List<string>();
				float num2 = 999f;
				string text3 = "";
				foreach (TextMeshProUGUI item in hud.Texts())
				{
					if (item.text.Length != 0 && item.gameObject.activeInHierarchy)
					{
						item.ForceMeshUpdate();
						Rect rect = item.rectTransform.rect;
						Bounds textBounds = item.textBounds;
						bool num3 = textBounds.min.x >= rect.xMin - 2f && textBounds.max.x <= rect.xMax + 2f && textBounds.min.y >= rect.yMin - 4f && textBounds.max.y <= rect.yMax + 4f;
						bool flag = item.textInfo.characterCount >= item.GetParsedText().Length && !item.isTextTruncated;
						if (!num3 || !flag)
						{
							list.Add("'" + item.text + "' (" + item.name + ": text " + textBounds.size.x.ToString("0") + "x" + textBounds.size.y.ToString("0") + " in " + rect.width.ToString("0") + "x" + rect.height.ToString("0") + ")");
						}
						float num4 = item.fontSize * scaleFactor;
						if (num4 < num2)
						{
							num2 = num4;
							text3 = item.text;
						}
					}
				}
				check(text2 + ": no HUD text is cut off or spills out of its box", list.Count == 0, (list.Count == 0) ? (hud.Texts().Count() + " texts") : string.Join("; ", list.ToArray()));
				check(text2 + ": every HUD text is at least 18 px tall at 1080p (and as big for its size at 1440p)", num2 * 1080f / (float)Screen.height >= 17.9f, "smallest " + num2.ToString("0.0") + " px ('" + text3 + "'), canvas scale " + scaleFactor.ToString("0.000"));
				Camera main = Camera.main;
				Transform transform = vis.transform;
				Rect rect2 = ChessHud.BoardSpace();
				float num5 = 1E+09f;
				float num6 = -1E+09f;
				float num7 = 1E+09f;
				float num8 = -1E+09f;
				float num9 = 0.7f;
				List<Vector3> list2 = new List<Vector3>();
				float[] array3 = new float[2]
				{
					0f - num9,
					num9
				};
				foreach (float x in array3)
				{
					float[] array4 = new float[2]
					{
						0f - num9,
						num9
					};
					foreach (float z in array4)
					{
						list2.Add(new Vector3(x, 0.826f, z));
					}
				}
				int[] array5 = new int[2] { 1, -1 };
				foreach (int code in array5)
				{
					int[] array6 = new int[2] { 0, 14 };
					foreach (int index in array6)
					{
						list2.Add(ChessDims.Table.TraySpot(code, index));
					}
				}
				foreach (Vector3 item2 in list2)
				{
					Vector3 vector = main.WorldToScreenPoint(transform.TransformPoint(item2));
					num5 = Mathf.Min(num5, vector.x);
					num6 = Mathf.Max(num6, vector.x);
					num7 = Mathf.Min(num7, vector.y);
					num8 = Mathf.Max(num8, vector.y);
				}
				check(text2 + ": the whole board and both trays are clear of the HUD", num5 > rect2.xMin && num6 < rect2.xMax && num7 > 0f && num8 < (float)Screen.height, "board x " + num5.ToString("0") + ".." + num6.ToString("0") + " y " + num7.ToString("0") + ".." + num8.ToString("0") + "; between the panels " + rect2.xMin.ToString("0") + ".." + rect2.xMax.ToString("0"));
				yield return TestBench.Screen("chess-hud-" + Screen.height);
			}
			HudLook.Palette();
			float num12 = 99f;
			string text4 = "";
			Color[] array7 = new Color[4]
			{
				HudLook.TextSel,
				HudLook.Text,
				HudLook.Warn,
				HudLook.Alarm
			};
			foreach (Color color in array7)
			{
				Color[] array8 = new Color[3]
				{
					Color.white,
					Color.black,
					new Color(0.55f, 0.75f, 0.95f)
				};
				foreach (Color color2 in array8)
				{
					float num13 = Contrast(color, Over(HudLook.Back, color2));
					if (num13 < num12)
					{
						num12 = num13;
						text4 = "text " + ColorUtility.ToHtmlStringRGB(color) + " on the panel over " + ColorUtility.ToHtmlStringRGB(color2);
					}
				}
			}
			check("the HUD reads in day and night light: every text colour against the panel, over white sky to black night, is 4.5:1 or more", num12 >= 4.5f, "lowest " + num12.ToString("0.0") + ":1 (" + text4 + "), panel " + HudLook.Back);
			TestBench.ListenUnfocused();
			HudButton target = hud.Find("Resign");
			Vector3[] array9 = new Vector3[4];
			target.Go.GetComponent<RectTransform>().GetWorldCorners(array9);
			Vector2 mid = (array9[0] + array9[2]) * 0.5f;
			InputState.Change(Mouse.current.position, mid);
			for (int num = 0; num < 10; num++)
			{
				yield return null;
			}
			int id0 = target.Go.GetInstanceID();
			int frames = 0;
			int lit = 0;
			int changed = 0;
			Color last = target.Bg.canvasRenderer.GetColor();
			string movesNote = "";
			for (int num = 0; num < 2; num++)
			{
				ChessMod.Net.ToServer(new ChessMsg
				{
					Kind = 3,
					Ship = b.Ship.Id,
					Part = table,
					Text = ((num == 0) ? "b1c3" : "g4f3")
				});
				for (int i = 0; i < 45; i++)
				{
					InputState.Change(Mouse.current.position, mid);
					yield return null;
					frames++;
					Color color3 = target.Bg.canvasRenderer.GetColor();
					if (color3.a > 0.4f)
					{
						lit++;
					}
					if (Mathf.Abs(color3.a - last.a) > 0.05f && frames > 3)
					{
						changed++;
					}
					last = color3;
					if (target.Go.GetInstanceID() != id0 || !target.Go.activeInHierarchy)
					{
						changed += 100;
					}
				}
				movesNote = movesNote + Game(b.Ship, table).Last + " ";
			}
			bool flag2 = lit > 0;
			check("no hover flicker: a button under the mouse stays lit, unchanged, while the HUD redraws (clock ticking, two moves arriving)", flag2 && changed == 0 && lit >= frames - 4, "lit " + lit + " of " + frames + " frames, " + changed + " change(s) of its tint after the first frames, same object " + (target.Go.GetInstanceID() == id0) + "; moves " + movesNote.Trim() + (flag2 ? "" : " - the game's UI did not take the test mouse, so hover was not seen"));
			yield return TestBench.Screen("chess-hud-hover");
			TestBench.RestoreInput();
			Screen.SetResolution(w0, h0, FullScreenMode.Windowed);
			for (int num = 0; num < 20; num++)
			{
				yield return null;
			}
			ChessView.Leave();
			yield return Secs(0.5f);
			yield return b.Dispose();
		}

		public static IEnumerator RemovalSet(Action<string, bool, string> check, Action<string> note)
		{
			TestBench b = null;
			yield return TestBench.Create(8, delegate(TestBench x)
			{
				b = x;
			}, -9f);
			ushort table = b.Place(TestBench.Part((PartSettings p) => p.id == 9400), new Vector3(2f, -0.46f, 2f));
			ushort fb = b.Place(TestBench.Part((PartSettings p) => p.id == 9401), new Vector3(5f, -0.46f, 2f));
			ushort sb = b.Place(TestBench.Part((PartSettings p) => p.id == 9402), new Vector3(5f, -0.46f, 5f));
			ushort ck = b.Place(TestBench.Part((PartSettings p) => p.id == 9403), new Vector3(6.4f, -0.46f, 2f));
			List<string> vanilla = new List<string>();
			float num = 1f;
			string[] array = new string[5] { "Chest", "Bed", "Lamp", "Locker", "Crate" };
			foreach (string name in array)
			{
				PartSettings partSettings = TestBench.Part((PartSettings p) => p.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0 && !(p is HullPartSettings) && p.snappingStyle == SnappingStyle.PreciseOnFloor && !PartKit.IsOurs(p));
				if (!(partSettings == null))
				{
					try
					{
						b.Place(partSettings, new Vector3(num, -0.46f, 6.5f));
						vanilla.Add(partSettings.name);
						num += 1.5f;
					}
					catch (Exception ex)
					{
						note("could not place " + partSettings.name + ": " + ex.Message);
					}
					if (vanilla.Count >= 3)
					{
						break;
					}
				}
			}
			yield return Secs(0.8f);
			b.Look(new Vector3(5f, -0.46f, 0.6f), new Vector3(5f, 0f, 2f));
			yield return Secs(0.5f);
			ChessView.Table = new PartContext
			{
				ShipId = b.Ship.Id,
				PartId = fb
			};
			yield return Ask(b.Ship, fb, 1, "w", 0.6f);
			yield return Ask(b.Ship, fb, 1, "b");
			yield return Ask(b.Ship, fb, 10, "180:2");
			string[] array2 = new string[3] { "e2e4", "c7c5", "g1f3" };
			foreach (string text in array2)
			{
				yield return Ask(b.Ship, fb, 3, text);
			}
			yield return Key(b.Ship, ck, ButtonOf(b.Ship, ck, fb, white: true));
			ChessView.Leave();
			yield return Secs(0.6f);
			ushort[] array3 = new ushort[2] { table, sb };
			foreach (ushort partId in array3)
			{
				b.Ship.TryGetStatefulPart(partId, out var part);
				ChessGame chessGame = new ChessGame();
				chessGame.Fen = "rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq e6 0 2";
				chessGame.Last = "e7e5";
				chessGame.LastSan = "e5";
				ChessServer.Save(b.Ship, part, chessGame);
			}
			yield return Secs(0.5f);
			ChessGame chessGame2 = Game(b.Ship, fb);
			int count = b.Ship.GetHullParts().Count;
			List<string> list = (from p in b.Ship.StatefulParts
				select p.Settings.id + ":" + p.Settings.name into s
				orderby s
				select s).ToList();
			string text2 = Path.Combine(Path.GetDirectoryName(MainGameSceneLoadData.SaveFileFullName), "world.chess-manifest");
			File.WriteAllText(text2, "ship_position=" + b.Ship.Position.x.ToString("R", CultureInfo.InvariantCulture) + "," + b.Ship.Position.y.ToString("R", CultureInfo.InvariantCulture) + "," + b.Ship.Position.z.ToString("R", CultureInfo.InvariantCulture) + "\nhull=" + count + "\nparts=" + string.Join(";", list.ToArray()) + "\nvanilla=" + string.Join(";", vanilla.ToArray()) + "\n");
			check("a ship with every chess part (a timed game running) and vanilla parts beside them, written down for the check without Chess", list.Count((string p) => p.StartsWith("940")) == 4 && vanilla.Count > 0 && chessGame2.ClockRunning, count + " hull pieces, parts: " + string.Join(", ", list.ToArray()) + "; timed game running " + chessGame2.ClockRunning + "; manifest " + text2);
		}
	}
}

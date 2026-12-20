using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Chess.Common;
using FishNet.Connection;
using FishNet.Serializing;
using HarmonyLib;
using Managers.Interface.Model;
using Managers.Server.Services;
using MelonLoader;
using Players;
using Players.Services;
using Players.Visuals.Camera;
using Ships.Interface.Model;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Services;
using Ships.Interface.Settings;
using Ships.Services;
using UI.BuildMenu;
using UI.Research;
using UnityEngine;

namespace Chess
{
	public class ChessMod : MelonMod
	{
		public const string Version = "1.1.0";

		public static ModChannel<ChessMsg> Net;

		public static MelonPreferences_Category Cat;

		public static string LastReply;

		public override void OnInitializeMelon()
		{
			Log.Logger = base.LoggerInstance;
			Cat = MelonPreferences.CreateCategory("Chess");
			MelonPreferences_Entry<float> melonPreferences_Entry = Cat.CreateEntry("KnockOverAt", 30f, null, "How hard a jolt (m/s^2, about 3 g) it takes to start knocking pieces over.");
			ChessServer.KnockAt = Mathf.Max(5f, melonPreferences_Entry.Value);
			ChessParts.Register();
			HarmonyLib.Harmony h = base.HarmonyInstance;
			Try("parts", delegate
			{
				PartKit.Patch(h);
			});
			Try("targeting computer filter", delegate
			{
				h.Patch(AccessTools.Method(typeof(ShipTargetProvisionService), "GetTargetsInWorld"), null, new HarmonyMethod(typeof(ChessMod), "TargetsPostfix"));
			});
			Try("beacon editor block", delegate
			{
				MethodInfo methodInfo = typeof(ShipInteractionService).GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault((MethodInfo m) => m.Name.StartsWith("RpcLogic___StartInteract_ServerRPC"));
				if (methodInfo == null)
				{
					throw new Exception("no StartInteract RPC in this build");
				}
				h.Patch(methodInfo, new HarmonyMethod(typeof(ChessMod), "StartInteractPrefix"));
			});
			Try("chess camera", delegate
			{
				h.Patch(AccessTools.Method(typeof(PlayerCamerasUpdater), "PlaceWalkingCamera"), new HarmonyMethod(typeof(ChessView), "CameraPrefix"));
			});
			Try("pick up", delegate
			{
				Pickable.Patch(h, (PartSettings s) => ChessParts.IsChess(s.id));
			});
			Try("clock on a board", delegate
			{
				ChessClockSnap.Patch(h);
			});
			Try("clock on a board (host)", delegate
			{
				ChessClockSnap.PatchHost(h);
			});
			Try("build menu", delegate
			{
				HarmonyMethod prefix = new HarmonyMethod(typeof(ChessParts), "MenuPrefix");
				h.Patch(AccessTools.Method(typeof(BuildMenu), "Start"), prefix);
				h.Patch(AccessTools.Method(typeof(BuildMenu), "LoadTabPanel"), prefix);
			});
			Try("tech tree spot", delegate
			{
				h.Patch(AccessTools.Method(typeof(ResearchCanvas), "GenerateButtons"), new HarmonyMethod(typeof(GamesResearch), "DrawPrefix"));
			});
			Try("chess clock saving", delegate
			{
				MethodInfo methodInfo = AccessTools.Method(AccessTools.TypeByName("Saving.Services.GameSaver"), "SaveGame", new Type[1] { AccessTools.TypeByName("Saving.Interface.Model.SaveGameParams") });
				if (methodInfo == null)
				{
					throw new Exception("no GameSaver.SaveGame(SaveGameParams)");
				}
				h.Patch(methodInfo, new HarmonyMethod(typeof(ChessServer), "SavePrefix"));
			});
			Net = new ModChannel<ChessMsg>(Write, Read);
			Net.OnServer = OnServerMsg;
			Net.OnClient = delegate(ChessMsg m)
			{
				if ((m.Kind & 0x80) != 0)
				{
					ChessView.OnReply(m);
				}
			};
			ChessView.Init();
			base.LoggerInstance.Msg("1.1.0 ready - build a Chess Table, Chess Board, Small Chess Board or Chess Clock (build menu, wood tab); F at White's or Black's end to play, F or ESC to get up.");
		}

		private void Try(string what, Action patch)
		{
			try
			{
				patch();
			}
			catch (Exception ex)
			{
				base.LoggerInstance.Warning(what + ": could not be applied on this game version, so it is off (" + ex.Message + ")");
			}
		}

		private static void Write(Writer w, ChessMsg m)
		{
			w.WriteUInt8Unpacked(m.Kind);
			w.WriteUInt32(m.Ship);
			w.WriteUInt16(m.Part);
			w.WriteString(m.Text ?? "");
		}

		private static ChessMsg Read(Reader r)
		{
			return new ChessMsg
			{
				Kind = r.ReadUInt8Unpacked(),
				Ship = r.ReadUInt32(),
				Part = r.ReadUInt16(),
				Text = r.ReadStringAllocated()
			};
		}

		private static void OnServerMsg(NetworkConnection conn, ChessMsg m)
		{
			TrackedPlayerServer trackedPlayerServer = Svc.Get<PlayersServerTracker>()?.GetTrackedPlayerFromConnectionId(conn.ClientId);
			if (trackedPlayerServer != null)
			{
				string text;
				try
				{
					text = ChessServer.Handle(trackedPlayerServer, m);
				}
				catch (Exception ex)
				{
					text = "That did not work.";
					Log.Error("chess request " + m.Kind + ": " + ex);
				}
				LastReply = text;
				if (text != null)
				{
					Net.ToClient(conn, new ChessMsg
					{
						Kind = (byte)(m.Kind | 0x80),
						Ship = m.Ship,
						Part = m.Part,
						Text = text
					});
				}
			}
		}

		private static void TargetsPostfix(IReadOnlyCollection<Target> __result)
		{
			if (!(__result is List<Target> list))
			{
				return;
			}
			IShipsClientProvider ships = Svc.Get<IShipsClientProvider>();
			if (ships == null)
			{
				return;
			}
			list.RemoveAll(delegate(Target t)
			{
				if (t.TargetType != TargetType.Beacon)
				{
					return false;
				}
				BeaconState partState;
				return ships.TryGetPartState<BeaconState>(t.Beacon, out partState) && (ChessGame.IsChess(partState.Name) || ClockSetting.IsClock(partState.Name));
			});
		}

		private static bool StartInteractPrefix(PartInteractNetworkRequest __0)
		{
			try
			{
				IShipsServerProvider shipsServerProvider = Svc.Get<IShipsServerProvider>();
				if (shipsServerProvider != null && shipsServerProvider.TryGetStatefulPart(new PartContext
				{
					ShipId = __0.ShipId,
					PartId = __0.PartId
				}, out var part) && ChessParts.IsChess(part.Settings.id))
				{
					return false;
				}
			}
			catch
			{
			}
			return true;
		}

		public override void OnUpdate()
		{
			try
			{
				Net.Update();
			}
			catch (Exception ex)
			{
				Log.Once("net", "network: " + ex.Message);
			}
			try
			{
				GamesResearch.Tick();
			}
			catch (Exception ex2)
			{
				Log.Once("games-tick", "Games research: " + ex2.Message);
			}
			try
			{
				PartKit.Tick();
			}
			catch (Exception ex3)
			{
				Log.Once("partkit-tick", "research/menu placement: " + ex3.Message);
			}
			try
			{
				ChessParts.Tick();
			}
			catch (Exception ex4)
			{
				Log.Once("chess-menu-tick", "chess build menu row: " + ex4.Message);
			}
			try
			{
				ChessServer.Update();
			}
			catch (Exception ex5)
			{
				Log.Once("server", "chess host: " + ex5);
			}
			try
			{
				ChessView.Update();
			}
			catch (Exception ex6)
			{
				Log.Once("view", "chess view: " + ex6);
			}
			try
			{
				ChessMpTest.HostUpdate();
			}
			catch (Exception ex7)
			{
				Log.Once("mptest", "chess two-game test (host): " + ex7.Message);
			}
		}

		public override void OnGUI()
		{
			try
			{
				ChessView.OnGUI();
			}
			catch (Exception ex)
			{
				Log.Once("gui", "chess panel: " + ex);
			}
		}

		public override void OnSceneWasLoaded(int buildIndex, string sceneName)
		{
			Svc.Clear();
			ChessView.Reset();
			ChessServer.Reset();
		}

		public static IEnumerator VerifyProbe(string probe, Action<string, bool, string> check, Action<string> note)
		{
			return ChessProbe.Run(probe, check, note);
		}
	}
}

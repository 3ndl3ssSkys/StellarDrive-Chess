using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Common;
using Players.Services;
using Ships.Interface.Model;
using Ships.Interface.Model.Parts;
using Ships.Interface.Settings;
using UI.BuildMenu;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chess
{
	public static class ChessParts
	{
		public const ushort TableId = 9400;

		public const ushort FloorBoardId = 9401;

		public const ushort SmallBoardId = 9402;

		public const ushort ClockId = 9403;

		public const float ClockTop = 0.14f;

		private static readonly ushort[] MenuOrder = new ushort[4] { 9400, 9401, 9402, 9403 };

		public static string WoodTabName = "";

		public static int WoodTabIndex = -1;

		private static float _nextMenu;

		private static float _menuUntil;

		private static int _menuScene = -1;

		public static bool IsBoard(ushort id)
		{
			if (id != 9400 && id != 9401)
			{
				return id == 9402;
			}
			return true;
		}

		public static bool IsChess(ushort id)
		{
			if (!IsBoard(id))
			{
				return id == 9403;
			}
			return true;
		}

		public static ChessDims DimsOf(ushort id)
		{
			return id switch
			{
				9402 => ChessDims.Small, 
				9401 => ChessDims.Floor, 
				_ => ChessDims.Table, 
			};
		}

		public static void Register()
		{
			ChessDims table = ChessDims.Table;
			ChessDims floor = ChessDims.Floor;
			ChessDims small = ChessDims.Small;
			PartDef partDef = new PartDef();
			partDef.Id = 9400;
			partDef.AssetName = "ModChessTable";
			partDef.Label = "Chess Table";
			partDef.Description = "A chess table (2 x 2). Walk up to White's or Black's side and press F to sit and play; from anywhere else you watch. F gets up again.";
			partDef.StateClass = "BeaconState";
			partDef.Snap = SnappingStyle.PreciseOnFloor;
			partDef.Mass = 45f;
			partDef.Size = new Vector3(2f, 1f, 2f);
			partDef.BoundsCenter = new Vector3(0f, 0.415f, 0f);
			partDef.BoundsSize = new Vector3(table.Extent * 2f, 0.83f, table.Extent * 2f);
			partDef.VisualType = typeof(ChessTableVisual);
			partDef.BuildVisual = ChessModels.BuildTable;
			partDef.InteractionType = typeof(ChessInteraction);
			partDef.InteractCenter = new Vector3(0f, 0.75f, 0f);
			partDef.InteractSize = new Vector3(table.Extent * 2f, 0.3f, table.Extent * 2f);
			partDef.Research = new string[3] { "Games", "Spaceship Necessities", "Doors" };
			partDef.Cost.Add(new KeyValuePair<uint, int>(110u, 8));
			partDef.Cost.Add(new KeyValuePair<uint, int>(101u, 2));
			PartKit.Register(partDef);
			partDef = new PartDef();
			partDef.Id = 9401;
			partDef.AssetName = "ModChessFloorBoard";
			partDef.Label = "Chess Board";
			partDef.Description = "A chess board that lies on the floor (2 x 2), no table needed. Play it like the table; left click picks it up to move it, game and all.";
			partDef.StateClass = "BeaconState";
			partDef.Snap = SnappingStyle.PreciseOnFloor;
			partDef.Mass = 8f;
			partDef.Size = new Vector3(2f, 0.25f, 2f);
			partDef.BoundsCenter = new Vector3(0f, floor.TopY * 0.5f, 0f);
			partDef.BoundsSize = new Vector3(floor.Extent * 2f, floor.TopY, floor.Extent * 2f);
			partDef.VisualType = typeof(ChessTableVisual);
			partDef.BuildVisual = ChessModels.BuildFloorBoard;
			partDef.InteractionType = typeof(ChessInteraction);
			partDef.InteractCenter = new Vector3(0f, 0.09f, 0f);
			partDef.InteractSize = new Vector3(floor.Extent * 2f + 0.01f, 0.18f, floor.Extent * 2f + 0.01f);
			partDef.Research = new string[3] { "Games", "Spaceship Necessities", "Doors" };
			partDef.Cost.Add(new KeyValuePair<uint, int>(110u, 4));
			partDef.Cost.Add(new KeyValuePair<uint, int>(101u, 1));
			PartKit.Register(partDef);
			partDef = new PartDef();
			partDef.Id = 9402;
			partDef.AssetName = "ModChessSmallBoard";
			partDef.Label = "Small Chess Board";
			partDef.Description = "A small chess board for one tile. Plays like the table; left click picks it up to move it, game and all.";
			partDef.StateClass = "BeaconState";
			partDef.Snap = SnappingStyle.PreciseOnFloor;
			partDef.Mass = 2f;
			partDef.Size = new Vector3(1f, 0.25f, 1f);
			partDef.BoundsCenter = new Vector3(0f, small.TopY * 0.5f, 0f);
			partDef.BoundsSize = new Vector3(small.Extent * 2f, small.TopY, small.Extent * 2f);
			partDef.VisualType = typeof(ChessTableVisual);
			partDef.BuildVisual = ChessModels.BuildSmallBoard;
			partDef.InteractionType = typeof(ChessInteraction);
			partDef.InteractCenter = new Vector3(0f, 0.05f, 0f);
			partDef.InteractSize = new Vector3(small.Extent * 2f + 0.01f, 0.1f, small.Extent * 2f + 0.01f);
			partDef.Research = new string[3] { "Games", "Spaceship Necessities", "Doors" };
			partDef.Cost.Add(new KeyValuePair<uint, int>(110u, 2));
			PartKit.Register(partDef);
			partDef = new PartDef();
			partDef.Id = 9403;
			partDef.AssetName = "ModChessClock";
			partDef.Label = "Chess Clock";
			partDef.Description = "A two-sided chess clock that works like a real one: after your move, press your paddle to start the other side's time. II pauses; MIN and +SEC set the time. Put it on a chess table or board (or within 2 m) and running out of time ends that game; anywhere else it is just a clock.";
			partDef.StateClass = "BeaconState";
			partDef.Snap = SnappingStyle.PreciseOnFloor;
			partDef.Mass = 1.5f;
			partDef.Size = new Vector3(1f, 0.25f, 1f);
			partDef.BoundsCenter = new Vector3(0f, 0.07f, 0f);
			partDef.BoundsSize = new Vector3(0.7f, 0.14f, 0.21f);
			partDef.VisualType = typeof(ChessClockVisual);
			partDef.BuildVisual = ChessModels.BuildClock;
			partDef.InteractionType = typeof(ChessClockInteraction);
			partDef.InteractCenter = new Vector3(0f, 0.072f, 0f);
			partDef.InteractSize = new Vector3(0.71f, 0.145f, 0.22f);
			partDef.PostBuild = AddClockKeys;
			partDef.Research = new string[3] { "Games", "Spaceship Necessities", "Doors" };
			partDef.Cost.Add(new KeyValuePair<uint, int>(110u, 1));
			partDef.Cost.Add(new KeyValuePair<uint, int>(101u, 1));
			PartKit.Register(partDef);
			ushort[] array = new ushort[4] { 9400, 9401, 9402, 9403 };
			for (int i = 0; i < array.Length; i++)
			{
				GamesResearch.AddPart(array[i]);
			}
		}

		private static void AddClockKeys(GameObject root)
		{
			Transform transform = root.transform.Find("Interactions");
			if (!(transform == null))
			{
				KeyValuePair<string, Vector4>[] array = new KeyValuePair<string, Vector4>[5]
				{
					new KeyValuePair<string, Vector4>("ClockButton0", new Vector4(0.142f, 0.132f, 0.04f, 0.092f)),
					new KeyValuePair<string, Vector4>("ClockButton1", new Vector4(-0.142f, 0.132f, 0.04f, 0.092f)),
					new KeyValuePair<string, Vector4>("ClockPause", new Vector4(0f, 0.042f, 0.026f, 0.05f)),
					new KeyValuePair<string, Vector4>("ClockMin", new Vector4(-0.05f, 0.048f, 0.026f, 0.076f)),
					new KeyValuePair<string, Vector4>("ClockInc", new Vector4(0.05f, 0.048f, 0.026f, 0.076f))
				};
				for (int i = 0; i < array.Length; i++)
				{
					KeyValuePair<string, Vector4> keyValuePair = array[i];
					GameObject gameObject = new GameObject(keyValuePair.Key);
					gameObject.layer = LayerMask.NameToLayer("Interactable");
					gameObject.tag = "Interactable";
					gameObject.transform.SetParent(transform, worldPositionStays: false);
					BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
					boxCollider.center = new Vector3(keyValuePair.Value.x, 0.138f + keyValuePair.Value.z * 0.5f, 0f);
					boxCollider.size = new Vector3(keyValuePair.Value.y, keyValuePair.Value.z, keyValuePair.Value.w);
					gameObject.AddComponent<ChessClockControl>();
				}
			}
		}

		public static int FindWoodTab(BuildMenuTabConfig[] tabs)
		{
			int result = -1;
			int num = 0;
			for (int i = 0; i < tabs.Length; i++)
			{
				if (tabs[i] == null || tabs[i].rows == null)
				{
					continue;
				}
				int num2 = 0;
				int num3 = 0;
				BuildMenuTabConfig.BuildMenuRow[] rows = tabs[i].rows;
				foreach (BuildMenuTabConfig.BuildMenuRow buildMenuRow in rows)
				{
					if (buildMenuRow == null || buildMenuRow.parts == null)
					{
						continue;
					}
					PartSettings[] parts = buildMenuRow.parts;
					for (int k = 0; k < parts.Length; k++)
					{
						HullPartSettings hullPartSettings = parts[k] as HullPartSettings;
						if (!(hullPartSettings == null))
						{
							num3++;
							if (hullPartSettings.hullMaterialType == HullMaterialType.Wood)
							{
								num2++;
							}
						}
					}
				}
				if (num2 >= 3 && num2 * 2 > num3 && num2 > num)
				{
					num = num2;
					result = i;
				}
			}
			return result;
		}

		public static void PlaceInMenu(BuildMenu menu)
		{
			BuildMenuTabConfig[] array = ((menu != null) ? (Refl.Get(menu, "tabsConfig") as BuildMenuTabConfig[]) : null);
			if (array == null)
			{
				return;
			}
			List<PartSettings> mine = new List<PartSettings>();
			ushort[] menuOrder = MenuOrder;
			for (int i = 0; i < menuOrder.Length; i++)
			{
				PartDef partDef = PartKit.Get(menuOrder[i]);
				if (partDef != null && partDef.Settings != null)
				{
					mine.Add(partDef.Settings);
				}
			}
			if (mine.Count == 0)
			{
				return;
			}
			int num = (WoodTabIndex = FindWoodTab(array));
			if (num < 0)
			{
				Log.Once("no-wood-tab", "no build menu tab lists wooden hull pieces - the chess parts stay where they are.");
				return;
			}
			WoodTabName = array[num].name;
			BuildMenuTabConfig buildMenuTabConfig = array[num];
			BuildMenuTabConfig.BuildMenuRow buildMenuRow = ((buildMenuTabConfig.rows.Length != 0) ? buildMenuTabConfig.rows[buildMenuTabConfig.rows.Length - 1] : null);
			if (buildMenuRow != null && buildMenuRow.parts != null && buildMenuRow.parts.SequenceEqual(mine))
			{
				bool flag = false;
				for (int j = 0; j < array.Length; j++)
				{
					if (flag)
					{
						break;
					}
					if (array[j] == null || array[j].rows == null)
					{
						continue;
					}
					BuildMenuTabConfig.BuildMenuRow[] rows = array[j].rows;
					foreach (BuildMenuTabConfig.BuildMenuRow buildMenuRow2 in rows)
					{
						if (buildMenuRow2 != buildMenuRow && buildMenuRow2 != null && buildMenuRow2.parts != null && buildMenuRow2.parts.Any((PartSettings p) => mine.Contains(p)))
						{
							flag = true;
							break;
						}
					}
				}
				if (!flag)
				{
					return;
				}
			}
			BuildMenuTabConfig[] array2 = array;
			foreach (BuildMenuTabConfig buildMenuTabConfig2 in array2)
			{
				if (buildMenuTabConfig2 == null || buildMenuTabConfig2.rows == null)
				{
					continue;
				}
				BuildMenuTabConfig.BuildMenuRow[] rows = buildMenuTabConfig2.rows;
				foreach (BuildMenuTabConfig.BuildMenuRow buildMenuRow3 in rows)
				{
					if (buildMenuRow3 != null && buildMenuRow3.parts != null && buildMenuRow3.parts.Any((PartSettings p) => mine.Contains(p)))
					{
						buildMenuRow3.parts = buildMenuRow3.parts.Where((PartSettings p) => !mine.Contains(p)).ToArray();
					}
				}
			}
			buildMenuTabConfig.rows = buildMenuTabConfig.rows.Where((BuildMenuTabConfig.BuildMenuRow r) => r.parts.Length != 0).Concat(new BuildMenuTabConfig.BuildMenuRow[1]
			{
				new BuildMenuTabConfig.BuildMenuRow
				{
					parts = mine.ToArray()
				}
			}).ToArray();
		}

		public static void MenuPrefix(BuildMenu __instance)
		{
			try
			{
				PlaceInMenu(__instance);
			}
			catch (Exception ex)
			{
				Log.Once("chess-menu", "chess parts in the build menu: " + ex.Message);
			}
		}

		public static void Tick()
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (realtimeSinceStartup < _nextMenu)
			{
				return;
			}
			_nextMenu = realtimeSinceStartup + 1f;
			int num = SceneManager.GetActiveScene().handle;
			if (num != _menuScene)
			{
				_menuScene = num;
				_menuUntil = realtimeSinceStartup + 75f;
			}
			if (realtimeSinceStartup > _menuUntil)
			{
				return;
			}
			PlayersClientTracker playersClientTracker = Svc.Get<PlayersClientTracker>();
			if (!(playersClientTracker == null) && playersClientTracker.LocalPlayer != null)
			{
				BuildMenu[] array = Resources.FindObjectsOfTypeAll<BuildMenu>();
				for (int i = 0; i < array.Length; i++)
				{
					MenuPrefix(array[i]);
				}
			}
		}
	}
}

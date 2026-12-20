using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Chess.Common;
using Items.Model;
using Research.Interface.Model;
using Research.Interface.Values;
using Ships.Interface.Settings;
using UI.Research;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chess
{
	public static class GamesResearch
	{
		public const ushort NodeId = 9400;

		public const string NodeName = "Games";

		public const string NamePrefix = "Games_";

		private static readonly HashSet<ushort> _ids = new HashSet<ushort>();

		private static readonly List<PartSettings> _parts = new List<PartSettings>();

		private static float _next;

		private static float _until = -1f;

		private static int _scene = -1;

		public static string LastNote = "";

		public static int Moves;

		public static ResearchSettings Node { get; private set; }

		public static void AddPart(ushort partId)
		{
			lock (_ids)
			{
				_ids.Add(partId);
			}
			_next = 0f;
		}

		public static void AddPart(PartSettings part)
		{
			if (part == null)
			{
				return;
			}
			lock (_ids)
			{
				if (!_parts.Contains(part))
				{
					_parts.Add(part);
				}
			}
			_next = 0f;
		}

		public static void Tick()
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (realtimeSinceStartup < _next)
			{
				return;
			}
			_next = realtimeSinceStartup + 1f;
			int num = SceneManager.GetActiveScene().handle;
			if (num != _scene)
			{
				_scene = num;
				_until = realtimeSinceStartup + 75f;
			}
			if (realtimeSinceStartup > _until)
			{
				return;
			}
			try
			{
				Ensure();
				Place();
			}
			catch (Exception ex)
			{
				Log.Once("games-research", "Games research: " + ex.Message);
			}
		}

		private static ResearchSettingsList[] Lists()
		{
			return (from l in Resources.FindObjectsOfTypeAll<ResearchSettingsList>()
				where l != null && l.list != null && l.list.Count > 0
				select l).ToArray();
		}

		public static void Ensure()
		{
			ResearchSettingsList[] array = Lists();
			if (array.Length == 0)
			{
				return;
			}
			ResearchSettings researchSettings = array.SelectMany((ResearchSettingsList l) => l.list).FirstOrDefault((ResearchSettings r) => r != null && r.id == 9400);
			ResearchSettingsList[] array2;
			if (researchSettings != null)
			{
				Node = researchSettings;
				array2 = array;
				foreach (ResearchSettingsList researchSettingsList in array2)
				{
					if (!researchSettingsList.list.Contains(researchSettings))
					{
						researchSettingsList.list.Add(researchSettings);
					}
				}
				Resolve();
				return;
			}
			List<ResearchSettings> source = (from r in array.SelectMany((ResearchSettingsList l) => l.list)
				where r != null
				select r).Distinct().ToList();
			ResearchSettings researchSettings2 = source.FirstOrDefault((ResearchSettings r) => r.techName == "Beacons") ?? source.FirstOrDefault((ResearchSettings r) => r.id == 14);
			ResearchSettings researchSettings3 = source.FirstOrDefault((ResearchSettings r) => r.techName == "Storage") ?? source.FirstOrDefault((ResearchSettings r) => r.id == 17);
			ResearchSettings researchSettings4 = ScriptableObject.CreateInstance<ResearchSettings>();
			researchSettings4.name = "ModResearch_Games";
			researchSettings4.hideFlags = HideFlags.DontUnloadUnusedAsset;
			researchSettings4.id = 9400;
			researchSettings4.techName = "Games";
			researchSettings4.unlockedParts = new PartSettings[0];
			researchSettings4.unlockedFeatures = new ResearchUnlockableFeature[0];
			researchSettings4.unlockedGuideEntriesIds = new uint[0];
			researchSettings4.requirements = ((!(researchSettings3 != null)) ? new ResearchSettings[0] : new ResearchSettings[1] { researchSettings3 });
			researchSettings4.resourceCost = ((researchSettings3 != null && researchSettings3.resourceCost != null) ? researchSettings3.resourceCost.ToArray() : Cost());
			researchSettings4.positionInTechTree = new Vector2Int(-99, -99);
			researchSettings4.hideFromTechTree = false;
			researchSettings4.availableInDemo = true;
			researchSettings4.exclusiveToDemo = false;
			array2 = array;
			for (int num = 0; num < array2.Length; num++)
			{
				array2[num].list.Add(researchSettings4);
			}
			Node = researchSettings4;
			Vector2Int vector2Int = Resolve();
			LastNote = "Games (#" + (ushort)9400 + ") at " + vector2Int.ToString() + ((researchSettings2 != null) ? (" (Beacons at " + researchSettings2.positionInTechTree.ToString() + ")") : "") + ", after " + ((researchSettings3 != null) ? researchSettings3.techName : "nothing");
			Log.Msg("[Research] " + LastNote);
			Refresh();
		}

		private static ItemInstance[] Cost()
		{
			ItemSettings itemSettings = Resources.FindObjectsOfTypeAll<ItemSettings>().FirstOrDefault((ItemSettings i) => i != null && i.id == 110);
			if (!(itemSettings != null))
			{
				return new ItemInstance[0];
			}
			return new ItemInstance[1]
			{
				new ItemInstance(itemSettings, 10)
			};
		}

		public static void Place()
		{
			if (Node == null)
			{
				return;
			}
			List<PartSettings> want = new List<PartSettings>();
			ushort[] source;
			PartSettings[] source2;
			lock (_ids)
			{
				source = _ids.ToArray();
				source2 = _parts.ToArray();
			}
			PartSettings[] array = Resources.FindObjectsOfTypeAll<PartSettings>();
			foreach (PartSettings partSettings in array)
			{
				if (partSettings != null && (source.Contains(partSettings.id) || source2.Contains(partSettings) || (partSettings.name != null && partSettings.name.StartsWith("Games_", StringComparison.Ordinal))) && !want.Contains(partSettings))
				{
					want.Add(partSettings);
				}
			}
			if (want.Count == 0)
			{
				return;
			}
			bool flag = false;
			ResearchSettingsList[] array2 = Lists();
			for (int i = 0; i < array2.Length; i++)
			{
				foreach (ResearchSettings item in array2[i].list)
				{
					if (item != null && item != Node && item.unlockedParts != null && item.unlockedParts.Any(want.Contains))
					{
						item.unlockedParts = item.unlockedParts.Where((PartSettings p) => !want.Contains(p)).ToArray();
						flag = true;
					}
				}
			}
			if (Node.unlockedParts == null)
			{
				Node.unlockedParts = new PartSettings[0];
			}
			PartSettings[] array3 = want.Where((PartSettings p) => !Node.unlockedParts.Contains(p)).ToArray();
			if (array3.Length != 0)
			{
				Node.unlockedParts = Node.unlockedParts.Concat(array3).ToArray();
				flag = true;
			}
			if (flag)
			{
				Refresh();
			}
		}

		private static Vector2 Cell(Vector2Int p)
		{
			return new Vector2(330f + 500f * (float)p.x, -810f + 260f * (float)p.y);
		}

		public static Vector2Int Resolve()
		{
			if (Node == null)
			{
				return Vector2Int.zero;
			}
			List<ResearchSettings> others = (from r in Lists().SelectMany((ResearchSettingsList l) => l.list)
				where r != null && r != Node && !r.hideFromTechTree && r.availableInDemo
				select r).Distinct().ToList();
			if (others.Count == 0)
			{
				return Node.positionInTechTree;
			}
			ResearchSettings researchSettings = others.FirstOrDefault((ResearchSettings r) => r.techName == "Beacons") ?? others.FirstOrDefault((ResearchSettings r) => r.id == 14);
			ResearchSettings storage = ((Node.requirements != null && Node.requirements.Length != 0) ? Node.requirements[0] : null);
			int maxY = others.Max((ResearchSettings r) => r.positionInTechTree.y);
			int num = others.Max((ResearchSettings r) => r.positionInTechTree.x);
			Vector2Int from = ((storage != null) ? storage.positionInTechTree : new Vector2Int(-1, 0));
			Vector2Int vector2Int = ((researchSettings != null) ? (researchSettings.positionInTechTree + new Vector2Int(0, -1)) : (from + new Vector2Int(1, 0)));
			Func<Vector2Int, bool> func = delegate(Vector2Int c)
			{
				if (c.y < 0 || c.y > maxY || c.x <= from.x)
				{
					return false;
				}
				foreach (ResearchSettings item in others)
				{
					if (item.positionInTechTree == c)
					{
						return false;
					}
				}
				if (storage == null)
				{
					return true;
				}
				Vector2 a = Cell(from) + new Vector2(200f, 0f);
				Vector2 b = Cell(c) - new Vector2(200f, 0f);
				foreach (ResearchSettings item2 in others)
				{
					if (!(item2 == storage))
					{
						Rect rect = new Rect(Cell(item2.positionInTechTree) - new Vector2(205f, 85f), new Vector2(410f, 170f));
						for (int i = 1; i < 24; i++)
						{
							if (rect.Contains(Vector2.Lerp(a, b, (float)i / 24f)))
							{
								return false;
							}
						}
					}
				}
				return true;
			};
			Vector2Int vector2Int2;
			if (func(vector2Int))
			{
				vector2Int2 = vector2Int;
			}
			else if (func(Node.positionInTechTree))
			{
				vector2Int2 = Node.positionInTechTree;
			}
			else
			{
				vector2Int2 = new Vector2Int(num + 1, 0);
				int num2 = int.MaxValue;
				for (int num3 = from.x + 1; num3 <= num + 1; num3++)
				{
					for (int num4 = 0; num4 <= maxY; num4++)
					{
						Vector2Int vector2Int3 = new Vector2Int(num3, num4);
						int num5 = 3 * Mathf.Abs(num3 - vector2Int.x) + Mathf.Abs(num4 - vector2Int.y);
						if (num5 < num2 && func(vector2Int3))
						{
							num2 = num5;
							vector2Int2 = vector2Int3;
						}
					}
				}
			}
			if (vector2Int2 != Node.positionInTechTree)
			{
				if (Node.positionInTechTree.x > -99)
				{
					Log.Msg("[Research] Games moved from " + Node.positionInTechTree.ToString() + " to " + vector2Int2.ToString() + " (another node took its place)");
				}
				Node.positionInTechTree = vector2Int2;
				Moves++;
			}
			return vector2Int2;
		}

		public static void DrawPrefix()
		{
			try
			{
				Resolve();
			}
			catch (Exception ex)
			{
				Log.Once("games-cell", "Games research cell: " + ex.Message);
			}
		}

		private static void Refresh()
		{
			try
			{
				MethodInfo method = typeof(ResearchCanvas).GetMethod("OnResearchDone", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (method == null)
				{
					return;
				}
				ResearchCanvas[] array = UnityEngine.Object.FindObjectsByType<ResearchCanvas>(FindObjectsSortMode.None);
				foreach (ResearchCanvas researchCanvas in array)
				{
					if (researchCanvas != null && researchCanvas.isActiveAndEnabled)
					{
						method.Invoke(researchCanvas, new object[1] { (ushort)0 });
					}
				}
			}
			catch
			{
			}
		}
	}
}

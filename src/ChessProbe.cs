using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Chess.Common;
using Managers.Interface.Model;
using Managers.Interface.Services;
using Players;
using Players.Interface.Model;
using Players.Interface.Services;
using Players.Inventory;
using Players.LocalClient.Controls;
using Ships;
using Ships.Interface.Model;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Placement;
using Ships.Interface.Services;
using Ships.Interface.Settings;
using Ships.Services;
using UI.Common;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chess
{
	public static class ChessProbe
	{
		private class Meter
		{
			private class Slab
			{
				public Mesh Mesh;

				public Bounds Box;
			}

			private static readonly Dictionary<Mesh, List<Slab>> _slabs = new Dictionary<Mesh, List<Slab>>();

			public const int Slabs = 48;

			private readonly Dictionary<Transform, List<MeshCollider>> _cols = new Dictionary<Transform, List<MeshCollider>>();

			private readonly Dictionary<Transform, Mesh> _colMesh = new Dictionary<Transform, Mesh>();

			private int _made;

			public float Hull;

			public float Model;

			public Vector3 Where;

			public string HullAt = "";

			public string ModelAt = "";

			public int Frames;

			private static List<Slab> SlabsOf(Mesh m)
			{
				if (_slabs.TryGetValue(m, out var value))
				{
					return value;
				}
				value = new List<Slab>();
				Vector3[] vertices = m.vertices;
				int[] triangles = m.triangles;
				float y = m.bounds.min.y;
				float num = (m.bounds.max.y - y) / 48f;
				for (int i = 0; i < 48; i++)
				{
					float lo = y + (float)i * num - 1E-06f;
					float hi = y + (float)(i + 1) * num + 1E-06f;
					List<Vector3> list = new List<Vector3>();
					for (int j = 0; j < triangles.Length; j += 3)
					{
						Clip(new List<Vector3>
						{
							vertices[triangles[j]],
							vertices[triangles[j + 1]],
							vertices[triangles[j + 2]]
						}, lo, hi, list);
					}
					if (list.Count >= 4)
					{
						Mesh mesh = new Mesh();
						mesh.SetVertices(list);
						int[] array = new int[(list.Count - 2) * 3];
						for (int k = 0; k < list.Count - 2; k++)
						{
							array[k * 3] = 0;
							array[k * 3 + 1] = k + 1;
							array[k * 3 + 2] = k + 2;
						}
						mesh.SetTriangles(array, 0);
						mesh.RecalculateBounds();
						value.Add(new Slab
						{
							Mesh = mesh,
							Box = mesh.bounds
						});
					}
				}
				return _slabs[m] = value;
			}

			private static void Clip(List<Vector3> poly, float lo, float hi, List<Vector3> into)
			{
				poly = Cut(poly, lo, keepAbove: true);
				if (poly.Count > 0)
				{
					poly = Cut(poly, hi, keepAbove: false);
				}
				into.AddRange(poly);
			}

			private static List<Vector3> Cut(List<Vector3> poly, float y, bool keepAbove)
			{
				List<Vector3> list = new List<Vector3>();
				for (int i = 0; i < poly.Count; i++)
				{
					Vector3 vector = poly[i];
					Vector3 b = poly[(i + 1) % poly.Count];
					bool num = (keepAbove ? (vector.y >= y) : (vector.y <= y));
					bool flag = (keepAbove ? (b.y >= y) : (b.y <= y));
					if (num)
					{
						list.Add(vector);
					}
					if (num != flag)
					{
						list.Add(Vector3.Lerp(vector, b, (y - vector.y) / (b.y - vector.y)));
					}
				}
				return list;
			}

			private List<MeshCollider> CollidersOf(Transform t)
			{
				MeshFilter component = t.GetComponent<MeshFilter>();
				if (component == null || component.sharedMesh == null)
				{
					return null;
				}
				if (_cols.TryGetValue(t, out var value) && _colMesh.TryGetValue(t, out var value2) && value2 == component.sharedMesh && value.Count > 0 && value[0] != null && value[0].transform.localScale == t.lossyScale)
				{
					return value;
				}
				if (value != null)
				{
					foreach (MeshCollider item in value)
					{
						if (item != null)
						{
							UnityEngine.Object.Destroy(item.gameObject);
						}
					}
				}
				value = new List<MeshCollider>();
				foreach (Slab item2 in SlabsOf(component.sharedMesh))
				{
					GameObject gameObject = new GameObject("ChessProbeSlab");
					gameObject.layer = 2;
					gameObject.transform.position = new Vector3(0f, -10000f - (float)_made++ * 0.5f, 0f);
					gameObject.transform.localScale = t.lossyScale;
					MeshCollider meshCollider = gameObject.AddComponent<MeshCollider>();
					meshCollider.convex = true;
					meshCollider.isTrigger = true;
					meshCollider.sharedMesh = item2.Mesh;
					value.Add(meshCollider);
				}
				_cols[t] = value;
				_colMesh[t] = component.sharedMesh;
				return value;
			}

			public float Depth(Transform a, Transform b)
			{
				List<MeshCollider> list = CollidersOf(a);
				List<MeshCollider> list2 = CollidersOf(b);
				if (list == null || list2 == null)
				{
					return 0f;
				}
				List<Slab> list3 = SlabsOf(a.GetComponent<MeshFilter>().sharedMesh);
				List<Slab> list4 = SlabsOf(b.GetComponent<MeshFilter>().sharedMesh);
				Bounds[] array = new Bounds[list4.Count];
				for (int i = 0; i < list4.Count; i++)
				{
					array[i] = WorldBox(b, list4[i].Box);
				}
				float num = 0f;
				for (int j = 0; j < list.Count; j++)
				{
					Bounds bounds = WorldBox(a, list3[j].Box);
					for (int k = 0; k < list2.Count; k++)
					{
						if (bounds.Intersects(array[k]) && Physics.ComputePenetration(list[j], a.position, a.rotation, list2[k], b.position, b.rotation, out var _, out var distance))
						{
							num = Mathf.Max(num, distance);
						}
					}
				}
				return num;
			}

			private static Bounds WorldBox(Transform t, Bounds local)
			{
				Bounds result = new Bounds(t.TransformPoint(local.center), Vector3.zero);
				Vector3 extents = local.extents;
				for (int i = 0; i < 8; i++)
				{
					result.Encapsulate(t.TransformPoint(local.center + new Vector3(((i & 1) != 0) ? extents.x : (0f - extents.x), ((i & 2) != 0) ? extents.y : (0f - extents.y), ((i & 4) != 0) ? extents.z : (0f - extents.z))));
				}
				return result;
			}

			public void Measure(ChessTableVisual vis)
			{
				Frames++;
				string where;
				float num = vis.DeepestOverlap(out where);
				if (num > Model)
				{
					Model = num;
					ModelAt = where;
				}
				HashSet<Transform> hashSet = vis.LooseObjects();
				List<Transform> list = vis.PieceObjects().ToList();
				for (int i = 0; i < list.Count; i++)
				{
					for (int j = i + 1; j < list.Count; j++)
					{
						Transform transform = list[i];
						Transform transform2 = list[j];
						if (!hashSet.Contains(transform) && !hashSet.Contains(transform2))
						{
							continue;
						}
						Renderer component = transform.GetComponent<Renderer>();
						Renderer component2 = transform2.GetComponent<Renderer>();
						if (!(component == null) && !(component2 == null) && component.bounds.Intersects(component2.bounds))
						{
							float num2 = Depth(transform, transform2);
							if (num2 > Hull)
							{
								Hull = num2;
								HullAt = vis.NameOf(transform) + "/" + vis.NameOf(transform2);
								Where = vis.transform.InverseTransformPoint((transform.position + transform2.position) * 0.5f);
							}
						}
					}
				}
			}

			public float SelfTest(Transform piece, float apart)
			{
				GameObject gameObject = new GameObject("ChessProbeTwin");
				gameObject.transform.SetPositionAndRotation(piece.position + piece.right * apart, piece.rotation);
				gameObject.transform.localScale = piece.lossyScale;
				gameObject.AddComponent<MeshFilter>().sharedMesh = piece.GetComponent<MeshFilter>().sharedMesh;
				float result = Depth(piece, gameObject.transform);
				if (_cols.ContainsKey(gameObject.transform))
				{
					foreach (MeshCollider item in _cols[gameObject.transform])
					{
						if (item != null)
						{
							UnityEngine.Object.Destroy(item.gameObject);
						}
					}
					_cols.Remove(gameObject.transform);
				}
				UnityEngine.Object.Destroy(gameObject);
				return result;
			}

			public string Report()
			{
				return "drawn meshes " + (Hull * 1000f).ToString("F1") + " mm (" + ((HullAt.Length > 0) ? HullAt : "none") + "), contact shapes " + (Model * 1000f).ToString("F1") + " mm (" + ((ModelAt.Length > 0) ? ModelAt : "none") + "), " + Frames + " frames";
			}

			public void Dispose()
			{
				foreach (List<MeshCollider> value in _cols.Values)
				{
					foreach (MeshCollider item in value)
					{
						if (item != null)
						{
							UnityEngine.Object.Destroy(item.gameObject);
						}
					}
				}
				_cols.Clear();
			}
		}

		private const float HullSlack = 0.0015f;

		private static string _expectFen;

		private static string _expectLast;

		private static uint _expectShip;

		private static ushort _expectTable;

		public static IEnumerator Run(string probe, Action<string, bool, string> check, Action<string> note)
		{
			switch (probe)
			{
			case "rules":
				return Rules(check, note);
			case "table":
				return TableGame(check, note);
			case "boards":
				return Boards(check, note);
			case "free":
				return Free(check, note);
			case "tumble":
				return Tumble(check, note);
			case "contact":
				return Contact(check, note);
			case "rock":
				return Rock(check, note);
			case "ceiling":
				return Ceiling(check, note);
			case "persist-set":
				return PersistSet(check, note);
			case "persist-check":
				return PersistCheck(check, note);
			case "uidump":
				return ChessUiDump.Run(check, note);
			case "clock":
				return ChessClockProbe.Clock(check, note);
			case "clockkeys":
				return ChessClockProbe.ClockKeys(check, note);
			case "clock-save-set":
				return ChessClockProbe.ClockSaveSet(check, note);
			case "clock-save-check":
				return ChessClockProbe.ClockSaveCheck(check, note);
			case "menu":
				return ChessClockProbe.Menu(check, note);
			case "hud":
				return ChessClockProbe.Hud(check, note);
			case "removal-set":
				return ChessClockProbe.RemovalSet(check, note);
			case "mp":
				return ChessMpTest.Guest(check, note);
			case "crown":
				return ChessClockProbe.Crown(check, note);
			case "tree":
				return ChessClockProbe.Tree(check, note);
			default:
				check("probe " + probe, arg2: false, "unknown");
				return null;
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

		private static IEnumerator Rules(Action<string, bool, string> check, Action<string> note)
		{
			long num = Position.FromFen("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1").Perft(3);
			long num2 = Position.FromFen("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1").Perft(2);
			check("the rules inside the game: move counts match the standard tests", num == 8902 && num2 == 2039, "start depth 3: " + num + ", kiwipete depth 2: " + num2);
			yield break;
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

		private static IEnumerator Ask(TrackedShipServer ship, ushort table, byte kind, string text)
		{
			ChessMod.LastReply = null;
			ChessMod.Net.ToServer(new ChessMsg
			{
				Kind = kind,
				Ship = ship.Id,
				Part = table,
				Text = text
			});
			yield return Secs(0.35f);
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
			string text = TestBench.Describe(TestBench.Hovered());
			bool flag = TestBench.Hovered() is ChessInteraction;
			bool flag2 = flag && TestBench.PressInteract();
			check("F on the table (" + where + "): the game's crosshair finds it and F interacts", flag && flag2, "crosshair on " + text + ", pressed " + flag2);
		}

		private static string StateOf(TrackedPlayerServer me)
		{
			PlayerState state = me.State;
			return state.Type.ToString() + ((state.Type == PlayerStateType.InteractingWithGenericPart) ? (" (ship " + state.EntityId + " part " + state.PartId + ")") : "");
		}

		private static bool On<T>() where T : MonoBehaviour
		{
			T val = UnityEngine.Object.FindFirstObjectByType<T>();
			if (val != null)
			{
				return val.isActiveAndEnabled;
			}
			return false;
		}

		private static string KeysFor(string method)
		{
			List<string> list = new List<string>();
			PlayerInput[] array = UnityEngine.Object.FindObjectsByType<PlayerInput>(FindObjectsSortMode.None);
			foreach (PlayerInput playerInput in array)
			{
				if (playerInput.actions == null)
				{
					continue;
				}
				foreach (PlayerInput.ActionEvent actionEvent in playerInput.actionEvents)
				{
					for (int j = 0; j < actionEvent.GetPersistentEventCount(); j++)
					{
						if (!(actionEvent.GetPersistentMethodName(j) == method))
						{
							continue;
						}
						InputAction a = playerInput.actions.FindAction(actionEvent.actionId);
						if (a != null)
						{
							list.AddRange(a.bindings.Select((InputBinding b) => a.name + "=" + b.effectivePath));
						}
					}
				}
			}
			return string.Join(", ", list.Distinct().ToArray());
		}

		private static void Extents(ChessTableVisual vis, out float all, out float onTop)
		{
			all = 0f;
			onTop = 0f;
			Transform transform = vis.transform;
			MeshFilter[] componentsInChildren = vis.GetComponentsInChildren<MeshFilter>(includeInactive: false);
			foreach (MeshFilter meshFilter in componentsInChildren)
			{
				MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
				if (meshFilter.sharedMesh == null || component == null || !component.enabled)
				{
					continue;
				}
				bool flag = meshFilter.gameObject.name == "Table";
				Vector3[] vertices = meshFilter.sharedMesh.vertices;
				foreach (Vector3 position in vertices)
				{
					Vector3 vector = transform.InverseTransformPoint(meshFilter.transform.TransformPoint(position));
					float b = Mathf.Max(Mathf.Abs(vector.x), Mathf.Abs(vector.z));
					all = Mathf.Max(all, b);
					if (!flag)
					{
						onTop = Mathf.Max(onTop, b);
					}
				}
			}
		}

		private static IEnumerator TableGame(Action<string, bool, string> check, Action<string> note)
		{
			PartSettings s = TestBench.Part((PartSettings p) => p.id == 9400);
			check("the chess table part exists", s != null && s.part != null, (s != null) ? s.fullLabel : "missing");
			if (s == null)
			{
				yield break;
			}
			check("it takes a 2 x 2 floor space", s.size == new Vector3(2f, 1f, 2f) && s.Bounds.size.x <= 2f && s.Bounds.size.z <= 2f, "size " + s.size.ToString() + ", bounds " + s.Bounds.size.ToString("F2"));
			TestBench b = null;
			yield return TestBench.Create(6, delegate(TestBench testBench)
			{
				b = testBench;
			});
			Vector3 at = new Vector3(3f, -0.46f, 3f);
			ushort table = b.Place(s, at);
			yield return Secs(0.6f);
			PartContext ctx = new PartContext
			{
				ShipId = b.Ship.Id,
				PartId = table
			};
			ChessTableVisual vis = ChessView.VisualOf(ctx);
			check("a new table shows the starting position", vis != null && vis.PiecesOnBoard == 32, (vis != null) ? (vis.PiecesOnBoard + " pieces on the board") : "no table visual");
			if (vis == null)
			{
				yield return b.Dispose();
				yield break;
			}
			Extents(vis, out var all, out var onTop);
			float num = 0f;
			int[] array;
			for (int num2 = 0; num2 < 15; num2++)
			{
				array = new int[2] { 1, -1 };
				foreach (int code in array)
				{
					Vector3 vector = ChessDims.Table.TraySpot(code, num2);
					num = Mathf.Max(num, Mathf.Abs(vector.x) + 0.040799998f, Mathf.Abs(vector.z) + 0.040799998f);
				}
			}
			check("everything fits the 2 x 2 table: the board and full trays stay on the top", all <= 1f && onTop <= 0.93f && num <= 0.93f, "table reaches " + all.ToString("F3") + " m from its centre (2 x 2 = 1.0), board and pieces " + onTop.ToString("F3") + ", full trays " + num.ToString("F3") + " (top edge " + 0.93f + ")");
			yield return b.Shot("chess-table", b.Look(new Vector3(5.4f, -0.46f, 0.7f), at + new Vector3(0f, 0.8f, 0f)));
			TrackedPlayerServer me = TestBench.Me();
			b.Look(new Vector3(3f, -0.46f, 1.55f), at + new Vector3(0f, 0.8f, 0.3f));
			yield return Secs(0.4f);
			yield return PressF(check, "at White's end");
			string track = "";
			for (int i = 0; i < 8; i++)
			{
				yield return Secs(0.25f);
				Camera main = Camera.main;
				track = track + " " + ((float)(i + 1) * 0.25f).ToString("F2") + "s:" + ChessView.Current.ToString() + "/" + ((main != null) ? Vector3.Angle(main.transform.forward, -vis.transform.up).ToString("F0") : "-");
			}
			note("seating, camera from straight down over time:" + track + " | " + ChessView.Debug);
			ChessGame chessGame = Game(b.Ship, table);
			check("pressing E at White's end sits you as White, in the game's own 'using a part' state", ChessView.Current == ChessView.Mode.White && chessGame.White == me.Id && me.State.Type == PlayerStateType.InteractingWithGenericPart && me.State.PartId == table, "view " + ChessView.Current.ToString() + ", white seat " + chessGame.White + " (you are " + me.Id + "), state " + StateOf(me));
			bool flag = On<PlayerWalkingControls>();
			bool flag2 = On<PlayerLookControls>();
			bool flag3 = On<PlayerLeavableObjectControl>();
			bool flag4 = On<PlayerEscapeControl>();
			check("at the table the game holds walking and looking; its own Leave and Escape controls are live", !flag && !flag2 && flag3 && flag4, "walking " + flag + ", looking " + flag2 + ", leave " + flag3 + ", escape " + flag4);
			string text = KeysFor("OnLeave");
			string text2 = KeysFor("OnEscape");
			check("... Leave is the F key and Escape is ESC", text.Contains("<Keyboard>/f") && text2.Contains("<Keyboard>/escape"), "leave: " + text + " | escape: " + text2);
			MenuTracker menuTracker = UnityEngine.Object.FindFirstObjectByType<MenuTracker>();
			check("the cursor is free for clicking pieces, and the chess view is a closable menu (so ESC gets you up, like F)", Cursor.visible && Cursor.lockState == CursorLockMode.None && menuTracker != null && menuTracker.HasClosableMenuOpen() && ChessView.PanelOpen, "cursor visible " + Cursor.visible + " lock " + Cursor.lockState.ToString() + ", closable menu open " + (menuTracker != null && menuTracker.HasClosableMenuOpen()) + ", HUD " + ChessView.PanelOpen);
			Camera cam = Camera.main;
			Transform tt = vis.transform;
			float num4 = Vector3.Angle(cam.transform.forward, -tt.up);
			float num5 = ChessView.PanelLeft / (float)Screen.width;
			float num6 = 1f;
			float num7 = 0f;
			float num8 = 1f;
			float num9 = 0f;
			float num10 = 0.7f;
			List<Vector3> list = new List<Vector3>();
			float[] array2 = new float[2]
			{
				0f - num10,
				num10
			};
			foreach (float x in array2)
			{
				float[] array3 = new float[2]
				{
					0f - num10,
					num10
				};
				foreach (float z in array3)
				{
					list.Add(new Vector3(x, 0.826f, z));
				}
			}
			array = new int[2] { 1, -1 };
			foreach (int code2 in array)
			{
				int[] array4 = new int[2] { 0, 14 };
				foreach (int index in array4)
				{
					list.Add(ChessDims.Table.TraySpot(code2, index));
				}
			}
			foreach (Vector3 item in list)
			{
				Vector3 vector2 = cam.WorldToViewportPoint(tt.TransformPoint(item));
				num6 = Mathf.Min(num6, vector2.x);
				num7 = Mathf.Max(num7, vector2.x);
				num8 = Mathf.Min(num8, vector2.y);
				num9 = Mathf.Max(num9, vector2.y);
			}
			check("seated, the camera looks down on the board (not across it)", num4 < 30f, "view is " + num4.ToString("F0") + " deg from straight down (fov " + cam.fieldOfView.ToString("F0") + ")");
			float num12 = ChessView.PanelRight / (float)Screen.width;
			check("... with the whole board and both trays on screen, between the HUD's panels", num6 > num12 && num7 < num5 && num8 > 0.01f && num9 < 0.99f, "on screen x " + num6.ToString("F2") + ".." + num7.ToString("F2") + " (panels end " + num12.ToString("F2") + ", start " + num5.ToString("F2") + "), y " + num8.ToString("F2") + ".." + num9.ToString("F2") + ", " + Screen.width + "x" + Screen.height);
			yield return TestBench.Screen("chess-seated");
			int num13 = Position.SquareOf("e2");
			int e4 = Position.SquareOf("e4");
			int num14 = ChessView.SquareUnder(vis, cam.ViewportPointToRay(cam.WorldToViewportPoint(tt.TransformPoint(ChessModels.SquareCenter(num13)))));
			check("the square under the cursor is the one drawn there", num14 == num13, "aimed at e2, got " + ((num14 >= 0) ? Position.SquareName(num14) : "none"));
			ChessView.Click(num13);
			yield return Secs(0.1f);
			yield return TestBench.Screen("chess-selected");
			ChessView.Click(e4);
			yield return Secs(0.7f);
			chessGame = Game(b.Ship, table);
			check("clicking a pawn and its square plays the move", chessGame.Last == "e2e4" && chessGame.Fen.StartsWith("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b"), "last " + chessGame.Last + ", " + chessGame.Fen);
			yield return Ask(b.Ship, table, 3, "e7e5");
			chessGame = Game(b.Ship, table);
			check("you can't move for the other side", chessGame.Last == "e2e4" && ChessMod.LastReply != null, "reply: " + ChessMod.LastReply);
			IPlayerPauseStateProxy paused = Svc.Get<IPlayerPauseStateProxy>();
			TestBench.ListenUnfocused();
			int closes = ChessView.MenuToken.Closes;
			yield return TestBench.Tap(Key.Escape);
			yield return Secs(0.8f);
			chessGame = Game(b.Ship, table);
			check("ESC gets you up (the game's pause menu does not open): walking, the seat free, the HUD gone", me.State.Type == PlayerStateType.Walking && !paused.IsPaused && chessGame.White == 0 && !ChessView.Active && !ChessView.PanelOpen && ChessView.MenuToken.Closes > closes, "state " + StateOf(me) + ", paused " + paused.IsPaused + ", white seat " + chessGame.White + ", view " + ChessView.Current.ToString() + ", HUD " + ChessView.PanelOpen + ", ESC closes " + (ChessView.MenuToken.Closes - closes));
			TestBench.RestoreInput();
			b.Look(new Vector3(3f, -0.46f, 1.55f), at + new Vector3(0f, 0.8f, 0.3f));
			yield return Secs(0.4f);
			yield return PressF(check, "again, after ESC");
			yield return Secs(1f);
			Svc.Get<IShipInteractionNetworkService>().StopInteract();
			yield return Secs(0.8f);
			chessGame = Game(b.Ship, table);
			flag = On<PlayerWalkingControls>();
			flag2 = On<PlayerLookControls>();
			check("F gets you up: walking again, the seat is free, the chess view and cursor are gone", me.State.Type == PlayerStateType.Walking && chessGame.White == 0 && !ChessView.Active && !ChessView.PanelOpen && flag && flag2 && Cursor.lockState == CursorLockMode.Locked, "state " + StateOf(me) + ", white seat " + chessGame.White + ", view " + ChessView.Current.ToString() + ", panel " + ChessView.PanelOpen + ", walking " + flag + ", looking " + flag2 + ", cursor " + Cursor.lockState);
			b.Look(new Vector3(4.6f, -0.46f, 3f), at + new Vector3(0f, 0.8f, 0f));
			yield return Secs(0.4f);
			yield return PressF(check, "from the side");
			yield return Secs(1f);
			chessGame = Game(b.Ship, table);
			num4 = Vector3.Angle(Camera.main.transform.forward, -tt.up);
			check("from the side you watch (no seat), from above too", ChessView.Current == ChessView.Mode.Watch && chessGame.White == 0 && chessGame.Black == 0 && me.State.Type == PlayerStateType.InteractingWithGenericPart && num4 < 30f, "view " + ChessView.Current.ToString() + ", seats " + chessGame.White + "/" + chessGame.Black + ", state " + StateOf(me) + ", " + num4.ToString("F0") + " deg from straight down");
			yield return TestBench.Screen("chess-watch");
			yield return Ask(b.Ship, table, 1, "b");
			yield return Secs(0.8f);
			check("a free seat can be taken from the panel while watching", Game(b.Ship, table).Black == me.Id && ChessView.Current == ChessView.Mode.Black, "black seat " + Game(b.Ship, table).Black + ", view " + ChessView.Current);
			ChessView.Leave();
			yield return Secs(0.6f);
			b.Look(new Vector3(3f, -0.46f, 1.55f), at + new Vector3(0f, 0.8f, 0.3f));
			yield return Secs(0.3f);
			yield return Ask(b.Ship, table, 1, "w");
			yield return Ask(b.Ship, table, 1, "b");
			yield return Ask(b.Ship, table, 3, "e7e8");
			check("an illegal move is refused", Game(b.Ship, table).Last == "e2e4" && ChessMod.LastReply != null, "reply: " + ChessMod.LastReply);
			string[] array5 = new string[6] { "e7e5", "f1c4", "b8c6", "d1h5", "g8f6", "h5f7" };
			foreach (string text3 in array5)
			{
				yield return Ask(b.Ship, table, 3, text3);
			}
			yield return Secs(0.8f);
			chessGame = Game(b.Ship, table);
			vis = ChessView.VisualOf(ctx) ?? vis;
			check("scholar's mate ends the game: checkmate, White wins", chessGame.Status == "M1" && chessGame.LastSan == "Qxf7#", chessGame.StatusText() + " (" + chessGame.LastSan + ")");
			Transform transform = vis.PieceAt(Position.SquareOf("f7"));
			check("the board shows it: queen on f7, the pawn in the tray", vis.PiecesOnBoard == 31 && vis.PiecesInTray == 1 && transform != null && transform.GetComponent<MeshFilter>().sharedMesh.name == "ChessWQ", vis.PiecesOnBoard + " on the board, " + vis.PiecesInTray + " in the tray, f7: " + ((transform != null) ? transform.GetComponent<MeshFilter>().sharedMesh.name : "empty"));
			yield return TestBench.Screen("chess-mate-seated");
			ChessView.Leave();
			yield return Secs(0.6f);
			yield return b.Shot("chess-mate", b.Look(new Vector3(4.9f, -0.46f, 1.1f), at + new Vector3(0f, 0.82f, 0.05f)));
			b.Look(new Vector3(3f, -0.46f, 1.55f), at + new Vector3(0f, 0.8f, 0.3f));
			yield return Secs(0.3f);
			yield return Ask(b.Ship, table, 1, "w");
			yield return Ask(b.Ship, table, 1, "b");
			yield return Ask(b.Ship, table, 6, "");
			int events = ChessServer.KnockEvents;
			yield return b.Shove(new Vector3(25f, 0f, 0f), 0.12f);
			yield return Secs(0.8f);
			b.Pin();
			yield return Secs(0.5f);
			chessGame = Game(b.Ship, table);
			int num15 = ChessServer.CountBits(chessGame.Knocked);
			check("a sudden jolt of the ship knocks pieces over (seen by the host watching the ship)", ChessServer.KnockEvents > events && num15 > 0, num15 + " piece(s) over - " + ChessServer.LastKnock);
			b.Look(new Vector3(3f, -0.46f, 1.55f), at + new Vector3(0f, 0.8f, 0.3f));
			yield return Ask(b.Ship, table, 1, "w");
			yield return Ask(b.Ship, table, 1, "b");
			yield return Ask(b.Ship, table, 7, "");
			b.Ship.TryGetStatefulPart(table, out var part);
			ChessServer.Jolt(b.Ship, part, b.Ship.Rotation * new Vector3(-45f, 0f, 0f));
			yield return Secs(0.2f);
			chessGame = Game(b.Ship, table);
			int soft = ChessServer.CountBits(chessGame.Knocked);
			check("pieces fall the way the ship was going when it stopped", soft > 0 && Mathf.Abs(Mathf.DeltaAngle(chessGame.KnockDir, 90f)) < 20f, soft + " over, towards " + chessGame.KnockDir + " deg (travel was +x = 90 deg)");
			yield return Ask(b.Ship, table, 7, "");
			b.Ship.TryGetStatefulPart(table, out part);
			ChessServer.Jolt(b.Ship, part, b.Ship.Rotation * new Vector3(0f, 0f, -140f));
			yield return Secs(0.2f);
			chessGame = Game(b.Ship, table);
			int num16 = ChessServer.CountBits(chessGame.Knocked);
			check("... and a harder crash knocks more over", num16 > soft && Mathf.Abs(Mathf.DeltaAngle(chessGame.KnockDir, 0f)) < 20f, soft + " at 45 m/s2, " + num16 + " at 140 m/s2 (towards " + chessGame.KnockDir + " deg)");
			yield return TestBench.Screen("chess-knocked-seated");
			yield return Ask(b.Ship, table, 3, "e2e4");
			check("while pieces are down you can't play on", Game(b.Ship, table).Last == "" && ChessMod.LastReply != null && ChessMod.LastReply.Contains("Stand"), "reply: " + ChessMod.LastReply);
			yield return Ask(b.Ship, table, 7, "");
			yield return Secs(0.5f);
			check("standing them back up", Game(b.Ship, table).Knocked == 0, "knocked mask " + Game(b.Ship, table).Knocked.ToString("x"));
			ChessView.Leave();
			yield return Secs(0.5f);
			yield return b.Dispose();
		}

		private static IEnumerator Boards(Action<string, bool, string> check, Action<string> note)
		{
			TrackedPlayerServer me = TestBench.Me();
			ushort[] array = new ushort[2] { 9401, 9402 };
			for (int i = 0; i < array.Length; i++)
			{
				ushort id = array[i];
				PartSettings s = TestBench.Part((PartSettings p) => p.id == id);
				ChessDims d = ChessParts.DimsOf(id);
				string name = ((s != null) ? s.fullLabel : ("part " + id));
				check(name + ": the part exists", s != null && s.part != null, name);
				if (s == null)
				{
					continue;
				}
				TestBench b = null;
				yield return TestBench.Create(6, delegate(TestBench testBench)
				{
					b = testBench;
				});
				Vector3 at = new Vector3(3f, -0.46f, 3f);
				ushort board = b.Place(s, at);
				yield return Secs(0.6f);
				PartContext ctx = new PartContext
				{
					ShipId = b.Ship.Id,
					PartId = board
				};
				ChessTableVisual vis = ChessView.VisualOf(ctx);
				float all;
				float onTop;
				if (vis != null)
				{
					Extents(vis, out all, out onTop);
				}
				else
				{
					all = 9f;
					onTop = 9f;
				}
				float num = s.size.x * 0.5f;
				check(name + ": fits its " + s.size.x + " x " + s.size.z + " space, every piece and tray on the board's base", vis != null && vis.Dims == d && all <= num + 0.001f && onTop <= d.Extent + 0.001f, (vis == null) ? "no visual" : ("reaches " + all.ToString("F3") + " m from its centre (space half " + num + "), pieces " + onTop.ToString("F3") + " (base half " + d.Extent + "), " + vis.PiecesOnBoard + " pieces"));
				yield return b.Shot("chess-" + ((id == 9401) ? "floor" : "small") + "-board", b.Look(new Vector3(3f + 2f * d.View, -0.46f, 3f - 2f * d.View), at + Vector3.up * 0.2f));
				yield return b.HoverAt(new Vector3(3f, -0.46f, 3f - d.Extent - 0.45f), at + new Vector3(0f, d.BoardY, (0f - d.Half) * 0.3f), 30);
				yield return PressF(check, name);
				yield return Secs(1f);
				ChessGame chessGame = Game(b.Ship, board);
				Camera main = Camera.main;
				Transform transform = vis.transform;
				float num2 = Vector3.Angle(main.transform.forward, -transform.up);
				float num3 = 1f;
				float num4 = 0f;
				float num5 = 1f;
				float num6 = 0f;
				float num7 = d.Half + d.Frame;
				float[] array2 = new float[2]
				{
					0f - num7,
					num7
				};
				foreach (float x in array2)
				{
					float[] array3 = new float[2]
					{
						0f - num7,
						num7
					};
					foreach (float z in array3)
					{
						Vector3 vector = main.WorldToViewportPoint(transform.TransformPoint(new Vector3(x, d.BoardY, z)));
						num3 = Mathf.Min(num3, vector.x);
						num4 = Mathf.Max(num4, vector.x);
						num5 = Mathf.Min(num5, vector.y);
						num6 = Mathf.Max(num6, vector.y);
					}
				}
				check(name + ": seated as White, looking down on the whole board", ChessView.Current == ChessView.Mode.White && chessGame.White == me.Id && num2 < 30f && num3 > 0.01f && num4 < ChessView.PanelLeft / (float)Screen.width && num5 > 0.01f && num6 < 0.99f, "view " + ChessView.Current.ToString() + ", " + num2.ToString("F0") + " deg from straight down, board on screen x " + num3.ToString("F2") + ".." + num4.ToString("F2") + " y " + num5.ToString("F2") + ".." + num6.ToString("F2"));
				int e2 = Position.SquareOf("e2");
				int sq = Position.SquareOf("e4");
				int under = ChessView.SquareUnder(vis, main.ViewportPointToRay(main.WorldToViewportPoint(transform.TransformPoint(d.SquareCenter(e2)))));
				ChessView.Click(e2);
				ChessView.Click(sq);
				yield return Secs(0.7f);
				chessGame = Game(b.Ship, board);
				check(name + ": a pawn moves by clicking it and its square", under == e2 && chessGame.Last == "e2e4", "under the cursor " + ((under >= 0) ? Position.SquareName(under) : "none") + ", last move " + chessGame.Last);
				yield return TestBench.Screen("chess-" + ((id == 9401) ? "floor" : "small") + "-seated");
				ChessView.Leave();
				yield return Secs(0.6f);
				UnityEngine.Object.FindFirstObjectByType<ToolBelt>()?.ClearSelection();
				yield return Secs(0.5f);
				yield return b.HoverAt(new Vector3(3f, -0.46f, 3f - d.Extent - 0.5f), at + new Vector3(0f, d.BoardY, 0f), 30);
				string onIt = TestBench.Describe(TestBench.Hovered());
				bool picked = TestBench.Hovered() is ChessInteraction && TestBench.PressPickUp();
				yield return Secs(0.5f);
				bool flag = me.State.Type == PlayerStateType.WalkingHoldingShipPart && me.State.PartId == board;
				check(name + ": left click picks it up", picked && flag, "crosshair on " + onIt + ", player " + me.State.Type);
				if (flag)
				{
					Vector3 newAt = at + new Vector3(-1f, 0f, 0f);
					Svc.Get<IShipInteractionNetworkService>().PlaceHeldPart(new PlaceHeldPartNetworkRequest
					{
						ShipId = b.Ship.Id,
						Placement = new FloatingPartPlacement(newAt, PartOrientation.Forward)
					});
					yield return Secs(0.8f);
					StatefulPart statefulPart = b.Ship.StatefulParts.FirstOrDefault((StatefulPart p) => p.Settings != null && p.Settings.id == id);
					ChessGame chessGame2 = ((statefulPart != null) ? Game(b.Ship, statefulPart.Id) : null);
					check(name + ": ... and put down elsewhere, with the game still on it", statefulPart != null && (statefulPart.LocalPosition - newAt).magnitude < 0.05f && chessGame2 != null && chessGame2.Last == "e2e4" && me.State.Type == PlayerStateType.Walking, (statefulPart != null) ? ("now at " + statefulPart.LocalPosition.ToString("F2") + ", last move " + ((chessGame2 != null) ? chessGame2.Last : "-") + ", player " + me.State.Type) : "gone");
				}
				yield return b.Dispose();
			}
		}

		private static IEnumerator Free(Action<string, bool, string> check, Action<string> note)
		{
			PartSettings s = TestBench.Part((PartSettings p) => p.id == 9402);
			TestBench b = null;
			yield return TestBench.Create(6, delegate(TestBench x)
			{
				b = x;
			});
			Vector3 at = new Vector3(3f, -0.46f, 3f);
			ushort board = b.Place(s, at);
			yield return Secs(0.6f);
			ChessDims chessDims = ChessParts.DimsOf(9402);
			yield return b.HoverAt(new Vector3(3f, -0.46f, 3f - chessDims.Extent - 0.45f), at + new Vector3(0f, chessDims.BoardY, (0f - chessDims.Half) * 0.3f), 30);
			yield return PressF(check, "Small Chess Board");
			yield return Secs(1f);
			Game(b.Ship, board);
			check("seated as White at the small board", ChessView.Current == ChessView.Mode.White, "view " + ChessView.Current);
			ChessView.Send(9, "1");
			yield return Secs(0.6f);
			ChessGame g = Game(b.Ship, board);
			check("the panel's Free play switch turns the rules off for this board", g.Free && g.StatusText().StartsWith("Free play"), "free " + g.Free + ", '" + g.StatusText() + "'");
			int e1 = Position.SquareOf("e1");
			int e3 = Position.SquareOf("e3");
			int d7 = Position.SquareOf("d7");
			int d8 = Position.SquareOf("d5");
			int d9 = Position.SquareOf("d1");
			int d10 = Position.SquareOf("d8");
			ChessView.Click(e1);
			ChessView.Click(e3);
			yield return Secs(0.7f);
			g = Game(b.Ship, board);
			bool kingMoved = g.Pos().Sq[e3] == 6 && g.Pos().Sq[e1] == 0;
			ChessView.Click(d7);
			ChessView.Click(d8);
			yield return Secs(0.7f);
			g = Game(b.Ship, board);
			bool pawnMoved = g.Pos().Sq[d8] == -1;
			ChessView.Click(d9);
			ChessView.Click(d10);
			yield return Secs(0.7f);
			g = Game(b.Ship, board);
			bool flag = g.Pos().Sq[d10] == 5 && g.Captured == 'q';
			check("in free play any piece goes anywhere: king e1-e3, a black pawn by White's player, the queen through to take on d8", kingMoved && pawnMoved && flag, "king " + kingMoved + ", pawn " + pawnMoved + ", took the queen " + flag + " (" + g.Fen + ")");
			yield return TestBench.Screen("chess-free-play");
			ChessGame g2;
			bool arg = ChessGame.TryDecode(g.Encode(), out g2) && g2.Free && g2.Fen == g.Fen;
			check("... free play is part of the board's saved state", arg, "decoded free " + (g2?.Free ?? false));
			ChessView.Send(9, "0");
			yield return Secs(0.6f);
			g = Game(b.Ship, board);
			check("switching the rules back on starts a new game", !g.Free && g.Fen == "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", "free " + g.Free + ", " + g.Fen);
			ChessView.Leave();
			yield return Secs(0.5f);
			yield return b.Dispose();
		}

		internal static IEnumerator Close(TestBench b, string name, Vector3 feet, Vector3 target, float fov)
		{
			Quaternion aim = b.Look(feet, target);
			Camera cam = Camera.main;
			float was = cam.fieldOfView;
			for (int i = 0; i < 20; i++)
			{
				b.Aim(aim);
				cam.fieldOfView = fov;
				yield return null;
			}
			cam.fieldOfView = fov;
			yield return TestBench.Screen(name);
			cam.fieldOfView = was;
		}

		private static IEnumerator Tumble(Action<string, bool, string> check, Action<string> note)
		{
			PartSettings s = TestBench.Part((PartSettings p) => p.id == 9400);
			TestBench b = null;
			yield return TestBench.Create(6, delegate(TestBench x)
			{
				b = x;
			});
			Vector3 at = new Vector3(3f, -0.46f, 3f);
			ushort table = b.Place(s, at);
			yield return Secs(0.6f);
			ChessTableVisual vis = ChessView.VisualOf(new PartContext
			{
				ShipId = b.Ship.Id,
				PartId = table
			});
			Quaternion view = b.Look(new Vector3(4.6f, -0.46f, 1.4f), at + new Vector3(0f, 0.85f, 0f));
			yield return Secs(0.4f);
			b.Ship.TryGetStatefulPart(table, out var part);
			int dom0 = vis.Dominoes;
			int con0 = vis.Contacts;
			Meter fall = new Meter();
			Transform piece = vis.PieceAt(Position.SquareOf("e1"));
			float num = 0.10971428f;
			float num2 = fall.SelfTest(piece, num - 0.01f);
			float num3 = fall.SelfTest(piece, num + 0.003f);
			check("the overlap meter works: two kings' meshes 1 cm into each other read as overlapping, 3 mm apart as not", num2 > 0.002f && num3 == 0f, "1 cm in: " + (num2 * 1000f).ToString("F1") + " mm, 3 mm apart: " + (num3 * 1000f).ToString("F1") + " mm");
			ChessServer.Jolt(b.Ship, part, b.Ship.Rotation * new Vector3(0f, 0f, -140f));
			note("tumble: " + ChessServer.LastKnock);
			Transform king = vis.PieceAt(Position.SquareOf("e1"));
			List<float> angles = new List<float>();
			float t0 = Time.time;
			float flat = -1f;
			bool shot = false;
			while (Time.time < t0 + 2.4f)
			{
				b.Aim(view);
				if (king != null)
				{
					float num4 = Vector3.Angle(king.up, vis.transform.up);
					angles.Add(num4);
					if (flat < 0f && num4 > 80f)
					{
						flat = Time.time - t0;
					}
				}
				fall.Measure(vis);
				yield return null;
				if (!shot && Time.time > t0 + 0.12f)
				{
					shot = true;
					yield return TestBench.Screen("chess-tumble-falling");
				}
			}
			int num5 = 0;
			for (int num6 = 1; num6 < angles.Count; num6++)
			{
				if (angles[num6] - angles[num6 - 1] > 0.5f)
				{
					num5++;
				}
			}
			float num7 = ((angles.Count > 0) ? angles[angles.Count - 1] : 0f);
			check("knocked pieces topple over (a fall, frame by frame - not a jump)", vis.LooseCount >= 24 && num5 >= 5 && ((flat > 0.1f && flat < 1.6f) || (num7 > 30f && vis.LeaningCount > 0)), vis.LooseCount + " pieces down; the king tipped over " + num5 + " frames and was flat after " + ((flat >= 0f) ? (flat.ToString("F2") + " s") : ("(never: propped at " + num7.ToString("F0") + " deg)")) + ", most " + ((angles.Count > 0) ? angles.Max().ToString("F0") : "?") + " deg");
			check("falling pieces hit the ones in their way: pushed over, shoved along, or leant on", vis.Dominoes > dom0 || vis.Contacts > con0, vis.Dominoes - dom0 + " set falling by the piece behind, " + (vis.Contacts - con0) + " pushes between pieces; " + vis.LyingCount + " lying, " + vis.LeaningCount + " leaning on another");
			check("... and while they fall, no piece goes into another", fall.Hull <= 0.0015f && fall.Model <= 0.001f, "deepest overlap " + fall.Report());
			yield return Close(b, "chess-tumble-fallen-white", new Vector3(3.1f, -0.46f, 1.7f), at + new Vector3(0f, 0.83f, -0.35f), 30f);
			yield return Close(b, "chess-tumble-fallen-white-near", new Vector3(2.4f, -0.46f, 1.8f), at + new Vector3(-0.2f, 0.83f, -0.4f), 18f);
			yield return Close(b, "chess-tumble-fallen-side", new Vector3(4.3f, -0.46f, 3.1f), at + new Vector3(0.1f, 0.83f, 0f), 30f);
			yield return Close(b, "chess-tumble-fallen-black", new Vector3(2.9f, -0.46f, 4.3f), at + new Vector3(0f, 0.83f, 0.45f), 30f);
			view = b.Look(new Vector3(4.6f, -0.46f, 1.4f), at + new Vector3(0f, 0.85f, 0f));
			yield return Secs(0.3f);
			List<Vector3> before = vis.LoosePositions().ToList();
			Meter roll = new Meter();
			int con1 = vis.Contacts;
			yield return b.Shove(new Vector3(4f, 0f, 0f), 0.35f, delegate
			{
				b.Aim(view);
				roll.Measure(vis);
			});
			for (int i = 0; i < 60; i++)
			{
				b.Aim(view);
				roll.Measure(vis);
				yield return null;
				if (i == 10)
				{
					yield return TestBench.Screen("chess-tumble-rolling");
				}
			}
			List<Vector3> list = vis.LoosePositions().ToList();
			float num8 = 0f;
			for (int num9 = 0; num9 < Mathf.Min(before.Count, list.Count); num9++)
			{
				num8 = Mathf.Max(num8, (list[num9] - before[num9]).magnitude);
			}
			check("... and the fallen pieces roll when the ship lurches", before.Count >= 24 && num8 > 0.02f, before.Count + " down; the furthest moved " + (num8 * 100f).ToString("F1") + " cm (push read from " + (vis.FromMomentum ? "Momentum" : "the set's own motion") + "; gravity for the physics engine " + Physics.gravity.ToString("F1") + ")");
			check("... knocking into each other as they go, still never through each other", roll.Hull <= 0.0015f && roll.Model <= 0.001f, vis.Contacts - con1 + " pushes between pieces; deepest overlap " + roll.Report());
			for (int i = 0; i < 90; i++)
			{
				b.Aim(view);
				yield return null;
			}
			List<Vector3> rest1 = vis.LoosePositions().ToList();
			yield return Secs(0.8f);
			List<Vector3> list2 = vis.LoosePositions().ToList();
			float num10 = 0f;
			int num11 = -1;
			for (int num12 = 0; num12 < Mathf.Min(rest1.Count, list2.Count); num12++)
			{
				if ((list2[num12] - rest1[num12]).magnitude > num10)
				{
					num10 = (list2[num12] - rest1[num12]).magnitude;
					num11 = num12;
				}
			}
			check("... then come to rest when the ship is still again", num10 < 0.005f, "moved at most " + (num10 * 1000f).ToString("F1") + " mm in 0.8 s" + ((num11 >= 0) ? (" (" + vis.LooseInfo(num11) + ")") : ""));
			Meter rest2 = new Meter();
			rest2.Measure(vis);
			check("... lying side by side, not through each other", vis.Overlaps() == 0 && rest2.Hull <= 0.0015f, vis.Overlaps() + " pair(s) of lying pieces overlapping; at rest " + rest2.Report());
			yield return b.Shot("chess-tumble-rest", view, 5);
			if (rest2.Hull > 0f)
			{
				Vector3 w = rest2.Where + at;
				Vector3 feet = w + new Vector3(0f, 0f, -0.9f);
				feet.y = -0.46f;
				yield return Close(b, "chess-tumble-worst-pair", feet, w, 9f);
				yield return Close(b, "chess-tumble-worst-pair-side", w + new Vector3(0.9f, -0.46f - w.y, 0f), w, 9f);
			}
			yield return Close(b, "chess-tumble-rest-close", new Vector3(3.1f, -0.46f, 1.7f), at + new Vector3(0f, 0.83f, -0.2f), 30f);
			fall.Dispose();
			roll.Dispose();
			rest2.Dispose();
			if (MomentumLink.Present)
			{
				check("with Momentum: the pieces feel the push Momentum gives the people aboard", vis.FromMomentum, "push read from " + (vis.FromMomentum ? "Momentum" : "the set's own motion"));
			}
			yield return b.Dispose();
		}

		private static IEnumerator SetBoard(TrackedShipServer ship, ushort table, string fen, ulong knocked, int dir)
		{
			if (ship.TryGetStatefulPart(table, out var part))
			{
				ChessGame chessGame = Game(ship, table);
				chessGame.Fen = fen;
				chessGame.Free = true;
				chessGame.Knocked = knocked;
				chessGame.KnockDir = dir;
				chessGame.Last = "";
				chessGame.LastSan = "";
				chessGame.Status = "";
				chessGame.Captured = '-';
				ChessServer.Save(ship, part, chessGame);
				yield return null;
			}
		}

		private static ulong Bits(params string[] squares)
		{
			ulong num = 0uL;
			foreach (string n in squares)
			{
				num |= (ulong)(1L << Position.SquareOf(n));
			}
			return num;
		}

		private static IEnumerator Contact(Action<string, bool, string> check, Action<string> note)
		{
			PartSettings s = TestBench.Part((PartSettings p) => p.id == 9400);
			TestBench b = null;
			yield return TestBench.Create(6, delegate(TestBench x)
			{
				b = x;
			});
			Vector3 at = new Vector3(3f, -0.46f, 3f);
			ushort table = b.Place(s, at);
			yield return Secs(0.6f);
			ChessTableVisual vis = ChessView.VisualOf(new PartContext
			{
				ShipId = b.Ship.Id,
				PartId = table
			});
			Quaternion view = b.Look(new Vector3(4.2f, -0.46f, 2.55f), at + new Vector3(0.08f, 0.86f, -0.3f));
			yield return SetBoard(b.Ship, table, "8/8/8/8/8/8/4Q3/4K3 w - - 0 1", 0uL, 0);
			yield return Secs(0.6f);
			yield return SetBoard(b.Ship, table, "8/8/8/8/8/8/4Q3/4K3 w - - 0 1", Bits("e1"), 0);
			Meter lean = new Meter();
			float t = Time.time;
			while (Time.time < t + 1.5f)
			{
				b.Aim(view);
				lean.Measure(vis);
				yield return null;
			}
			float num = vis.TippedAt(Position.SquareOf("e1"));
			float num2 = vis.TippedAt(Position.SquareOf("e2"));
			check("a piece falling onto one that stays up leans on it (it doesn't fall through it)", vis.LeaningCount == 1 && num > 10f && num < 85f && num2 < 1f && lean.Hull <= 0.0015f && lean.Model <= 0.001f, "king over " + num.ToString("F0") + " deg, queen " + num2.ToString("F0") + " deg; deepest overlap " + lean.Report());
			yield return Close(b, "chess-contact-lean", new Vector3(4.2f, -0.46f, 2.4f), at + new Vector3(0.08f, 0.86f, -0.48f), 20f);
			view = b.Look(new Vector3(4.2f, -0.46f, 2.55f), at + new Vector3(0.08f, 0.86f, -0.3f));
			lean.Dispose();
			string row = "8/8/8/4B3/4R3/4N3/4Q3/4K3 w - - 0 1";
			yield return SetBoard(b.Ship, table, row, 0uL, 0);
			yield return Secs(0.9f);
			int dom0 = vis.Dominoes;
			yield return SetBoard(b.Ship, table, row, Bits("e1", "e2", "e3", "e4", "e5"), 0);
			Meter row2 = new Meter();
			string track = "";
			t = Time.time;
			while (Time.time < t + 2.5f)
			{
				b.Aim(view);
				row2.Measure(vis);
				if (Time.frameCount % 6 == 0)
				{
					track = track + " " + (Time.time - t).ToString("F2") + ":" + string.Join("/", new string[5] { "e1", "e2", "e3", "e4", "e5" }.Select((string q) => vis.TippedAt(Position.SquareOf(q)).ToString("F0")).ToArray());
				}
				yield return null;
			}
			note("contact: the row over time (degrees over, e1..e5):" + track);
			check("a row knocked over falls like dominoes: each is set going by the piece behind", vis.Dominoes - dom0 >= 3 && vis.LyingCount + vis.LeaningCount == 5 && row2.Hull <= 0.0015f && row2.Model <= 0.001f, vis.Dominoes - dom0 + " hit into falling, " + vis.LyingCount + " lying, " + vis.LeaningCount + " leaning; deepest overlap " + row2.Report());
			yield return Close(b, "chess-contact-dominoes", new Vector3(4.2f, -0.46f, 2.6f), at + new Vector3(0.08f, 0.84f, -0.25f), 24f);
			yield return Close(b, "chess-contact-dominoes-above", new Vector3(3.1f, -0.46f, 1.7f), at + new Vector3(0.08f, 0.83f, -0.25f), 24f);
			view = b.Look(new Vector3(4.2f, -0.46f, 2.55f), at + new Vector3(0.08f, 0.86f, -0.3f));
			int con = vis.Contacts;
			Meter roll = new Meter();
			yield return b.Shove(new Vector3(-4f, 0f, 0f), 0.3f, delegate
			{
				b.Aim(view);
				roll.Measure(vis);
			});
			for (int i = 0; i < 90; i++)
			{
				b.Aim(view);
				roll.Measure(vis);
				yield return null;
			}
			check("... and rolling, they push each other along, never through each other", roll.Hull <= 0.0015f && roll.Model <= 0.001f, vis.Contacts - con + " pushes; deepest overlap " + roll.Report());
			row2.Dispose();
			roll.Dispose();
			int dominoes = 0;
			int tries = 0;
			string got = "";
			for (; tries < 15; tries++)
			{
				if (dominoes != 0)
				{
					break;
				}
				yield return SetBoard(b.Ship, table, row, 0uL, 0);
				b.Ship.TryGetStatefulPart(table, out var part);
				ChessServer.Jolt(b.Ship, part, b.Ship.Rotation * new Vector3(0f, 0f, (0f - ChessServer.KnockAt) * 1.4f));
				got = ChessServer.LastKnock;
				if (Game(b.Ship, table).Knocked != 0L)
				{
					dominoes = ChessServer.LastDominoes;
				}
				yield return Secs(0.1f);
			}
			check("the host: a piece knocked over can take down the one it falls onto", dominoes > 0, "after " + tries + " jolt(s): " + got);
			yield return Secs(2f);
			yield return b.Shot("chess-contact-host-dominoes", view, 5);
			yield return b.Dispose();
		}

		private static IEnumerator Rock(Action<string, bool, string> check, Action<string> note)
		{
			PartSettings s = TestBench.Part((PartSettings p) => p.id == 9400);
			TestBench b = null;
			yield return TestBench.Create(6, delegate(TestBench x)
			{
				b = x;
			});
			Vector3 at = new Vector3(3f, -0.46f, 3f);
			ushort table = b.Place(s, at);
			yield return Secs(0.6f);
			ChessTableVisual vis = ChessView.VisualOf(new PartContext
			{
				ShipId = b.Ship.Id,
				PartId = table
			});
			Quaternion view = b.Look(new Vector3(4.6f, -0.46f, 1.4f), at + new Vector3(0f, 0.85f, 0f));
			yield return Secs(0.5f);
			float knockAt = ChessServer.KnockAt;
			ChessServer.KnockAt = 100000f;
			int mostRocking = 0;
			float mostAngle = 0f;
			float mostPush = 0f;
			bool shot = false;
			Action watch = delegate
			{
				b.Aim(view);
				mostRocking = Mathf.Max(mostRocking, vis.Rocking);
				mostAngle = Mathf.Max(mostAngle, vis.MostRock);
				mostPush = Mathf.Max(mostPush, vis.PlaneForce.magnitude);
			};
			yield return b.Shove(new Vector3(0f, 0f, 3f), 0.12f, watch);
			yield return b.Shove(new Vector3(0f, 0f, -3f), 0.12f, watch);
			yield return b.Shove(new Vector3(0f, 0f, 3f), 0.12f, watch);
			for (int i = 0; i < 20; i++)
			{
				watch();
				yield return null;
				if (!shot && vis.Rocking > 0)
				{
					shot = true;
					yield return TestBench.Screen("chess-rocking");
				}
			}
			ChessServer.KnockAt = knockAt;
			check("a lurch too small to knock pieces over rocks them on their bases", mostRocking > 0 && mostAngle > 0.5f && mostAngle <= 10.01f, mostRocking + " rocking at once, the most " + mostAngle.ToString("F1") + " deg over; strongest push along the board " + mostPush.ToString("F1") + " m/s2 (read from " + (vis.FromMomentum ? "Momentum" : "the set's own motion") + ")");
			yield return Secs(2f);
			float num = 0f;
			for (int num2 = 0; num2 < 64; num2++)
			{
				Transform transform = vis.PieceAt(num2);
				if (transform != null)
				{
					num = Mathf.Max(num, (transform.localPosition - ChessDims.Table.SquareCenter(num2)).magnitude);
				}
			}
			ChessGame chessGame = Game(b.Ship, table);
			check("... then they settle back onto their squares, none knocked over", vis.Rocking == 0 && num < 0.0005f && chessGame.Knocked == 0L && vis.PiecesOnBoard == 32, vis.Rocking + " still rocking, furthest off its square " + (num * 1000f).ToString("F1") + " mm, knocked " + ChessServer.CountBits(chessGame.Knocked));
			yield return b.Dispose();
		}

		private static IEnumerator Ceiling(Action<string, bool, string> check, Action<string> note)
		{
			PartSettings s = TestBench.Part((PartSettings p) => p.id == 9400);
			HullPartSettings floor = TestBench.Part((PartSettings p) => p.name == "IronFloor") as HullPartSettings;
			TestBench b = null;
			yield return TestBench.Create(6, delegate(TestBench testBench)
			{
				b = testBench;
			});
			Vector3 at = new Vector3(3f, -0.46f, 3f);
			ushort table = b.Place(s, at);
			for (int num = 0; num < 6; num++)
			{
				for (int num2 = 0; num2 < 6; num2++)
				{
					b.Ship.AddHullPart(floor, new HullPartPlacement(new HullPartPosition
					{
						Type = VoxelPartType.Floor,
						VoxelCoord = new Vector3Int(num, 2, num2)
					}, PartOrientation.Up, PartOrientation.Forward));
				}
			}
			yield return Secs(1f);
			PartContext ctx = new PartContext
			{
				ShipId = b.Ship.Id,
				PartId = table
			};
			ChessTableVisual vis = ChessView.VisualOf(ctx);
			Svc.Get<IShipsClientProvider>().TryGetShipVisualTransform(b.Ship.Id, out var shipT);
			float before = 0f;
			float after = 0f;
			bool[] array = new bool[2] { false, true };
			foreach (bool fixOn in array)
			{
				ChessView.CeilingOff = !fixOn;
				b.Look(new Vector3(3f, -0.46f, 1.55f), at + new Vector3(0f, 0.8f, 0.3f));
				yield return Secs(0.4f);
				yield return PressF(check, fixOn ? "under a low ceiling" : "under a low ceiling, the old camera");
				yield return Secs(1.3f);
				Camera cam = Camera.main;
				Vector3 camShip = shipT.InverseTransformPoint(cam.transform.position);
				yield return new WaitForEndOfFrame();
				Texture2D texture2D = ScreenCapture.CaptureScreenshotAsTexture();
				TestBench.Save(fixOn ? "chess-ceiling-seated" : "chess-ceiling-old-camera", texture2D);
				float num4 = float.MaxValue;
				string text = "";
				string[][] array2 = new string[2][]
				{
					new string[2] { "d3", "e3" },
					new string[2] { "d6", "e6" }
				};
				foreach (string[] array3 in array2)
				{
					Color color = Patch(texture2D, cam, vis.transform.TransformPoint(ChessDims.Table.SquareCenter(Position.SquareOf(array3[0]))));
					Color color2 = Patch(texture2D, cam, vis.transform.TransformPoint(ChessDims.Table.SquareCenter(Position.SquareOf(array3[1]))));
					float b2 = (Mathf.Abs(color2.r - color.r) + Mathf.Abs(color2.g - color.g) + Mathf.Abs(color2.b - color.b)) / 3f;
					num4 = Mathf.Min(num4, b2);
					text = text + " " + array3[0] + "/" + array3[1] + " " + b2.ToString("F3");
				}
				UnityEngine.Object.Destroy(texture2D);
				float num6 = 1f;
				float num7 = 0f;
				float num8 = 1f;
				float num9 = 0f;
				float num10 = 0.7f;
				float[] array4 = new float[2]
				{
					0f - num10,
					num10
				};
				foreach (float x in array4)
				{
					float[] array5 = new float[2]
					{
						0f - num10,
						num10
					};
					foreach (float z in array5)
					{
						Vector3 vector = cam.WorldToViewportPoint(vis.transform.TransformPoint(new Vector3(x, 0.826f, z)));
						num6 = Mathf.Min(num6, vector.x);
						num7 = Mathf.Max(num7, vector.x);
						num8 = Mathf.Min(num8, vector.y);
						num9 = Mathf.Max(num9, vector.y);
					}
				}
				string text2 = "camera at " + camShip.y.ToString("F2") + " m (deck -0.50, ceiling tiles' floor level 1.50), " + ChessView.CeilingNote + "; light/dark square contrast" + text + "; board on screen x " + num6.ToString("F2") + ".." + num7.ToString("F2") + " y " + num8.ToString("F2") + ".." + num9.ToString("F2");
				if (fixOn)
				{
					after = num4;
					check("under a 2 m ceiling the chess camera stays below it and sees the board", camShip.y < 1.4f && num4 > 0.06f && num6 > 0.01f && num7 < ChessView.PanelLeft / (float)Screen.width && num8 > 0.01f && num9 < 0.99f, text2);
				}
				else
				{
					before = num4;
					note("ceiling: the old camera - " + text2);
				}
				ChessView.Leave();
				yield return Secs(0.8f);
			}
			ChessView.CeilingOff = false;
			check("... where the old camera went up through it (the measure tells the two apart)", before < after * 0.5f, "old camera contrast " + before.ToString("F3") + ", now " + after.ToString("F3"));
			yield return b.Dispose();
		}

		private static Color Patch(Texture2D tex, Camera cam, Vector3 world)
		{
			Vector3 vector = cam.WorldToScreenPoint(world);
			if (vector.z <= 0f)
			{
				return Color.black;
			}
			int num = Mathf.RoundToInt(vector.x * (float)tex.width / (float)Screen.width);
			int num2 = Mathf.RoundToInt(vector.y * (float)tex.height / (float)Screen.height);
			int num3 = Mathf.Max(2, tex.width / 400);
			Color clear = Color.clear;
			int num4 = 0;
			for (int i = num - num3; i <= num + num3; i++)
			{
				for (int j = num2 - num3; j <= num2 + num3; j++)
				{
					if (i >= 0 && j >= 0 && i < tex.width && j < tex.height)
					{
						clear += tex.GetPixel(i, j);
						num4++;
					}
				}
			}
			if (num4 <= 0)
			{
				return Color.black;
			}
			return clear / num4;
		}

		private static IEnumerator PersistSet(Action<string, bool, string> check, Action<string> note)
		{
			PartSettings s = TestBench.Part((PartSettings p) => p.id == 9400);
			TestBench b = null;
			yield return TestBench.Create(4, delegate(TestBench x)
			{
				b = x;
			}, -9f);
			Vector3 at = new Vector3(2f, -0.46f, 2f);
			ushort table = b.Place(s, at);
			yield return Secs(0.6f);
			PartContext partContext = new PartContext
			{
				ShipId = b.Ship.Id,
				PartId = table
			};
			b.Look(new Vector3(2f, -0.46f, 0.55f), at + new Vector3(0f, 0.8f, 0.3f));
			yield return Secs(0.4f);
			yield return PressF(check, "before leaving");
			yield return Secs(1f);
			ChessView.Click(Position.SquareOf("d2"));
			ChessView.Click(Position.SquareOf("d4"));
			yield return Secs(0.5f);
			yield return Ask(b.Ship, table, 1, "b");
			string[] array = new string[3] { "g8f6", "c2c4", "e7e6" };
			foreach (string text in array)
			{
				yield return Ask(b.Ship, table, 3, text);
			}
			yield return Secs(0.5f);
			ChessGame chessGame = Game(b.Ship, table);
			_expectFen = chessGame.Fen;
			_expectLast = chessGame.Last;
			_expectShip = b.Ship.Id;
			_expectTable = table;
			check("before leaving: four moves played, still seated at the table", chessGame.Last == "e7e6" && TestBench.Me().State.Type == PlayerStateType.InteractingWithGenericPart, chessGame.Fen + ", state " + StateOf(TestBench.Me()));
		}

		private static IEnumerator PersistCheck(Action<string, bool, string> check, Action<string> note)
		{
			if (_expectFen == null)
			{
				check("chess save: persist-set ran first", arg2: false, "no game was set up before the reload");
				yield break;
			}
			yield return Secs(1.5f);
			ShipsServerTracker shipsServerTracker = Svc.Get<ShipsServerTracker>();
			TrackedShipServer ship = null;
			StatefulPart part = null;
			foreach (TrackedShipServer ship2 in shipsServerTracker.Ships)
			{
				foreach (StatefulPart allStatefulPart in ship2.GetAllStatefulParts<BeaconState>())
				{
					if (allStatefulPart.Settings != null && allStatefulPart.Settings.id == 9400)
					{
						ship = ship2;
						part = allStatefulPart;
					}
				}
			}
			check("after leaving and loading the save, the table is still there", part != null, (part != null) ? ("ship " + ship.Id + " (was " + _expectShip + "), part " + part.Id + " (was " + _expectTable + ")") : "no chess table in the world");
			if (part == null)
			{
				yield break;
			}
			ChessGame chessGame = Game(ship, part.Id);
			TrackedPlayerServer me = TestBench.Me();
			check("... with the game exactly where it was left", chessGame.Fen == _expectFen && chessGame.Last == _expectLast, chessGame.Fen + " last " + chessGame.Last + " (expected " + _expectFen + " last " + _expectLast + ")");
			check("... you come back standing, and the seats you held are free again", me.State.Type == PlayerStateType.Walking && chessGame.White == 0 && chessGame.Black == 0 && !ChessView.Active, "state " + StateOf(me) + ", seats " + chessGame.White + "/" + chessGame.Black + ", view " + ChessView.Current);
			ChessTableVisual chessTableVisual = ChessView.VisualOf(new PartContext
			{
				ShipId = ship.Id,
				PartId = part.Id
			});
			check("... and the board shows it", chessTableVisual != null && chessTableVisual.PiecesOnBoard == 32 && chessTableVisual.PieceAt(Position.SquareOf("d4")) != null && chessTableVisual.PieceAt(Position.SquareOf("d2")) == null, (chessTableVisual == null) ? "no visual" : (chessTableVisual.PiecesOnBoard + " pieces, d4 " + (chessTableVisual.PieceAt(Position.SquareOf("d4")) != null) + ", d2 empty " + (chessTableVisual.PieceAt(Position.SquareOf("d2")) == null)));
			TestBench b = TestBench.For(ship);
			Vector3 localPosition = part.LocalPosition;
			b.Look(localPosition + part.LocalRotation * new Vector3(0f, 0f, -1.45f), localPosition + part.LocalRotation * new Vector3(0f, 0.8f, 0.3f));
			yield return Secs(0.5f);
			yield return PressF(check, "after the reload");
			yield return Secs(1f);
			if (Game(ship, part.Id).Knocked != 0L)
			{
				note("chess save: the reloaded deck dropped and knocked " + ChessServer.CountBits(Game(ship, part.Id).Knocked) + " piece(s) over; standing them up");
				yield return Ask(ship, part.Id, 7, "");
			}
			ChessView.Click(Position.SquareOf("b1"));
			ChessView.Click(Position.SquareOf("c3"));
			yield return Secs(0.6f);
			chessGame = Game(ship, part.Id);
			check("... sit down again and play on from there", chessGame.Last == "b1c3" && chessGame.White == me.Id, "last " + chessGame.Last + ", white " + chessGame.White + ", view " + ChessView.Current.ToString() + " - " + b.Where());
			yield return TestBench.Screen("chess-after-reload");
			ChessView.Leave();
			yield return Secs(0.5f);
			foreach (ushort item in ship.StatefulParts.Select((StatefulPart p) => p.Id).ToList())
			{
				ship.RemoveStatefulPart(item);
			}
			foreach (HullPartPosition item2 in ship.GetHullParts().Keys.ToList())
			{
				ship.RemoveHullPart(item2);
			}
		}
	}
}

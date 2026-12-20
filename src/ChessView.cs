using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Chess.Common;
using Managers.Interface.Services;
using Players.Interface.Model;
using Players.Interface.Services;
using Players.Services;
using Players.Visuals.Camera;
using Ships.Grid.Model;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.State;
using Ships.Services;
using UI.Common;
using UI.Interface.Model;
using UI.Interface.Services;
using UnityEngine;
using UnityEngine.InputSystem;
using WorldTracking.Interface.Values;

namespace Chess
{
	public static class ChessView
	{
		public enum Mode
		{
			None,
			White,
			Black,
			Watch
		}

		public class MenuToken : MonoBehaviour, IClosableMenu
		{
			private bool _othersOpen;

			public static int Closes;

			private void LateUpdate()
			{
				try
				{
					MenuTracker menuTracker = Menus();
					IList list = ((menuTracker != null) ? (Refl.Get(menuTracker, "_activeMenus") as IList) : null);
					bool othersOpen = false;
					if (list != null)
					{
						foreach (object item in list)
						{
							if (item != this && item is IClosableMenu)
							{
								othersOpen = true;
								break;
							}
						}
					}
					_othersOpen = othersOpen;
				}
				catch
				{
					_othersOpen = false;
				}
			}

			public void Close()
			{
				if (!_othersOpen && Active)
				{
					Closes++;
					Leave();
				}
			}
		}

		public static Mode Current = Mode.None;

		public static PartContext Table;

		public static string Message = "";

		public static int Selected = -1;

		public static int Hover = -1;

		private static Vector3 _watchDir = Vector3.back;

		private static Mode _endAtEntry = Mode.Watch;

		private static float _enterTime;

		private static Vector3 _fromPos;

		private static Quaternion _fromRot;

		private static GameObject _rig;

		private static Move? _pendingPromo;

		private static MenuToken _token;

		private static bool _entered;

		public static string Debug = "";

		private static ChessClockControl _hoverKey;

		private static readonly RaycastHit[] _hits = new RaycastHit[32];

		public static string LastClockAct = "";

		public const float EyeBack = 0.62f;

		public const float EyeUp = 1.3f;

		public const float AimBack = 0.08f;

		public const float CeilingThick = 0.2f;

		public static bool CeilingOff;

		public static string CeilingNote = "";

		private static float _clockLook;

		private static bool _hasClock;

		private static int _clockBase = 300;

		private static int _clockInc = 0;

		public static bool Active => Current != Mode.None;

		public static bool PanelOpen => ChessHud.Shown;

		public static float PanelLeft
		{
			get
			{
				if (!ChessHud.Shown)
				{
					return Screen.width;
				}
				return ChessHud.BoardSpace().xMax;
			}
		}

		public static float PanelRight
		{
			get
			{
				if (!ChessHud.Shown)
				{
					return 0f;
				}
				return ChessHud.BoardSpace().xMin;
			}
		}

		public static bool PausedNow
		{
			get
			{
				ChessTableVisual chessTableVisual = Visual();
				if (chessTableVisual != null && chessTableVisual.Game != null)
				{
					return chessTableVisual.Game.Paused;
				}
				return false;
			}
		}

		public static void Init()
		{
		}

		public static ChessTableVisual Visual()
		{
			return VisualOf(Table);
		}

		public static ChessTableVisual VisualOf(PartContext ctx)
		{
			ShipsClientTracker shipsClientTracker = Svc.Get<ShipsClientTracker>();
			if (shipsClientTracker == null || !shipsClientTracker.TryGetShipVisuals(ctx.ShipId, out var shipVisuals) || shipVisuals == null || !shipVisuals.TryGetFloatingPartVisual(ctx.PartId, out var partVisual) || partVisual == null || partVisual.GameObject == null)
			{
				return null;
			}
			return partVisual.GameObject.GetComponentInChildren<ChessTableVisual>(includeInactive: true);
		}

		public static Mode SideAt(Vector3 local, out Vector3 dir)
		{
			dir = new Vector3(local.x, 0f, local.z);
			if (dir.sqrMagnitude < 0.0001f)
			{
				dir = Vector3.back;
			}
			dir.Normalize();
			if (dir.z < -0.766f)
			{
				return Mode.White;
			}
			if (dir.z > 0.766f)
			{
				return Mode.Black;
			}
			return Mode.Watch;
		}

		public static void Enter(PartContext table)
		{
			ChessTableVisual chessTableVisual = VisualOf(table);
			Camera main = Camera.main;
			if (chessTableVisual == null || main == null)
			{
				return;
			}
			Vector3 dir;
			Mode mode = SideAt(chessTableVisual.transform.InverseTransformPoint(main.transform.position), out dir);
			Table = table;
			_watchDir = dir;
			_endAtEntry = mode;
			_entered = true;
			_fromPos = main.transform.position;
			_fromRot = main.transform.rotation;
			Message = "";
			ChessGame chessGame = chessTableVisual.Game ?? new ChessGame();
			uint num = MyId();
			if (mode != Mode.Watch)
			{
				uint num2 = ((mode == Mode.White) ? chessGame.White : chessGame.Black);
				if (num2 == 0 || num2 == num)
				{
					Send(1, (mode == Mode.White) ? "w" : "b");
					return;
				}
				Message = ((mode == Mode.White) ? "White" : "Black") + "'s seat is taken. You are watching.";
			}
			Send(8, "");
		}

		public static uint MyId()
		{
			PlayersClientTracker playersClientTracker = Svc.Get<PlayersClientTracker>();
			if (!(playersClientTracker != null) || playersClientTracker.LocalPlayer == null)
			{
				return 0u;
			}
			return playersClientTracker.LocalPlayer.Id;
		}

		public static void Leave()
		{
			Svc.Get<IShipInteractionNetworkService>()?.StopInteract();
		}

		public static ChessClockControl KeyUnderMouse()
		{
			Camera main = Camera.main;
			Mouse current = Mouse.current;
			if (main == null || current == null)
			{
				return null;
			}
			return KeyAlong(main.ScreenPointToRay(current.position.ReadValue()));
		}

		public static ChessClockControl KeyAlong(Ray ray)
		{
			int layerMask = (1 << LayerMask.NameToLayer("Default")) | (1 << LayerMask.NameToLayer("Ship")) | (1 << LayerMask.NameToLayer("Interactable"));
			int num = ClientScene.PhysicsScene.Raycast(ray.origin, ray.direction, _hits, 4f, layerMask, QueryTriggerInteraction.Collide);
			ChessClockControl chessClockControl = null;
			float num2 = float.MaxValue;
			float num3 = float.MaxValue;
			for (int i = 0; i < num; i++)
			{
				Collider collider = _hits[i].collider;
				if (collider == null)
				{
					continue;
				}
				ChessClockControl component = collider.GetComponent<ChessClockControl>();
				if (component != null)
				{
					if (_hits[i].distance < num2)
					{
						num2 = _hits[i].distance;
						chessClockControl = component;
					}
				}
				else if (!collider.CompareTag("Interactable") && _hits[i].distance < num3)
				{
					num3 = _hits[i].distance;
				}
			}
			if (!(chessClockControl != null) || !(num2 <= num3 + 0.002f))
			{
				return null;
			}
			return chessClockControl;
		}

		private static void HoverKey(ChessClockControl key)
		{
			if (key == _hoverKey)
			{
				return;
			}
			try
			{
				if (_hoverKey != null)
				{
					_hoverKey.DisableHover();
				}
			}
			catch
			{
			}
			_hoverKey = key;
			try
			{
				if (key != null)
				{
					key.EnableHover();
				}
			}
			catch
			{
			}
		}

		public static void ClockAct(PartContext clock, string action)
		{
			if (string.IsNullOrEmpty(action))
			{
				return;
			}
			if (action == "a" || action == "b")
			{
				ChessClockVisual chessClockVisual = ClockVisualOf(clock);
				if (chessClockVisual != null)
				{
					chessClockVisual.PressFx(action[0]);
				}
			}
			if (!ChessMod.Net.ToServer(new ChessMsg
			{
				Kind = 12,
				Ship = clock.ShipId,
				Part = clock.PartId,
				Text = action
			}))
			{
				Say("Not connected.");
			}
			LastClockAct = action;
		}

		public static ChessClockVisual ClockVisualOf(PartContext ctx)
		{
			ShipsClientTracker shipsClientTracker = Svc.Get<ShipsClientTracker>();
			if (shipsClientTracker == null || !shipsClientTracker.TryGetShipVisuals(ctx.ShipId, out var shipVisuals) || shipVisuals == null || !shipVisuals.TryGetFloatingPartVisual(ctx.PartId, out var partVisual) || partVisual == null || partVisual.GameObject == null)
			{
				return null;
			}
			return partVisual.GameObject.GetComponentInChildren<ChessClockVisual>(includeInactive: true);
		}

		public static void Send(byte kind, string text)
		{
			if (!ChessMod.Net.ToServer(new ChessMsg
			{
				Kind = kind,
				Ship = Table.ShipId,
				Part = Table.PartId,
				Text = (text ?? "")
			}))
			{
				Say("Not connected.");
			}
		}

		public static void OnReply(ChessMsg m)
		{
			if (!string.IsNullOrEmpty(m.Text))
			{
				Say(m.Text);
			}
		}

		public static void Say(string text)
		{
			Message = text ?? "";
			if (Message.Length == 0)
			{
				return;
			}
			if (Active)
			{
				if (ChessHud.Instance != null)
				{
					ChessHud.Instance.Message(Message);
				}
			}
			else
			{
				ChessHud.Note(Message);
			}
		}

		public static bool Paused()
		{
			return Svc.Get<IPlayerPauseStateProxy>()?.IsPaused ?? false;
		}

		public static bool AtTable(out PartContext table)
		{
			table = default(PartContext);
			PlayersClientTracker playersClientTracker = Svc.Get<PlayersClientTracker>();
			if (playersClientTracker == null || playersClientTracker.LocalPlayer == null)
			{
				return false;
			}
			PlayerState state = playersClientTracker.LocalPlayer.State;
			if (state.Type != PlayerStateType.InteractingWithGenericPart)
			{
				return false;
			}
			table = new PartContext
			{
				ShipId = state.EntityId,
				PartId = state.PartId
			};
			return VisualOf(table) != null;
		}

		public static void Update()
		{
			if (!AtTable(out var table))
			{
				if (Active)
				{
					Stop();
				}
				ChessHud.TickAlone();
				return;
			}
			if (!Active || table.ShipId != Table.ShipId || table.PartId != Table.PartId)
			{
				Start(table);
			}
			ChessTableVisual chessTableVisual = Visual();
			ChessGame chessGame = chessTableVisual.Game ?? new ChessGame();
			uint num = MyId();
			Mode mode = ((chessGame.White != num || chessGame.Black != num) ? ((chessGame.White == num) ? Mode.White : ((chessGame.Black == num) ? Mode.Black : Mode.Watch)) : ((_endAtEntry != Mode.Black) ? Mode.White : Mode.Black));
			if (mode != Current)
			{
				if (mode == Mode.Watch && Current != Mode.Watch)
				{
					_watchDir = ((Current == Mode.Black) ? Vector3.forward : Vector3.back);
				}
				Current = mode;
				Camera main = Camera.main;
				if (main != null)
				{
					_fromPos = main.transform.position;
					_fromRot = main.transform.rotation;
				}
				_enterTime = Time.time;
			}
			bool num2 = Paused();
			if (num2)
			{
				ChessHud.Hide();
			}
			else
			{
				int baseSec;
				int incSec;
				bool hasClock = ClockSettingHere(out baseSec, out incSec);
				ChessHud.Get().Refresh(chessGame, num, Current, _pendingPromo.HasValue, baseSec, incSec, hasClock);
			}
			Mouse current = Mouse.current;
			bool flag = current != null && ChessHud.Over(current.position.ReadValue());
			ChessClockControl chessClockControl = ((num2 || flag) ? null : KeyUnderMouse());
			HoverKey(chessClockControl);
			Hover = ((num2 || flag || chessClockControl != null) ? (-1) : PointedSquare(chessTableVisual));
			if (!num2 && current != null && current.leftButton.wasPressedThisFrame && !flag)
			{
				if (chessClockControl != null)
				{
					ClockAct(chessClockControl.Context, chessClockControl.Action);
				}
				else
				{
					Click(Hover);
				}
			}
			IEnumerable<int> targets = null;
			if (Selected >= 0)
			{
				targets = (chessGame.Free ? new List<int>() : (from m in chessGame.Pos().Legal()
					where m.From == Selected
					select m).Select((Func<Move, int>)((Move m) => m.To)).Distinct().ToList());
			}
			chessTableVisual.ShowMarks(Selected, targets, Hover);
		}

		private static void Start(PartContext at)
		{
			if (Active)
			{
				Stop();
			}
			if (!_entered || at.ShipId != Table.ShipId || at.PartId != Table.PartId)
			{
				Table = at;
				Camera main = Camera.main;
				ChessTableVisual chessTableVisual = Visual();
				if (main != null && chessTableVisual != null)
				{
					_endAtEntry = SideAt(chessTableVisual.transform.InverseTransformPoint(main.transform.position), out _watchDir);
					_fromPos = main.transform.position;
					_fromRot = main.transform.rotation;
				}
			}
			_entered = false;
			Current = Mode.Watch;
			_enterTime = Time.time;
			Selected = -1;
			Hover = -1;
			_pendingPromo = null;
			HideRig(hide: true);
			if (_token == null)
			{
				GameObject gameObject = new GameObject("ChessViewMenuToken");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				_token = gameObject.AddComponent<MenuToken>();
			}
			Menus()?.TrackMenu(_token);
			ChessHud chessHud = ChessHud.Get();
			if (Message.Length > 0)
			{
				chessHud.Message(Message);
			}
		}

		private static void Stop()
		{
			HoverKey(null);
			ChessTableVisual chessTableVisual = Visual();
			if (chessTableVisual != null)
			{
				chessTableVisual.ShowMarks(-1, null, -1);
			}
			Current = Mode.None;
			Selected = -1;
			Hover = -1;
			_pendingPromo = null;
			HideRig(hide: false);
			ChessHud.Hide();
			if (_token != null)
			{
				Menus()?.UntrackMenu(_token);
			}
		}

		public static void Reset()
		{
			Current = Mode.None;
			Selected = -1;
			Hover = -1;
			_pendingPromo = null;
			_entered = false;
			_rig = null;
			ChessHud.Hide();
			HudLook.Forget();
		}

		private static MenuTracker Menus()
		{
			MenuTracker menuTracker = Svc.Get<IClosableMenuService>() as MenuTracker;
			if (!(menuTracker != null))
			{
				return UnityEngine.Object.FindFirstObjectByType<MenuTracker>();
			}
			return menuTracker;
		}

		private static void HideRig(bool hide)
		{
			try
			{
				if (_rig == null)
				{
					PlayerCamera playerCamera = UnityEngine.Object.FindFirstObjectByType<PlayerCamera>();
					if (playerCamera != null)
					{
						Transform[] componentsInChildren = playerCamera.GetComponentsInChildren<Transform>(includeInactive: true);
						foreach (Transform transform in componentsInChildren)
						{
							if (transform.name == "PlayerRig")
							{
								_rig = transform.gameObject;
								break;
							}
						}
					}
				}
				if (_rig != null)
				{
					_rig.SetActive(!hide);
				}
			}
			catch
			{
			}
		}

		public static void Seat(Vector3 back, ChessDims d, out Vector3 eye, out Vector3 look)
		{
			Vector3 vector = new Vector3(0f, d.BoardY, 0f);
			eye = vector + (back * 0.62f + Vector3.up * 1.3f) * d.View;
			look = vector + back * 0.08f * d.View;
		}

		public static bool CameraPose(out Vector3 pos, out Quaternion rot)
		{
			pos = Vector3.zero;
			rot = Quaternion.identity;
			ChessTableVisual chessTableVisual = (Active ? Visual() : null);
			if (chessTableVisual == null)
			{
				return false;
			}
			Transform transform = chessTableVisual.transform;
			Vector3 back = ((Current == Mode.White) ? Vector3.back : ((Current == Mode.Black) ? Vector3.forward : _watchDir));
			Seat(back, chessTableVisual.Dims, out var eye, out var look);
			if (!CeilingOff)
			{
				eye = UnderCeiling(chessTableVisual, eye, look, back);
			}
			Vector3 vector = transform.TransformPoint(eye);
			Quaternion b = Quaternion.LookRotation(transform.TransformPoint(look) - vector, transform.up);
			float num = Mathf.Clamp01((Time.time - _enterTime) / 0.5f);
			Debug = "mode " + Current.ToString() + " k " + num.ToString("F2") + " eye " + eye.ToString("F2") + " look " + look.ToString("F2");
			num = num * num * (3f - 2f * num);
			pos = Vector3.Lerp(_fromPos, vector, num);
			rot = Quaternion.Slerp(_fromRot, b, num);
			return true;
		}

		public static Vector3 UnderCeiling(ChessTableVisual v, Vector3 eye, Vector3 look, Vector3 back)
		{
			CeilingNote = "";
			ShipsClientTracker shipsClientTracker = Svc.Get<ShipsClientTracker>();
			IShipStateRead ship = null;
			Transform shipT = null;
			if ((shipsClientTracker == null || !shipsClientTracker.TryGetShip(Table.ShipId, out ship) || ship == null || !shipsClientTracker.TryGetShipVisualTransform(Table.ShipId, out shipT) || shipT == null) && !v.TryShip(out ship, out shipT))
			{
				CeilingNote = "no ship found";
				return eye;
			}
			Transform transform = v.transform;
			if (Vector3.Dot(shipT.up, transform.up) < 0.98f)
			{
				CeilingNote = "set not level with the ship";
				return eye;
			}
			Camera main = Camera.main;
			float num = ((main != null) ? main.nearClipPlane : 0.1f);
			float num2 = ((main != null) ? main.fieldOfView : 60f);
			float num3 = ((main != null) ? main.aspect : 1.78f);
			float num4 = num * Mathf.Tan(num2 * 0.5f * (MathF.PI / 180f));
			float num5 = Mathf.Sqrt(num * num + num4 * num4 * (1f + num3 * num3)) + 0.03f;
			float magnitude = (eye - look).magnitude;
			for (int i = 0; i < 3; i++)
			{
				float num6 = CeilingAbove(ship, shipT, transform, look, eye, num5);
				if (float.IsInfinity(num6))
				{
					if (i == 0)
					{
						CeilingNote = "open above";
					}
					return eye;
				}
				float num7 = num6 - num5;
				if (eye.y <= num7 + 0.001f)
				{
					if (i == 0)
					{
						CeilingNote = "ceiling " + num6.ToString("F2") + " (eye " + eye.y.ToString("F2") + ") - clear";
					}
					return eye;
				}
				float num8 = Mathf.Max(num7 - look.y, 0.12f * v.Dims.View);
				float num9 = Mathf.Sqrt(Mathf.Max(0f, magnitude * magnitude - num8 * num8));
				eye = look + back * num9 + Vector3.up * num8;
				CeilingNote = "ceiling " + num6.ToString("F2") + ": eye lowered to " + eye.y.ToString("F2") + ", " + num9.ToString("F2") + " back";
			}
			return eye;
		}

		public static float CeilingAbove(IShipStateRead ship, Transform shipT, Transform t, Vector3 look, Vector3 eye, float margin)
		{
			float num = float.PositiveInfinity;
			HashSet<Vector2Int> hashSet = new HashSet<Vector2Int>();
			List<Vector3> list = new List<Vector3>();
			for (int i = 0; i <= 8; i++)
			{
				list.Add(Vector3.Lerp(look, eye, (float)i / 8f));
			}
			Vector3[] array = new Vector3[4]
			{
				Vector3.right,
				Vector3.left,
				Vector3.forward,
				Vector3.back
			};
			foreach (Vector3 vector in array)
			{
				list.Add(eye + vector * margin);
			}
			int num2 = Mathf.FloorToInt(shipT.InverseTransformPoint(t.TransformPoint(look)).y + 0.5f) + 1;
			foreach (Vector3 item2 in list)
			{
				Vector3 vector2 = shipT.InverseTransformPoint(t.TransformPoint(item2));
				Vector2Int item = new Vector2Int(Mathf.RoundToInt(vector2.x), Mathf.RoundToInt(vector2.z));
				if (!hashSet.Add(item))
				{
					continue;
				}
				for (int k = num2; k <= num2 + 4; k++)
				{
					ShipVoxel voxel = ship.GetVoxel(new Vector3Int(item.x, k, item.y));
					if (voxel != null && voxel.Floor.HasValue)
					{
						Vector3 position = shipT.TransformPoint(new Vector3(vector2.x, (float)k - 0.5f - 0.2f, vector2.z));
						num = Mathf.Min(num, t.InverseTransformPoint(position).y);
						break;
					}
				}
			}
			return num;
		}

		public static int PointedSquare(ChessTableVisual v)
		{
			Camera main = Camera.main;
			Mouse current = Mouse.current;
			if (main == null || current == null)
			{
				return -1;
			}
			return SquareUnder(v, main.ScreenPointToRay(current.position.ReadValue()));
		}

		public static int SquareUnder(ChessTableVisual v, Ray ray)
		{
			Transform transform = v.transform;
			if (!new Plane(transform.up, transform.TransformPoint(new Vector3(0f, v.Dims.BoardY, 0f))).Raycast(ray, out float enter))
			{
				return -1;
			}
			return v.Dims.SquareAt(transform.InverseTransformPoint(ray.GetPoint(enter)));
		}

		public static void Click(int sq)
		{
			ChessTableVisual chessTableVisual = Visual();
			if (chessTableVisual == null || sq < 0)
			{
				return;
			}
			ChessGame chessGame = chessTableVisual.Game ?? new ChessGame();
			if (Current != Mode.White && Current != Mode.Black)
			{
				Say("You are watching. Take a free seat to play.");
				return;
			}
			Position position = chessGame.Pos();
			uint num = MyId();
			if (chessGame.Free)
			{
				if (Selected < 0 || Selected == sq)
				{
					Selected = ((position.Sq[sq] != 0 && Selected != sq) ? sq : (-1));
					Message = "";
				}
				else
				{
					Send(3, Position.SquareName(Selected) + Position.SquareName(sq));
					Selected = -1;
				}
				return;
			}
			if (chessGame.Over)
			{
				Say(chessGame.StatusText());
				return;
			}
			bool flag = (position.WhiteToMove && chessGame.White == num) || (!position.WhiteToMove && chessGame.Black == num);
			sbyte b = position.Sq[sq];
			bool flag2 = b != 0 && b > 0 == position.WhiteToMove;
			if (Selected < 0 || flag2)
			{
				if (!flag)
				{
					Say("Wait for your move.");
					Selected = -1;
				}
				else if (!flag2)
				{
					Selected = -1;
				}
				else
				{
					Selected = sq;
					Message = "";
				}
				return;
			}
			List<Move> list = (from m in position.Legal()
				where m.From == Selected && m.To == sq
				select m).ToList();
			Selected = -1;
			if (list.Count == 0)
			{
				Say("That piece can't go there.");
			}
			else if (list.Count > 1)
			{
				_pendingPromo = list[0];
			}
			else
			{
				Send(3, list[0].Uci());
			}
		}

		public static void Promote(int piece)
		{
			if (_pendingPromo.HasValue)
			{
				ChessTableVisual chessTableVisual = Visual();
				ChessGame chessGame = ((chessTableVisual != null && chessTableVisual.Game != null) ? chessTableVisual.Game : new ChessGame());
				Move value = _pendingPromo.Value;
				value.Promo = (sbyte)(chessGame.Pos().WhiteToMove ? piece : (-piece));
				Send(3, value.Uci());
				_pendingPromo = null;
			}
		}

		public static void SitAs(bool white)
		{
			_endAtEntry = (white ? Mode.White : Mode.Black);
			Send(1, white ? "w" : "b");
		}

		public static void AlsoOther()
		{
			ChessTableVisual chessTableVisual = Visual();
			ChessGame chessGame = ((chessTableVisual != null && chessTableVisual.Game != null) ? chessTableVisual.Game : new ChessGame());
			Send(1, (chessGame.White == MyId()) ? "b" : "w");
		}

		public static void ToggleFree()
		{
			ChessTableVisual chessTableVisual = Visual();
			ChessGame chessGame = ((chessTableVisual != null && chessTableVisual.Game != null) ? chessTableVisual.Game : new ChessGame());
			Send(9, chessGame.Free ? "0" : "1");
		}

		public static void SetClock(int baseSec, int incSec)
		{
			if (ClockSettingHere(out var baseSec2, out var incSec2))
			{
				Send(10, ((baseSec >= 0) ? baseSec : baseSec2) + ":" + ((incSec >= 0) ? incSec : incSec2));
			}
		}

		public static bool ClockSettingHere(out int baseSec, out int incSec)
		{
			if (Time.unscaledTime >= _clockLook)
			{
				_clockLook = Time.unscaledTime + 0.5f;
				_hasClock = false;
				ShipsClientTracker shipsClientTracker = Svc.Get<ShipsClientTracker>();
				if (shipsClientTracker != null && shipsClientTracker.TryGetShip(Table.ShipId, out IShipStateRead ship) && ship != null && ship.TryGetStatefulPart(Table.PartId, out var part) && part.Settings != null)
				{
					StatefulPart statefulPart = ChessLink.ClockFor(ship, part);
					if (statefulPart != null)
					{
						_hasClock = true;
						ClockSetting.Decode((statefulPart.State as BeaconState)?.Name, out _clockBase, out _clockInc);
					}
				}
			}
			baseSec = _clockBase;
			incSec = _clockInc;
			return _hasClock;
		}

		public static void OnGUI()
		{
		}

		public static bool CameraPrefix(PlayerCamerasUpdater __instance)
		{
			if (!CameraPose(out var pos, out var rot))
			{
				return true;
			}
			try
			{
				Refl.Call(Refl.Get(__instance, "_camera"), "UpdateCamera", pos, rot);
				Refl.Call(Refl.Get(__instance, "_distantCamera"), "UpdateCamera", pos, rot);
				return false;
			}
			catch
			{
				return true;
			}
		}
	}
}

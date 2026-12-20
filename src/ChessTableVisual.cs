using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Common;
using Ships;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Interface.Model.State;
using Ships.Parts.Common;
using Ships.Services;
using TMPro;
using UnityEngine;

namespace Chess
{
	public class ChessTableVisual : DefaultShipPartVisuals
	{
		private class Piece
		{
			public GameObject Go;

			public int Code;

			public int Sq;

			public Vector3 From;

			public Vector3 To;

			public float T0;

			public float Dur;

			public bool Lift;

			public Quaternion RotFrom;

			public Quaternion RotTo;

			public bool DieAtEnd;

			public Loose Loose;

			public Rock Rock;

			public readonly Body Body = new Body();
		}

		private class Loose
		{
			public Vector3 Home;

			public Vector3 Fall;

			public Quaternion Facing;

			public float BaseR;

			public float Rest;

			public float Angle;

			public float Spin;

			public bool Started;

			public bool Down;

			public float WaitUntil;

			public int Bounces;

			public Quaternion Lie;

			public Vector3 C;

			public Vector3 Vel;

			public float Yaw;

			public float Omega;

			public float Roll;

			public float Mass;

			public float Inertia;

			public float Mid;

			public float Apex;
		}

		private class Rock
		{
			public Vector3 Dir;

			public float Angle;

			public float Rate;
		}

		public ChessGame Game;

		public ChessDims Dims = ChessDims.Table;

		public static readonly HashSet<ChessTableVisual> All = new HashSet<ChessTableVisual>();

		private readonly Dictionary<int, Piece> _board = new Dictionary<int, Piece>();

		private readonly List<Piece> _flying = new List<Piece>();

		private readonly List<GameObject> _tray = new List<GameObject>();

		private readonly List<Body> _trayBodies = new List<Body>();

		private Transform _root;

		private Transform _marks;

		private Material _mat;

		private Vector3 _lastPos;

		private Vector3 _lastVel;

		private Vector3 _accel;

		private bool _hasLast;

		private uint _clockShipId;

		private IShipStateRead _clockShip;

		private ushort _boardPartId;

		private float _nextBoardLocate;

		private Transform _win;

		private TextMeshPro _winText;

		private GameObject _crownW;

		private GameObject _crownB;

		public char WinShown = '-';

		public string WinText = "";

		private readonly List<Piece> _lying = new List<Piece>();

		private readonly List<Piece> _tipping = new List<Piece>();

		private readonly Body _probe = new Body();

		private int _quiet;

		public int Contacts;

		public int Dominoes;

		private readonly Dictionary<object, float> _gapNow = new Dictionary<object, float>();

		public const float MaxRock = 10f;

		public Vector3 PlaneForce;

		public float Press = 9.8f;

		public bool FromMomentum;

		private Transform _rootT;

		private Transform _shipT;

		private uint _rootId;

		private uint _shipId;

		private float _nextFind;

		private static readonly int[] StartCount = new int[7] { 0, 8, 2, 2, 2, 1, 1 };

		private readonly List<GameObject> _markObjs = new List<GameObject>();

		private static readonly Dictionary<float, Mesh> _discs = new Dictionary<float, Mesh>();

		private static readonly Dictionary<float, Mesh> _squares = new Dictionary<float, Mesh>();

		private float Slop => 0.0003f * Dims.PieceScale;

		public int Rocking => _board.Values.Count((Piece p) => p.Rock != null);

		public float MostRock
		{
			get
			{
				float num = 0f;
				foreach (Piece value in _board.Values)
				{
					if (value.Rock != null)
					{
						num = Mathf.Max(num, value.Rock.Angle);
					}
				}
				return num;
			}
		}

		public int LooseCount => _board.Values.Count((Piece p) => p.Loose != null);

		public int LyingCount => _board.Values.Count((Piece p) => p.Loose != null && p.Loose.Down);

		public int LeaningCount => _board.Values.Count((Piece p) => p.Loose != null && !p.Loose.Down && p.Loose.Started && p.Loose.Angle > 1f);

		public bool Animating
		{
			get
			{
				if (_flying.Count <= 0)
				{
					return _board.Values.Any((Piece p) => p.Loose != null && !p.Loose.Down && (!p.Loose.Started || p.Loose.Spin != 0f));
				}
				return true;
			}
		}

		public int PiecesOnBoard => _board.Count;

		public int PiecesInTray => _tray.Count((GameObject g) => g != null);

		public override void SetNetworkState(IStatefulPartState state)
		{
			Apply(state, animate: false);
		}

		public override void ReactToNetworkStateChange(StatefulPartStateChangeEvent change)
		{
			Apply(change.NewState, animate: true);
		}

		private void OnEnable()
		{
			All.Add(this);
			_clockShip = null;
			_nextBoardLocate = 0f;
		}

		private void OnDisable()
		{
			All.Remove(this);
		}

		private void Ensure()
		{
			if (_root != null)
			{
				return;
			}
			foreach (Transform item in base.transform.Cast<Transform>().ToList())
			{
				if ((item.name == "Pieces" || item.name == "Marks" || item.name == "WinMark") && item != _win)
				{
					item.gameObject.SetActive(value: false);
					UnityEngine.Object.Destroy(item.gameObject);
				}
			}
			Dims = ChessDims.OfKind(ChessModels.KindOf(base.transform));
			_root = new GameObject("Pieces").transform;
			_root.SetParent(base.transform, worldPositionStays: false);
			_marks = new GameObject("Marks").transform;
			_marks.SetParent(base.transform, worldPositionStays: false);
			_mat = ChessModels.Mat();
		}

		private void Apply(IStatefulPartState state, bool animate)
		{
			BeaconState beaconState = state as BeaconState;
			if (!(beaconState == null))
			{
				if (!ChessGame.TryDecode(beaconState.Name, out var g))
				{
					g = new ChessGame();
				}
				g.ClockSource = OwnClock;
				ChessGame game = Game;
				Game = g;
				Ensure();
				Layout(game, animate && game != null);
				ShowWinner();
			}
		}

		public bool Where(out uint shipId, out IShipStateRead ship, out ushort partId)
		{
			if (_clockShip == null && Time.unscaledTime >= _nextBoardLocate)
			{
				_nextBoardLocate = Time.unscaledTime + 1f;
				if (ChessLink.Locate(this, ChessParts.IsBoard, out _clockShipId, out _clockShip, out var part))
				{
					_boardPartId = part.Id;
				}
				else
				{
					_clockShip = null;
				}
			}
			shipId = _clockShipId;
			ship = _clockShip;
			partId = _boardPartId;
			return _clockShip != null;
		}

		private ClockState OwnClock()
		{
			if (Game == null || Game.ClockPart == 0 || !Where(out var shipId, out var ship, out var partId))
			{
				return null;
			}
			if (!ship.TryGetStatefulPart(partId, out var part) || !ship.TryGetStatefulPart(Game.ClockPart, out var part2) || part2.Settings == null || part2.Settings.id != 9403)
			{
				if (!ship.TryGetStatefulPart(partId, out part))
				{
					_clockShip = null;
				}
				return null;
			}
			return ClockRead.Of(shipId, part2, part);
		}

		public static char Winner(ChessGame g)
		{
			switch (g.Status)
			{
			case "M1":
			case "R1":
			case "T1":
				return 'w';
			case "M0":
			case "R0":
			case "T0":
				return 'b';
			default:
				return '-';
			}
		}

		private void ShowWinner()
		{
			char c = ((Game != null) ? Winner(Game) : '-');
			if (c == '-')
			{
				if (_win != null && _win.gameObject.activeSelf)
				{
					_win.gameObject.SetActive(value: false);
				}
				WinShown = '-';
				WinText = "";
				return;
			}
			if (_win == null)
			{
				BuildWinMark();
			}
			string text = ((c == 'w') ? Game.WhiteName : Game.BlackName);
			if (string.IsNullOrEmpty(text))
			{
				text = ((c == 'w') ? "White" : "Black");
			}
			string text2 = text + " won!";
			_winText.text = text2;
			_winText.color = ((c == 'w') ? new Color(0.97f, 0.95f, 0.9f) : new Color(0.08f, 0.08f, 0.1f));
			_winText.outlineColor = ((c == 'w') ? new Color32(20, 20, 24, byte.MaxValue) : new Color32(240, 238, 230, byte.MaxValue));
			_crownW.SetActive(c == 'w');
			_crownB.SetActive(c == 'b');
			_win.gameObject.SetActive(value: true);
			WinShown = c;
			WinText = text2;
			TurnWinMark();
		}

		private void BuildWinMark()
		{
			_win = new GameObject("WinMark").transform;
			_win.SetParent(base.transform, worldPositionStays: false);
			_win.localPosition = new Vector3(0f, Dims.BoardY + 0.0012f, 0f);
			float num = Dims.Square * 1.6f;
			_crownW = ChessModels.Crown(_win, "CrownWhite", Palette.Light, Palette.Dark, num, ChessModels.Mat());
			_crownB = ChessModels.Crown(_win, "CrownBlack", Palette.Dark, Palette.Light, num, ChessModels.Mat());
			Transform obj = _crownW.transform;
			Vector3 localPosition = (_crownB.transform.localPosition = new Vector3(0f, 0f, -0.55f * num));
			obj.localPosition = localPosition;
			_winText = PartKit.Text(_win, "WinText", new Vector3(0f, 0.002f, 1.05f * num), Quaternion.Euler(90f, 0f, 0f), 0.55f * Dims.View, Color.white);
			_winText.rectTransform.sizeDelta = new Vector2(Dims.Square * 7.6f, Dims.Square * 1.2f);
			_winText.enableWordWrapping = false;
			_winText.enableAutoSizing = true;
			_winText.fontSizeMin = 0.25f * Dims.View;
			_winText.fontSizeMax = 0.55f * Dims.View;
			_winText.fontStyle = FontStyles.Bold;
			_winText.outlineWidth = 0.28f;
		}

		private void TurnWinMark()
		{
			Camera main = Camera.main;
			if (!(_win == null) && !(main == null))
			{
				Quaternion quaternion = ((base.transform.InverseTransformPoint(main.transform.position).z > 0f) ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity);
				if (_win.localRotation != quaternion)
				{
					_win.localRotation = quaternion;
				}
			}
		}

		private GameObject Make(int code)
		{
			GameObject obj = new GameObject("Piece" + code);
			obj.transform.SetParent(_root, worldPositionStays: false);
			obj.AddComponent<MeshFilter>().sharedMesh = ChessModels.PieceMesh(code);
			obj.AddComponent<MeshRenderer>().sharedMaterial = _mat;
			obj.transform.localScale = Vector3.one * Dims.PieceScale;
			return obj;
		}

		private Quaternion Facing(int code)
		{
			return ChessPhysics.Facing(code);
		}

		private void Layout(ChessGame prev, bool animate)
		{
			Position position = Game.Pos();
			float time = Time.time;
			_quiet = 0;
			if (animate && Game.Last.Length >= 4 && (Game.Last != prev.Last || Game.Seq != prev.Seq) && Game.Seq > prev.Seq && Game.Fen != prev.Fen)
			{
				int num = Position.SquareOf(Game.Last.Substring(0, 2));
				int num2 = Position.SquareOf(Game.Last.Substring(2, 2));
				if (_board.TryGetValue(num, out var value))
				{
					_board.Remove(num);
					int key = num2;
					if (!_board.TryGetValue(key, out var value2) && Math.Abs(value.Code) == 1 && Position.File(num) != Position.File(num2))
					{
						key = num2 - 8 * Math.Sign(value.Code);
						_board.TryGetValue(key, out value2);
					}
					if (value2 != null)
					{
						_board.Remove(key);
						value2.Loose = null;
						value2.Rock = null;
						Fly(value2, Dims.TraySpot(value2.Code, CountTray(value2.Code > 0)), 0.5f, lift: true, time + 0.15f, value2.Go.transform.localRotation, Facing(value2.Code), die: true);
					}
					value.Loose = null;
					value.Rock = null;
					Fly(value, Dims.SquareCenter(num2), 0.45f, lift: true, time, value.Go.transform.localRotation, Facing(value.Code));
					_board[num2] = value;
					if (Math.Abs(value.Code) == 6 && Math.Abs(num2 - num) == 2)
					{
						int key2 = ((num2 > num) ? (num + 3) : (num - 4));
						int num3 = ((num2 > num) ? (num + 1) : (num - 1));
						if (_board.TryGetValue(key2, out var value3))
						{
							_board.Remove(key2);
							value3.Loose = null;
							value3.Rock = null;
							Fly(value3, Dims.SquareCenter(num3), 0.45f, lift: true, time + 0.2f, value3.Go.transform.localRotation, Facing(value3.Code));
							_board[num3] = value3;
						}
					}
				}
			}
			List<int> list = new List<int>();
			for (int i = 0; i < 64; i++)
			{
				int num4 = position.Sq[i];
				_board.TryGetValue(i, out var value4);
				if (num4 == 0)
				{
					if (value4 != null)
					{
						UnityEngine.Object.Destroy(value4.Go);
						_board.Remove(i);
					}
					continue;
				}
				if (value4 != null && value4.Code != num4)
				{
					value4.Code = num4;
					value4.Go.GetComponent<MeshFilter>().sharedMesh = ChessModels.PieceMesh(num4);
				}
				if (value4 == null)
				{
					value4 = new Piece
					{
						Go = Make(num4),
						Code = num4
					};
					_board[i] = value4;
					value4.Go.transform.localPosition = Dims.SquareCenter(i);
					value4.Go.transform.localRotation = Facing(num4);
				}
				value4.Sq = i;
				if ((Game.Knocked & (ulong)(1L << i)) != 0)
				{
					if (value4.Loose == null)
					{
						_flying.Remove(value4);
						value4.Rock = null;
						value4.Loose = NewLoose(value4, i, animate);
						list.Add(i);
					}
					continue;
				}
				bool flag = value4.Loose != null;
				value4.Loose = null;
				Vector3 vector = Dims.SquareCenter(i);
				Quaternion quaternion = Facing(num4);
				if (_flying.Contains(value4))
				{
					value4.To = vector;
					value4.RotTo = quaternion;
				}
				else if ((value4.Go.transform.localPosition - vector).sqrMagnitude > 1E-06f || Quaternion.Angle(value4.Go.transform.localRotation, quaternion) > 0.5f)
				{
					value4.Rock = null;
					if (animate || flag)
					{
						Fly(value4, vector, flag ? 0.5f : 0.35f, flag, time, value4.Go.transform.localRotation, quaternion);
						continue;
					}
					value4.Go.transform.localPosition = vector;
					value4.Go.transform.localRotation = quaternion;
				}
			}
			if (animate && list.Count > 0)
			{
				ulong num5 = 0uL;
				foreach (int item in list)
				{
					num5 |= (ulong)(1L << item);
				}
				foreach (int item2 in list)
				{
					float high;
					float angle;
					int num6 = ChessPhysics.FirstHit(Dims, position.Sq, Game.Knocked & ~num5, item2, _board[item2].Loose.Fall, out high, out angle);
					if (num6 >= 0 && (num5 & (ulong)(1L << num6)) != 0L && _board.TryGetValue(num6, out var value5) && value5.Loose != null)
					{
						value5.Loose.Started = false;
						value5.Loose.WaitUntil = time + 1.5f;
					}
				}
			}
			if (!animate)
			{
				RebuildTray();
			}
			else
			{
				Invoke("RebuildTray", 0.8f);
			}
		}

		private Loose NewLoose(Piece p, int sq, bool animate)
		{
			float pieceScale = Dims.PieceScale;
			float num = Dims.Height(p.Code);
			Loose loose = new Loose
			{
				Home = Dims.SquareCenter(sq),
				Fall = ChessPhysics.FallDir(Game.KnockDir, sq),
				Facing = Facing(p.Code),
				Started = true
			};
			loose.BaseR = ChessPhysics.BaseRadius(p.Code) * pieceScale;
			loose.Rest = ChessPhysics.RestAngle(p.Code, loose.Fall, loose.Facing);
			loose.Spin = (150f + (float)(sq % 5) * 18f) / Mathf.Sqrt(pieceScale);
			loose.Mass = ChessPhysics.Mass(p.Code);
			loose.Mid = num * 0.38f;
			loose.Inertia = loose.Mass * (num * num / 12f + loose.BaseR * loose.BaseR / 4f);
			float num2 = (loose.Rest - 90f) * (MathF.PI / 180f);
			loose.Apex = ((Math.Abs(p.Code) != 2 && num2 > 0.01f) ? (loose.BaseR / Mathf.Tan(num2)) : 0f);
			p.Loose = loose;
			if (!animate)
			{
				Land(p, loose, 0f);
			}
			else
			{
				p.Go.transform.localPosition = loose.Home;
				p.Go.transform.localRotation = loose.Facing;
			}
			return loose;
		}

		private void Fly(Piece p, Vector3 to, float dur, bool lift, float t0, Quaternion rotFrom, Quaternion rotTo, bool die = false)
		{
			p.From = p.Go.transform.localPosition;
			p.To = to;
			p.Dur = dur;
			p.Lift = lift;
			p.T0 = t0;
			p.RotFrom = rotFrom;
			p.RotTo = rotTo;
			p.DieAtEnd = die;
			if (!_flying.Contains(p))
			{
				_flying.Add(p);
			}
		}

		private void Fly(Piece p, Vector3 to, float dur, bool lift, float t0, Quaternion rotFrom, Quaternion rotTo)
		{
			Fly(p, to, dur, lift, t0, rotFrom, rotTo, die: false);
		}

		private void Update()
		{
			float time = Time.time;
			float num = Mathf.Min(Time.deltaTime, 0.05f);
			SenseMotion(num);
			if (WinShown != '-')
			{
				TurnWinMark();
			}
			for (int num2 = _flying.Count - 1; num2 >= 0; num2--)
			{
				Piece piece = _flying[num2];
				if (piece.Go == null)
				{
					_flying.RemoveAt(num2);
				}
				else
				{
					float num3 = Mathf.Clamp01((time - piece.T0) / piece.Dur);
					if (!(time < piece.T0))
					{
						float num4 = num3 * num3 * (3f - 2f * num3);
						Vector3 localPosition = Vector3.Lerp(piece.From, piece.To, num4);
						if (piece.Lift)
						{
							localPosition.y += Mathf.Sin(num3 * MathF.PI) * 0.12f * Dims.View;
						}
						piece.Go.transform.localPosition = localPosition;
						piece.Go.transform.localRotation = Quaternion.Slerp(piece.RotFrom, piece.RotTo, piece.Lift ? num4 : (num3 * num3));
						if (num3 >= 1f)
						{
							_flying.RemoveAt(num2);
							if (piece.DieAtEnd)
							{
								UnityEngine.Object.Destroy(piece.Go);
							}
						}
					}
				}
			}
			if (num <= 0f)
			{
				return;
			}
			StepRocking(num);
			foreach (KeyValuePair<int, Piece> item in _board)
			{
				if (item.Value.Loose != null && item.Value.Go != null)
				{
					StepLoose(time, num);
					break;
				}
			}
		}

		private void Sync(Piece p)
		{
			Transform transform = p.Go.transform;
			ChessPhysics.SetPose(p.Body, p.Code, transform.localPosition, transform.localRotation, transform.localScale.x);
		}

		private void StepLoose(float now, float dt)
		{
			_lying.Clear();
			_tipping.Clear();
			bool flag = false;
			foreach (Piece value in _board.Values)
			{
				if (value.Go == null)
				{
					continue;
				}
				Sync(value);
				Loose loose = value.Loose;
				if (loose == null)
				{
					continue;
				}
				if (!loose.Started && now >= loose.WaitUntil)
				{
					loose.Started = true;
				}
				if (loose.Down)
				{
					_lying.Add(value);
					continue;
				}
				flag = true;
				if (loose.Started)
				{
					_tipping.Add(value);
				}
			}
			foreach (Piece item in _tipping)
			{
				Tip(item, dt);
			}
			float num = 0f;
			foreach (Piece item2 in _lying)
			{
				num = Mathf.Max(num, item2.Loose.Vel.magnitude);
			}
			int num2 = Mathf.Clamp(Mathf.CeilToInt(num * dt / (0.07f * Dims.Square)), 1, 10);
			float dt2 = dt / (float)num2;
			for (int i = 0; i < num2; i++)
			{
				foreach (Piece item3 in _lying)
				{
					if (Drive(item3, dt2))
					{
						flag = true;
					}
				}
				if (!flag && _quiet >= 30)
				{
					continue;
				}
				for (int j = 0; j < 4; j++)
				{
					foreach (Piece item4 in _lying)
					{
						Separate(item4);
					}
					foreach (Piece item5 in _lying)
					{
						KeepOn(item5);
					}
				}
			}
			_quiet = ((!flag) ? (_quiet + 1) : 0);
			foreach (Piece item6 in _lying)
			{
				Place(item6);
			}
		}

		private void GapsNow(Piece p)
		{
			_gapNow.Clear();
			Loose loose = p.Loose;
			_ = Quaternion.identity;
			ChessPhysics.TipPose(loose.Home, loose.Fall, loose.BaseR, loose.Angle, loose.Facing, out var pos, out var rot);
			ChessPhysics.SetPose(_probe, p.Code, pos, rot, p.Go.transform.localScale.x);
			Vector3 n;
			Vector3 at;
			foreach (Piece value in _board.Values)
			{
				if (value != p && value.Go != null)
				{
					_gapNow[value] = ChessPhysics.Gap(_probe, value.Body, out n, out at);
				}
			}
			foreach (Body trayBody in _trayBodies)
			{
				_gapNow[trayBody] = ChessPhysics.Gap(_probe, trayBody, out n, out at);
			}
		}

		private bool Blocked(Piece p, float angle, out Piece hit)
		{
			Loose loose = p.Loose;
			ChessPhysics.TipPose(loose.Home, loose.Fall, loose.BaseR, angle, loose.Facing, out var pos, out var rot);
			ChessPhysics.SetPose(_probe, p.Code, pos, rot, p.Go.transform.localScale.x);
			hit = null;
			float num = 0f - Slop;
			bool result = false;
			Vector3 n;
			Vector3 at;
			float value;
			foreach (Piece value2 in _board.Values)
			{
				if (value2 != p && !(value2.Go == null))
				{
					float num2 = ChessPhysics.Gap(_probe, value2.Body, out n, out at);
					if ((!(num2 < num) || value2.Loose == null || !value2.Loose.Started || !(Vector3.Dot(at - loose.Home, loose.Fall) < 0f)) && num2 < num && (!_gapNow.TryGetValue(value2, out value) || !(num2 >= value - 1E-06f)))
					{
						num = num2;
						hit = value2;
						result = true;
					}
				}
			}
			foreach (Body trayBody in _trayBodies)
			{
				float num3 = ChessPhysics.Gap(_probe, trayBody, out n, out at);
				if (num3 < num && (!_gapNow.TryGetValue(trayBody, out value) || !(num3 >= value - 1E-06f)))
				{
					num = num3;
					hit = null;
					result = true;
				}
			}
			return result;
		}

		private void Tip(Piece p, float dt)
		{
			Loose loose = p.Loose;
			loose.Spin += (700f + 900f * Mathf.Sin(Mathf.Clamp(loose.Angle, 0f, 90f) * (MathF.PI / 180f))) / Dims.PieceScale * dt;
			float num = Mathf.Clamp(loose.Angle + loose.Spin * dt, 0f, loose.Rest);
			if (num > loose.Angle)
			{
				GapsNow(p);
			}
			if (num > loose.Angle && Blocked(p, num, out var hit))
			{
				float num2 = loose.Angle;
				float num3 = num;
				for (int i = 0; i < 7; i++)
				{
					float num4 = (num2 + num3) * 0.5f;
					if (Blocked(p, num4, out var _))
					{
						num3 = num4;
					}
					else
					{
						num2 = num4;
					}
				}
				loose.Angle = num2;
				Struck(p, hit);
			}
			else
			{
				loose.Angle = num;
			}
			if (loose.Angle <= 0f && loose.Spin < 0f)
			{
				loose.Spin = 0f;
			}
			ChessPhysics.TipPose(loose.Home, loose.Fall, loose.BaseR, loose.Angle, loose.Facing, out var pos, out var rot);
			p.Go.transform.localPosition = pos;
			p.Go.transform.localRotation = rot;
			Sync(p);
			Lift(p);
			if (loose.Angle >= loose.Rest - 0.01f && loose.Spin > 0f)
			{
				if (loose.Bounces < 1 && loose.Spin > 120f)
				{
					loose.Spin = (0f - loose.Spin) * 0.22f;
					loose.Bounces++;
				}
				else
				{
					Land(p, loose, 0.08f * Dims.View);
				}
			}
		}

		private void Lift(Piece p)
		{
			foreach (Piece item in _tipping)
			{
				if (item == p || item.Go == null || item.Loose == null || item.Loose.Down)
				{
					continue;
				}
				Loose loose = item.Loose;
				if (ChessPhysics.Gap(item.Body, p.Body, out var n, out var at) >= 0f - Slop)
				{
					continue;
				}
				float num = 0f;
				float num2 = loose.Angle;
				Vector3 pos;
				Quaternion rot;
				for (int i = 0; i < 8; i++)
				{
					float num3 = (num + num2) * 0.5f;
					ChessPhysics.TipPose(loose.Home, loose.Fall, loose.BaseR, num3, loose.Facing, out pos, out rot);
					ChessPhysics.SetPose(_probe, item.Code, pos, rot, item.Go.transform.localScale.x);
					if (ChessPhysics.Gap(_probe, p.Body, out n, out at) >= 0f - Slop)
					{
						num = num3;
					}
					else
					{
						num2 = num3;
					}
				}
				loose.Angle = num;
				loose.Spin = Mathf.Min(loose.Spin, 0f);
				ChessPhysics.TipPose(loose.Home, loose.Fall, loose.BaseR, loose.Angle, loose.Facing, out pos, out rot);
				item.Go.transform.localPosition = pos;
				item.Go.transform.localRotation = rot;
				Sync(item);
			}
		}

		private void Struck(Piece p, Piece q)
		{
			Loose loose = p.Loose;
			if (q == null || q.Loose == null)
			{
				loose.Spin = 0f;
				return;
			}
			Loose loose2 = q.Loose;
			if (!loose2.Down)
			{
				if (!loose2.Started)
				{
					loose2.Started = true;
					Dominoes++;
				}
				loose2.Spin = Mathf.Max(loose2.Spin, loose.Spin * Mathf.Clamp(0.55f * loose.Mass / loose2.Mass + 0.25f, 0.4f, 1.1f));
				loose.Spin *= 0.35f;
			}
			else
			{
				float num = loose.Spin * (MathF.PI / 180f) * Dims.Height(p.Code) * 0.6f;
				loose2.Vel += loose.Fall * num * (loose.Mass / (loose.Mass + loose2.Mass));
				loose.Spin *= 0.5f;
				Contacts++;
				_quiet = 0;
			}
		}

		private void Land(Piece p, Loose l, float speed)
		{
			ChessPhysics.TipPose(l.Home, l.Fall, l.BaseR, l.Rest, l.Facing, out var pos, out var rot);
			l.Down = true;
			l.Started = true;
			l.Angle = l.Rest;
			l.Spin = 0f;
			l.Lie = rot;
			l.Yaw = 0f;
			l.Omega = 0f;
			l.Roll = 0f;
			l.C = pos + rot * Vector3.up * l.Mid;
			l.C.y = 0f;
			l.Vel = l.Fall * speed;
			_quiet = 0;
			Place(p);
		}

		private void LyingPose(Loose l, out Vector3 pos, out Quaternion rot)
		{
			Quaternion quaternion = Quaternion.AngleAxis(l.Yaw, Vector3.up) * l.Lie;
			Vector3 vector = quaternion * Vector3.up;
			rot = Quaternion.AngleAxis(l.Roll, vector) * quaternion;
			Vector3 vector2 = l.C - vector * l.Mid;
			float num = ((Mathf.Abs(vector2.x) <= Dims.Half + Dims.Frame && Mathf.Abs(vector2.z) <= Dims.Half + Dims.Frame) ? Dims.BoardY : Dims.TopY);
			pos = new Vector3(vector2.x, num + l.BaseR * Mathf.Sin(l.Rest * (MathF.PI / 180f)), vector2.z);
		}

		private void Place(Piece p)
		{
			LyingPose(p.Loose, out var pos, out var rot);
			p.Go.transform.localPosition = pos;
			p.Go.transform.localRotation = rot;
			ChessPhysics.SetPose(p.Body, p.Code, pos, rot, p.Go.transform.localScale.x);
		}

		private bool Drive(Piece p, float dt)
		{
			Loose loose = p.Loose;
			Vector3 normalized = Vector3.ProjectOnPlane(Quaternion.AngleAxis(loose.Yaw, Vector3.up) * loose.Lie * Vector3.up, Vector3.up).normalized;
			Vector3 vector = Vector3.Cross(Vector3.up, normalized);
			bool flag = Math.Abs(p.Code) == 2;
			Vector3 planeForce = PlaneForce;
			Vector3 vector2 = vector * Vector3.Dot(planeForce, vector) * (flag ? 0.25f : 0.55f) + normalized * Vector3.Dot(planeForce, normalized) * 0.25f;
			bool flag2 = vector2.magnitude >= 0.4f;
			float num = 1.8f + (flag2 ? 0f : 4f);
			loose.Vel += (vector2 - loose.Vel * num) * dt;
			loose.Vel.y = 0f;
			loose.Vel = Vector3.ClampMagnitude(loose.Vel, 15f * Dims.Square);
			if (loose.Vel.magnitude < 0.002f && !flag2)
			{
				loose.Vel = Vector3.zero;
			}
			float num2 = Vector3.Dot(loose.Vel, vector);
			if (!flag && loose.Apex > loose.Mid * 1.05f && Mathf.Abs(num2) > 0.001f)
			{
				Vector3 lhs = normalized * (loose.Mid - loose.Apex);
				float num3 = Vector3.Cross(lhs, vector * num2).y / lhs.sqrMagnitude;
				loose.Omega = Mathf.Lerp(loose.Omega, num3 * 57.29578f, 1f - Mathf.Exp((0f - dt) / 0.06f));
			}
			else
			{
				loose.Omega *= Mathf.Exp((0f - (flag2 ? 2f : 6f)) * dt);
			}
			if (Mathf.Abs(loose.Omega) < 0.5f && !flag2)
			{
				loose.Omega = 0f;
			}
			loose.C += loose.Vel * dt;
			loose.Yaw += loose.Omega * dt;
			if (!flag)
			{
				loose.Roll -= num2 * dt / Mathf.Max(0.001f, loose.BaseR * 0.8f) * 57.29578f;
			}
			Place(p);
			if (!(loose.Vel.sqrMagnitude > 0f))
			{
				return loose.Omega != 0f;
			}
			return true;
		}

		private void Separate(Piece p)
		{
			Loose loose = p.Loose;
			Vector3 n;
			Vector3 at;
			foreach (Piece value in _board.Values)
			{
				if (value != p && !(value.Go == null))
				{
					float num = ChessPhysics.Gap(p.Body, value.Body, out n, out at);
					if (!(num >= 0f - Slop))
					{
						Loose b = ((value.Loose != null && value.Loose.Down) ? value.Loose : null);
						Push(p, loose, value, b, 0f - num, n, at);
					}
				}
			}
			foreach (Body trayBody in _trayBodies)
			{
				float num2 = ChessPhysics.Gap(p.Body, trayBody, out n, out at);
				if (num2 < 0f - Slop)
				{
					Push(p, loose, null, null, 0f - num2, n, at);
				}
			}
		}

		private void Push(Piece p, Loose a, Piece q, Loose b, float depth, Vector3 n, Vector3 at)
		{
			Vector3 vector = new Vector3(n.x, 0f, n.z);
			if (vector.sqrMagnitude < 0.04f)
			{
				Vector3 vector2 = q?.Body.Center ?? at;
				vector = new Vector3(p.Body.Center.x - vector2.x, 0f, p.Body.Center.z - vector2.z);
				if (vector.sqrMagnitude < 1E-10f)
				{
					vector = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(p.Go.transform.up, Vector3.up));
				}
			}
			float num = Mathf.Clamp(new Vector3(n.x, 0f, n.z).magnitude, 0.3f, 1f);
			depth /= num;
			vector.Normalize();
			float num2 = ((b != null) ? (b.Mass / (a.Mass + b.Mass)) : 1f);
			a.C += vector * (depth * num2);
			if (b != null)
			{
				b.C -= vector * (depth * (1f - num2));
			}
			Vector3 vector3 = at - a.C;
			vector3.y = 0f;
			Vector3 vector4 = a.Vel + Vector3.Cross(Vector3.up * (a.Omega * (MathF.PI / 180f)), vector3);
			Vector3 vector5 = Vector3.zero;
			Vector3 vector6 = Vector3.zero;
			if (b != null)
			{
				vector6 = at - b.C;
				vector6.y = 0f;
				vector5 = b.Vel + Vector3.Cross(Vector3.up * (b.Omega * (MathF.PI / 180f)), vector6);
			}
			float num3 = Vector3.Dot(vector4 - vector5, vector);
			if (num3 < 0f)
			{
				float y = Vector3.Cross(vector3, vector).y;
				float num4 = ((b != null) ? Vector3.Cross(vector6, vector).y : 0f);
				float num5 = 1f / a.Mass + y * y / a.Inertia + ((b != null) ? (1f / b.Mass + num4 * num4 / b.Inertia) : 0f);
				float num6 = -1.3f * num3 / num5;
				a.Vel += vector * (num6 / a.Mass);
				a.Omega += y * num6 / a.Inertia * 57.29578f;
				if (b != null)
				{
					b.Vel -= vector * (num6 / b.Mass);
					b.Omega -= num4 * num6 / b.Inertia * 57.29578f;
					Contacts++;
				}
				_quiet = 0;
			}
			Place(p);
			if (q != null && b != null)
			{
				Place(q);
			}
		}

		private void KeepOn(Piece p)
		{
			Loose loose = p.Loose;
			float num = Dims.Extent - 0.002f;
			float num2 = float.MaxValue;
			float num3 = float.MinValue;
			float num4 = float.MaxValue;
			float num5 = float.MinValue;
			foreach (Prim prim in p.Body.Prims)
			{
				Vector3[] array = ((!prim.Disc) ? new Vector3[2] { prim.A, prim.B } : new Vector3[1] { prim.A });
				for (int i = 0; i < array.Length; i++)
				{
					Vector3 vector = array[i];
					num2 = Mathf.Min(num2, vector.x - prim.R);
					num3 = Mathf.Max(num3, vector.x + prim.R);
					num4 = Mathf.Min(num4, vector.z - prim.R);
					num5 = Mathf.Max(num5, vector.z + prim.R);
				}
			}
			bool flag = false;
			if (num3 > num)
			{
				loose.C.x -= num3 - num;
				if (loose.Vel.x > 0f)
				{
					loose.Vel.x = (0f - loose.Vel.x) * 0.3f;
				}
				flag = true;
			}
			else if (num2 < 0f - num)
			{
				loose.C.x += 0f - num - num2;
				if (loose.Vel.x < 0f)
				{
					loose.Vel.x = (0f - loose.Vel.x) * 0.3f;
				}
				flag = true;
			}
			if (num5 > num)
			{
				loose.C.z -= num5 - num;
				if (loose.Vel.z > 0f)
				{
					loose.Vel.z = (0f - loose.Vel.z) * 0.3f;
				}
				flag = true;
			}
			else if (num4 < 0f - num)
			{
				loose.C.z += 0f - num - num4;
				if (loose.Vel.z < 0f)
				{
					loose.Vel.z = (0f - loose.Vel.z) * 0.3f;
				}
				flag = true;
			}
			if (flag)
			{
				Place(p);
			}
		}

		private void StepRocking(float dt)
		{
			float magnitude = PlaneForce.magnitude;
			float press = Press;
			foreach (Piece value in _board.Values)
			{
				if (value.Go == null || value.Loose != null || _flying.Contains(value))
				{
					value.Rock = null;
					continue;
				}
				float num = ChessPhysics.BaseRadius(value.Code) * Dims.PieceScale;
				float num2 = Dims.Height(value.Code) * 0.38f;
				if (value.Rock == null)
				{
					if (press < 0.5f || magnitude * num2 <= press * num)
					{
						continue;
					}
					value.Rock = new Rock
					{
						Dir = PlaneForce / magnitude
					};
				}
				Rock rock = value.Rock;
				float num3 = Mathf.Max(0f, Vector3.Dot(PlaneForce, rock.Dir));
				float f = rock.Angle * (MathF.PI / 180f);
				float num4 = (num3 * (num2 * Mathf.Cos(f) + num * Mathf.Sin(f)) - press * (num * Mathf.Cos(f) - num2 * Mathf.Sin(f))) / (1.3f * (num2 * num2 + num * num));
				rock.Rate += num4 * 57.29578f * dt;
				rock.Rate *= Mathf.Exp(-1.5f * dt);
				rock.Angle += rock.Rate * dt;
				if (rock.Angle >= 10f)
				{
					rock.Angle = 10f;
					if (rock.Rate > 0f)
					{
						rock.Rate = 0f;
					}
				}
				Vector3 vector = Dims.SquareCenter(value.Sq);
				if (rock.Angle <= 0f)
				{
					rock.Angle = 0f;
					if (!(rock.Rate < -25f))
					{
						value.Rock = null;
						value.Go.transform.localPosition = vector;
						value.Go.transform.localRotation = Facing(value.Code);
						continue;
					}
					rock.Rate = (0f - rock.Rate) * 0.25f;
				}
				ChessPhysics.TipPose(vector, rock.Dir, num, rock.Angle, Facing(value.Code), out var pos, out var rot);
				value.Go.transform.localPosition = pos;
				value.Go.transform.localRotation = rot;
			}
		}

		private void FindShip()
		{
			if (_shipT != null && Time.time < _nextFind)
			{
				return;
			}
			_nextFind = Time.time + 2f;
			_shipT = null;
			_rootT = null;
			try
			{
				ShipsClientTracker shipsClientTracker = Svc.Get<ShipsClientTracker>();
				if (shipsClientTracker == null)
				{
					return;
				}
				int num = -1;
				foreach (TrackedShipClient ship2 in shipsClientTracker.Ships)
				{
					if (shipsClientTracker.TryGetShipVisualTransform(ship2.Id, out var shipTransform) && !(shipTransform == null) && (base.transform.IsChildOf(shipTransform) || (shipsClientTracker.TryGetShipVisuals(ship2.Id, out var shipVisuals) && !(shipVisuals == null) && base.transform.IsChildOf(shipVisuals.transform))))
					{
						int num2 = 0;
						Transform transform = shipTransform;
						while (transform != null)
						{
							num2++;
							transform = transform.parent;
						}
						if (num2 > num)
						{
							num = num2;
							_shipT = shipTransform;
							_shipId = ship2.Id;
						}
					}
				}
				if (_shipT != null && shipsClientTracker.TryGetRootShip(_shipId, out var ship) && ship != null)
				{
					_rootId = ship.Id;
					if (shipsClientTracker.TryGetShipVisualTransform(ship.Id, out var shipTransform2))
					{
						_rootT = shipTransform2;
					}
				}
			}
			catch
			{
				_shipT = null;
				_rootT = null;
			}
		}

		public bool TryShip(out IShipStateRead ship, out Transform shipT)
		{
			FindShip();
			ship = null;
			shipT = _shipT;
			ShipsClientTracker shipsClientTracker = Svc.Get<ShipsClientTracker>();
			if (_shipT != null && shipsClientTracker != null && shipsClientTracker.TryGetShip(_shipId, out ship))
			{
				return ship != null;
			}
			return false;
		}

		private void SenseMotion(float dt)
		{
			if (dt <= 0f)
			{
				return;
			}
			Vector3 position = base.transform.position;
			Vector3 vector = _lastPos + _lastVel * dt;
			if (_hasLast && (position - vector).magnitude < 0.2f + 30f * dt)
			{
				Vector3 vector2 = (position - _lastPos) / dt;
				Vector3 vector3 = (vector2 - _lastVel) / dt;
				_accel += (vector3 - _accel) * (1f - Mathf.Exp((0f - dt) / 0.05f));
				_lastVel = vector2;
			}
			else
			{
				_accel *= Mathf.Exp((0f - dt) / 0.05f);
			}
			_lastPos = position;
			_hasLast = true;
			Vector3 vector4 = -_accel;
			FromMomentum = false;
			if (MomentumLink.Present)
			{
				FindShip();
				if (_rootT != null && (MomentumLink.TryFelt(server: false, _rootId, _rootT.InverseTransformPoint(position), out var felt) || MomentumLink.TryFelt(server: true, _rootId, _rootT.InverseTransformPoint(position), out felt)))
				{
					vector4 = _rootT.TransformDirection(felt);
					FromMomentum = true;
				}
			}
			Vector3 vector5 = ((Physics.gravity.sqrMagnitude > 0.01f) ? Physics.gravity : (-base.transform.up * 9.8f));
			Vector3 vector6 = base.transform.InverseTransformDirection(vector5 + vector4);
			PlaneForce = new Vector3(vector6.x, 0f, vector6.z);
			Press = 0f - vector6.y;
		}

		public IEnumerable<Vector3> LoosePositions()
		{
			return from p in _board.Values
				where p.Loose != null && p.Go != null
				orderby p.Sq
				select p.Go.transform.localPosition;
		}

		public float DeepestOverlap(out string where)
		{
			where = "";
			float num = 0f;
			List<Piece> list = _board.Values.Where((Piece p) => p.Go != null).ToList();
			foreach (Piece item in list)
			{
				Sync(item);
			}
			for (int num2 = 0; num2 < list.Count; num2++)
			{
				Vector3 n;
				Vector3 at;
				for (int num3 = num2 + 1; num3 < list.Count; num3++)
				{
					if (list[num2].Loose != null || list[num3].Loose != null)
					{
						float num4 = ChessPhysics.Gap(list[num2].Body, list[num3].Body, out n, out at);
						if (0f - num4 > num)
						{
							num = 0f - num4;
							where = Position.SquareName(list[num2].Sq) + "/" + Position.SquareName(list[num3].Sq);
						}
					}
				}
				if (list[num2].Loose == null)
				{
					continue;
				}
				foreach (Body trayBody in _trayBodies)
				{
					float num5 = ChessPhysics.Gap(list[num2].Body, trayBody, out n, out at);
					if (0f - num5 > num)
					{
						num = 0f - num5;
						where = Position.SquareName(list[num2].Sq) + "/tray";
					}
				}
			}
			return num;
		}

		public int Overlaps()
		{
			List<Piece> list = _board.Values.Where((Piece p) => p.Loose != null && p.Loose.Down && p.Go != null).ToList();
			foreach (Piece item in list)
			{
				Sync(item);
			}
			int num = 0;
			for (int num2 = 0; num2 < list.Count; num2++)
			{
				for (int num3 = num2 + 1; num3 < list.Count; num3++)
				{
					if (ChessPhysics.Gap(list[num2].Body, list[num3].Body, out var _, out var _) < -0.001f)
					{
						num++;
					}
				}
			}
			return num;
		}

		public IEnumerable<Transform> PieceObjects()
		{
			return (from p in _board.Values
				where p.Go != null
				select p.Go.transform).Concat(from g in _tray
				where g != null
				select g.transform);
		}

		public string LooseInfo(int i)
		{
			Piece piece = (from x in _board.Values
				where x.Loose != null && x.Go != null
				orderby x.Sq
				select x).ElementAtOrDefault(i);
			if (piece == null)
			{
				return "?";
			}
			Loose loose = piece.Loose;
			return Position.SquareName(piece.Sq) + " " + (loose.Down ? "lying" : ("at " + loose.Angle.ToString("F0") + " deg")) + ", speed " + (loose.Vel.magnitude * 1000f).ToString("F0") + " mm/s, turning " + loose.Omega.ToString("F0") + " deg/s, push " + PlaneForce.magnitude.ToString("F2");
		}

		public HashSet<Transform> LooseObjects()
		{
			return new HashSet<Transform>(from p in _board.Values
				where p.Go != null && p.Loose != null
				select p.Go.transform);
		}

		public string NameOf(Transform t)
		{
			Piece piece = _board.Values.FirstOrDefault((Piece x) => x.Go != null && x.Go.transform == t);
			if (piece == null)
			{
				return "tray";
			}
			return Position.SquareName(piece.Sq);
		}

		public float TippedAt(int sq)
		{
			if (!_board.TryGetValue(sq, out var value) || !(value.Go != null))
			{
				return -1f;
			}
			return Vector3.Angle(value.Go.transform.localRotation * Vector3.up, Vector3.up);
		}

		private int CountTray(bool white)
		{
			return _tray.Count((GameObject g) => g != null && g.name.StartsWith("TrayW") == white);
		}

		private void RebuildTray()
		{
			foreach (GameObject item in _tray)
			{
				if (item != null)
				{
					UnityEngine.Object.Destroy(item);
				}
			}
			_tray.Clear();
			_trayBodies.Clear();
			_quiet = 0;
			if (Game == null)
			{
				return;
			}
			Position position = Game.Pos();
			bool[] array = new bool[2] { true, false };
			foreach (bool flag in array)
			{
				int num = 0;
				int[] array2 = new int[5] { 5, 4, 3, 2, 1 };
				for (int j = 0; j < array2.Length; j++)
				{
					int num2 = array2[j];
					int code = (flag ? num2 : (-num2));
					for (int num3 = position.Sq.Count((sbyte v) => v == code); num3 < StartCount[num2]; num3++)
					{
						GameObject gameObject = Make(code);
						gameObject.name = (flag ? "TrayW" : "TrayB") + num2;
						gameObject.transform.localPosition = Dims.TraySpot(code, num++);
						gameObject.transform.localRotation = Facing(code);
						gameObject.transform.localScale = Vector3.one * (0.85f * Dims.PieceScale);
						_tray.Add(gameObject);
						Body body = new Body();
						ChessPhysics.SetPose(body, code, gameObject.transform.localPosition, gameObject.transform.localRotation, 0.85f * Dims.PieceScale);
						_trayBodies.Add(body);
					}
				}
			}
		}

		public Transform PieceAt(int sq)
		{
			if (!_board.TryGetValue(sq, out var value) || !(value.Go != null))
			{
				return null;
			}
			return value.Go.transform;
		}

		public void ShowMarks(int selected, IEnumerable<int> targets, int hover)
		{
			Ensure();
			foreach (GameObject markObj in _markObjs)
			{
				if (markObj != null)
				{
					UnityEngine.Object.Destroy(markObj);
				}
			}
			_markObjs.Clear();
			if (Game != null && Game.Last.Length >= 4)
			{
				Mark(Position.SquareOf(Game.Last.Substring(0, 2)), Square(), new Color(0.95f, 0.8f, 0.2f), 0.55f);
				Mark(Position.SquareOf(Game.Last.Substring(2, 2)), Square(), new Color(0.95f, 0.8f, 0.2f), 0.55f);
			}
			if (hover >= 0)
			{
				Mark(hover, Square(), new Color(0.6f, 0.85f, 1f), 0.5f);
			}
			if (selected >= 0)
			{
				Mark(selected, Square(), new Color(0.3f, 1f, 0.45f), 0.9f);
			}
			if (targets == null)
			{
				return;
			}
			foreach (int target in targets)
			{
				Mark(target, Disc(), new Color(0.3f, 1f, 0.45f), 1f);
			}
		}

		private void Mark(int sq, Mesh mesh, Color c, float strength)
		{
			GameObject gameObject = new GameObject("Mark" + sq);
			gameObject.transform.SetParent(_marks, worldPositionStays: false);
			gameObject.transform.localPosition = Dims.SquareCenter(sq) + Vector3.up * 0.0008f;
			gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			gameObject.AddComponent<MeshRenderer>().sharedMaterial = Looks.Get("chessmark" + ColorUtility.ToHtmlStringRGB(c) + strength.ToString("0.0"), Color.white, 1f, 0f, c * strength);
			_markObjs.Add(gameObject);
		}

		private Mesh Square()
		{
			if (_squares.TryGetValue(Dims.Square, out var value) && value != null)
			{
				return value;
			}
			MeshKit meshKit = new MeshKit
			{
				Pal = Palette.Yellow
			};
			float num = Dims.Square * 0.5f;
			float num2 = num - 0.075f * Dims.Square;
			meshKit.Quad(new Vector3(0f - num, 0f, 0f - num), new Vector3(0f - num, 0f, num), new Vector3(0f - num2, 0f, num), new Vector3(0f - num2, 0f, 0f - num), 12);
			meshKit.Quad(new Vector3(num2, 0f, 0f - num), new Vector3(num2, 0f, num), new Vector3(num, 0f, num), new Vector3(num, 0f, 0f - num), 12);
			meshKit.Quad(new Vector3(0f - num2, 0f, 0f - num), new Vector3(0f - num2, 0f, 0f - num2), new Vector3(num2, 0f, 0f - num2), new Vector3(num2, 0f, 0f - num), 12);
			meshKit.Quad(new Vector3(0f - num2, 0f, num2), new Vector3(0f - num2, 0f, num), new Vector3(num2, 0f, num), new Vector3(num2, 0f, num2), 12);
			return _squares[Dims.Square] = meshKit.ToMesh("ChessMarkSquare");
		}

		private Mesh Disc()
		{
			if (_discs.TryGetValue(Dims.Square, out var value) && value != null)
			{
				return value;
			}
			MeshKit meshKit = new MeshKit
			{
				Pal = Palette.Green
			};
			float x = Dims.Square * 0.16f;
			meshKit.Lathe(Vector3.zero, new List<Vector2>
			{
				new Vector2(x, 0f),
				new Vector2(x, 0.003f),
				new Vector2(0f, 0.003f)
			}, 16, 12, capBottom: false, capTop: false);
			return _discs[Dims.Square] = meshKit.ToMesh("ChessMarkDisc");
		}
	}
}

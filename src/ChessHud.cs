using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chess
{
	public class ChessHud
	{
		public class Card
		{
			public RectTransform Box;

			public Image Fill;

			public Image Frame;

			public Image Swatch;

			public TextMeshProUGUI Name;

			public TextMeshProUGUI Clock;

			public TextMeshProUGUI Note;

			public RectTransform Taken;

			public readonly List<RawImage> Icons = new List<RawImage>();

			public string TakenKey = "";
		}

		public const float RefW = 3840f;

		public const float RefH = 2160f;

		public const float Margin = 56f;

		public const float LeftW = 820f;

		public const float RightW = 640f;

		public const float TopGap = 420f;

		private static ChessHud _hud;

		public GameObject Root;

		public Canvas Canvas;

		public RectTransform Left;

		public RectTransform Right;

		public RectTransform Toast;

		private Card _top;

		private Card _bottom;

		private TextMeshProUGUI _headline;

		private TextMeshProUGUI _detail;

		private TextMeshProUGUI _last;

		private TextMeshProUGUI _toast;

		private TextMeshProUGUI _promoTitle;

		private TextMeshProUGUI _clockTitle;

		private TextMeshProUGUI _clockNow;

		private RectTransform _promoBox;

		private RectTransform _clockBox;

		private RectTransform _status;

		private readonly List<HudButton> _promo = new List<HudButton>();

		private readonly List<HudButton> _minutes = new List<HudButton>();

		private readonly List<HudButton> _incs = new List<HudButton>();

		public HudButton Draw;

		public HudButton Resign;

		public HudButton Pause;

		public HudButton NewGame;

		public HudButton StandUp;

		public HudButton Free;

		public HudButton SitWhite;

		public HudButton SitBlack;

		public HudButton AlsoOther;

		public readonly List<HudButton> All = new List<HudButton>();

		private float _toastUntil;

		private float _resignArmed;

		private bool _toastDirty;

		private string _toastText = "";

		private bool _alone;

		private ChessGame _lastG;

		private long _lastKey = long.MinValue;

		private static readonly int[] StartCount = new int[7] { 0, 8, 2, 2, 2, 1, 1 };

		public static ChessHud Instance => _hud;

		public static bool Shown
		{
			get
			{
				if (_hud != null && _hud.Root != null)
				{
					return _hud.Root.activeSelf;
				}
				return false;
			}
		}

		public string ToastText
		{
			get
			{
				if (!(Toast != null) || !Toast.gameObject.activeSelf)
				{
					return "";
				}
				return _toast.text;
			}
		}

		public Card TopCard => _top;

		public Card BottomCard => _bottom;

		public string Headline => _headline.text;

		public string Detail
		{
			get
			{
				if (!_detail.gameObject.activeSelf)
				{
					return "";
				}
				return _detail.text;
			}
		}

		public bool ClockChoiceShown => _clockBox.gameObject.activeInHierarchy;

		public static ChessHud Get()
		{
			if (_hud != null && _hud.Root != null)
			{
				return _hud;
			}
			_hud = new ChessHud();
			_hud.Build();
			return _hud;
		}

		public static void Hide()
		{
			if (_hud != null && _hud.Root != null && _hud.Root.activeSelf)
			{
				_hud.Root.SetActive(value: false);
			}
			if (_hud != null)
			{
				_hud._alone = false;
			}
		}

		public static void Note(string text)
		{
			ChessHud chessHud = Get();
			chessHud.Message(text);
			if (!chessHud.Root.activeSelf || chessHud._alone)
			{
				chessHud._alone = true;
				if (!chessHud.Root.activeSelf)
				{
					chessHud.Root.SetActive(value: true);
				}
				SetActive(chessHud.Left, on: false);
				SetActive(chessHud.Right, on: false);
				TickAlone();
			}
		}

		public static void TickAlone()
		{
			if (_hud != null && _hud._alone && !(_hud.Root == null))
			{
				if (Time.unscaledTime < _hud._toastUntil && _hud._toastText.Length > 0)
				{
					SetText(_hud._toast, _hud._toastText);
					SetActive(_hud.Toast, on: true);
				}
				else
				{
					_hud._alone = false;
					SetActive(_hud.Toast, on: false);
					_hud.Root.SetActive(value: false);
				}
			}
		}

		public static bool Over(Vector2 mouse)
		{
			if (!Shown)
			{
				return false;
			}
			RectTransform[] array = new RectTransform[3] { _hud.Left, _hud.Right, _hud.Toast };
			foreach (RectTransform rectTransform in array)
			{
				if (rectTransform != null && rectTransform.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rectTransform, mouse, null))
				{
					return true;
				}
			}
			return false;
		}

		public static Rect BoardSpace()
		{
			if (!Shown)
			{
				return new Rect(0f, 0f, Screen.width, Screen.height);
			}
			Vector3[] array = new Vector3[4];
			_hud.Left.GetWorldCorners(array);
			float x = array[2].x;
			_hud.Right.GetWorldCorners(array);
			float x2 = array[0].x;
			return new Rect(x, 0f, x2 - x, Screen.height);
		}

		private void Build()
		{
			HudLook.Palette();
			Root = new GameObject("ChessHud");
			Object.DontDestroyOnLoad(Root);
			Root.layer = 5;
			Canvas = Root.AddComponent<Canvas>();
			Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			Canvas.sortingOrder = 40;
			CanvasScaler canvasScaler = Root.AddComponent<CanvasScaler>();
			canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			canvasScaler.referenceResolution = new Vector2(3840f, 2160f);
			canvasScaler.matchWidthOrHeight = 0.5f;
			Root.AddComponent<GraphicRaycaster>();
			Left = Panel("Players", new Vector2(0f, 0.5f), new Vector2(56f, 0f), 820f);
			_top = MakeCard(Left, "TopPlayer");
			_status = HudLook.Rect("Status", Left);
			VerticalLayoutGroup verticalLayoutGroup = _status.gameObject.AddComponent<VerticalLayoutGroup>();
			verticalLayoutGroup.childControlWidth = true;
			verticalLayoutGroup.childControlHeight = true;
			verticalLayoutGroup.childForceExpandHeight = false;
			verticalLayoutGroup.spacing = 6f;
			verticalLayoutGroup.padding = new RectOffset(8, 8, 10, 10);
			_headline = HudLook.Label(_status, "Headline", title: true, 64f, HudLook.TextSel);
			_headline.enableWordWrapping = false;
			_headline.enableAutoSizing = true;
			_headline.fontSizeMin = 40f;
			_headline.fontSizeMax = 64f;
			_detail = HudLook.Label(_status, "Detail", title: false, 44f, HudLook.Warn);
			_last = HudLook.Label(_status, "LastMove", title: false, 40f, HudLook.Text);
			Line(_status);
			_bottom = MakeCard(Left, "BottomPlayer");
			Right = Panel("Actions", new Vector2(1f, 1f), new Vector2(-56f, -420f), 640f);
			_promoBox = Section(Right, "Promote", out _promoTitle);
			_promoTitle.text = "Promote to";
			RectTransform parent = Grid(_promoBox, "PromoGrid", 2, 88f);
			KeyValuePair<string, int>[] array = new KeyValuePair<string, int>[4]
			{
				new KeyValuePair<string, int>("Queen", 5),
				new KeyValuePair<string, int>("Rook", 4),
				new KeyValuePair<string, int>("Bishop", 3),
				new KeyValuePair<string, int>("Knight", 2)
			};
			for (int i = 0; i < array.Length; i++)
			{
				KeyValuePair<string, int> keyValuePair = array[i];
				int code = keyValuePair.Value;
				HudButton hudButton = new HudButton(parent, "Promo" + keyValuePair.Key, 88f, delegate
				{
					ChessView.Promote(code);
				});
				hudButton.Set(keyValuePair.Key);
				_promo.Add(hudButton);
				All.Add(hudButton);
			}
			Draw = Add(new HudButton(Right, "Draw", 96f, delegate
			{
				ChessView.Send(5, "");
			}));
			Resign = Add(new HudButton(Right, "Resign", 96f, ClickResign, bad: true));
			Pause = Add(new HudButton(Right, "Pause", 96f, delegate
			{
				ChessView.Send(11, ChessView.PausedNow ? "resume" : "");
			}));
			NewGame = Add(new HudButton(Right, "NewGame", 96f, delegate
			{
				ChessView.Send(6, "");
			}));
			StandUp = Add(new HudButton(Right, "StandUp", 96f, delegate
			{
				ChessView.Send(7, "");
			}));
			SitWhite = Add(new HudButton(Right, "SitWhite", 96f, delegate
			{
				ChessView.SitAs(white: true);
			}));
			SitBlack = Add(new HudButton(Right, "SitBlack", 96f, delegate
			{
				ChessView.SitAs(white: false);
			}));
			AlsoOther = Add(new HudButton(Right, "AlsoOther", 96f, ChessView.AlsoOther));
			Free = Add(new HudButton(Right, "Free", 96f, ChessView.ToggleFree));
			_clockBox = Section(Right, "Clock", out _clockTitle);
			_clockTitle.text = "Chess clock";
			_clockNow = HudLook.Label(_clockBox, "ClockSetting", title: false, 40f, HudLook.Text);
			_clockBox.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 16, 0);
			RectTransform parent2 = Grid(_clockBox, "Minutes", 3, 80f);
			int[] minutes = ClockSetting.Minutes;
			for (int i = 0; i < minutes.Length; i++)
			{
				int num = minutes[i];
				int mm = num;
				HudButton hudButton2 = new HudButton(parent2, "Min" + num, 80f, delegate
				{
					ChessView.SetClock(mm * 60, -1);
				});
				hudButton2.Set(num + " min");
				_minutes.Add(hudButton2);
				All.Add(hudButton2);
			}
			RectTransform parent3 = Grid(_clockBox, "Increments", 3, 80f);
			minutes = ClockSetting.Increments;
			for (int i = 0; i < minutes.Length; i++)
			{
				int num2 = minutes[i];
				int ii = num2;
				HudButton hudButton3 = new HudButton(parent3, "Inc" + num2, 80f, delegate
				{
					ChessView.SetClock(-1, ii);
				});
				hudButton3.Set("+" + num2 + " s");
				_incs.Add(hudButton3);
				All.Add(hudButton3);
			}
			StandUp.Set("Stand pieces up");
			SitWhite.Set("Sit as White");
			SitBlack.Set("Sit as Black");
			Toast = HudLook.Rect("Message", Root.transform);
			RectTransform toast = Toast;
			Vector2 anchorMin = (Toast.anchorMax = new Vector2(0.5f, 0f));
			toast.anchorMin = anchorMin;
			Toast.pivot = new Vector2(0.5f, 0f);
			Toast.anchoredPosition = new Vector2(0f, 90f);
			HudLook.Box(Toast, HudLook.Back, HudLook.Line);
			HorizontalLayoutGroup horizontalLayoutGroup = Toast.gameObject.AddComponent<HorizontalLayoutGroup>();
			horizontalLayoutGroup.padding = new RectOffset(40, 40, 22, 22);
			horizontalLayoutGroup.childControlWidth = true;
			horizontalLayoutGroup.childControlHeight = true;
			ContentSizeFitter contentSizeFitter = Toast.gameObject.AddComponent<ContentSizeFitter>();
			contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
			contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			_toast = HudLook.Label(Toast, "Text", title: false, 44f, HudLook.TextSel, TextAlignmentOptions.Center);
			_toast.enableWordWrapping = false;
			Toast.gameObject.SetActive(value: false);
		}

		private HudButton Add(HudButton b)
		{
			All.Add(b);
			return b;
		}

		private RectTransform Panel(string name, Vector2 anchor, Vector2 pos, float width)
		{
			RectTransform rectTransform = HudLook.Rect(name, Root.transform);
			Vector2 anchorMin = (rectTransform.anchorMax = anchor);
			rectTransform.anchorMin = anchorMin;
			rectTransform.pivot = anchor;
			rectTransform.anchoredPosition = pos;
			rectTransform.sizeDelta = new Vector2(width, 100f);
			HudLook.Box(rectTransform, HudLook.Back, HudLook.Line);
			VerticalLayoutGroup verticalLayoutGroup = rectTransform.gameObject.AddComponent<VerticalLayoutGroup>();
			verticalLayoutGroup.padding = new RectOffset(36, 36, 36, 36);
			verticalLayoutGroup.spacing = 20f;
			verticalLayoutGroup.childControlWidth = true;
			verticalLayoutGroup.childControlHeight = true;
			verticalLayoutGroup.childForceExpandWidth = true;
			verticalLayoutGroup.childForceExpandHeight = false;
			rectTransform.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			return rectTransform;
		}

		private static void Line(Transform parent)
		{
			RectTransform rectTransform = HudLook.Rect("Line", parent);
			Image image = rectTransform.gameObject.AddComponent<Image>();
			image.sprite = HudLook.LineSprite;
			image.type = Image.Type.Sliced;
			image.color = HudLook.Line;
			image.raycastTarget = false;
			LayoutElement layoutElement = rectTransform.gameObject.AddComponent<LayoutElement>();
			float minHeight = (layoutElement.preferredHeight = 12f);
			layoutElement.minHeight = minHeight;
		}

		private static RectTransform Section(Transform parent, string name, out TextMeshProUGUI title)
		{
			RectTransform rectTransform = HudLook.Rect(name, parent);
			VerticalLayoutGroup verticalLayoutGroup = rectTransform.gameObject.AddComponent<VerticalLayoutGroup>();
			verticalLayoutGroup.spacing = 12f;
			verticalLayoutGroup.childControlWidth = true;
			verticalLayoutGroup.childControlHeight = true;
			verticalLayoutGroup.childForceExpandHeight = false;
			verticalLayoutGroup.padding = new RectOffset(0, 0, 0, 12);
			title = HudLook.Label(rectTransform, "Title", title: true, 44f, HudLook.TextSel);
			title.enableWordWrapping = false;
			Line(rectTransform);
			return rectTransform;
		}

		private static RectTransform Grid(Transform parent, string name, int columns, float cell)
		{
			RectTransform rectTransform = HudLook.Rect(name, parent);
			GridLayoutGroup gridLayoutGroup = rectTransform.gameObject.AddComponent<GridLayoutGroup>();
			float num = 568f;
			gridLayoutGroup.spacing = new Vector2(12f, 12f);
			gridLayoutGroup.cellSize = new Vector2((num - 12f * (float)(columns - 1)) / (float)columns, cell);
			gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			gridLayoutGroup.constraintCount = columns;
			return rectTransform;
		}

		private Card MakeCard(Transform parent, string name)
		{
			Card card = new Card();
			card.Box = HudLook.Rect(name, parent);
			card.Fill = HudLook.Box(card.Box, new Color(HudLook.Line.r, HudLook.Line.g, HudLook.Line.b, 0.12f), HudLook.ButtonBorder);
			card.Frame = card.Box.Find("Frame").GetComponent<Image>();
			VerticalLayoutGroup verticalLayoutGroup = card.Box.gameObject.AddComponent<VerticalLayoutGroup>();
			verticalLayoutGroup.padding = new RectOffset(28, 28, 22, 22);
			verticalLayoutGroup.spacing = 10f;
			verticalLayoutGroup.childControlWidth = true;
			verticalLayoutGroup.childControlHeight = true;
			verticalLayoutGroup.childForceExpandHeight = false;
			RectTransform rectTransform = HudLook.Rect("Row", card.Box);
			HorizontalLayoutGroup horizontalLayoutGroup = rectTransform.gameObject.AddComponent<HorizontalLayoutGroup>();
			horizontalLayoutGroup.spacing = 18f;
			horizontalLayoutGroup.childControlWidth = true;
			horizontalLayoutGroup.childControlHeight = true;
			horizontalLayoutGroup.childForceExpandWidth = false;
			horizontalLayoutGroup.childForceExpandHeight = false;
			horizontalLayoutGroup.childAlignment = TextAnchor.MiddleLeft;
			RectTransform rectTransform2 = HudLook.Rect("Swatch", rectTransform);
			card.Swatch = rectTransform2.gameObject.AddComponent<Image>();
			card.Swatch.sprite = HudLook.BgSprite;
			card.Swatch.type = Image.Type.Sliced;
			card.Swatch.pixelsPerUnitMultiplier = 2f;
			LayoutElement layoutElement = rectTransform2.gameObject.AddComponent<LayoutElement>();
			float minWidth = (layoutElement.preferredWidth = 40f);
			layoutElement.minWidth = minWidth;
			minWidth = (layoutElement.preferredHeight = 40f);
			layoutElement.minHeight = minWidth;
			card.Name = HudLook.Label(rectTransform, "Name", title: false, 46f, HudLook.TextSel);
			card.Name.fontStyle = FontStyles.Bold;
			card.Name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
			RectTransform rectTransform3 = HudLook.Rect("Row2", card.Box);
			HorizontalLayoutGroup horizontalLayoutGroup2 = rectTransform3.gameObject.AddComponent<HorizontalLayoutGroup>();
			horizontalLayoutGroup2.spacing = 18f;
			horizontalLayoutGroup2.childControlWidth = true;
			horizontalLayoutGroup2.childControlHeight = true;
			horizontalLayoutGroup2.childForceExpandWidth = false;
			horizontalLayoutGroup2.childForceExpandHeight = false;
			horizontalLayoutGroup2.childAlignment = TextAnchor.MiddleLeft;
			card.Clock = HudLook.Label(rectTransform3, "Clock", title: true, 88f, HudLook.TextSel);
			card.Clock.enableWordWrapping = false;
			LayoutElement layoutElement2 = card.Clock.gameObject.AddComponent<LayoutElement>();
			minWidth = (layoutElement2.preferredWidth = 250f);
			layoutElement2.minWidth = minWidth;
			card.Taken = HudLook.Rect("Taken", rectTransform3);
			GridLayoutGroup gridLayoutGroup = card.Taken.gameObject.AddComponent<GridLayoutGroup>();
			gridLayoutGroup.cellSize = new Vector2(52f, 52f);
			gridLayoutGroup.spacing = new Vector2(2f, 4f);
			gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			gridLayoutGroup.constraintCount = 7;
			LayoutElement layoutElement3 = card.Taken.gameObject.AddComponent<LayoutElement>();
			layoutElement3.minHeight = 52f;
			layoutElement3.flexibleWidth = 1f;
			card.Note = HudLook.Label(card.Box, "Note", title: false, 38f, HudLook.Warn);
			card.Note.gameObject.SetActive(value: false);
			return card;
		}

		private void ClickResign()
		{
			if (Time.unscaledTime < _resignArmed)
			{
				_resignArmed = 0f;
				ChessView.Send(4, "");
			}
			else
			{
				_resignArmed = Time.unscaledTime + 3f;
			}
			_toastDirty = true;
		}

		public void Message(string text)
		{
			if (!string.IsNullOrEmpty(text))
			{
				_toastText = text;
				_toastUntil = Time.unscaledTime + 4f;
				_toastDirty = true;
			}
		}

		private static void SetText(TextMeshProUGUI t, string s)
		{
			if (t.text != s)
			{
				t.text = s;
			}
		}

		private static void SetColor(Graphic t, Color c)
		{
			if (t.color != c)
			{
				t.color = c;
			}
		}

		private static void SetActive(Component c, bool on)
		{
			if (c.gameObject.activeSelf != on)
			{
				c.gameObject.SetActive(on);
			}
		}

		public void Refresh(ChessGame g, uint me, ChessView.Mode mode, bool promoting, int clockSetBase, int clockSetInc, bool hasClock)
		{
			if (!Root.activeSelf)
			{
				Root.SetActive(value: true);
			}
			if (_alone)
			{
				_alone = false;
				SetActive(Left, on: true);
				SetActive(Right, on: true);
				_lastKey = long.MinValue;
			}
			bool flag = Time.unscaledTime < _toastUntil;
			bool flag2 = Time.unscaledTime < _resignArmed;
			long num = ((long)me * 31L + (long)mode) * 31 + (promoting ? 1 : 0) + (hasClock ? 2 : 0) + (flag ? 4 : 0) + (flag2 ? 8 : 0);
			num = num * 1000003 + clockSetBase * 101 + clockSetInc;
			if (g.Timed)
			{
				ClockState clock = g.Clock;
				num = num * 1000003 + (long)NetClock.Shown(NetClock.Left(g, white: true)) * 7919L + NetClock.Shown(NetClock.Left(g, white: false));
				if (clock != null)
				{
					num = num * 131 + clock.Run * 7 + clock.Pause * 3 + clock.Flag + (clock.Running ? 1 : 0) + clock.WhiteEnd * 11;
				}
			}
			if (g == _lastG && num == _lastKey && !_toastDirty)
			{
				return;
			}
			_lastG = g;
			_lastKey = num;
			_toastDirty = false;
			bool flag3 = g.White == me || g.Black == me;
			bool flag4 = g.White == me && g.Black == me;
			bool flag5 = mode != ChessView.Mode.Black;
			Position position = g.Pos();
			FillCard(flag5 ? _bottom : _top, g, white: true, me, position);
			FillCard(flag5 ? _top : _bottom, g, white: false, me, position);
			string detail;
			string s = g.Headline(out detail);
			if (g.Timed && g.Paused && !g.Over)
			{
				detail = "Clock paused";
			}
			if (g.Knocked != 0L && !g.Over)
			{
				detail = ServerCount(g.Knocked) + ((ServerCount(g.Knocked) == 1) ? " piece is" : " pieces are") + " knocked over";
			}
			SetText(_headline, s);
			SetColor(_headline, g.Over ? HudLook.Warn : HudLook.TextSel);
			SetText(_detail, detail);
			SetColor(_detail, (detail == "Check!") ? HudLook.Alarm : (g.Over ? HudLook.Text : HudLook.Warn));
			SetActive(_detail, detail.Length > 0);
			SetText(_last, (g.LastSan.Length > 0) ? ("Last move: " + g.LastSan) : "");
			SetActive(_last, g.LastSan.Length > 0);
			SetActive(_promoBox, promoting && flag3);
			bool flag6 = !g.Free && (g.Last.Length == 0 || g.Over) && (!g.Timed || g.Over);
			bool flag7 = hasClock && flag3 && flag6;
			SetActive(_clockBox, flag7);
			if (flag7)
			{
				SetText(_clockNow, "Each side: " + ClockSetting.Label(clockSetBase, clockSetInc));
				for (int i = 0; i < _minutes.Count; i++)
				{
					_minutes[i].Select(ClockSetting.Minutes[i] * 60 == clockSetBase);
				}
				for (int j = 0; j < _incs.Count; j++)
				{
					_incs[j].Select(ClockSetting.Increments[j] == clockSetInc);
				}
			}
			bool flag8 = flag3 && !g.Over && !g.Free;
			char c = ((!flag4) ? ((g.White == me) ? 'w' : 'b') : (position.WhiteToMove ? 'w' : 'b'));
			Draw.Show(flag8);
			Draw.Set((g.DrawOffer != '-' && g.DrawOffer != c) ? "Accept draw" : ((g.DrawOffer == c) ? "Draw offered" : "Offer draw"));
			Resign.Show(flag8);
			Resign.Set((Time.unscaledTime < _resignArmed) ? "Click again to resign" : "Resign");
			Pause.Show(flag8 && g.Timed && g.Last.Length > 0);
			Pause.Set(g.Paused ? "Resume clock" : (flag4 ? "Pause clock" : ((g.Pause != '-' && g.Pause != c && !flag4) ? "Agree to pause" : ((g.Pause == c && !flag4) ? "Pause asked" : "Ask to pause"))));
			NewGame.Show(flag3 && (g.Over || g.Free || flag4));
			NewGame.Set("New game");
			StandUp.Show(g.Knocked != 0);
			SitWhite.Show(!flag3 && g.White == 0);
			SitBlack.Show(!flag3 && g.Black == 0);
			AlsoOther.Show((g.White == me && g.Black == 0) || (g.Black == me && g.White == 0));
			AlsoOther.Set((g.White == me) ? "Also play Black" : "Also play White");
			Free.Show(flag3);
			Free.Set(g.Free ? "Back to chess rules" : "Play without rules");
			bool flag9 = Time.unscaledTime < _toastUntil && _toastText.Length > 0;
			if (flag9)
			{
				SetText(_toast, _toastText);
			}
			SetActive(Toast, flag9);
		}

		private static int ServerCount(ulong v)
		{
			return ChessServer.CountBits(v);
		}

		private void FillCard(Card c, ChessGame g, bool white, uint me, Position pos)
		{
			uint num = (white ? g.White : g.Black);
			string text = (white ? g.WhiteName : g.BlackName);
			string s = ((num == 0) ? ((white ? "White" : "Black") + " - free seat") : ((string.IsNullOrEmpty(text) ? ("Player " + num) : text) + ((num == me) ? " (you)" : "")));
			SetText(c.Name, s);
			SetColor(c.Name, (num == 0) ? HudLook.Text : HudLook.TextSel);
			SetColor(c.Swatch, white ? new Color(0.94f, 0.92f, 0.86f) : new Color(0.13f, 0.13f, 0.15f));
			bool flag = !g.Over && !g.Free && pos.WhiteToMove == white;
			if (g.Timed)
			{
				int num2 = NetClock.Left(g, white);
				SetText(c.Clock, NetClock.Format(num2));
				bool flag2 = g.Flagged == (white ? 119 : 98);
				bool flag3 = g.ClockSide == (white ? 119 : 98);
				SetColor(c.Clock, flag2 ? HudLook.Alarm : ((flag3 && num2 < 20000) ? HudLook.Warn : (flag3 ? HudLook.TextSel : HudLook.Text)));
			}
			else
			{
				SetText(c.Clock, "");
			}
			SetActive(c.Clock, g.Timed);
			Color c2 = (flag ? new Color(HudLook.Line.r, HudLook.Line.g, HudLook.Line.b, 0.42f) : new Color(HudLook.Line.r, HudLook.Line.g, HudLook.Line.b, 0.1f));
			SetColor(c.Fill, c2);
			SetColor(c.Frame, flag ? HudLook.TextSel : HudLook.ButtonBorder);
			List<int> list = new List<int>();
			int[] array = new int[5] { 5, 4, 3, 2, 1 };
			foreach (int num3 in array)
			{
				int num4 = (white ? (-num3) : num3);
				int num5 = 0;
				for (int j = 0; j < 64; j++)
				{
					if (pos.Sq[j] == num4)
					{
						num5++;
					}
				}
				for (int k = num5; k < StartCount[num3]; k++)
				{
					list.Add(num4);
				}
			}
			string text2 = string.Join(",", list.Select((int x) => x.ToString()).ToArray());
			if (text2 != c.TakenKey)
			{
				c.TakenKey = text2;
				while (c.Icons.Count < list.Count)
				{
					RawImage rawImage = HudLook.Rect("Taken" + c.Icons.Count, c.Taken).gameObject.AddComponent<RawImage>();
					rawImage.raycastTarget = false;
					c.Icons.Add(rawImage);
				}
				for (int num6 = 0; num6 < c.Icons.Count; num6++)
				{
					bool flag4 = num6 < list.Count;
					if (flag4)
					{
						c.Icons[num6].texture = ChessIcons.Get(list[num6]);
					}
					SetActive(c.Icons[num6], flag4);
				}
			}
			SetActive(c.Taken, list.Count > 0);
			SetActive(c.Clock.transform.parent, g.Timed || list.Count > 0);
			string text3 = "";
			char c3 = (white ? 'w' : 'b');
			if (g.Flagged == c3)
			{
				text3 = "Out of time";
			}
			else if (!g.Over && g.DrawOffer == c3)
			{
				text3 = "Offers a draw";
			}
			else if (!g.Over && g.Timed && g.Pause == c3)
			{
				text3 = "Asks to pause the clock";
			}
			else if (!g.Over && g.ClockSide == c3 && pos.WhiteToMove != white)
			{
				text3 = ((num == me) ? "Press your clock" : "Has to press the clock");
			}
			SetText(c.Note, text3);
			SetColor(c.Note, (g.Flagged == c3) ? HudLook.Alarm : HudLook.Warn);
			SetActive(c.Note, text3.Length > 0);
		}

		public IEnumerable<TextMeshProUGUI> Texts()
		{
			return Root.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: false);
		}

		public HudButton Find(string label)
		{
			return All.FirstOrDefault((HudButton b) => b.Visible && b.Label == label);
		}
	}
}

using Core.Values;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chess
{
	public static class HudLook
	{
		private static TMP_FontAsset _text;

		private static TMP_FontAsset _title;

		private static Sprite _bg;

		private static Sprite _border;

		private static Sprite _line;

		private static bool _spritesLooked;

		private static bool _palLooked;

		public static Color Back = new Color(0.02f, 0.06f, 0.09f, 0.9f);

		public static Color Line = new Color(0.196f, 0.529f, 0.745f, 1f);

		public static Color Text = new Color(0.82f, 0.9f, 0.95f, 1f);

		public static Color TextSel = new Color(0.95f, 0.95f, 0.95f, 1f);

		public static Color Bad = new Color(0.75f, 0.25f, 0.22f, 1f);

		public static Color ButtonBg = new Color(0.196f, 0.529f, 0.745f, 1f);

		public static Color ButtonBorder = new Color(0.137f, 0.369f, 0.519f, 1f);

		public static readonly Color Warn = new Color(1f, 0.78f, 0.35f, 1f);

		public static readonly Color Alarm = new Color(1f, 0.52f, 0.46f, 1f);

		public static Sprite BgSprite
		{
			get
			{
				Sprites();
				return _bg;
			}
		}

		public static Sprite BorderSprite
		{
			get
			{
				Sprites();
				return _border;
			}
		}

		public static Sprite LineSprite
		{
			get
			{
				Sprites();
				return _line;
			}
		}

		public static TMP_FontAsset TextFont()
		{
			if (_text == null)
			{
				_text = Find("Mulish");
			}
			return _text ?? TitleFont();
		}

		public static TMP_FontAsset TitleFont()
		{
			if (_title == null)
			{
				_title = Find("Anta");
			}
			return _title ?? _text;
		}

		private static TMP_FontAsset Find(string part)
		{
			TMP_FontAsset[] array = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
			foreach (TMP_FontAsset tMP_FontAsset in array)
			{
				if (tMP_FontAsset != null && tMP_FontAsset.name.Contains(part))
				{
					return tMP_FontAsset;
				}
			}
			return null;
		}

		private static void Sprites()
		{
			if (_spritesLooked && _bg != null)
			{
				return;
			}
			_spritesLooked = true;
			Sprite[] array = Resources.FindObjectsOfTypeAll<Sprite>();
			foreach (Sprite sprite in array)
			{
				if (!(sprite == null))
				{
					if (sprite.name == "unit_bg")
					{
						_bg = sprite;
					}
					else if (sprite.name == "unit_borders")
					{
						_border = sprite;
					}
					else if (sprite.name == "menu_parts_line")
					{
						_line = sprite;
					}
				}
			}
		}

		public static void Palette()
		{
			if (_palLooked)
			{
				return;
			}
			try
			{
				GameColorPalette[] array = Resources.FindObjectsOfTypeAll<GameColorPalette>();
				if (array != null && array.Length != 0)
				{
					_palLooked = true;
					GameColorPalette gameColorPalette = array[0];
					Back = gameColorPalette.uiBackgroundColor;
					Back.a = Mathf.Clamp(Back.a, 0.9f, 0.94f);
					Line = gameColorPalette.uiLineColor;
					Line.a = 1f;
					Text = gameColorPalette.uiTextColor;
					Text.a = 1f;
					TextSel = gameColorPalette.uiTextColorSelected;
					TextSel.a = 1f;
					if (gameColorPalette.uiBadButtonBackgroundColor.a > 0.1f)
					{
						Bad = gameColorPalette.uiBadButtonBackgroundColor;
						Bad.a = 1f;
					}
				}
			}
			catch
			{
			}
		}

		public static void Forget()
		{
			_bg = (_border = (_line = null));
			_spritesLooked = false;
			_palLooked = false;
		}

		public static RectTransform Rect(string name, Transform parent)
		{
			GameObject gameObject = new GameObject(name, typeof(RectTransform));
			gameObject.layer = 5;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			return (RectTransform)gameObject.transform;
		}

		public static Image Box(RectTransform r, Color fill, Color frame)
		{
			Image image = r.gameObject.AddComponent<Image>();
			image.sprite = BgSprite;
			image.type = Image.Type.Sliced;
			image.pixelsPerUnitMultiplier = 2f;
			image.color = fill;
			if (frame.a > 0f)
			{
				RectTransform rectTransform = Rect("Frame", r);
				rectTransform.anchorMin = Vector2.zero;
				rectTransform.anchorMax = Vector2.one;
				Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
				rectTransform.offsetMin = offsetMin;
				rectTransform.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
				Image image2 = rectTransform.gameObject.AddComponent<Image>();
				image2.sprite = BorderSprite;
				image2.type = Image.Type.Sliced;
				image2.pixelsPerUnitMultiplier = 2f;
				image2.color = frame;
				image2.raycastTarget = false;
			}
			return image;
		}

		public static TextMeshProUGUI Label(Transform parent, string name, bool title, float size, Color c, TextAlignmentOptions align = TextAlignmentOptions.Left)
		{
			TextMeshProUGUI textMeshProUGUI = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
			TMP_FontAsset tMP_FontAsset = (title ? TitleFont() : TextFont());
			if (tMP_FontAsset != null)
			{
				textMeshProUGUI.font = tMP_FontAsset;
			}
			textMeshProUGUI.fontSize = size;
			textMeshProUGUI.color = c;
			textMeshProUGUI.alignment = align;
			textMeshProUGUI.enableWordWrapping = true;
			textMeshProUGUI.overflowMode = TextOverflowModes.Overflow;
			textMeshProUGUI.raycastTarget = false;
			textMeshProUGUI.text = "";
			return textMeshProUGUI;
		}
	}
}

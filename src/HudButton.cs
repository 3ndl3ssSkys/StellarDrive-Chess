using System;
using Chess.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chess
{
	public class HudButton
	{
		public GameObject Go;

		public Button Button;

		public TextMeshProUGUI Text;

		public Image Bg;

		private bool _selected;

		private bool _bad;

		private string _label = "";

		public bool Visible => Go.activeInHierarchy;

		public string Label => _label;

		public HudButton(Transform parent, string name, float height, Action onClick, bool bad = false)
		{
			RectTransform rectTransform = HudLook.Rect(name, parent);
			Go = rectTransform.gameObject;
			_bad = bad;
			Bg = HudLook.Box(rectTransform, bad ? HudLook.Bad : HudLook.ButtonBg, bad ? HudLook.Bad : HudLook.ButtonBorder);
			Button = Go.AddComponent<Button>();
			Button.targetGraphic = Bg;
			Button.transition = Selectable.Transition.ColorTint;
			Button.navigation = new Navigation
			{
				mode = Navigation.Mode.None
			};
			Paint();
			Button.onClick.AddListener(delegate
			{
				try
				{
					onClick();
				}
				catch (Exception ex)
				{
					Log.Once("hud-click-" + name, "chess button: " + ex.Message);
				}
			});
			LayoutElement layoutElement = Go.AddComponent<LayoutElement>();
			layoutElement.minHeight = (layoutElement.preferredHeight = height);
			layoutElement.flexibleWidth = 1f;
			Text = HudLook.Label(rectTransform, "Text", title: true, 44f, HudLook.TextSel, TextAlignmentOptions.Center);
			Text.enableWordWrapping = false;
			Text.enableAutoSizing = true;
			Text.fontSizeMin = 36f;
			Text.fontSizeMax = 44f;
			RectTransform rectTransform2 = Text.rectTransform;
			rectTransform2.anchorMin = Vector2.zero;
			rectTransform2.anchorMax = Vector2.one;
			rectTransform2.offsetMin = new Vector2(16f, 6f);
			rectTransform2.offsetMax = new Vector2(-16f, -6f);
		}

		private void Paint()
		{
			ColorBlock colors = Button.colors;
			colors.normalColor = new Color(1f, 1f, 1f, _selected ? 1f : 0.2f);
			colors.highlightedColor = new Color(1f, 1f, 1f, _selected ? 1f : 0.502f);
			colors.selectedColor = colors.normalColor;
			colors.pressedColor = new Color(0.784f, 0.784f, 0.784f, 1f);
			colors.disabledColor = new Color(1f, 1f, 1f, 0.08f);
			colors.colorMultiplier = 1f;
			colors.fadeDuration = 0.08f;
			Button.colors = colors;
		}

		public void Set(string label)
		{
			if (label != _label)
			{
				_label = label;
				Text.text = label;
			}
		}

		public void Show(bool on)
		{
			if (Go.activeSelf != on)
			{
				Go.SetActive(on);
			}
		}

		public void Select(bool on)
		{
			if (on != _selected)
			{
				_selected = on;
				Paint();
			}
		}
	}
}

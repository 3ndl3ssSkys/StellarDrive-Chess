using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Chess.Common;
using MelonLoader.Utils;
using TMPro;
using UI.Common;
using UnityEngine;
using UnityEngine.UI;

namespace Chess
{
	public static class ChessUiDump
	{
		public static IEnumerator Run(Action<string, bool, string> check, Action<string> note)
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("== fonts");
			TMP_FontAsset[] array = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
			foreach (TMP_FontAsset tMP_FontAsset in array)
			{
				stringBuilder.AppendLine(tMP_FontAsset.name + " | material " + ((tMP_FontAsset.material != null) ? tMP_FontAsset.material.name : "-"));
			}
			stringBuilder.AppendLine("== canvas scalers");
			CanvasScaler[] array2 = Resources.FindObjectsOfTypeAll<CanvasScaler>();
			foreach (CanvasScaler canvasScaler in array2)
			{
				stringBuilder.AppendLine(Path(canvasScaler.transform) + " | mode " + canvasScaler.uiScaleMode.ToString() + " ref " + canvasScaler.referenceResolution.ToString() + " match " + canvasScaler.matchWidthOrHeight + " | canvas order " + ((canvasScaler.GetComponent<Canvas>() != null) ? canvasScaler.GetComponent<Canvas>().sortingOrder.ToString() : "-"));
			}
			stringBuilder.AppendLine("== action buttons");
			foreach (ActionButtonStylization item in Resources.FindObjectsOfTypeAll<ActionButtonStylization>().Take(40))
			{
				Button component = item.GetComponent<Button>();
				stringBuilder.AppendLine(Path(item.transform) + " | scene " + item.gameObject.scene.name + " | bg " + Img(item.background) + " | border " + Img(item.border) + " | text " + ((item.buttonText != null) ? (item.buttonText.font?.name + " " + item.buttonText.fontSize + " " + item.buttonText.color) : "-") + " | transition " + ((component != null) ? (component.transition.ToString() + " " + component.colors.normalColor.ToString() + "/" + component.colors.highlightedColor.ToString() + "/" + component.colors.pressedColor) : "-") + " | size " + ((RectTransform)item.transform).rect.size.ToString() + " | comps " + string.Join(",", (from x in item.GetComponentsInChildren<Component>(includeInactive: true)
					select x.GetType().Name).Distinct()));
			}
			stringBuilder.AppendLine("== button bases");
			foreach (ButtonBase item2 in Resources.FindObjectsOfTypeAll<ButtonBase>().Take(10))
			{
				stringBuilder.AppendLine(Path(item2.transform) + " | contour " + Img(Refl.Get(item2, "contourImage") as Image) + " | bg " + Img(Refl.Get(item2, "backgroundImage") as Image));
			}
			stringBuilder.AppendLine("== sprites (frame/border/panel/button/back)");
			foreach (Sprite item3 in (from x in Resources.FindObjectsOfTypeAll<Sprite>()
				where Regex.IsMatch(x.name, "frame|border|panel|button|back|outline|corner|line|window|box", RegexOptions.IgnoreCase)
				select x).Take(200))
			{
				stringBuilder.AppendLine(item3.name + " | " + item3.rect.size.ToString() + " | border " + item3.border.ToString() + " | ppu " + item3.pixelsPerUnit + " | tex " + ((item3.texture != null) ? item3.texture.name : "-"));
			}
			stringBuilder.AppendLine("== images with a sprite in loaded menus (first 300)");
			foreach (Image item4 in (from x in Resources.FindObjectsOfTypeAll<Image>()
				where x.sprite != null
				select x).Take(300))
			{
				stringBuilder.AppendLine(Path(item4.transform) + " | " + Img(item4) + " | size " + item4.rectTransform.rect.size);
			}
			string text = System.IO.Path.Combine(MelonEnvironment.UserDataDirectory, "chess-uidump.txt");
			File.WriteAllText(text, stringBuilder.ToString());
			check("ui dump written", arg2: true, text);
			yield break;
		}

		private static string Img(Image i)
		{
			if (!(i == null))
			{
				return ((i.sprite != null) ? i.sprite.name : "nosprite") + " " + i.type.ToString() + " " + i.color.ToString() + " ppum " + i.pixelsPerUnitMultiplier;
			}
			return "-";
		}

		private static string Path(Transform t)
		{
			string text = t.name;
			Transform parent = t.parent;
			while (parent != null)
			{
				text = parent.name + "/" + text;
				parent = parent.parent;
			}
			return text;
		}
	}
}

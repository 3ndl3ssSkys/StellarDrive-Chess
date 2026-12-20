using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Common;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Parts.Common;
using TMPro;
using UnityEngine;

namespace Chess
{
	public class ChessClockVisual : DefaultShipPartVisuals
	{
		private class Slot
		{
			public int Face;

			public char End;

			public Vector3 Pos;

			public TextMeshPro Text;

			public GameObject PlateW;

			public GameObject PlateB;

			public GameObject Lamp;

			public GameObject Flag;
		}

		public static readonly HashSet<ChessClockVisual> All = new HashSet<ChessClockVisual>();

		public ClockState State = new ClockState();

		public string ShownWhite = "";

		public string ShownBlack = "";

		public string ShownStatus = "";

		public char ShownRunning = '-';

		public char ShownFlag = '-';

		public bool Linked;

		public uint ShipId;

		public ushort PartId;

		public ushort BoardPart;

		private readonly List<Slot> _slots = new List<Slot>();

		private readonly List<TextMeshPro> _status = new List<TextMeshPro>();

		private readonly Transform[] _buttons = new Transform[2];

		private readonly float[] _pressedUntil = new float[2];

		private bool _built;

		private ChessTableVisual _boardVis;

		private float _nextFind;

		private string _lastKey = "";

		private static TMP_FontAsset _digits;

		public int BaseSec => State.BaseSec;

		public int IncSec => State.IncSec;

		public ChessTableVisual BoardVisual
		{
			get
			{
				if (!Linked)
				{
					return null;
				}
				return _boardVis;
			}
		}

		private void OnEnable()
		{
			All.Add(this);
			_nextFind = 0f;
			_lastKey = "";
		}

		private void OnDisable()
		{
			All.Remove(this);
			Linked = false;
		}

		public override void SetNetworkState(IStatefulPartState state)
		{
			Apply(state);
		}

		public override void ReactToNetworkStateChange(StatefulPartStateChangeEvent change)
		{
			Apply(change.NewState);
		}

		private void Apply(IStatefulPartState state)
		{
			BeaconState beaconState = state as BeaconState;
			if (!(beaconState == null))
			{
				char whiteEnd = State.WhiteEnd;
				bool linked = State.Linked;
				State = ClockState.Decode(beaconState.Name);
				State.WhiteEnd = whiteEnd;
				State.Linked = linked;
				_lastKey = "";
			}
		}

		public void PressFx(char end)
		{
			int num = ((end != 'a') ? 1 : 0);
			_pressedUntil[num] = Time.unscaledTime + 0.18f;
			_lastKey = "";
		}

		private void Build()
		{
			if (_built)
			{
				return;
			}
			_built = true;
			foreach (Transform item in base.transform.Cast<Transform>().ToList())
			{
				if (item.GetComponent<TextMeshPro>() != null || Generated(item.name))
				{
					item.gameObject.SetActive(value: false);
					UnityEngine.Object.Destroy(item.gameObject);
				}
			}
			TMP_FontAsset tMP_FontAsset = HudLook.TitleFont() ?? PartKit.Font();
			float num = 0.06f;
			float num2 = 0.11f;
			float num3 = Mathf.Sqrt(num * num + num2 * num2);
			for (int i = 0; i < 2; i++)
			{
				float num4 = ((i == 0) ? 1f : (-1f));
				Vector3 vector = new Vector3(0f, num, num2 * num4) / num3;
				Vector3 vector2 = new Vector3(0f, num2, (0f - num) * num4) / num3;
				Vector3 vector3 = new Vector3(0f, 0.03f, num4 * (0.04f + num)) + vector * 0.0015f;
				Quaternion quaternion = Quaternion.LookRotation(-vector, vector2);
				Vector3 vector4 = quaternion * Vector3.right;
				bool[] array = new bool[2] { true, false };
				for (int j = 0; j < array.Length; j++)
				{
					bool flag = array[j];
					Vector3 vector5 = vector4 * (flag ? (-0.085f) : 0.085f);
					Slot slot = new Slot
					{
						Face = i,
						Pos = vector3 + vector2 * (num3 * 0.5f) + vector5
					};
					slot.End = ((slot.Pos.x > 0f) ? 'a' : 'b');
					slot.Text = DigitText("ClockTime" + i + (flag ? "L" : "R"), vector3 + vector2 * (num3 * 0.56f) + vector5, quaternion, 0.16f, 0.09f);
					slot.PlateW = Blob("ClockPlateW" + i + flag, vector3 + vector2 * 0.009f + vector5, new Vector3(0.15f, 0.003f, 0.008f), quaternion, new Color(0.95f, 0.93f, 0.88f), 0.35f);
					slot.PlateB = Blob("ClockPlateB" + i + flag, vector3 + vector2 * 0.009f + vector5, new Vector3(0.15f, 0.003f, 0.008f), quaternion, new Color(0.06f, 0.06f, 0.07f), 0f);
					slot.Lamp = Blob("ClockLamp" + i + flag, vector3 + vector2 * (num3 - 0.01f) + vector5, new Vector3(0.07f, 0.003f, 0.008f), quaternion, new Color(0.35f, 1f, 0.45f), 2.2f);
					slot.Flag = Blob("ClockFlag" + i + flag, vector3 + vector2 * (num3 * 0.55f) + vector4 * (flag ? (-0.176f) : 0.176f), new Vector3(0.01f, 0.003f, 0.045f), quaternion, new Color(1f, 0.15f, 0.12f), 2.4f);
					Rim(slot.PlateB);
					slot.PlateW.SetActive(value: false);
					slot.PlateB.SetActive(value: false);
					slot.Flag.SetActive(value: false);
					_slots.Add(slot);
				}
				TextMeshPro textMeshPro = PartKit.Text(base.transform, "ClockStatus" + i, vector3 + vector2 * 0.024f, quaternion, 0.4f, new Color(0.85f, 0.78f, 0.62f));
				if (tMP_FontAsset != null)
				{
					textMeshPro.font = tMP_FontAsset;
				}
				textMeshPro.rectTransform.sizeDelta = new Vector2(0.16f, 0.02f);
				textMeshPro.enableWordWrapping = false;
				textMeshPro.enableAutoSizing = true;
				textMeshPro.fontSizeMin = 0.15f;
				textMeshPro.fontSizeMax = 0.4f;
				_status.Add(textMeshPro);
			}
			for (int k = 0; k < 2; k++)
			{
				float side = ((k == 0) ? 1f : (-1f));
				Vector3 vector6 = ChessModels.ClockEndN(side);
				Vector3 vector7 = ChessModels.ClockEndU(side);
				Quaternion quaternion2 = Quaternion.LookRotation(-vector6, vector7);
				Vector3 vector8 = quaternion2 * Vector3.right;
				Vector3 vector9 = ChessModels.ClockEndFoot(side) + vector6 * 0.0018f;
				float num5 = 0.17f;
				bool[] array = new bool[2] { true, false };
				for (int j = 0; j < array.Length; j++)
				{
					bool flag2 = array[j];
					float num6 = (flag2 ? (num5 * 0.29f) : (num5 * 0.71f));
					Vector3 vector10 = vector9 + vector7 * num6;
					Slot slot2 = new Slot
					{
						Face = 2 + k,
						Pos = vector10
					};
					slot2.End = ((k == 0 == flag2) ? 'a' : 'b');
					slot2.Text = DigitText("ClockEndTime" + k + (flag2 ? "N" : "F"), vector10 + vector8 * 0.009f, quaternion2, 0.158f, 0.09f);
					slot2.PlateW = Blob("ClockEndPlateW" + k + flag2, vector10 - vector8 * 0.083f, new Vector3(0.012f, 0.003f, 0.05f), quaternion2, new Color(0.95f, 0.93f, 0.88f), 0.35f);
					slot2.PlateB = Blob("ClockEndPlateB" + k + flag2, vector10 - vector8 * 0.083f, new Vector3(0.012f, 0.003f, 0.05f), quaternion2, new Color(0.06f, 0.06f, 0.07f), 0f);
					slot2.Lamp = Blob("ClockEndLamp" + k + flag2, vector10 - vector7 * 0.034f + vector8 * 0.009f, new Vector3(0.13f, 0.003f, 0.0045f), quaternion2, new Color(0.35f, 1f, 0.45f), 2.2f);
					slot2.Flag = Blob("ClockEndFlag" + k + flag2, vector10 - vector7 * 0.034f + vector8 * 0.009f, new Vector3(0.13f, 0.003f, 0.0045f), quaternion2, new Color(1f, 0.15f, 0.12f), 2.4f);
					Rim(slot2.PlateB);
					slot2.PlateW.SetActive(value: false);
					slot2.PlateB.SetActive(value: false);
					slot2.Flag.SetActive(value: false);
					_slots.Add(slot2);
				}
			}
			for (int l = 0; l < 2; l++)
			{
				_buttons[l] = base.transform.Find("ClockButton" + l);
			}
			float num7 = 0.1488f;
			KeyValuePair<float, string>[] array2 = new KeyValuePair<float, string>[3]
			{
				new KeyValuePair<float, string>(-0.05f, "MIN"),
				new KeyValuePair<float, string>(0.05f, "+SEC"),
				new KeyValuePair<float, string>(0f, "II")
			};
			for (int j = 0; j < array2.Length; j++)
			{
				KeyValuePair<float, string> keyValuePair = array2[j];
				for (int m = 0; m < 2; m++)
				{
					float num8 = ((m == 0) ? 1f : (-1f));
					Quaternion localRot = Quaternion.LookRotation(Vector3.down, new Vector3(0f, 0f, 0f - num8));
					float y = ((keyValuePair.Value == "II") ? 0.1505f : num7);
					TextMeshPro textMeshPro2 = PartKit.Text(base.transform, "ClockKeyLabel" + keyValuePair.Value + m, new Vector3(keyValuePair.Key, y, num8 * ((keyValuePair.Value == "II") ? 0.0075f : 0.017f)), localRot, 0.3f, (keyValuePair.Value == "II") ? new Color(1f, 0.93f, 0.85f) : new Color(0.95f, 0.9f, 0.78f));
					TMP_FontAsset tMP_FontAsset2 = DigitFont();
					if (tMP_FontAsset2 != null)
					{
						textMeshPro2.font = tMP_FontAsset2;
					}
					textMeshPro2.fontStyle = FontStyles.Bold;
					textMeshPro2.rectTransform.sizeDelta = ((keyValuePair.Value == "II") ? new Vector2(0.024f, 0.016f) : new Vector2(0.038f, 0.026f));
					textMeshPro2.enableWordWrapping = false;
					textMeshPro2.enableAutoSizing = true;
					textMeshPro2.fontSizeMin = 0.06f;
					textMeshPro2.fontSizeMax = 0.4f;
					textMeshPro2.text = keyValuePair.Value;
				}
			}
		}

		private static bool Generated(string n)
		{
			string[] array = new string[6] { "ClockPlate", "ClockLamp", "ClockFlag", "ClockEndPlate", "ClockEndLamp", "ClockEndFlag" };
			foreach (string value in array)
			{
				if (n.StartsWith(value, StringComparison.Ordinal))
				{
					return true;
				}
			}
			return false;
		}

		private TextMeshPro DigitText(string name, Vector3 pos, Quaternion rot, float w, float h)
		{
			TextMeshPro textMeshPro = PartKit.Text(base.transform, name, pos, rot, 1f, new Color(1f, 0.9f, 0.62f));
			TMP_FontAsset tMP_FontAsset = DigitFont();
			if (tMP_FontAsset != null)
			{
				textMeshPro.font = tMP_FontAsset;
			}
			textMeshPro.fontStyle = FontStyles.Bold;
			textMeshPro.transform.localScale = new Vector3(0.78f, 1f, 1f);
			textMeshPro.rectTransform.sizeDelta = new Vector2(w / 0.78f, h);
			textMeshPro.enableWordWrapping = false;
			textMeshPro.overflowMode = TextOverflowModes.Overflow;
			textMeshPro.margin = Vector4.zero;
			textMeshPro.enableAutoSizing = true;
			textMeshPro.fontSizeMin = 0.2f;
			textMeshPro.fontSizeMax = 4f;
			return textMeshPro;
		}

		public static TMP_FontAsset DigitFont()
		{
			if (_digits != null)
			{
				return _digits;
			}
			TMP_FontAsset[] array = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
			foreach (TMP_FontAsset tMP_FontAsset in array)
			{
				if (tMP_FontAsset != null && tMP_FontAsset.name == "LiberationSans SDF")
				{
					return _digits = tMP_FontAsset;
				}
			}
			array = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
			foreach (TMP_FontAsset tMP_FontAsset2 in array)
			{
				if (tMP_FontAsset2 != null && tMP_FontAsset2.name.Contains("Mulish"))
				{
					return _digits = tMP_FontAsset2;
				}
			}
			return PartKit.Font();
		}

		private static void Rim(GameObject plate)
		{
			GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
			UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
			obj.name = plate.name + "Rim";
			obj.transform.SetParent(plate.transform, worldPositionStays: false);
			Vector3 localScale = plate.transform.localScale;
			obj.transform.localPosition = new Vector3(0f, 0.25f, 0f);
			obj.transform.localScale = new Vector3(1f + 0.003f / localScale.x, 1f, 1f + 0.003f / localScale.z);
			Color color = new Color(0.78f, 0.75f, 0.68f);
			obj.GetComponent<MeshRenderer>().sharedMaterial = Looks.Get("chessclockrim", color, 0.6f, 0f, color * 0.25f);
		}

		private GameObject Blob(string name, Vector3 pos, Vector3 size, Quaternion rot, Color c, float glow)
		{
			GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
			UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
			obj.name = name;
			obj.transform.SetParent(base.transform, worldPositionStays: false);
			obj.transform.localPosition = pos;
			obj.transform.localRotation = rot * Quaternion.Euler(90f, 0f, 0f);
			obj.transform.localScale = size;
			obj.GetComponent<MeshRenderer>().sharedMaterial = Looks.Get("chessclock" + ColorUtility.ToHtmlStringRGB(c), c, 0.6f, 0f, c * glow);
			return obj;
		}

		private void FindLink()
		{
			if (Time.unscaledTime < _nextFind)
			{
				return;
			}
			_nextFind = Time.unscaledTime + 1f;
			bool linked = Linked;
			char whiteEnd = State.WhiteEnd;
			Linked = false;
			BoardPart = 0;
			_boardVis = null;
			if (!ChessLink.Locate(this, (ushort id) => id == 9403, out var shipId, out var ship, out var part))
			{
				State.Linked = false;
				return;
			}
			ShipId = shipId;
			PartId = part.Id;
			StatefulPart statefulPart = ChessLink.BoardFor(ship, part);
			if (statefulPart != null)
			{
				BoardPart = statefulPart.Id;
				Linked = true;
				_boardVis = ChessView.VisualOf(new PartContext
				{
					ShipId = shipId,
					PartId = statefulPart.Id
				});
				State.WhiteEnd = ChessLink.WhiteEnd(part, statefulPart);
			}
			State.Linked = Linked;
			if (Linked != linked || State.WhiteEnd != whiteEnd)
			{
				_lastKey = "";
			}
		}

		private void Update()
		{
			Build();
			FindLink();
			ClockState state = State;
			int num = NetClock.Shown(state.Left('a'));
			int num2 = NetClock.Shown(state.Left('b'));
			bool flag = Time.unscaledTime < _pressedUntil[0];
			bool flag2 = Time.unscaledTime < _pressedUntil[1];
			char c = (state.Running ? state.Run : '-');
			string text = num + "|" + num2 + "|" + c + state.Flag + state.Pause + state.BaseSec + "|" + state.IncSec + (Linked ? state.WhiteEnd : '-') + (flag ? "A" : "") + (flag2 ? "B" : "");
			if (text == _lastKey)
			{
				return;
			}
			_lastKey = text;
			string text2 = NetClock.Format(state.Left('a'));
			string text3 = NetClock.Format(state.Left('b'));
			char c2 = (Linked ? state.WhiteEnd : 'a');
			ShownWhite = ((c2 == 'a') ? text2 : text3);
			ShownBlack = ((c2 == 'a') ? text3 : text2);
			ShownRunning = ((c == '-') ? '-' : ((c == c2) ? 'w' : 'b'));
			ShownFlag = ((state.Flag == '-') ? '-' : ((state.Flag == c2) ? 'w' : 'b'));
			string text4 = (ShownStatus = ((state.Flag != '-') ? "TIME UP" : (state.Paused ? "PAUSED" : ClockSetting.Label(state.BaseSec, state.IncSec).ToUpperInvariant())));
			foreach (TextMeshPro item in _status)
			{
				if (item.text != text4)
				{
					item.text = text4;
				}
			}
			foreach (Slot slot in _slots)
			{
				char end = slot.End;
				slot.Text.text = ((end == 'a') ? text2 : text3);
				slot.Text.color = ((state.Flag == end) ? new Color(1f, 0.3f, 0.25f) : ((c == end) ? new Color(1f, 0.95f, 0.78f) : new Color(0.9f, 0.8f, 0.6f)));
				bool flag3 = c == end || (state.Paused && state.Run == end);
				if (slot.Lamp.activeSelf != flag3)
				{
					slot.Lamp.SetActive(flag3);
				}
				if (slot.Flag.activeSelf != (state.Flag == end))
				{
					slot.Flag.SetActive(state.Flag == end);
				}
				bool flag4 = Linked && end == state.WhiteEnd;
				bool flag5 = Linked && end != state.WhiteEnd;
				if (slot.PlateW.activeSelf != flag4)
				{
					slot.PlateW.SetActive(flag4);
				}
				if (slot.PlateB.activeSelf != flag5)
				{
					slot.PlateB.SetActive(flag5);
				}
			}
			for (int i = 0; i < 2; i++)
			{
				if (!(_buttons[i] == null))
				{
					char c3 = ((i == 0) ? 'a' : 'b');
					float num3 = (((i == 0) ? flag : flag2) ? 0f : ((c == c3) ? 9f : ((c == '-') ? 5f : 1.5f)));
					_buttons[i].localRotation = Quaternion.Euler(0f, 0f, (i == 0) ? num3 : (0f - num3));
				}
			}
			if (flag || flag2)
			{
				_lastKey = "";
			}
		}
	}
}

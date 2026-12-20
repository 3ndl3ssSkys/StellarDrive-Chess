using System;
using System.Collections.Generic;
using Chess.Common;
using TMPro;
using UnityEngine;

namespace Chess
{
	public static class ChessModels
	{
		public const float TableHalf = 0.93f;

		public const float Square = 0.16f;

		public const float PieceScale = 2.2857141f;

		public const float TopY = 0.8f;

		public const float BoardY = 0.826f;

		public const float Frame = 0.06f;

		public const float Half = 0.64f;

		public const float ClockLen = 0.7f;

		public const float ClockBaseH = 0.03f;

		public const float ClockBaseD = 0.21f;

		public const float ClockTopD = 0.08f;

		public const float ClockSlopeDz = 0.06f;

		public const float ClockSlopeDy = 0.11f;

		public const float ClockEndUp = 55f;

		public const float ClockEndL = 0.17f;

		public const float ClockEndW = 0.2f;

		public const float ClockEndLip = 0.006f;

		public const float ClockMinX = -0.05f;

		public const float ClockIncX = 0.05f;

		public const float ClockKeyH = 0.008f;

		public const float ClockPaddleX = 0.078f;

		public const float ClockPaddleL = 0.128f;

		public const float ClockPaddleW = 0.086f;

		public const float ClockButtonX = 0.142f;

		private static readonly Dictionary<int, Mesh> _meshes = new Dictionary<int, Mesh>();

		public static Vector3 SquareCenter(int sq)
		{
			return new Vector3(((float)Position.File(sq) - 3.5f) * 0.16f, 0.826f, ((float)Position.Rank(sq) - 3.5f) * 0.16f);
		}

		public static int SquareAt(Vector3 local)
		{
			int num = Mathf.FloorToInt(local.x / 0.16f + 4f);
			int num2 = Mathf.FloorToInt(local.z / 0.16f + 4f);
			if (num < 0 || num >= 8 || num2 < 0 || num2 >= 8)
			{
				return -1;
			}
			return num + 8 * num2;
		}

		public static Material Mat()
		{
			return Looks.Get("chess", Color.white, 0.55f, 0.05f);
		}

		public static void BuildTable(Transform visual)
		{
			Material mat = Mat();
			MeshKit meshKit = new MeshKit
			{
				Pal = Palette.Brown
			};
			float[] array = new float[2] { -0.8f, 0.8f };
			foreach (float x in array)
			{
				float[] array2 = new float[2] { -0.8f, 0.8f };
				foreach (float z in array2)
				{
					meshKit.Lathe(new Vector3(x, 0f, z), new List<Vector2>
					{
						new Vector2(0.055f, 0f),
						new Vector2(0.06f, 0.03f),
						new Vector2(0.045f, 0.07f),
						new Vector2(0.04f, 0.3f),
						new Vector2(0.052f, 0.34f),
						new Vector2(0.04f, 0.38f),
						new Vector2(0.042f, 0.62f),
						new Vector2(0.06f, 0.66f),
						new Vector2(0.06f, 0.72f)
					}, 12, 8, capBottom: true, capTop: false);
				}
			}
			meshKit.BevelBox(new Vector3(0f, 0.7f, -0.8f), new Vector3(1.6f, 0.1f, 0.05f), 0.01f);
			meshKit.BevelBox(new Vector3(0f, 0.7f, 0.8f), new Vector3(1.6f, 0.1f, 0.05f), 0.01f);
			meshKit.BevelBox(new Vector3(-0.8f, 0.7f, 0f), new Vector3(0.05f, 0.1f, 1.6f), 0.01f);
			meshKit.BevelBox(new Vector3(0.8f, 0.7f, 0f), new Vector3(0.05f, 0.1f, 1.6f), 0.01f);
			meshKit.BevelBox(new Vector3(0f, 0.77500004f, 0f), new Vector3(1.86f, 0.05f, 1.86f), 0.015f);
			meshKit.ToObject("Table", visual, mat);
			BoardOn(visual, ChessDims.Table, mat);
			Kind(visual, 0);
		}

		public static void BuildFloorBoard(Transform visual)
		{
			BuildLowBoard(visual, ChessDims.Floor);
		}

		public static void BuildSmallBoard(Transform visual)
		{
			BuildLowBoard(visual, ChessDims.Small);
		}

		private static void BuildLowBoard(Transform visual, ChessDims d)
		{
			Material mat = Mat();
			MeshKit meshKit = new MeshKit();
			meshKit.Pal = Palette.Brown;
			meshKit.BevelBox(new Vector3(0f, d.TopY * 0.5f, 0f), new Vector3(d.Extent * 2f, d.TopY, d.Extent * 2f), Mathf.Min(0.012f, d.TopY * 0.4f));
			meshKit.ToObject("Base", visual, mat);
			BoardOn(visual, d, mat);
			Kind(visual, d.Kind);
		}

		private static void Kind(Transform visual, int kind)
		{
			new GameObject("ChessKind" + kind).transform.SetParent(visual, worldPositionStays: false);
		}

		public static int KindOf(Transform visual)
		{
			for (int num = 2; num >= 1; num--)
			{
				if (visual.Find("ChessKind" + num) != null)
				{
					return num;
				}
			}
			return 0;
		}

		private static void BoardOn(Transform visual, ChessDims d, Material mat)
		{
			MeshKit meshKit = new MeshKit();
			meshKit.Pal = Palette.Dark;
			float num = d.Half + d.Frame;
			meshKit.BevelBox(new Vector3(0f, d.TopY + (d.BoardY - d.TopY) * 0.5f, 0f), new Vector3(num * 2f, d.BoardY - d.TopY, num * 2f), Mathf.Min(0.008f, (d.BoardY - d.TopY) * 0.3f));
			meshKit.ToObject("BoardFrame", visual, mat);
			MeshKit meshKit2 = new MeshKit();
			Vector3 vector = Vector3.up * 0.0005f;
			for (int i = 0; i < 64; i++)
			{
				bool flag = ((Position.File(i) + Position.Rank(i)) & 1) == 0;
				meshKit2.Pal = (flag ? Palette.Brown : Palette.Beige);
				Vector3 vector2 = d.SquareCenter(i);
				float num2 = d.Square * 0.5f;
				meshKit2.Quad(new Vector3(vector2.x - num2, d.BoardY, vector2.z - num2) + vector, new Vector3(vector2.x - num2, d.BoardY, vector2.z + num2) + vector, new Vector3(vector2.x + num2, d.BoardY, vector2.z + num2) + vector, new Vector3(vector2.x + num2, d.BoardY, vector2.z - num2) + vector, flag ? 4 : 0);
			}
			meshKit2.ToObject("Squares", visual, mat);
			Color c = new Color(0.86f, 0.8f, 0.66f);
			float view = d.View;
			for (int j = 0; j < 8; j++)
			{
				float num3 = ((float)j - 3.5f) * d.Square;
				Letter(visual, ((char)(97 + j)).ToString(), new Vector3(num3, d.BoardY + 0.001f, 0f - d.Half - d.Frame * 0.5f), c, view);
				Letter(visual, ((char)(49 + j)).ToString(), new Vector3(0f - d.Half - d.Frame * 0.5f, d.BoardY + 0.001f, num3), c, view);
			}
		}

		private static void Letter(Transform parent, string s, Vector3 at, Color c, float scale)
		{
			TextMeshPro textMeshPro = PartKit.Text(parent, "Label" + s, at, Quaternion.Euler(90f, 0f, 0f), 0.36f * scale, c);
			textMeshPro.rectTransform.sizeDelta = new Vector2(0.06f, 0.06f) * scale;
			textMeshPro.alignment = TextAlignmentOptions.Center;
			textMeshPro.text = s;
		}

		public static Vector3 ClockEndN(float side)
		{
			float f = 0.9599311f;
			return new Vector3(side * Mathf.Cos(f), Mathf.Sin(f), 0f);
		}

		public static Vector3 ClockEndU(float side)
		{
			float f = 0.9599311f;
			return new Vector3((0f - side) * Mathf.Sin(f), Mathf.Cos(f), 0f);
		}

		public static Vector3 ClockEndFoot(float side)
		{
			return new Vector3(side * 0.7f * 0.5f, 0.036f, 0f);
		}

		public static void BuildClock(Transform visual)
		{
			Material mat = Mat();
			MeshKit meshKit = new MeshKit();
			meshKit.Pal = Palette.Brown;
			meshKit.BevelBox(new Vector3(0f, 0.015f, 0f), new Vector3(0.7f, 0.03f, 0.21f), 0.005f);
			float y = 0.11f;
			float num = 0.099999994f;
			float num2 = 0.04f;
			List<Vector2> outline = new List<Vector2>
			{
				new Vector2(0f - num, 0f),
				new Vector2(num, 0f),
				new Vector2(num2, y),
				new Vector2(0f - num2, y)
			};
			meshKit.M = Matrix4x4.TRS(new Vector3(0f, 0.03f, 0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
			float num3 = ClockEndFoot(1f).x + ClockEndU(1f).x * 0.17f - 0.012f;
			meshKit.Extrude(outline, 0f - num3, num3, 0, 13, 0);
			meshKit.M = Matrix4x4.identity;
			meshKit.ToObject("ClockBody", visual, mat);
			MeshKit meshKit2 = new MeshKit
			{
				Pal = Palette.Dark
			};
			float[] array = new float[2] { 1f, -1f };
			foreach (float num4 in array)
			{
				float num5 = ClockEndFoot(1f).x + ClockEndU(1f).x * 0.17f - 0.02f;
				float x = 0f - num5;
				Vector3 vector = new Vector3(0f, 0.06f, 0.11f * num4).normalized * 0.0008f;
				Vector3 vector2 = new Vector3(0f, 0.11f, -0.06f * num4);
				Vector3 vector3 = new Vector3(0f, 0.03f, num4 * num) + vector;
				Vector3 vector4 = vector3 + vector2 * 0.02f;
				Vector3 vector5 = vector3 + vector2 * 0.97f;
				if (num4 > 0f)
				{
					meshKit2.Quad(new Vector3(num5, vector4.y, vector4.z), new Vector3(num5, vector5.y, vector5.z), new Vector3(x, vector5.y, vector5.z), new Vector3(x, vector4.y, vector4.z), 14);
				}
				else
				{
					meshKit2.Quad(new Vector3(x, vector4.y, vector4.z), new Vector3(x, vector5.y, vector5.z), new Vector3(num5, vector5.y, vector5.z), new Vector3(num5, vector4.y, vector4.z), 14);
				}
			}
			MeshKit meshKit3 = new MeshKit
			{
				Pal = Palette.Brown
			};
			array = new float[2] { 1f, -1f };
			foreach (float num6 in array)
			{
				Vector3 vector6 = ClockEndN(num6);
				Vector3 vector7 = ClockEndU(num6);
				Vector3 vector8 = ClockEndFoot(num6);
				Vector3 vector9 = vector8 + vector7 * 0.17f;
				float x2 = num6 * 0.7f * 0.5f;
				float x3 = vector9.x - num6 * 0.012f;
				float y2 = 0.03f;
				float y3 = vector9.y;
				List<Vector2> list = new List<Vector2>
				{
					new Vector2(x3, y2),
					new Vector2(x2, y2),
					new Vector2(x2, vector8.y),
					new Vector2(vector9.x, y3),
					new Vector2(x3, y3)
				};
				if (num6 < 0f)
				{
					list.Reverse();
				}
				meshKit3.Extrude(list, -0.1f, 0.1f, 0, 13, 0);
				Vector3 vector10 = vector6 * 0.0008f;
				Vector3 vector11 = vector8 + vector7 * 0.006f + vector10;
				Vector3 vector12 = vector9 - vector7 * 0.006f + vector10;
				float z = -0.092f;
				float z2 = 0.092f;
				if (num6 > 0f)
				{
					meshKit2.Quad(new Vector3(vector11.x, vector11.y, z), new Vector3(vector12.x, vector12.y, z), new Vector3(vector12.x, vector12.y, z2), new Vector3(vector11.x, vector11.y, z2), 14);
				}
				else
				{
					meshKit2.Quad(new Vector3(vector11.x, vector11.y, z2), new Vector3(vector12.x, vector12.y, z2), new Vector3(vector12.x, vector12.y, z), new Vector3(vector11.x, vector11.y, z), 14);
				}
			}
			meshKit3.ToObject("ClockEnds", visual, mat);
			meshKit2.ToObject("ClockGlass", visual, mat);
			for (int j = 0; j < 2; j++)
			{
				float num7 = ((j == 0) ? 1f : (-1f));
				MeshKit meshKit4 = new MeshKit
				{
					Pal = Palette.Dark
				};
				meshKit4.BevelBox(new Vector3(num7 * 0.128f * 0.5f, 0.006f, 0f), new Vector3(0.128f, 0.012f, 0.086f), 0.003f, 8, 8, 8);
				for (int k = 0; k < 4; k++)
				{
					meshKit4.BevelBox(new Vector3(num7 * (0.11400001f - (float)k * 0.011f), 0.0125f, 0f), new Vector3(0.005f, 0.003f, 0.068f), 0.001f, 8, 8, 8);
				}
				meshKit4.BevelBox(new Vector3(num7 * 0.128f * 0.72f, -0.02f, 0f), new Vector3(0.03f, 0.042f, 0.04f), 0.002f, 8, 8, 8);
				meshKit4.ToObject("ClockButton" + j, visual, mat).transform.localPosition = new Vector3(num7 * 0.078f, 0.143f, 0f);
			}
			MeshKit meshKit5 = new MeshKit();
			meshKit5.Pal = Palette.Light;
			meshKit5.Lathe(Vector3.zero, new List<Vector2>
			{
				new Vector2(0.018f, 0f),
				new Vector2(0.018f, 0.007f),
				new Vector2(0.015f, 0.01f),
				new Vector2(0f, 0.01f)
			}, 12);
			meshKit5.ToObject("ClockPause", visual, Looks.Get("chessclockpause", new Color(0.72f, 0.16f, 0.12f), 0.6f)).transform.localPosition = new Vector3(0f, 0.14f, 0f);
			KeyValuePair<string, float>[] array2 = new KeyValuePair<string, float>[2]
			{
				new KeyValuePair<string, float>("ClockMin", -0.05f),
				new KeyValuePair<string, float>("ClockInc", 0.05f)
			};
			for (int i = 0; i < array2.Length; i++)
			{
				KeyValuePair<string, float> keyValuePair = array2[i];
				MeshKit meshKit6 = new MeshKit();
				meshKit6.Pal = Palette.Dark;
				meshKit6.BevelBox(new Vector3(0f, 0.004f, 0f), new Vector3(0.042f, 0.008f, 0.068f), 0.002f, 8, 8, 8);
				meshKit6.ToObject(keyValuePair.Key, visual, mat).transform.localPosition = new Vector3(keyValuePair.Value, 0.14f, 0f);
			}
		}

		public static GameObject Crown(Transform parent, string name, Vector2 fill, Vector2 rim, float k, Material mat)
		{
			List<List<Vector2>> list = new List<List<Vector2>>
			{
				new List<Vector2>
				{
					new Vector2(-1f, 0f),
					new Vector2(1f, 0f),
					new Vector2(1f, 0.35f),
					new Vector2(-1f, 0.35f)
				},
				new List<Vector2>
				{
					new Vector2(-1f, 0.35f),
					new Vector2(-0.4f, 0.35f),
					new Vector2(-1.12f, 1f)
				},
				new List<Vector2>
				{
					new Vector2(-0.4f, 0.35f),
					new Vector2(0.4f, 0.35f),
					new Vector2(0f, 1.2f)
				},
				new List<Vector2>
				{
					new Vector2(0.4f, 0.35f),
					new Vector2(1f, 0.35f),
					new Vector2(1.12f, 1f)
				}
			};
			Vector2[] array = new Vector2[3]
			{
				new Vector2(-1.12f, 1f),
				new Vector2(0f, 1.2f),
				new Vector2(1.12f, 1f)
			};
			foreach (Vector2 vector in array)
			{
				list.Add(new List<Vector2>
				{
					vector + new Vector2(0f, -0.02f),
					vector + new Vector2(0.11f, 0.1f),
					vector + new Vector2(0f, 0.22f),
					vector + new Vector2(-0.11f, 0.1f)
				});
			}
			GameObject gameObject = new GameObject(name);
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			float num = 0.0016f;
			Matrix4x4 m = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90f, 0f, 0f), Vector3.one);
			MeshKit meshKit = new MeshKit
			{
				Pal = rim
			};
			Vector2 vector2 = new Vector2(0f, 0.6f);
			foreach (List<Vector2> item in list)
			{
				List<Vector2> list2 = new List<Vector2>();
				foreach (Vector2 item2 in item)
				{
					list2.Add((vector2 + (item2 - vector2) * 1.07f) * k + new Vector2(0f, 0f));
				}
				meshKit.M = m;
				meshKit.Extrude(list2, 0f - num, 0f, 12, 12, 12);
			}
			meshKit.ToObject("Rim", gameObject.transform, mat);
			MeshKit meshKit2 = new MeshKit
			{
				Pal = fill
			};
			foreach (List<Vector2> item3 in list)
			{
				List<Vector2> list3 = new List<Vector2>();
				foreach (Vector2 item4 in item3)
				{
					list3.Add(item4 * k);
				}
				meshKit2.M = m;
				meshKit2.Extrude(list3, -2f * num, 0f - num, 12, 12, 12);
			}
			meshKit2.ToObject("Fill", gameObject.transform, mat);
			return gameObject;
		}

		public static Mesh PieceMesh(int code)
		{
			if (_meshes.TryGetValue(code, out var value) && value != null)
			{
				return value;
			}
			MeshKit meshKit = new MeshKit
			{
				Pal = ((code > 0) ? Palette.Light : Palette.Dark)
			};
			int num = Math.Abs(code);
			List<Vector2> list = new List<Vector2>(new List<Vector2>
			{
				new Vector2(0.021f, 0f),
				new Vector2(0.021f, 0.0045f),
				new Vector2(0.018f, 0.0075f),
				new Vector2(0.014f, 0.0095f)
			});
			switch (num)
			{
			case 1:
				list.AddRange(new Vector2[5]
				{
					new Vector2(0.0095f, 0.017f),
					new Vector2(0.0078f, 0.025f),
					new Vector2(0.012f, 0.027f),
					new Vector2(0.012f, 0.0288f),
					new Vector2(0.0072f, 0.0305f)
				});
				Ball(list, 0.0375f, 0.0088f);
				meshKit.Lathe(Vector3.zero, list, 14, 11);
				break;
			case 4:
			{
				list.AddRange(new Vector2[7]
				{
					new Vector2(0.0135f, 0.012f),
					new Vector2(0.0125f, 0.036f),
					new Vector2(0.0165f, 0.038f),
					new Vector2(0.0165f, 0.046f),
					new Vector2(0.0115f, 0.046f),
					new Vector2(0.0115f, 0.043f),
					new Vector2(0f, 0.043f)
				});
				meshKit.Lathe(Vector3.zero, list, 14, 11, capBottom: true, capTop: false);
				for (int i = 0; i < 4; i++)
				{
					float f = (float)i * MathF.PI * 0.5f + MathF.PI / 4f;
					meshKit.BevelBox(new Vector3(Mathf.Cos(f) * 0.0138f, 0.0485f, Mathf.Sin(f) * 0.0138f), new Vector3(0.0075f, 0.006f, 0.0075f), 0.0012f, 11, 13, 13);
				}
				break;
			}
			case 3:
				list.AddRange(new Vector2[10]
				{
					new Vector2(0.0092f, 0.022f),
					new Vector2(0.0078f, 0.03f),
					new Vector2(0.0118f, 0.032f),
					new Vector2(0.0118f, 0.0338f),
					new Vector2(0.007f, 0.0355f),
					new Vector2(0.0098f, 0.04f),
					new Vector2(0.0108f, 0.045f),
					new Vector2(0.0092f, 0.05f),
					new Vector2(0.0052f, 0.0545f),
					new Vector2(0.0022f, 0.0558f)
				});
				Ball(list, 0.0585f, 0.0032f);
				meshKit.Lathe(Vector3.zero, list, 14, 11);
				meshKit.M = Matrix4x4.TRS(new Vector3(0f, 0.0475f, 0f), Quaternion.Euler(0f, 0f, 30f), Vector3.one);
				meshKit.Box(Vector3.zero, new Vector3(0.0215f, 0.0016f, 0.004f), 14, 14, 14, 14, 14, 14);
				meshKit.M = Matrix4x4.identity;
				break;
			case 5:
				list.Clear();
				list.AddRange(new Vector2[14]
				{
					new Vector2(0.023f, 0f),
					new Vector2(0.023f, 0.0045f),
					new Vector2(0.019f, 0.008f),
					new Vector2(0.014f, 0.0105f),
					new Vector2(0.0102f, 0.024f),
					new Vector2(0.0082f, 0.036f),
					new Vector2(0.0128f, 0.038f),
					new Vector2(0.0128f, 0.0398f),
					new Vector2(0.0082f, 0.0418f),
					new Vector2(0.0102f, 0.05f),
					new Vector2(0.0148f, 0.0598f),
					new Vector2(0.0118f, 0.0608f),
					new Vector2(0.0078f, 0.0585f),
					new Vector2(0.0042f, 0.0615f)
				});
				Ball(list, 0.065f, 0.0042f);
				meshKit.Lathe(Vector3.zero, list, 16, 11);
				break;
			case 6:
				list.Clear();
				list.AddRange(new Vector2[13]
				{
					new Vector2(0.024f, 0f),
					new Vector2(0.024f, 0.0045f),
					new Vector2(0.02f, 0.008f),
					new Vector2(0.015f, 0.0105f),
					new Vector2(0.011f, 0.026f),
					new Vector2(0.0092f, 0.04f),
					new Vector2(0.0138f, 0.042f),
					new Vector2(0.0138f, 0.044f),
					new Vector2(0.009f, 0.046f),
					new Vector2(0.011f, 0.056f),
					new Vector2(0.0132f, 0.0618f),
					new Vector2(0.006f, 0.0628f),
					new Vector2(0f, 0.0628f)
				});
				meshKit.Lathe(Vector3.zero, list, 16, 11);
				meshKit.BevelBox(new Vector3(0f, 0.0705f, 0f), new Vector3(0.0045f, 0.016f, 0.0045f), 0.001f, 11, 13, 13);
				meshKit.BevelBox(new Vector3(0f, 0.0725f, 0f), new Vector3(0.013f, 0.0045f, 0.0045f), 0.001f, 11, 13, 13);
				break;
			case 2:
			{
				list.AddRange(new Vector2[2]
				{
					new Vector2(0.0142f, 0.0125f),
					new Vector2(0f, 0.0125f)
				});
				meshKit.Lathe(Vector3.zero, list, 14, 11);
				List<Vector2> outline = new List<Vector2>
				{
					new Vector2(-0.0125f, 0.012f),
					new Vector2(0.011f, 0.012f),
					new Vector2(0.0095f, 0.021f),
					new Vector2(0.0155f, 0.03f),
					new Vector2(0.0215f, 0.0355f),
					new Vector2(0.0235f, 0.0415f),
					new Vector2(0.018f, 0.0465f),
					new Vector2(0.0095f, 0.0515f),
					new Vector2(0.0062f, 0.0585f),
					new Vector2(0.0022f, 0.0538f),
					new Vector2(-0.0035f, 0.0575f),
					new Vector2(-0.0098f, 0.0495f),
					new Vector2(-0.0138f, 0.036f),
					new Vector2(-0.0142f, 0.021f)
				};
				meshKit.M = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, -90f, 0f), Vector3.one);
				meshKit.Extrude(outline, -0.0088f, 0.0088f, 11, 13, 11);
				meshKit.M = Matrix4x4.identity;
				meshKit.Box(new Vector3(0f, 0.044f, 0.0135f), new Vector3(0.0185f, 0.0028f, 0.0028f), 14, 14, 14, 14, 14, 14);
				break;
			}
			}
			value = meshKit.ToMesh("Chess" + ((code > 0) ? "W" : "B") + "PNBRQK"[num - 1]);
			_meshes[code] = value;
			return value;
		}

		public static float Height(int code)
		{
			return MeshHeight(code) * 2.2857141f;
		}

		public static float MeshHeight(int code)
		{
			return Math.Abs(code) switch
			{
				1 => 0.047f, 
				2 => 0.059f, 
				3 => 0.062f, 
				4 => 0.051f, 
				5 => 0.069f, 
				_ => 0.078f, 
			};
		}

		private static void Ball(List<Vector2> p, float cy, float r)
		{
			for (int i = -3; i <= 6; i++)
			{
				float f = (float)i * MathF.PI / 12f;
				p.Add(new Vector2(Mathf.Max(0f, Mathf.Cos(f) * r), cy + Mathf.Sin(f) * r));
			}
		}
	}
}

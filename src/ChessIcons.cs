using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chess
{
	public static class ChessIcons
	{
		public const int Size = 64;

		private static readonly Dictionary<int, Texture2D> _icons = new Dictionary<int, Texture2D>();

		public static Texture2D Get(int code)
		{
			if (_icons.TryGetValue(code, out var value) && value != null)
			{
				return value;
			}
			value = Make(code);
			_icons[code] = value;
			return value;
		}

		private static Texture2D Make(int code)
		{
			Mesh mesh = ChessModels.PieceMesh(code);
			Vector3[] vertices = mesh.vertices;
			int[] triangles = mesh.triangles;
			bool[] array = new bool[16384];
			float num = ChessModels.MeshHeight(code) + 0.004f;
			float scale = 118f / num;
			Func<Vector3, Vector2> func = (Vector3 p) => new Vector2(64f + p.z * scale, 5f + p.y * scale);
			for (int num2 = 0; num2 + 2 < triangles.Length; num2 += 3)
			{
				Vector2 vector = func(vertices[triangles[num2]]);
				Vector2 vector2 = func(vertices[triangles[num2 + 1]]);
				Vector2 vector3 = func(vertices[triangles[num2 + 2]]);
				int num3 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(vector.x, Mathf.Min(vector2.x, vector3.x))));
				int num4 = Mathf.Min(127, Mathf.CeilToInt(Mathf.Max(vector.x, Mathf.Max(vector2.x, vector3.x))));
				int num5 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(vector.y, Mathf.Min(vector2.y, vector3.y))));
				int num6 = Mathf.Min(127, Mathf.CeilToInt(Mathf.Max(vector.y, Mathf.Max(vector2.y, vector3.y))));
				if (Mathf.Abs((vector2.x - vector.x) * (vector3.y - vector.y) - (vector2.y - vector.y) * (vector3.x - vector.x)) < 1E-06f)
				{
					continue;
				}
				for (int num7 = num5; num7 <= num6; num7++)
				{
					for (int num8 = num3; num8 <= num4; num8++)
					{
						float num9 = (float)num8 + 0.5f;
						float num10 = (float)num7 + 0.5f;
						float num11 = (vector2.x - num9) * (vector3.y - num10) - (vector2.y - num10) * (vector3.x - num9);
						float num12 = (vector3.x - num9) * (vector.y - num10) - (vector3.y - num10) * (vector.x - num9);
						float num13 = (vector.x - num9) * (vector2.y - num10) - (vector.y - num10) * (vector2.x - num9);
						if ((num11 >= 0f && num12 >= 0f && num13 >= 0f) || (num11 <= 0f && num12 <= 0f && num13 <= 0f))
						{
							array[num7 * 128 + num8] = true;
						}
					}
				}
			}
			bool[] array2 = new bool[16384];
			for (int num14 = 0; num14 < 128; num14++)
			{
				for (int num15 = 0; num15 < 128; num15++)
				{
					if (array[num14 * 128 + num15])
					{
						continue;
					}
					for (int num16 = -3; num16 <= 3; num16++)
					{
						if (array2[num14 * 128 + num15])
						{
							break;
						}
						for (int num17 = -3; num17 <= 3; num17++)
						{
							int num18 = num15 + num17;
							int num19 = num14 + num16;
							if (num18 >= 0 && num19 >= 0 && num18 < 128 && num19 < 128 && num17 * num17 + num16 * num16 <= 10 && array[num19 * 128 + num18])
							{
								array2[num14 * 128 + num15] = true;
								break;
							}
						}
					}
				}
			}
			Color color = ((code > 0) ? new Color(0.95f, 0.93f, 0.87f, 1f) : new Color(0.12f, 0.12f, 0.14f, 1f));
			Color color2 = ((code > 0) ? new Color(0.08f, 0.09f, 0.11f, 1f) : new Color(0.86f, 0.88f, 0.9f, 1f));
			Color[] array3 = new Color[4096];
			for (int num20 = 0; num20 < 64; num20++)
			{
				for (int num21 = 0; num21 < 64; num21++)
				{
					Color clear = Color.clear;
					for (int num22 = 0; num22 < 4; num22++)
					{
						int num23 = (num20 * 2 + (num22 >> 1)) * 128 + num21 * 2 + (num22 & 1);
						clear += (array[num23] ? color : (array2[num23] ? color2 : new Color(color2.r, color2.g, color2.b, 0f)));
					}
					array3[num20 * 64 + num21] = clear * 0.25f;
				}
			}
			Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
			texture2D.name = "ChessIcon" + code;
			texture2D.hideFlags = HideFlags.DontSave;
			texture2D.wrapMode = TextureWrapMode.Clamp;
			texture2D.SetPixels(array3);
			texture2D.Apply();
			return texture2D;
		}
	}
}

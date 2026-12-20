using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chess
{
	public static class ChessPhysics
	{
		private static readonly Prim[][] _shapes = new Prim[7][];

		private static Prim Cap(float y0, float y1, float r)
		{
			return new Prim
			{
				A = new Vector3(0f, y0, 0f),
				B = new Vector3(0f, y1, 0f),
				R = r
			};
		}

		private static Prim Cap(Vector3 a, Vector3 b, float r)
		{
			return new Prim
			{
				A = a,
				B = b,
				R = r
			};
		}

		private static Prim Disc(float y, float r, float halfThick)
		{
			return new Prim
			{
				Disc = true,
				A = new Vector3(0f, y, 0f),
				B = Vector3.up,
				R = r,
				T = halfThick
			};
		}

		public static Prim[] Shape(int code)
		{
			int num = Math.Abs(code);
			if (_shapes[num] != null)
			{
				return _shapes[num];
			}
			Prim[] array = num switch
			{
				1 => new Prim[5]
				{
					Disc(0.0048f, 0.021f, 0.0048f),
					Disc(0.0105f, 0.0152f, 0.002f),
					Cap(0.012f, 0.027f, 0.0105f),
					Disc(0.028f, 0.012f, 0.001f),
					Cap(0.0375f, 0.0375f, 0.0088f)
				}, 
				2 => new Prim[9]
				{
					Disc(0.0048f, 0.021f, 0.0048f),
					Disc(0.0105f, 0.0152f, 0.002f),
					Disc(0.011f, 0.0142f, 0.0015f),
					Cap(new Vector3(-0.0045f, 0.018f, -0.0036f), new Vector3(-0.0045f, 0.052f, 0f), 0.0125f),
					Cap(new Vector3(0.0045f, 0.018f, -0.0036f), new Vector3(0.0045f, 0.052f, 0f), 0.0125f),
					Cap(new Vector3(-0.0045f, 0.026f, 0.006f), new Vector3(-0.0045f, 0.04f, 0.0165f), 0.0085f),
					Cap(new Vector3(0.0045f, 0.026f, 0.006f), new Vector3(0.0045f, 0.04f, 0.0165f), 0.0085f),
					Cap(new Vector3(-0.0045f, 0.0135f, 0.0035f), new Vector3(-0.0045f, 0.022f, 0.0045f), 0.009f),
					Cap(new Vector3(0.0045f, 0.0135f, 0.0035f), new Vector3(0.0045f, 0.022f, 0.0045f), 0.009f)
				}, 
				3 => new Prim[4]
				{
					Disc(0.0048f, 0.021f, 0.0048f),
					Disc(0.0105f, 0.0152f, 0.002f),
					Cap(0.012f, 0.05f, 0.0118f),
					Cap(0.0585f, 0.0585f, 0.0035f)
				}, 
				4 => new Prim[4]
				{
					Disc(0.0048f, 0.021f, 0.0048f),
					Disc(0.0105f, 0.0152f, 0.002f),
					Cap(0.012f, 0.038f, 0.0135f),
					Disc(0.0438f, 0.0191f, 0.0077f)
				}, 
				5 => new Prim[6]
				{
					Disc(0.0048f, 0.023f, 0.0048f),
					Disc(0.0105f, 0.0152f, 0.002f),
					Cap(0.012f, 0.055f, 0.0115f),
					Disc(0.039f, 0.0128f, 0.001f),
					Disc(0.0578f, 0.0148f, 0.0035f),
					Cap(0.065f, 0.065f, 0.0042f)
				}, 
				_ => new Prim[7]
				{
					Disc(0.0048f, 0.024f, 0.0048f),
					Disc(0.0105f, 0.0152f, 0.002f),
					Cap(0.012f, 0.058f, 0.0125f),
					Disc(0.043f, 0.0138f, 0.001f),
					Disc(0.0615f, 0.0132f, 0.0012f),
					Cap(0.0628f, 0.078f, 0.0023f),
					Cap(new Vector3(-0.0065f, 0.0725f, 0f), new Vector3(0.0065f, 0.0725f, 0f), 0.0023f)
				}, 
			};
			return _shapes[num] = array;
		}

		public static float BaseRadius(int code)
		{
			return Shape(code)[0].R;
		}

		public static float Mass(int code)
		{
			return Math.Abs(code) switch
			{
				1 => 1f, 
				2 => 1.4f, 
				3 => 1.4f, 
				4 => 1.7f, 
				5 => 2.1f, 
				_ => 2.4f, 
			};
		}

		public static Quaternion Facing(int code)
		{
			if (Math.Abs(code) == 2)
			{
				return Quaternion.Euler(0f, (code > 0) ? (-90f) : 90f, 0f);
			}
			if (code <= 0)
			{
				return Quaternion.Euler(0f, 180f, 0f);
			}
			return Quaternion.identity;
		}

		public static Vector3 FallDir(int knockDir, int sq)
		{
			float num = sq * 37 % 41 - 20;
			float f = ((float)knockDir + num) * (MathF.PI / 180f);
			return new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f));
		}

		public static void TipPose(Vector3 home, Vector3 fall, float baseR, float angle, Quaternion facing, out Vector3 pos, out Quaternion rot)
		{
			Quaternion quaternion = Quaternion.AngleAxis(angle, Vector3.Cross(Vector3.up, fall));
			pos = home + fall * baseR + quaternion * (-fall * baseR);
			rot = quaternion * facing;
		}

		public static float RestAngle(int code, Vector3 fall, Quaternion facing)
		{
			Prim[] s = Shape(code);
			float num = 90f;
			float num2 = 125f;
			if (Lowest(s, fall, facing, num) <= 0f)
			{
				return num;
			}
			for (int i = 0; i < 24; i++)
			{
				float num3 = (num + num2) * 0.5f;
				if (Lowest(s, fall, facing, num3) > 0f)
				{
					num = num3;
				}
				else
				{
					num2 = num3;
				}
			}
			return num;
		}

		private static float Lowest(Prim[] s, Vector3 fall, Quaternion facing, float angle)
		{
			TipPose(Vector3.zero, fall, s[0].R, angle, facing, out var pos, out var rot);
			float num = float.MaxValue;
			for (int i = 1; i < s.Length; i++)
			{
				Prim p = World(s[i], pos, rot, 1f);
				num = Mathf.Min(num, LowestOf(p));
			}
			return num;
		}

		public static float LowestOf(Prim p)
		{
			if (!p.Disc)
			{
				return Mathf.Min(p.A.y, p.B.y) - p.R;
			}
			float num = Mathf.Abs(p.B.y);
			return p.A.y - p.R * Mathf.Sqrt(Mathf.Max(0f, 1f - num * num)) - p.T * num;
		}

		public static Prim World(Prim p, Vector3 pos, Quaternion rot, float scale)
		{
			Prim result = p;
			result.A = pos + rot * (p.A * scale);
			result.B = (p.Disc ? (rot * p.B).normalized : (pos + rot * (p.B * scale)));
			result.R = p.R * scale;
			result.T = p.T * scale;
			return result;
		}

		public static void SetPose(Body b, int code, Vector3 pos, Quaternion rot, float scale)
		{
			b.Code = code;
			b.Pos = pos;
			b.Rot = rot;
			b.Scale = scale;
			b.Prims.Clear();
			Vector3 zero = Vector3.zero;
			Prim[] array = Shape(code);
			for (int i = 0; i < array.Length; i++)
			{
				Prim item = World(array[i], pos, rot, scale);
				b.Prims.Add(item);
				zero += item.A + (item.Disc ? item.A : item.B);
			}
			b.Center = zero / (2f * (float)b.Prims.Count);
			float num = 0f;
			foreach (Prim prim in b.Prims)
			{
				float num2 = (prim.Disc ? prim.R : prim.R);
				num = Mathf.Max(num, (prim.A - b.Center).magnitude + num2);
				if (!prim.Disc)
				{
					num = Mathf.Max(num, (prim.B - b.Center).magnitude + num2);
				}
			}
			b.Radius = num;
		}

		public static void SegSeg(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out Vector3 c1, out Vector3 c2)
		{
			Vector3 vector = q1 - p1;
			Vector3 vector2 = q2 - p2;
			Vector3 rhs = p1 - p2;
			float num = Vector3.Dot(vector, vector);
			float num2 = Vector3.Dot(vector2, vector2);
			float num3 = Vector3.Dot(vector2, rhs);
			if (num < 1E-12f && num2 < 1E-12f)
			{
				c1 = p1;
				c2 = p2;
				return;
			}
			float num4;
			float num5;
			if (num < 1E-12f)
			{
				num4 = 0f;
				num5 = Mathf.Clamp01(num3 / num2);
			}
			else
			{
				float num6 = Vector3.Dot(vector, rhs);
				if (num2 < 1E-12f)
				{
					num5 = 0f;
					num4 = Mathf.Clamp01((0f - num6) / num);
				}
				else
				{
					float num7 = Vector3.Dot(vector, vector2);
					float num8 = num * num2 - num7 * num7;
					num4 = ((num8 > 1E-12f) ? Mathf.Clamp01((num7 * num3 - num6 * num2) / num8) : 0f);
					num5 = (num7 * num4 + num3) / num2;
					if (num5 < 0f)
					{
						num5 = 0f;
						num4 = Mathf.Clamp01((0f - num6) / num);
					}
					else if (num5 > 1f)
					{
						num5 = 1f;
						num4 = Mathf.Clamp01((num7 - num6) / num);
					}
				}
			}
			c1 = p1 + vector * num4;
			c2 = p2 + vector2 * num5;
		}

		private static Vector3 SegPoint(Vector3 a, Vector3 b, Vector3 p)
		{
			Vector3 vector = b - a;
			float sqrMagnitude = vector.sqrMagnitude;
			if (!(sqrMagnitude < 1E-12f))
			{
				return a + vector * Mathf.Clamp01(Vector3.Dot(p - a, vector) / sqrMagnitude);
			}
			return a;
		}

		private static void DiscEdge(Prim d, Vector3 toward, out Vector3 a, out Vector3 b)
		{
			Vector3 vector = Vector3.ProjectOnPlane(toward - d.A, d.B);
			if (vector.sqrMagnitude < 1E-12f)
			{
				vector = Vector3.ProjectOnPlane(Vector3.right, d.B);
				if (vector.sqrMagnitude < 1E-06f)
				{
					vector = Vector3.ProjectOnPlane(Vector3.forward, d.B);
				}
			}
			vector = vector.normalized * Mathf.Max(0f, d.R - d.T);
			a = d.A - vector;
			b = d.A + vector;
		}

		public static float Gap(Prim x, Prim y, out Vector3 n, out Vector3 at)
		{
			Vector3 a = x.A;
			Vector3 b = x.B;
			Vector3 a2 = y.A;
			Vector3 b2 = y.B;
			float num = (x.Disc ? x.T : x.R);
			float num2 = (y.Disc ? y.T : y.R);
			Vector3 toward = (x.Disc ? x.A : SegPoint(x.A, x.B, y.A));
			Vector3 toward2 = (y.Disc ? y.A : SegPoint(y.A, y.B, x.A));
			Vector3 c;
			Vector3 c2;
			for (int i = 0; i < 2; i++)
			{
				if (x.Disc)
				{
					DiscEdge(x, toward2, out a, out b);
				}
				if (y.Disc)
				{
					DiscEdge(y, toward, out a2, out b2);
				}
				SegSeg(a, b, a2, b2, out c, out c2);
				toward = c;
				toward2 = c2;
				if (!x.Disc && !y.Disc)
				{
					break;
				}
			}
			SegSeg(a, b, a2, b2, out c, out c2);
			Vector3 vector = c - c2;
			float magnitude = vector.magnitude;
			n = ((magnitude > 1E-07f) ? (vector / magnitude) : Vector3.up);
			at = (c - n * num + c2 + n * num2) * 0.5f;
			return magnitude - num - num2;
		}

		public static float Gap(Body x, Body y, out Vector3 n, out Vector3 at)
		{
			n = Vector3.up;
			at = x.Center;
			if ((x.Center - y.Center).sqrMagnitude > (x.Radius + y.Radius) * (x.Radius + y.Radius))
			{
				return float.MaxValue;
			}
			float num = float.MaxValue;
			for (int i = 0; i < x.Prims.Count; i++)
			{
				for (int j = 0; j < y.Prims.Count; j++)
				{
					Vector3 n2;
					Vector3 at2;
					float num2 = Gap(x.Prims[i], y.Prims[j], out n2, out at2);
					if (num2 < num)
					{
						num = num2;
						n = n2;
						at = at2;
					}
				}
			}
			return num;
		}

		public static int FirstHit(ChessDims d, sbyte[] board, ulong skip, int sq, Vector3 fall, out float high, out float angle)
		{
			high = 0f;
			angle = 0f;
			int num = board[sq];
			if (num == 0)
			{
				return -1;
			}
			float pieceScale = d.PieceScale;
			Vector3 vector = d.SquareCenter(sq);
			float num2 = d.Height(num) + 0.03f * pieceScale;
			List<int> list = new List<int>();
			List<Body> list2 = new List<Body>();
			for (int i = 0; i < 64; i++)
			{
				if (i != sq && board[i] != 0 && (skip & (ulong)(1L << i)) == 0L && !((d.SquareCenter(i) - vector).magnitude > num2))
				{
					Body body = new Body();
					SetPose(body, board[i], d.SquareCenter(i), Facing(board[i]), pieceScale);
					list.Add(i);
					list2.Add(body);
				}
			}
			if (list.Count == 0)
			{
				return -1;
			}
			Quaternion facing = Facing(num);
			float num3 = RestAngle(num, fall, facing);
			float baseR = BaseRadius(num) * pieceScale;
			Body body2 = new Body();
			for (float num4 = 2f; num4 <= num3 + 0.01f; num4 += 2f)
			{
				TipPose(vector, fall, baseR, num4, facing, out var pos, out var rot);
				SetPose(body2, num, pos, rot, pieceScale);
				for (int j = 0; j < list2.Count; j++)
				{
					if (Gap(body2, list2[j], out var _, out var at) < 0f)
					{
						angle = num4;
						high = Mathf.Clamp01((at.y - d.BoardY) / Mathf.Max(0.001f, d.Height(board[list[j]])));
						return list[j];
					}
				}
			}
			return -1;
		}
	}
}

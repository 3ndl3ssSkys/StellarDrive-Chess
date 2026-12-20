using UnityEngine;

namespace Chess
{
	public class ChessDims
	{
		public int Kind;

		public float Square;

		public float Frame;

		public float TopY;

		public float BoardY;

		public float Extent;

		public static readonly ChessDims Table = new ChessDims
		{
			Kind = 0,
			Square = 0.16f,
			Frame = 0.06f,
			TopY = 0.8f,
			BoardY = 0.826f,
			Extent = 0.93f
		};

		public static readonly ChessDims Floor = new ChessDims
		{
			Kind = 1,
			Square = 0.16f,
			Frame = 0.06f,
			TopY = 0.03f,
			BoardY = 0.052f,
			Extent = 0.93f
		};

		public static readonly ChessDims Small = new ChessDims
		{
			Kind = 2,
			Square = 0.08f,
			Frame = 0.03f,
			TopY = 0.022f,
			BoardY = 0.034f,
			Extent = 0.46f
		};

		public float PieceScale => Square / 0.07f;

		public float Half => Square * 4f;

		public float View => Half / 0.64f;

		public float TrayX => Half + Frame + (Extent - Half - Frame) * 0.5f;

		public float TrayZ0 => Half * 1.03f;

		public float TrayStep => Square * 0.5875f;

		public Vector3 SquareCenter(int sq)
		{
			return new Vector3(((float)Position.File(sq) - 3.5f) * Square, BoardY, ((float)Position.Rank(sq) - 3.5f) * Square);
		}

		public int SquareAt(Vector3 local)
		{
			int num = Mathf.FloorToInt(local.x / Square + 4f);
			int num2 = Mathf.FloorToInt(local.z / Square + 4f);
			if (num < 0 || num >= 8 || num2 < 0 || num2 >= 8)
			{
				return -1;
			}
			return num + 8 * num2;
		}

		public float Height(int code)
		{
			return ChessModels.MeshHeight(code) * PieceScale;
		}

		public Vector3 TraySpot(int code, int index)
		{
			return new Vector3(((code > 0) ? (-1f) : 1f) * TrayX, z: ((code > 0) ? 1f : (-1f)) * (TrayZ0 - (float)index * TrayStep), y: TopY);
		}

		public static ChessDims OfKind(int kind)
		{
			return kind switch
			{
				2 => Small, 
				1 => Floor, 
				_ => Table, 
			};
		}
	}
}

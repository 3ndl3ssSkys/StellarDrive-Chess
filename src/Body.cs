using System.Collections.Generic;
using UnityEngine;

namespace Chess
{
	public class Body
	{
		public readonly List<Prim> Prims = new List<Prim>();

		public Vector3 Center;

		public float Radius;

		public int Code;

		public Vector3 Pos;

		public Quaternion Rot = Quaternion.identity;

		public float Scale = 1f;
	}
}

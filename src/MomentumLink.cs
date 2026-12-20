using System;
using System.Reflection;
using UnityEngine;

namespace Chess
{
	public static class MomentumLink
	{
		private static bool _looked;

		private static MethodInfo _get;

		private static MethodInfo _felt;

		private static FieldInfo _strength;

		private static PropertyInfo _value;

		public static bool Present
		{
			get
			{
				Look();
				if (_get != null)
				{
					return _felt != null;
				}
				return false;
			}
		}

		private static void Look()
		{
			if (_looked)
			{
				return;
			}
			_looked = true;
			try
			{
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				foreach (Assembly assembly in assemblies)
				{
					Type type = assembly.GetType("Momentum.ShipMotion");
					if (!(type == null))
					{
						_get = type.GetMethod("Get", new Type[2]
						{
							typeof(bool),
							typeof(uint)
						});
						_felt = type.GetMethods().FirstOrDefaultNamed("Felt");
						Type type2 = assembly.GetType("Momentum.MomentumMod");
						_strength = ((type2 != null) ? type2.GetField("Strength", BindingFlags.Static | BindingFlags.Public) : null);
						break;
					}
				}
			}
			catch
			{
				_get = null;
				_felt = null;
			}
		}

		public static bool TryFelt(bool server, uint rootShip, Vector3 local, out Vector3 felt)
		{
			felt = Vector3.zero;
			if (!Present)
			{
				return false;
			}
			try
			{
				object obj = _get.Invoke(null, new object[2] { server, rootShip });
				if (obj == null)
				{
					return false;
				}
				felt = (Vector3)_felt.Invoke(null, new object[2] { obj, local });
				object obj2 = ((_strength != null) ? _strength.GetValue(null) : null);
				if (obj2 != null)
				{
					if (_value == null)
					{
						_value = obj2.GetType().GetProperty("Value");
					}
					object obj3 = ((_value != null) ? _value.GetValue(obj2, null) : null);
					if (obj3 is float)
					{
						felt *= Mathf.Max(0f, (float)obj3);
					}
				}
				return true;
			}
			catch
			{
				_get = null;
				return false;
			}
		}

		private static MethodInfo FirstOrDefaultNamed(this MethodInfo[] ms, string name)
		{
			foreach (MethodInfo methodInfo in ms)
			{
				if (methodInfo.Name == name && methodInfo.GetParameters().Length == 2)
				{
					return methodInfo;
				}
			}
			return null;
		}
	}
}

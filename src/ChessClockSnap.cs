using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Common;
using HarmonyLib;
using Ships;
using Ships.Interface.Model;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Placement;
using Ships.Interface.Model.State;
using Ships.Interface.Services;
using Ships.Physics.Utils;
using Tools.Build;
using Tools.Build.Model;
using Tools.Build.SnapDetectors.Model;
using UnityEngine;
using WorldTracking.Interface.Values;

namespace Chess
{
	public static class ChessClockSnap
	{
		public static int Snapped;

		public static int Refused;

		public static int HostAllowed;

		public static string LastWhy = "";

		public static FloatingPartPlacement? LastPlacement;

		public static void Patch(HarmonyLib.Harmony h)
		{
			h.Patch(AccessTools.Method(typeof(PartPreviewDetection), "TryFindSnapInRayHit"), null, new HarmonyMethod(typeof(ChessClockSnap), "RayHitPostfix"));
		}

		public static void PatchHost(HarmonyLib.Harmony h)
		{
			h.Patch(AccessTools.Method(typeof(TrackedShipServer), "IsFloatingPartPlacementFree"), null, new HarmonyMethod(typeof(ChessClockSnap), "HostFreePostfix"));
		}

		private static bool IsClockBounds(Bounds b)
		{
			Vector3 vector = new Vector3(0.7f, 0.14f, 0.21f);
			return (b.size - vector).sqrMagnitude < 1E-06f;
		}

		private static void RayHitPostfix(SnapDetectionState state, RaycastHit hit, ref Pivot? pivot, ref IPartPlacement partPlacement, ref bool __result)
		{
			if (state.PartSettings == null || state.PartSettings.id != 9403)
			{
				return;
			}
			try
			{
				IShipPartPlacements proxy = ((hit.collider != null) ? hit.collider.GetComponentInParent<IShipPartPlacements>() : null);
				if (proxy == null)
				{
					return;
				}
				IShipsClientProvider shipsClientProvider = Svc.Get<IShipsClientProvider>();
				if (shipsClientProvider == null || !shipsClientProvider.TryGetShip(proxy.ShipId, out IShipStateRead ship) || ship == null || !hit.collider.TryGetComponent<IShipFloatingPartId>(out var component) || !ship.TryGetStatefulPart(component.Id, out var part) || part.Settings == null || !ChessParts.IsBoard(part.Settings.id))
				{
					return;
				}
				PartHit partHit = proxy.ConvertHitToLocalHit(hit);
				Quaternion previewRot = proxy.ToLocalRotation(state.PartRotation);
				string why;
				FloatingPartPlacement? lastPlacement = OnBoard(part, partHit.Pos, partHit.Normal, previewRot, out why);
				if (lastPlacement.HasValue)
				{
					Vector3 shipPosition = proxy.ToWorldPos(new FloatingPartPlacement(Vector3.zero, PartOrientation.Forward));
					Quaternion shipRotation = proxy.ToWorldRotation(Quaternion.identity);
					HashSet<ushort> boards = new HashSet<ushort>(from p in ship.StatefulParts
						where p.Settings != null && ChessParts.IsBoard(p.Settings.id)
						select p.Id);
					PartContext? ignored = state.IgnoredPart;
					Predicate<Collider> checkColliderIsIgnoredPredicate = delegate(Collider c)
					{
						if (!c.TryGetComponent<IShipFloatingPartId>(out var component2) || c.GetComponentInParent<IShipPartPlacements>() != proxy)
						{
							return false;
						}
						return boards.Contains(component2.Id) || (ignored.HasValue && ignored.Value.ShipId == proxy.ShipId && ignored.Value.PartId == component2.Id);
					};
					if (!ShipPartPlacementPhysicsQuery.IsFloatingPartPlacementFree(ClientScene.PhysicsScene, shipPosition, shipRotation, lastPlacement.Value, state.PartSettings.Bounds, checkColliderIsIgnoredPredicate, 0.01f))
					{
						lastPlacement = null;
						why = "something else is in the way";
					}
				}
				LastWhy = why;
				LastPlacement = lastPlacement;
				if (!lastPlacement.HasValue)
				{
					Refused++;
					return;
				}
				partPlacement = lastPlacement.Value;
				pivot = null;
				__result = true;
				Snapped++;
			}
			catch (Exception ex)
			{
				Log.Once("clock-snap", "chess clock placement on a board: " + ex.Message);
			}
		}

		public static FloatingPartPlacement? OnBoard(StatefulPart board, Vector3 pos, Vector3 normal, Quaternion previewRot, out string why)
		{
			ChessDims chessDims = ChessParts.DimsOf(board.Settings.id);
			Quaternion localRotation = board.LocalRotation;
			Vector3 vector = localRotation * Vector3.up;
			if (Vector3.Dot(normal.normalized, vector) < 0.8f)
			{
				why = "not the top of the " + board.Settings.fullLabel;
				return null;
			}
			Vector3 vector2 = Quaternion.Inverse(localRotation) * (pos - board.LocalPosition);
			Vector3 vector3 = Quaternion.Inverse(localRotation) * (previewRot * Vector3.right);
			bool flag = Mathf.Abs(vector3.x) >= Mathf.Abs(vector3.z);
			float num = (flag ? Mathf.Sign((vector3.x == 0f) ? 1f : vector3.x) : Mathf.Sign((vector3.z == 0f) ? 1f : vector3.z));
			Vector3 vector4 = (flag ? new Vector3(num, 0f, 0f) : new Vector3(0f, 0f, num));
			float extent = chessDims.Extent;
			float num2 = chessDims.Half + chessDims.Frame;
			float num3 = extent - num2;
			bool flag2 = Mathf.Abs(vector2.x) > num2 && Mathf.Abs(vector2.z) <= num2;
			bool flag3 = Mathf.Abs(vector2.z) > num2 && Mathf.Abs(vector2.x) <= num2;
			if (0.7f > num3 * 2f && 0.21f <= num3)
			{
				if (flag2 && flag)
				{
					flag = false;
					num = 1f;
				}
				else if (flag3 && !flag)
				{
					flag = true;
					num = 1f;
				}
			}
			vector4 = (flag ? new Vector3(num, 0f, 0f) : new Vector3(0f, 0f, num));
			float num4 = (flag ? 0.7f : 0.21f) * 0.5f;
			float num5 = (flag ? 0.21f : 0.7f) * 0.5f;
			if (num4 * 2f > extent * 2f || num5 * 2f > extent * 2f)
			{
				why = "too small for a clock";
				return null;
			}
			float num6 = Mathf.Clamp(vector2.x, 0f - extent + num4, extent - num4);
			float num7 = Mathf.Clamp(vector2.z, 0f - extent + num5, extent - num5);
			float num8 = chessDims.Half + chessDims.Frame;
			if (Mathf.Abs(num6) > num8 && num8 + num4 <= extent - num4)
			{
				num6 = Mathf.Sign(num6) * Mathf.Max(Mathf.Abs(num6), num8 + num4 + 0.001f);
			}
			else if (Mathf.Abs(num7) > num8 && num8 + num5 <= extent - num5)
			{
				num7 = Mathf.Sign(num7) * Mathf.Max(Mathf.Abs(num7), num8 + num5 + 0.001f);
			}
			bool flag4 = Mathf.Abs(num6) - num4 < num8 && Mathf.Abs(num7) - num5 < num8;
			float y = (flag4 ? chessDims.BoardY : chessDims.TopY);
			Vector3 coord = board.LocalPosition + localRotation * new Vector3(num6, y, num7);
			Vector3 direction = localRotation * Vector3.Cross(vector4, Vector3.up);
			PartOrientation partOrientation = PartOrientationHelper.SnapAnyOrientation(vector);
			PartOrientation partOrientation2 = PartOrientationHelper.SnapAnyOrientation(direction);
			if (Vector3.Dot(partOrientation.GetVector3().normalized, vector) < 0.99f || Vector3.Dot(partOrientation2.GetVector3().normalized, direction.normalized) < 0.99f)
			{
				why = "the board stands at an odd angle";
				return null;
			}
			why = "on the " + board.Settings.fullLabel + (flag4 ? " (board)" : " (wood)");
			return new FloatingPartPlacement(coord, partOrientation2, partOrientation);
		}

		private static void HostFreePostfix(TrackedShipServer __instance, FloatingPartPlacement placement, Bounds bounds, PartContext? ignoredPart, ref bool __result)
		{
			if (__result || !IsClockBounds(bounds))
			{
				return;
			}
			try
			{
				if (!__instance.IsColliderObjectCreated)
				{
					return;
				}
				List<StatefulPart> list = (from p in __instance.GetAllStatefulParts<BeaconState>()
					where p.Settings != null && ChessParts.IsBoard(p.Settings.id)
					select p).ToList();
				bool flag = false;
				foreach (StatefulPart item in list)
				{
					ChessDims chessDims = ChessParts.DimsOf(item.Settings.id);
					Vector3 vector = Quaternion.Inverse(item.LocalRotation) * (placement.Coord - item.LocalPosition);
					if (Mathf.Abs(vector.x) <= chessDims.Extent + 0.01f && Mathf.Abs(vector.z) <= chessDims.Extent + 0.01f && (Mathf.Abs(vector.y - chessDims.TopY) < 0.01f || Mathf.Abs(vector.y - chessDims.BoardY) < 0.01f))
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					return;
				}
				HashSet<ushort> ids = new HashSet<ushort>(list.Select((StatefulPart b) => b.Id));
				Transform colliders = __instance.CollidersObject.transform;
				Predicate<Collider> checkColliderIsIgnoredPredicate = delegate(Collider c)
				{
					if (!c.TryGetComponent<IShipFloatingPartId>(out var component) || !c.transform.IsChildOf(colliders))
					{
						return false;
					}
					return ids.Contains(component.Id) || (ignoredPart.HasValue && ignoredPart.Value.ShipId == __instance.Id && ignoredPart.Value.PartId == component.Id);
				};
				Physics.SyncTransforms();
				Transform transform = __instance.RigidbodyObject.transform;
				if (ShipPartPlacementPhysicsQuery.IsFloatingPartPlacementFree(__instance.RigidbodyObject.scene.GetPhysicsScene(), transform.position, transform.rotation, placement, bounds, checkColliderIsIgnoredPredicate, 0.01f))
				{
					__result = true;
					HostAllowed++;
				}
			}
			catch (Exception ex)
			{
				Log.Once("clock-host-free", "chess clock on a board (host check): " + ex.Message);
			}
		}
	}
}

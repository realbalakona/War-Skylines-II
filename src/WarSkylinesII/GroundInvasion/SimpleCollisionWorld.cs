using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace GroundInvasion
{
	public sealed partial class SimpleCollisionWorld : ICollisionWorld
	{

		public List<OrientedBox> Boxes { get; } = new List<OrientedBox>();

		public float? GroundHeight { get; set; }

		public bool Sweep(Vector3 start, Vector3 end, float radius, int ignoredEntityId, out HitResult hit)
		{
			PhysicsNumbers.Vector(start, "start");
			PhysicsNumbers.Vector(end, "end");
			PhysicsNumbers.Nonnegative(radius, "radius");
			if (GroundHeight.HasValue && !PhysicsNumbers.Finite(GroundHeight.Value))
			{
				throw new ArgumentException("Ground height must be finite.", "GroundHeight");
			}
			hit = default;
			bool flag = false;
			for (int i = 0; i < Boxes.Count; i++)
			{
				OrientedBox box = Boxes[i];
				if (box.EntityId != ignoredEntityId && SweepBox(start, end, radius, box, out var hit2) && (!flag || Before(hit2, hit)))
				{
					hit = hit2;
					flag = true;
				}
			}
			if (GroundHeight.HasValue)
			{
				double num = GroundHeight.Value;
				double num2 = num + (double)radius;
				double num3 = -1.0;
				if ((double)start.Y <= num2)
				{
					num3 = 0.0;
				}
				else if ((double)end.Y <= num2)
				{
					num3 = ((double)start.Y - num2) / ((double)start.Y - (double)end.Y);
				}
				if (num3 >= 0.0)
				{
					HitResult hitResult = new HitResult
					{
						EntityId = int.MinValue,
						Part = HitPart.Terrain,
						Face = HitFace.Top,
						Fraction = (float)num3,
						Normal = Vector3.UnitY,
						Point = PhysicsNumbers.Result((double)start.X + ((double)end.X - (double)start.X) * num3, num, (double)start.Z + ((double)end.Z - (double)start.Z) * num3)
					};
					if (!flag || Before(hitResult, hit))
					{
						hit = hitResult;
						flag = true;
					}
				}
			}
			return flag;
		}

		internal static bool Before(HitResult candidate, HitResult current)
		{
			if (candidate.Fraction != current.Fraction)
			{
				return candidate.Fraction < current.Fraction;
			}
			if (candidate.EntityId != current.EntityId)
			{
				return candidate.EntityId < current.EntityId;
			}
			if (candidate.Part != current.Part)
			{
				return candidate.Part < current.Part;
			}
			if (candidate.Face != current.Face)
			{
				return candidate.Face < current.Face;
			}
			if (candidate.Point.X != current.Point.X)
			{
				return candidate.Point.X < current.Point.X;
			}
			if (candidate.Point.Y != current.Point.Y)
			{
				return candidate.Point.Y < current.Point.Y;
			}
			if (candidate.Point.Z != current.Point.Z)
			{
				return candidate.Point.Z < current.Point.Z;
			}
			if (candidate.Normal.X != current.Normal.X)
			{
				return candidate.Normal.X < current.Normal.X;
			}
			if (candidate.Normal.Y != current.Normal.Y)
			{
				return candidate.Normal.Y < current.Normal.Y;
			}
			return candidate.Normal.Z < current.Normal.Z;
		}

		private static bool SweepBox(Vector3 start, Vector3 end, float radius, OrientedBox box, out HitResult hit)
		{
			PhysicsNumbers.Vector(box.Center, "box.Center");
			PhysicsNumbers.Vector(box.HalfExtents, "box.HalfExtents");
			if (box.HalfExtents.X < 0f || box.HalfExtents.Y < 0f || box.HalfExtents.Z < 0f)
			{
				throw new ArgumentException("Box half extents must be nonnegative.", "box.HalfExtents");
			}
			Quaternion quaternion = PhysicsNumbers.UnitQuaternion(box.Rotation);
			Quaternion rotation = Quaternion.Conjugate(quaternion);
			Vector3 value = Vector3.Transform(start - box.Center, rotation);
			Vector3 value2 = Vector3.Transform(end - box.Center, rotation);
			PhysicsNumbers.Vector(value, "localStart");
			PhysicsNumbers.Vector(value2, "localEnd");
			double[] array = new double[3] { value.X, value.Y, value.Z };
			double[] array2 = new double[3] { value2.X, value2.Y, value2.Z };
			double[] array3 = new double[3]
			{
				(double)box.HalfExtents.X + (double)radius,
				(double)box.HalfExtents.Y + (double)radius,
				(double)box.HalfExtents.Z + (double)radius
			};
			double num = 0.0;
			double num2 = 1.0;
			int num3 = -1;
			float num4 = 1f;
			bool flag = true;
			for (int i = 0; i < 3; i++)
			{
				if (array[i] < 0.0 - array3[i] || array[i] > array3[i])
				{
					flag = false;
				}
			}
			if (flag)
			{
				double num5 = double.PositiveInfinity;
				for (int j = 0; j < 3; j++)
				{
					double num6 = array3[j] - Math.Abs(array[j]);
					if (num6 < num5)
					{
						num5 = num6;
						num3 = j;
						num4 = ((array[j] < 0.0) ? (-1f) : 1f);
					}
				}
			}
			else
			{
				for (int k = 0; k < 3; k++)
				{
					double num7 = array2[k] - array[k];
					if (num7 == 0.0)
					{
						if (array[k] < 0.0 - array3[k] || array[k] > array3[k])
						{
							hit = default;
							return false;
						}
						continue;
					}
					double num8 = (0.0 - array3[k] - array[k]) / num7;
					double num9 = (array3[k] - array[k]) / num7;
					float num10 = -1f;
					if (num8 > num9)
					{
						double num11 = num8;
						num8 = num9;
						num9 = num11;
						num10 = 1f;
					}
					if (num8 > num || (num8 == num && num3 < 0))
					{
						num = num8;
						num3 = k;
						num4 = num10;
					}
					if (num9 < num2)
					{
						num2 = num9;
					}
					if (num > num2)
					{
						hit = default;
						return false;
					}
				}
				if (num < 0.0 || num > 1.0 || num3 < 0)
				{
					hit = default;
					return false;
				}
			}
			double value3 = array[0] + (array2[0] - array[0]) * num;
			double value4 = array[1] + (array2[1] - array[1]) * num;
			double value5 = array[2] + (array2[2] - array[2]) * num;
			Vector3 value6 = new Vector3(Clamp(value3, box.HalfExtents.X), Clamp(value4, box.HalfExtents.Y), Clamp(value5, box.HalfExtents.Z));
			Vector3 value7;
			HitFace face;
			switch (num3)
			{
			case 0:
				value6.X = num4 * box.HalfExtents.X;
				value7 = new Vector3(num4, 0f, 0f);
				face = ((num4 > 0f) ? HitFace.Right : HitFace.Left);
				break;
			case 1:
				value6.Y = num4 * box.HalfExtents.Y;
				value7 = new Vector3(0f, num4, 0f);
				face = ((num4 > 0f) ? HitFace.Top : HitFace.Bottom);
				break;
			default:
				value6.Z = num4 * box.HalfExtents.Z;
				value7 = new Vector3(0f, 0f, num4);
				face = ((!(num4 > 0f)) ? HitFace.Rear : HitFace.Front);
				break;
			}
			hit = new HitResult
			{
				EntityId = box.EntityId,
				Part = box.Part,
				Face = face,
				Fraction = (float)num,
				Point = Vector3.Transform(value6, quaternion) + box.Center,
				Normal = Vector3.Normalize(Vector3.Transform(value7, quaternion))
			};
			PhysicsNumbers.Vector(hit.Point, "hit.Point");
			return true;
		}

		private static float Clamp(double value, float halfExtent)
		{
			return (float)Math.Max(0f - halfExtent, Math.Min(halfExtent, value));
		}
	}
}

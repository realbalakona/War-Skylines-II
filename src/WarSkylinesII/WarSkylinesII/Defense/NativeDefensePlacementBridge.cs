using System;
using System.Reflection;
using Game.Prefabs;
using Unity.Entities;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Defense
{
	public static class NativeDefensePlacementBridge
	{
		internal static Entity ExpectedPrefab = Entity.Null;

		internal static NativeDefensePlacementKind ExpectedKind;

		internal static string ExpectedPrefabName = string.Empty;

		internal static int SessionVersion;

		private static object s_objectTool;

		private static object s_toolSystem;

		private static object s_prefabObject;

		private static object s_defaultTool;

		public static bool Begin(World world, EntityManager em, string prefabName, NativeDefensePlacementKind kind, out string detail)
		{
			detail = string.Empty;
			try
			{
				PrefabSystem orCreateSystemManaged = world.GetOrCreateSystemManaged<PrefabSystem>();
				PrefabBase prefabBase = ExternalStaticPrefabUtility.FindPrefabBase(orCreateSystemManaged, prefabName);
				Entity entity = ExternalStaticPrefabUtility.FindPrefabEntity(orCreateSystemManaged, em, prefabName);
				if (prefabBase == null || entity == Entity.Null || !em.Exists(entity))
				{
					detail = "prefab '" + prefabName + "' is not ready";
					return false;
				}
				object managedSystem = GetManagedSystem(world, "Game.Tools.ObjectToolSystem");
				object managedSystem2 = GetManagedSystem(world, "Game.Tools.ToolSystem");
				object managedSystem3 = GetManagedSystem(world, "Game.Tools.DefaultToolSystem");
				if (managedSystem == null || managedSystem2 == null)
				{
					detail = "native ObjectToolSystem/ToolSystem not available";
					return false;
				}
				if (!SetMember(managedSystem, new string[3] { "prefab", "Prefab", "m_Prefab" }, prefabBase))
				{
					detail = "ObjectToolSystem prefab member was not found";
					return false;
				}
				bool flag = ExpectedPrefab == entity && ExpectedKind == kind;
				if (!flag)
				{
					world.GetOrCreateSystemManaged<NativeDefensePlacementIntegrationSystem>().CapturePlacementBaseline(entity, kind, SessionVersion + 1);
				}
				TrySetCreateMode(managedSystem);
				if (!SetMember(managedSystem2, new string[3] { "activeTool", "ActiveTool", "m_ActiveTool" }, managedSystem))
				{
					detail = "ToolSystem active-tool member was not found";
					return false;
				}
				ExpectedPrefab = entity;
				ExpectedKind = kind;
				ExpectedPrefabName = prefabName;
				s_objectTool = managedSystem;
				s_toolSystem = managedSystem2;
				s_prefabObject = prefabBase;
				s_defaultTool = managedSystem3;
				if (!flag)
				{
					SessionVersion++;
				}
				detail = "native placement tool active";
				WarLog.Info("NATIVE DEFENSE PLACEMENT TOOL v0.1.1.16: prefab='" + prefabName + "' kind=" + kind.ToString() + " native ObjectToolSystem activated; preview/rotation owned by CS2; pause-safe single-shot commit session=" + SessionVersion + ".");
				return true;
			}
			catch (Exception ex)
			{
				detail = ex.GetBaseException().Message;
				WarLog.Warn("NATIVE DEFENSE PLACEMENT TOOL FAILED v0.0.26.1: prefab='" + prefabName + "' error=" + detail);
				return false;
			}
		}

		private static object GetManagedSystem(World world, string typeName)
		{
			Type type = typeof(PrefabSystem).Assembly.GetType(typeName, throwOnError: false);
			if (type == null)
			{
				return null;
			}
			MethodInfo[] methods = world.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo in methods)
			{
				if (!(methodInfo.Name != "GetOrCreateSystemManaged") && methodInfo.IsGenericMethodDefinition && methodInfo.GetParameters().Length == 0)
				{
					try
					{
						return methodInfo.MakeGenericMethod(type).Invoke(world, null);
					}
					catch
					{
					}
				}
			}
			methods = world.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo2 in methods)
			{
				if (methodInfo2.Name != "GetExistingSystemManaged" && methodInfo2.Name != "GetOrCreateSystemManaged")
				{
					continue;
				}
				ParameterInfo[] parameters = methodInfo2.GetParameters();
				if (parameters.Length == 1 && !(parameters[0].ParameterType != typeof(Type)))
				{
					try
					{
						return methodInfo2.Invoke(world, new object[1] { type });
					}
					catch
					{
					}
				}
			}
			return null;
		}

		internal static bool IsExpectedPlacementToolActive()
		{
			if (ExpectedPrefab == Entity.Null || s_objectTool == null || s_toolSystem == null || s_prefabObject == null)
			{
				return false;
			}
			if (GetMember(s_toolSystem, new string[3] { "activeTool", "ActiveTool", "m_ActiveTool" }) != s_objectTool)
			{
				return false;
			}
			return GetMember(s_objectTool, new string[3] { "prefab", "Prefab", "m_Prefab" }) == s_prefabObject;
		}

		internal static bool TryEndPlacementAfterCommit(out string detail, bool retainCommitWatch = false)
		{
			bool flag = false;
			bool flag2 = false;
			try
			{
				if (s_toolSystem != null && s_defaultTool != null && s_defaultTool != s_objectTool)
				{
					flag = SetMember(s_toolSystem, new string[3] { "activeTool", "ActiveTool", "m_ActiveTool" }, s_defaultTool);
				}
				if (!flag && s_objectTool != null)
				{
					flag2 = SetMemberAllowNull(s_objectTool, new string[3] { "prefab", "Prefab", "m_Prefab" }, null);
				}
				if (flag)
				{
					detail = "returned CS2 to DefaultToolSystem";
				}
				else if (flag2)
				{
					detail = "cleared the native ObjectTool prefab/preview";
				}
				else
				{
					detail = "WSII placement session ended; CS2 preview could not be cancelled through the non-invasive tool members";
				}
			}
			catch (Exception ex)
			{
				detail = "WSII placement session ended; native preview cancellation failed: " + ex.GetBaseException().Message;
			}
			if (!retainCommitWatch)
			{
				ClearExpectedPlacement();
			}
			return flag | flag2;
		}

		internal static void ClearExpectedPlacement()
		{
			ExpectedPrefab = Entity.Null;
			ExpectedPrefabName = string.Empty;
			s_objectTool = null;
			s_toolSystem = null;
			s_prefabObject = null;
			s_defaultTool = null;
		}

		private static object GetMember(object target, string[] names)
		{
			if (target == null)
			{
				return null;
			}
			Type type = target.GetType();
			for (int i = 0; i < names.Length; i++)
			{
				PropertyInfo property = type.GetProperty(names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (property != null && property.CanRead)
				{
					try
					{
						return property.GetValue(target, null);
					}
					catch
					{
					}
				}
				FieldInfo field = type.GetField(names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (field != null)
				{
					try
					{
						return field.GetValue(target);
					}
					catch
					{
					}
				}
			}
			return null;
		}

		private static bool SetMember(object target, string[] names, object value)
		{
			if (target == null)
			{
				return false;
			}
			Type type = target.GetType();
			for (int i = 0; i < names.Length; i++)
			{
				PropertyInfo property = type.GetProperty(names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (property != null && property.CanWrite && value != null && property.PropertyType.IsAssignableFrom(value.GetType()))
				{
					try
					{
						property.SetValue(target, value, null);
						return true;
					}
					catch
					{
					}
				}
				FieldInfo field = type.GetField(names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (field != null && value != null && field.FieldType.IsAssignableFrom(value.GetType()))
				{
					try
					{
						field.SetValue(target, value);
						return true;
					}
					catch
					{
					}
				}
			}
			string value2 = ((names.Length != 0 && names[0].IndexOf("prefab", StringComparison.OrdinalIgnoreCase) >= 0) ? "Prefab" : "Tool");
			MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo in methods)
			{
				if (methodInfo.IsGenericMethodDefinition)
				{
					continue;
				}
				string text = methodInfo.Name ?? string.Empty;
				if (text.IndexOf(value2, StringComparison.OrdinalIgnoreCase) < 0 || (!text.StartsWith("Set", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("Activate", StringComparison.OrdinalIgnoreCase)))
				{
					continue;
				}
				ParameterInfo[] parameters = methodInfo.GetParameters();
				if (parameters.Length == 1 && value != null && parameters[0].ParameterType.IsAssignableFrom(value.GetType()))
				{
					try
					{
						methodInfo.Invoke(target, new object[1] { value });
						return true;
					}
					catch
					{
					}
				}
			}
			return false;
		}

		private static bool SetMemberAllowNull(object target, string[] names, object value)
		{
			if (target == null)
			{
				return false;
			}
			Type type = target.GetType();
			for (int i = 0; i < names.Length; i++)
			{
				PropertyInfo property = type.GetProperty(names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (property != null && property.CanWrite)
				{
					bool num;
					if (value == null)
					{
						if (!property.PropertyType.IsValueType)
						{
							goto IL_0069;
						}
						num = Nullable.GetUnderlyingType(property.PropertyType) != null;
					}
					else
					{
						num = property.PropertyType.IsAssignableFrom(value.GetType());
					}
					if (num)
					{
						goto IL_0069;
					}
				}
				goto IL_007a;
				IL_00c8:
				FieldInfo field;
				try
				{
					field.SetValue(target, value);
					return true;
				}
				catch
				{
				}
				continue;
				IL_0069:
				try
				{
					property.SetValue(target, value, null);
					return true;
				}
				catch
				{
				}
				goto IL_007a;
				IL_007a:
				field = type.GetField(names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (!(field != null))
				{
					continue;
				}
				bool num2;
				if (value == null)
				{
					if (!field.FieldType.IsValueType)
					{
						goto IL_00c8;
					}
					num2 = Nullable.GetUnderlyingType(field.FieldType) != null;
				}
				else
				{
					num2 = field.FieldType.IsAssignableFrom(value.GetType());
				}
				if (!num2)
				{
					continue;
				}
				goto IL_00c8;
			}
			return false;
		}

		private static void TrySetCreateMode(object objectTool)
		{
			if (objectTool == null)
			{
				return;
			}
			Type type = objectTool.GetType();
			string[] array = new string[3] { "mode", "Mode", "m_Mode" };
			for (int i = 0; i < array.Length; i++)
			{
				PropertyInfo property = type.GetProperty(array[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (property != null && property.CanWrite && property.PropertyType.IsEnum)
				{
					try
					{
						property.SetValue(objectTool, Enum.Parse(property.PropertyType, "Create", ignoreCase: true), null);
						break;
					}
					catch
					{
					}
				}
				FieldInfo field = type.GetField(array[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (field != null && field.FieldType.IsEnum)
				{
					try
					{
						field.SetValue(objectTool, Enum.Parse(field.FieldType, "Create", ignoreCase: true));
						break;
					}
					catch
					{
					}
				}
			}
		}
	}
}

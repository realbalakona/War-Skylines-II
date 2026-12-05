using System;
using System.Reflection;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Core
{
	internal static class TerrainHeightResolver
	{
		private static bool s_probed;

		private static object s_terrainSystem;

		private static Type s_terrainSystemType;

		private static MethodInfo s_directSampler;

		private static MethodInfo s_getHeightData;

		private static object[] s_getHeightDataArgs;

		private static MethodInfo s_dataSampler;

		private static bool s_directUsesFloat2;

		private static bool s_dataPositionFirst;

		private static bool s_dataUsesFloat2;

		private static string s_mode = "fallback";

		private static bool s_loggedFailure;

		internal static string Mode
		{
			get
			{
				EnsureProbe();
				return s_mode;
			}
		}

		internal static bool TrySample(float3 worldPosition, out float height)
		{
			height = 0f;
			EnsureProbe();
			try
			{
				if (s_directSampler != null && s_terrainSystem != null)
				{
					object obj = (s_directUsesFloat2 ? ((object)new float2(worldPosition.x, worldPosition.z)) : ((object)worldPosition));
					if (TryConvertHeight(s_directSampler.Invoke(s_terrainSystem, new object[1] { obj }), out height))
					{
						return true;
					}
				}
				if (s_getHeightData != null && s_dataSampler != null && s_terrainSystem != null)
				{
					object obj2 = s_getHeightData.Invoke(s_terrainSystem, s_getHeightDataArgs);
					if (obj2 != null)
					{
						object obj3 = (s_dataUsesFloat2 ? ((object)new float2(worldPosition.x, worldPosition.z)) : ((object)worldPosition));
						object[] parameters = ((!s_dataPositionFirst) ? new object[2] { obj2, obj3 } : new object[2] { obj3, obj2 });
						if (TryConvertHeight(s_dataSampler.Invoke(null, parameters), out height))
						{
							return true;
						}
					}
				}
			}
			catch (Exception ex)
			{
				if (!s_loggedFailure)
				{
					s_loggedFailure = true;
					WarLog.Warn("TERRAIN SAMPLE WARNING: mode=" + s_mode + " error=" + ex.GetBaseException().Message + ". Falling back to carried ground reference where needed.");
				}
			}
			return false;
		}

		private static void EnsureProbe()
		{
			if (s_probed)
			{
				return;
			}
			s_probed = true;
			try
			{
				s_terrainSystemType = FindType("Game.Simulation.TerrainSystem");
				if (s_terrainSystemType == null)
				{
					WarLog.Warn("TERRAIN HEIGHT RESOLVER: Game.Simulation.TerrainSystem was not found; carried ground references remain fallback authority.");
					return;
				}
				World defaultGameObjectInjectionWorld = World.DefaultGameObjectInjectionWorld;
				if (defaultGameObjectInjectionWorld == null || !defaultGameObjectInjectionWorld.IsCreated)
				{
					WarLog.Warn("TERRAIN HEIGHT RESOLVER: default world is not ready during probe; carried ground references remain fallback authority.");
					return;
				}
				s_terrainSystem = GetExistingSystem(defaultGameObjectInjectionWorld, s_terrainSystemType);
				if (s_terrainSystem == null)
				{
					WarLog.Warn("TERRAIN HEIGHT RESOLVER: TerrainSystem instance was not available; carried ground references remain fallback authority.");
				}
				else if (FindDirectSampler())
				{
					WarLog.Info("TERRAIN HEIGHT RESOLVER READY: mode=" + s_mode + " using " + MethodLabel(s_directSampler) + ". Drone/debris ground contact will sample current X/Z terrain instead of spawn-time camera height.");
				}
				else if (FindHeightDataSampler())
				{
					WarLog.Info("TERRAIN HEIGHT RESOLVER READY: mode=" + s_mode + " getData=" + MethodLabel(s_getHeightData) + " sample=" + MethodLabel(s_dataSampler) + ". Drone/debris ground contact will sample current X/Z terrain instead of spawn-time camera height.");
				}
				else
				{
					WarLog.Warn("TERRAIN HEIGHT RESOLVER: no compatible height sampler was discovered on the current game build. Impacts will use the older carried ground reference and the log will make that fallback explicit.");
					LogTerrainMethodHints();
				}
			}
			catch (Exception ex)
			{
				WarLog.Warn("TERRAIN HEIGHT RESOLVER PROBE FAILED: " + ex.GetBaseException().Message);
			}
		}

		private static bool FindDirectSampler()
		{
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
			MethodInfo[] methods = s_terrainSystemType.GetMethods(bindingAttr);
			for (int i = 0; i < 2; i++)
			{
				foreach (MethodInfo methodInfo in methods)
				{
					if (!IsHeightLikeName(methodInfo.Name) || !IsNumeric(methodInfo.ReturnType))
					{
						continue;
					}
					ParameterInfo[] parameters = methodInfo.GetParameters();
					if (parameters.Length != 1)
					{
						continue;
					}
					Type type = StripByRef(parameters[0].ParameterType);
					if (type == typeof(float3) || type == typeof(float2))
					{
						bool flag = string.Equals(methodInfo.Name, "SampleHeight", StringComparison.OrdinalIgnoreCase) || string.Equals(methodInfo.Name, "GetHeight", StringComparison.OrdinalIgnoreCase);
						if (i != 0 || flag)
						{
							s_directSampler = methodInfo;
							s_directUsesFloat2 = type == typeof(float2);
							s_mode = "terrain-system-direct";
							return true;
						}
					}
				}
			}
			return false;
		}

		private static bool FindHeightDataSampler()
		{
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
			MethodInfo[] methods = s_terrainSystemType.GetMethods(bindingAttr);
			foreach (MethodInfo methodInfo in methods)
			{
				if (methodInfo.ReturnType == typeof(void))
				{
					continue;
				}
				string text = methodInfo.Name.ToLowerInvariant();
				string text2 = (methodInfo.ReturnType.FullName ?? methodInfo.ReturnType.Name).ToLowerInvariant();
				if (text.Contains("heightdata") || (text.Contains("height") && text2.Contains("terrain")))
				{
					ParameterInfo[] parameters = methodInfo.GetParameters();
					if (parameters.Length == 0)
					{
						s_getHeightData = methodInfo;
						s_getHeightDataArgs = null;
						break;
					}
					if (parameters.Length == 1 && parameters[0].ParameterType == typeof(bool))
					{
						s_getHeightData = methodInfo;
						s_getHeightDataArgs = new object[1] { false };
						break;
					}
				}
			}
			if (s_getHeightData == null)
			{
				PropertyInfo[] properties = s_terrainSystemType.GetProperties(bindingAttr);
				foreach (PropertyInfo propertyInfo in properties)
				{
					if (!propertyInfo.CanRead || propertyInfo.GetIndexParameters().Length != 0)
					{
						continue;
					}
					string text3 = propertyInfo.Name.ToLowerInvariant();
					string text4 = (propertyInfo.PropertyType.FullName ?? propertyInfo.PropertyType.Name).ToLowerInvariant();
					if (text3.Contains("heightdata") || (text3.Contains("height") && text4.Contains("terrain")))
					{
						MethodInfo getMethod = propertyInfo.GetGetMethod(nonPublic: true);
						if (!(getMethod == null))
						{
							s_getHeightData = getMethod;
							s_getHeightDataArgs = null;
							break;
						}
					}
				}
			}
			if (s_getHeightData == null)
			{
				return false;
			}
			Type returnType = s_getHeightData.ReturnType;
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly assembly in assemblies)
			{
				string text5 = string.Empty;
				try
				{
					text5 = assembly.GetName().Name ?? string.Empty;
				}
				catch
				{
				}
				if (!text5.StartsWith("Game", StringComparison.OrdinalIgnoreCase) && !text5.StartsWith("Colossal", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				Type[] array = null;
				try
				{
					array = assembly.GetTypes();
				}
				catch (ReflectionTypeLoadException ex)
				{
					array = ex.Types;
				}
				catch
				{
				}
				if (array == null)
				{
					continue;
				}
				foreach (Type type in array)
				{
					if (type == null || !(type.FullName ?? type.Name).ToLowerInvariant().Contains("terrain"))
					{
						continue;
					}
					MethodInfo[] methods2 = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
					foreach (MethodInfo methodInfo2 in methods2)
					{
						if (!IsHeightLikeName(methodInfo2.Name) || !IsNumeric(methodInfo2.ReturnType))
						{
							continue;
						}
						ParameterInfo[] parameters2 = methodInfo2.GetParameters();
						if (parameters2.Length != 2)
						{
							continue;
						}
						int num = -1;
						int num2 = -1;
						for (int n = 0; n < 2; n++)
						{
							Type type2 = StripByRef(parameters2[n].ParameterType);
							if (type2 == returnType)
							{
								num = n;
							}
							else if (type2 == typeof(float3) || type2 == typeof(float2))
							{
								num2 = n;
							}
						}
						if (num >= 0 && num2 >= 0)
						{
							s_dataSampler = methodInfo2;
							s_dataPositionFirst = num2 == 0;
							s_dataUsesFloat2 = StripByRef(parameters2[num2].ParameterType) == typeof(float2);
							s_mode = "terrain-heightdata-utility";
							return true;
						}
					}
				}
			}
			return false;
		}

		private static object GetExistingSystem(World world, Type systemType)
		{
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
			MethodInfo[] methods = typeof(World).GetMethods(bindingAttr);
			foreach (MethodInfo methodInfo in methods)
			{
				if (methodInfo.Name != "GetExistingSystemManaged" || methodInfo.IsGenericMethod)
				{
					continue;
				}
				ParameterInfo[] parameters = methodInfo.GetParameters();
				if (parameters.Length == 1 && parameters[0].ParameterType == typeof(Type))
				{
					try
					{
						return methodInfo.Invoke(world, new object[1] { systemType });
					}
					catch
					{
					}
				}
			}
			foreach (MethodInfo methodInfo2 in methods)
			{
				if (!(methodInfo2.Name != "GetExistingSystemManaged") && methodInfo2.IsGenericMethodDefinition && methodInfo2.GetParameters().Length == 0)
				{
					try
					{
						return methodInfo2.MakeGenericMethod(systemType).Invoke(world, null);
					}
					catch
					{
					}
				}
			}
			return null;
		}

		private static Type FindType(string fullName)
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			for (int i = 0; i < assemblies.Length; i++)
			{
				try
				{
					Type type = assemblies[i].GetType(fullName, throwOnError: false, ignoreCase: false);
					if (type != null)
					{
						return type;
					}
				}
				catch
				{
				}
			}
			return null;
		}

		private static bool IsHeightLikeName(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return false;
			}
			string text = name.ToLowerInvariant();
			if (text.Contains("height"))
			{
				if (!text.Contains("sample") && !text.Contains("get"))
				{
					return text.Contains("terrain");
				}
				return true;
			}
			return false;
		}

		private static bool IsNumeric(Type type)
		{
			if (!(type == typeof(float)))
			{
				return type == typeof(double);
			}
			return true;
		}

		private static Type StripByRef(Type type)
		{
			if (!(type != null) || !type.IsByRef)
			{
				return type;
			}
			return type.GetElementType();
		}

		private static bool TryConvertHeight(object raw, out float height)
		{
			height = 0f;
			try
			{
				if (raw == null)
				{
					return false;
				}
				height = Convert.ToSingle(raw);
				return !float.IsNaN(height) && !float.IsInfinity(height) && height > -2000f && height < 20000f;
			}
			catch
			{
				return false;
			}
		}

		private static string MethodLabel(MethodInfo method)
		{
			if (method == null)
			{
				return "<none>";
			}
			return ((method.DeclaringType != null) ? (method.DeclaringType.FullName + ".") : string.Empty) + method.Name;
		}

		private static void LogTerrainMethodHints()
		{
			try
			{
				MethodInfo[] methods = s_terrainSystemType.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				string text = string.Empty;
				foreach (MethodInfo methodInfo in methods)
				{
					if (methodInfo.Name.ToLowerInvariant().Contains("height"))
					{
						if (text.Length > 0)
						{
							text += " | ";
						}
						text = text + methodInfo.Name + "(" + methodInfo.GetParameters().Length + ")->" + methodInfo.ReturnType.Name;
						if (text.Length > 900)
						{
							text += " ...";
							break;
						}
					}
				}
				if (text.Length > 0)
				{
					WarLog.Info("TERRAIN HEIGHT METHOD HINTS: " + text);
				}
			}
			catch
			{
			}
		}
	}
}

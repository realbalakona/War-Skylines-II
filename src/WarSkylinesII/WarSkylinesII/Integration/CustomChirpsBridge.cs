using System;
using System.Reflection;
using Unity.Entities;

namespace WarSkylinesII.Integration
{
	internal static class CustomChirpsBridge
	{
		private const string ApiTypeName = "CustomChirps.Systems.CustomChirpApiSystem";

		private const string DepartmentTypeName = "CustomChirps.Systems.DepartmentAccount";

		private static readonly object Sync = new object();

		private static MethodInfo s_postChirp;

		private static MethodInfo s_postCitizenChirp;

		private static object s_policeDepartment;

		private static object s_communicationsDepartment;

		private static bool s_initialized;

		private static bool s_readyLogged;

		private static bool s_failureLogged;

		internal static bool IsAvailable
		{
			get
			{
				EnsureInitialized();
				if (s_postChirp != null)
				{
					return s_policeDepartment != null;
				}
				return false;
			}
		}

		internal static bool TryPost(string text, Entity target)
		{
			EnsureInitialized();
			return TryPostDepartment(text, target, s_policeDepartment, "War Skylines II");
		}

		internal static bool TryPostNationalGuard(string text, Entity target)
		{
			EnsureInitialized();
			return TryPostDepartment(text, target, s_communicationsDepartment, "National Guard");
		}

		internal static bool TryPostCitizen(string text, Entity citizen, Entity target)
		{
			if (string.IsNullOrWhiteSpace(text) || citizen == Entity.Null || !IsAvailable || s_postCitizenChirp == null)
			{
				return false;
			}
			try
			{
				s_postCitizenChirp.Invoke(null, new object[4] { text, citizen, target, null });
				return true;
			}
			catch (Exception ex)
			{
				LogPostFailure(ex);
				return false;
			}
		}

		private static bool TryPostDepartment(string text, Entity target, object department, string sender)
		{
			if (string.IsNullOrWhiteSpace(text) || !IsAvailable || department == null)
			{
				return false;
			}
			try
			{
				s_postChirp.Invoke(null, new object[4] { text, department, target, sender });
				return true;
			}
			catch (Exception ex)
			{
				LogPostFailure(ex);
				return false;
			}
		}

		private static void LogPostFailure(Exception ex)
		{
			if (!s_failureLogged)
			{
				s_failureLogged = true;
				Exception ex2 = ((ex is TargetInvocationException && ex.InnerException != null) ? ex.InnerException : ex);
				WarLog.Warn("CUSTOM CHIRPS POST FAILED v0.0.28.1-hotfix: " + ex2.GetType().Name + ": " + ex2.Message);
			}
		}

		private static void EnsureInitialized()
		{
			if (s_initialized)
			{
				return;
			}
			lock (Sync)
			{
				if (s_initialized)
				{
					return;
				}
				s_initialized = true;
				AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				for (int i = 0; i < assemblies.Length; i++)
				{
					if (!(s_postChirp == null))
					{
						break;
					}
					TryBind(assemblies[i]);
				}
			}
		}

		private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
		{
			if (s_postChirp == null && args != null && args.LoadedAssembly != null)
			{
				TryBind(args.LoadedAssembly);
			}
		}

		private static void TryBind(Assembly assembly)
		{
			try
			{
				Type type = assembly.GetType("CustomChirps.Systems.CustomChirpApiSystem", throwOnError: false);
				Type type2 = assembly.GetType("CustomChirps.Systems.DepartmentAccount", throwOnError: false);
				if (type == null || type2 == null || !type2.IsEnum)
				{
					return;
				}
				MethodInfo method = type.GetMethod("PostChirp", BindingFlags.Static | BindingFlags.Public, null, new Type[4]
				{
					typeof(string),
					type2,
					typeof(Entity),
					typeof(string)
				}, null);
				if (!(method == null))
				{
					object obj = Enum.Parse(type2, "Police", ignoreCase: false);
					object obj2 = Enum.Parse(type2, "Communications", ignoreCase: false);
					MethodInfo method2 = type.GetMethod("PostChirpFromEntity", BindingFlags.Static | BindingFlags.Public, null, new Type[4]
					{
						typeof(string),
						typeof(Entity),
						typeof(Entity),
						typeof(string)
					}, null);
					lock (Sync)
					{
						s_postChirp = method;
						s_policeDepartment = obj;
						s_communicationsDepartment = obj2;
						s_postCitizenChirp = method2;
					}
					if (!s_readyLogged)
					{
						s_readyLogged = true;
						WarLog.Info("CUSTOM CHIRPS BRIDGE READY v0.0.28.1-hotfix: optional department and citizen APIs detected; translated WSII and National Guard chirps can be posted without a hard dependency.");
					}
				}
			}
			catch
			{
			}
		}
	}
}

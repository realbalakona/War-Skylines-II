using System;
using Game.City;
using Game.Simulation;
using Unity.Entities;

namespace WarSkylinesII.Economy
{
	internal static class CityTreasuryBridge
	{
		private static bool s_ready;

		private static string s_description = "CitySystem.City/PlayerMoney";

		private static CitySystem s_citySystem;

		internal static bool Ready => s_ready;

		internal static string Description => s_description;

		internal static bool EnsureReady(World world)
		{
			if (world == null || !world.IsCreated)
			{
				s_ready = false;
				return false;
			}
			try
			{
				if (s_citySystem == null || s_citySystem.World != world)
				{
					s_citySystem = world.GetOrCreateSystemManaged<CitySystem>();
				}
				Entity entity = ((s_citySystem != null) ? s_citySystem.City : Entity.Null);
				s_ready = entity != Entity.Null && world.EntityManager.Exists(entity) && world.EntityManager.HasComponent<PlayerMoney>(entity);
				return s_ready;
			}
			catch
			{
				s_ready = false;
				return false;
			}
		}

		internal static bool TryRead(World world, out long amount)
		{
			amount = 0L;
			if (!EnsureReady(world))
			{
				return false;
			}
			try
			{
				Entity city = s_citySystem.City;
				amount = world.EntityManager.GetComponentData<PlayerMoney>(city).money;
				return true;
			}
			catch
			{
				return false;
			}
		}

		internal static bool TryAdd(World world, long displayDelta)
		{
			if (displayDelta == 0L)
			{
				return EnsureReady(world);
			}
			if (!EnsureReady(world))
			{
				return false;
			}
			try
			{
				Entity city = s_citySystem.City;
				PlayerMoney componentData = world.EntityManager.GetComponentData<PlayerMoney>(city);
				if (!componentData.m_Unlimited && !TreasuryTransferRules.CanApply(componentData.money, displayDelta))
				{
					return false;
				}
				long num = displayDelta;
				if (num > int.MaxValue)
				{
					num = 2147483647L;
				}
				if (num < int.MinValue)
				{
					num = -2147483648L;
				}
				componentData.Add((int)num);
				world.EntityManager.SetComponentData(city, componentData);
				return true;
			}
			catch (Exception ex)
			{
				WarLog.Warn("CITY TREASURY DIRECT WRITE FAILED v0.0.27.1: " + ex.GetType().Name + ": " + ex.Message);
				return false;
			}
		}

		internal static bool TrySet(World world, long displayAmount)
		{
			if (!TryRead(world, out var amount))
			{
				return false;
			}
			return TryAdd(world, displayAmount - amount);
		}
	}
}

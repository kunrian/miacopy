using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace Mia
{
    public class GameCondition_DysonEclipse : GameCondition
    {
        private const int ChargeInterval = 250;
        private const int BreakdownInterval = 2500;
        private const int CacheInterval = 2500;
        private const float ChargePercentPerInterval = 0.02f;

        private static readonly MethodInfo BatteryAddEnergyMethod = typeof(CompPowerBattery).GetMethod("AddEnergy", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly PropertyInfo BatteryStoredEnergyProp = typeof(CompPowerBattery).GetProperty("StoredEnergy", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly FieldInfo BatteryStoredEnergyField = typeof(CompPowerBattery).GetField("storedEnergy", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly string[] BreakdownMethodNames = { "DoBreakdown", "Breakdown", "Notify_Breakdown" };

        private readonly List<CompPowerBattery> batteries = new List<CompPowerBattery>();
        private readonly List<ThingWithComps> breakdownCandidates = new List<ThingWithComps>();
        private int nextCacheTick = -1;

        public override void Init()
        {
            base.Init();
            RefreshCaches();
            nextCacheTick = Find.TickManager.TicksGame + CacheInterval;
        }

        public override void GameConditionTick()
        {
            base.GameConditionTick();

            if (SingleMap == null) return;

            int ticks = Find.TickManager.TicksGame;
            if (nextCacheTick < 0 || ticks >= nextCacheTick)
            {
                RefreshCaches();
                nextCacheTick = ticks + CacheInterval;
            }

            if (ticks % ChargeInterval == 0)
            {
                ChargeBatteries();
            }

            if (ticks % BreakdownInterval == 0)
            {
                TryCauseBreakdown();
            }
        }

        public override float SkyTargetLerpFactor(Map map)
        {
            return GameConditionUtility.LerpInOutValue(this, 5000f, 1f);
        }

        public override SkyTarget? SkyTarget(Map map)
        {
            return new SkyTarget(0.6f,
                new SkyColorSet(new Color(0.25f, 0.26f, 0.28f), new Color(0.55f, 0.56f, 0.6f), new Color(0.38f, 0.38f, 0.4f), 1f),
                1f,
                0f);
        }

        public override int TransitionTicks => 5000;

        private void RefreshCaches()
        {
            Map map = SingleMap;
            if (map?.listerBuildings == null) return;

            batteries.Clear();
            breakdownCandidates.Clear();

            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            if (buildings == null) return;

            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];
                if (building == null || building.Destroyed) continue;

                CompPowerBattery battery = building.GetComp<CompPowerBattery>();
                if (battery != null)
                {
                    batteries.Add(battery);
                }

                if (battery != null) continue;
                if (building.GetComp<CompPowerTrader>() == null) continue;

                if (GetBreakdownComp(building) != null)
                {
                    breakdownCandidates.Add(building);
                }
            }
        }

        private void ChargeBatteries()
        {
            for (int i = 0; i < batteries.Count; i++)
            {
                CompPowerBattery battery = batteries[i];
                if (battery?.parent == null || battery.parent.Destroyed || !battery.parent.Spawned) continue;

                float max = GetStoredEnergyMax(battery);
                if (max <= 0f) continue;

                float amount = max * ChargePercentPerInterval;
                if (amount <= 0f) continue;

                AddEnergySafe(battery, amount, max);
            }
        }

        private void TryCauseBreakdown()
        {
            if (breakdownCandidates.Count == 0) return;

            float chance = Mathf.Clamp(0.06f + breakdownCandidates.Count * 0.0015f, 0.08f, 0.25f);
            if (Rand.Value > chance) return;

            ThingWithComps target = breakdownCandidates.RandomElement();
            if (target == null || target.Destroyed)
            {
                RefreshCaches();
                return;
            }

            ThingComp breakdownComp = GetBreakdownComp(target);
            if (breakdownComp == null || IsBrokenDown(breakdownComp)) return;

            TryInvokeBreakdown(breakdownComp);
        }

        private static ThingComp GetBreakdownComp(ThingWithComps thing)
        {
            if (thing?.AllComps == null) return null;

            for (int i = 0; i < thing.AllComps.Count; i++)
            {
                ThingComp comp = thing.AllComps[i];
                if (comp != null && comp.GetType().Name == "CompBreakdownable")
                {
                    return comp;
                }
            }

            return null;
        }

        private static bool IsBrokenDown(ThingComp breakdownComp)
        {
            var prop = breakdownComp.GetType().GetProperty("BrokenDown", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.PropertyType == typeof(bool))
            {
                return (bool)prop.GetValue(breakdownComp, null);
            }

            var field = breakdownComp.GetType().GetField("brokenDown", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null && field.FieldType == typeof(bool))
            {
                return (bool)field.GetValue(breakdownComp);
            }

            return false;
        }

        private static bool TryInvokeBreakdown(ThingComp breakdownComp)
        {
            for (int i = 0; i < BreakdownMethodNames.Length; i++)
            {
                string name = BreakdownMethodNames[i];
                MethodInfo method = breakdownComp.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, System.Type.EmptyTypes, null);
                if (method == null) continue;

                method.Invoke(breakdownComp, null);
                return true;
            }

            return false;
        }

        private static float GetStoredEnergyMax(CompPowerBattery battery)
        {
            object props = battery?.Props;
            if (props == null) return 0f;

            FieldInfo field = props.GetType().GetField("storedEnergyMax", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null && field.FieldType == typeof(float))
            {
                return (float)field.GetValue(props);
            }

            PropertyInfo prop = props.GetType().GetProperty("storedEnergyMax", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.PropertyType == typeof(float))
            {
                return (float)prop.GetValue(props, null);
            }

            return 0f;
        }

        private static void AddEnergySafe(CompPowerBattery battery, float amount, float max)
        {
            if (BatteryAddEnergyMethod != null)
            {
                BatteryAddEnergyMethod.Invoke(battery, new object[] { amount });
                return;
            }

            if (BatteryStoredEnergyProp != null && BatteryStoredEnergyProp.CanRead && BatteryStoredEnergyProp.CanWrite && BatteryStoredEnergyProp.PropertyType == typeof(float))
            {
                float current = (float)BatteryStoredEnergyProp.GetValue(battery, null);
                BatteryStoredEnergyProp.SetValue(battery, Mathf.Min(current + amount, max), null);
                return;
            }

            if (BatteryStoredEnergyField != null && BatteryStoredEnergyField.FieldType == typeof(float))
            {
                float current = (float)BatteryStoredEnergyField.GetValue(battery);
                BatteryStoredEnergyField.SetValue(battery, Mathf.Min(current + amount, max));
            }
        }
    }
}

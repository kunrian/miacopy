using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
namespace Mia
{
    [HarmonyPatch(typeof(StorytellerUtility), "DefaultThreatPointsNow")]
    public static class Patch_ThreatPoints
    {
        [HarmonyPostfix]
        public static void Postfix(IIncidentTarget target, ref float __result)
        {
            if (Current.Game == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null) return;
            if (Find.Storyteller.def.defName != "Mia") return;
            if (HarmonyPatches.isCalculatingVoidProvocation) return;
            if (HarmonyPatches.voidProvocationGraceUntilTick > 0 && Find.TickManager != null &&
                Find.TickManager.TicksGame <= HarmonyPatches.voidProvocationGraceUntilTick) return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            switch (comp.CurrentStage)
            {
                case InterestStage.DeepSleep:
                    __result *= 0.1f; 
                    break;
                case InterestStage.Drowsy:
                    __result *= 0.5f; 
                    break;
                case InterestStage.Attentive:
                    __result *= 1.0f; 
                    break;
                case InterestStage.Playful:
                    __result *= 1.25f; 
                    break;
                case InterestStage.Zoomies:
                    __result *= 2.0f; 
                    break;
                case InterestStage.Fury:
                    __result *= 3.0f; 
                    break;
            }
            MiaSetType setType = MiaSetType.Standard;
            Map map = target as Map;
            if (map != null)
            {
                var mapComp = map.GetComponent<MapComponent_MiaSetType>();
                if (mapComp != null)
                {
                    setType = mapComp.currentSetType;
                }
            }
            else
            {
            }
            switch (setType)
            {
                case MiaSetType.Action:
                    __result *= 1.5f;
                    break;
                case MiaSetType.Horror:
                    __result *= 0.8f;
                    break;
                case MiaSetType.Romance:
                    __result *= 0.5f;
                    break;
                case MiaSetType.SciFi:
                    break;
                case MiaSetType.Anime:
                    break;
                case MiaSetType.Comedy:
                    __result *= 0.6f;
                    break;
            }
        }
    }
    [HarmonyPatch(typeof(Storyteller), "TryFire")]
    public static class Patch_TryFire
    {
        private static bool IsThreatIncident(FiringIncident fi)
        {
            if (fi?.def == null) return false;
            return fi.def.category == IncidentCategoryDefOf.ThreatBig || fi.def.category == IncidentCategoryDefOf.ThreatSmall;
        }
        private static bool IsComedySet(Map map)
        {
            if (map == null) return false;
            var mapComp = map.GetComponent<MapComponent_MiaSetType>();
            return mapComp != null && mapComp.currentSetType == MiaSetType.Comedy;
        }
        private static bool IsFixedTimeIncident(FiringIncident fi)
        {
            if (fi == null) return false;
            var source = ReflectionHelper.GetFieldValue<object>(fi, "source");
            if (source == null) return false;
            var sourceType = source.GetType();
            string sourceName = sourceType.Name;
            if (sourceName.Contains("OnDays") || sourceName.Contains("OnOff") || sourceName.Contains("OnOffCycle") || sourceName.Contains("RandomQuest")) return true;
            var propsProp = ReflectionHelper.GetMethod(sourceType, "get_Props", null, false); 
            var props = propsProp?.Invoke(source, null);
            if (props == null) return false;
            var propsType = props.GetType();
            string propsName = propsType.Name;
            if (propsName.Contains("OnDays") || propsName.Contains("OnOff") || propsName.Contains("OnOffCycle") || propsName.Contains("RandomQuest")) return true;
            if (ReflectionHelper.GetField(propsType, "onDays", false) != null) return true;
            if (ReflectionHelper.GetField(propsType, "onDaysOfYear", false) != null) return true;
            if (ReflectionHelper.GetField(propsType, "onDaysRandomOffset", false) != null) return true;
            if (ReflectionHelper.GetField(propsType, "onDaysOffset", false) != null) return true;
            return false;
        }
        private static bool IsQuestIncident(IncidentDef def)
        {
            if (def == null) return false;
            var defType = def.GetType();
            string[] propNames = { "questScriptDef", "questScriptDefName" };
            foreach (var name in propNames)
            {
                var prop = ReflectionHelper.GetMethod(defType, "get_" + name, null, false);
                if (prop != null)
                {
                    var val = prop.Invoke(def, null);
                    if (val != null && (!(val is string s) || !s.NullOrEmpty())) return true;
                }
            }
            string[] fieldNames = { "questScriptDef", "questScriptDefName" };
            foreach (var name in fieldNames)
            {
                var field = ReflectionHelper.GetField(defType, name, false);
                if (field != null)
                {
                    var val = field.GetValue(def);
                    if (val != null && (!(val is string s) || !s.NullOrEmpty())) return true;
                }
            }
            return false;
        }
        [HarmonyPrefix]
        public static bool Prefix(FiringIncident fi)
        {
            if (fi != null && fi.def != null)
            {
                if (MiaSettings.disabledIncidents != null && MiaSettings.disabledIncidents.Contains(fi.def.defName) &&
                    (fi.parms == null || !fi.parms.forced))
                {
                    return false;
                }
            }
            if (Current.Game == null) return true;
            if (Find.Storyteller == null || Find.Storyteller.def == null) return true;
            if (Find.Storyteller.def.defName != "Mia") return true;
            if (fi != null && fi.def != null && fi.def.modContentPack != null)
            {
                string pid = fi.def.modContentPack.PackageIdPlayerFacing;
                if (!pid.NullOrEmpty() && pid.ToLowerInvariant().Contains("anomaly"))
                {
                    if (fi.parms != null && fi.parms.forced) return true;
                    MiaSetType setType = MiaSetType.Standard;
                    Map map = fi.parms.target as Map;
                    if (map != null)
                    {
                        var mc = map.GetComponent<MapComponent_MiaSetType>();
                        if (mc != null) setType = mc.currentSetType;
                    }
                    var c = Current.Game.GetComponent<GameComponent_MiaInterest>();
                    if (c != null)
                    {
                        if (setType != MiaSetType.Horror && c.CurrentStage < InterestStage.Playful)
                        {
                            return false;
                        }
                    }
                }
            }
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return true;
            InterestStage stage = comp.CurrentStage;
            if (comp.isFuryMode) return true;
            if (IsFixedTimeIncident(fi)) return true;
            IncidentCategoryDef category = null;
            string incidentDefName = null;
            bool isQuestIncident = false;
            bool isThreatIncident = false;
            if (fi != null && fi.def != null)
            {
                if (fi.parms != null && fi.parms.forced) return true;
                category = fi.def.category;
                incidentDefName = fi.def.defName;
                isQuestIncident = category == DefDatabase<IncidentCategoryDef>.GetNamedSilentFail("GiveQuest") || 
                    incidentDefName.Contains("Quest") || 
                    incidentDefName.Contains("quest") ||
                    IsQuestIncident(fi.def);
                if (isQuestIncident)
                {
                    return true;
                }
                isThreatIncident = category == IncidentCategoryDefOf.ThreatBig || category == IncidentCategoryDefOf.ThreatSmall;
            }
            float eventMultiplier = 1f;
            switch (stage)
            {
                case InterestStage.DeepSleep:
                    eventMultiplier = 0.3f; 
                    break;
                case InterestStage.Drowsy:
                    eventMultiplier = 0.7f; 
                    break;
                case InterestStage.Attentive:
                    eventMultiplier = 1.2f; 
                    break;
                case InterestStage.Playful:
                    eventMultiplier = 1.8f; 
                    break;
                case InterestStage.Zoomies:
                    eventMultiplier = 2.5f; 
                    break;
            }
            eventMultiplier *= MiaSettings.baseEventMultiplier;
            if (eventMultiplier > 1f)
            {
            }
            else if (eventMultiplier < 1f && isThreatIncident)
            {
                float blockChance = (1f - eventMultiplier) * 0.8f;
                if (Rand.Value < blockChance)
                {
                    return false;
                }
            }
            if (fi != null && fi.def != null)
            {
                if (isQuestIncident)
                {
                    if (stage >= InterestStage.Attentive)
                    {
                        return true;
                    }
                }
                else if (stage >= InterestStage.Playful && 
                         (incidentDefName == "TraderCaravanArrival" || 
                          incidentDefName == "VisitorGroup" || 
                          incidentDefName == "TravelerGroup"))
                {
                    float baseBoostChance = 0f;
                    switch (stage)
                    {
                        case InterestStage.Playful:
                            baseBoostChance = 0.2f; 
                            break;
                        case InterestStage.Zoomies:
                            baseBoostChance = 0.4f; 
                            break;
                    }
                    float additionalBoostChance = baseBoostChance * MiaSettings.traderVisitorMultiplier;
                    if (Rand.Value < additionalBoostChance)
                    {
                        return true;
                    }
                }
                MiaSetType setType = MiaSetType.Standard;
                Map map = fi.parms.target as Map;
                MapComponent_MiaSetType mapComp = null;
                if (map != null)
                {
                    mapComp = map.GetComponent<MapComponent_MiaSetType>();
                    if (mapComp != null)
                    {
                        setType = mapComp.currentSetType;
                    }
                }
                if (setType == MiaSetType.Action)
                {
                    if (category == IncidentCategoryDefOf.ThreatBig)
                    {
                        if (Rand.Value < 0.3f) return true;
                    }
                }
                else if (setType == MiaSetType.Horror)
                {
                    if (ModsConfig.AnomalyActive && mapComp != null && !mapComp.anomalyFiredInCurrentHorrorSet)
                    {
                        if (fi.def.defName.Contains("Anomaly"))
                        {
                            mapComp.anomalyFiredInCurrentHorrorSet = true;
                        }
                    }
                }
                else if (setType == MiaSetType.Romance)
                {
                    if (category == IncidentCategoryDefOf.ThreatBig)
                    {
                        if (Rand.Value < 0.5f) return false;
                    }
                    if (incidentDefName == "VisitorGroup" || 
                        incidentDefName == "TraderCaravanArrival" || 
                        incidentDefName == "TravelerGroup")
                    {
                        float chance = 0.3f;
                        if (stage == InterestStage.Playful) chance = 0.8f; 
                        if (Rand.Value < chance) return true;
                    }
                }
            }
            return true;
        }
        [HarmonyPostfix]
        public static void Postfix(bool __result, FiringIncident fi)
        {
            if (!__result) return;
            if (fi == null || fi.def == null) return;
            if (fi.parms == null) return;
            if (Current.Game == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null && fi.def.category == IncidentCategoryDefOf.ThreatBig)
            {
                comp.UpdateLastMajorEvent();
            }
            if (fi.parms.forced) return;
            if (!IsThreatIncident(fi)) return;
            Map map = fi.parms.target as Map;
            if (!IsComedySet(map)) return;
            if (Rand.Value > 0.5f) return;

            IncidentParms extraParms = StorytellerUtility.DefaultParmsNow(fi.def.category, map);
            extraParms.forced = true;
            float basePoints = fi.parms.points > 0f ? fi.parms.points : extraParms.points;
            extraParms.points = Mathf.Max(35f, basePoints * 0.85f);
            if (fi.parms.faction != null)
            {
                extraParms.faction = fi.parms.faction;
            }
            fi.def.Worker.TryExecute(extraParms);
        }
    }
}

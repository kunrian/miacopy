﻿﻿﻿﻿﻿using RimWorld;
using Verse;
using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace Mia
{
    [StaticConstructorOnStartup]
    public static class MiaStartup
    {
        static MiaStartup()
        {
            ApplySettings();
        }
        public static void ApplySettings()
        {
            HediffDef buffDef = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_GroupBlessing");
            if (buffDef != null)
            {
                var compDisappears = buffDef.CompProps<HediffCompProperties_Disappears>();
                if (compDisappears != null)
                {
                    int ticks = (int)(MiaSettings.buffDurationDays * 60000);
                    compDisappears.disappearsAfterTicks = new IntRange(ticks, ticks);
                }
                if (buffDef.stages != null && buffDef.stages.Count > 0)
                {
                    var stage = buffDef.stages[0];
                    if (stage.statOffsets != null)
                    {
                        var moveSpeed = stage.statOffsets.FirstOrDefault(s => s.stat == StatDefOf.MoveSpeed);
                        if (moveSpeed != null) moveSpeed.value = MiaSettings.buffMoveSpeed;
                        var workSpeed = stage.statOffsets.FirstOrDefault(s => s.stat == StatDefOf.WorkSpeedGlobal);
                        if (workSpeed != null) workSpeed.value = MiaSettings.buffWorkSpeed;
                    }
                }
            }
            ThoughtDef moodDef = DefDatabase<ThoughtDef>.GetNamedSilentFail("Mia_GroupBlessing_Thought");
            if (moodDef != null && moodDef.stages != null && moodDef.stages.Count > 0)
            {
                moodDef.stages[0].baseMoodEffect = MiaSettings.buffMood;
            }
            HediffDef soloDef = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_SoloBlessing");
            if (soloDef != null)
            {
                var compDisappears = soloDef.CompProps<HediffCompProperties_Disappears>();
                if (compDisappears != null)
                {
                    int ticks = (int)(MiaSettings.soloBlessingDurationDays * 60000);
                    compDisappears.disappearsAfterTicks = new IntRange(ticks, ticks);
                }
                if (soloDef.stages != null && soloDef.stages.Count > 0)
                {
                    var stage = soloDef.stages[0];
                    if (stage.statOffsets != null)
                    {
                        var moveSpeed = stage.statOffsets.FirstOrDefault(s => s.stat == StatDefOf.MoveSpeed);
                        if (moveSpeed != null) moveSpeed.value = MiaSettings.soloBlessingMoveSpeed;
                        var workSpeed = stage.statOffsets.FirstOrDefault(s => s.stat == StatDefOf.WorkSpeedGlobal);
                        if (workSpeed != null) workSpeed.value = MiaSettings.soloBlessingWorkSpeed;
                        var shooting = stage.statOffsets.FirstOrDefault(s => s.stat == StatDefOf.ShootingAccuracyPawn);
                        if (shooting != null) shooting.value = MiaSettings.soloBlessingShooting;
                        var melee = stage.statOffsets.FirstOrDefault(s => s.stat == StatDefOf.MeleeHitChance);
                        if (melee != null) melee.value = MiaSettings.soloBlessingMelee;
                        var learning = stage.statOffsets.FirstOrDefault(s => s.stat == StatDefOf.GlobalLearningFactor);
                        if (learning != null) learning.value = MiaSettings.soloBlessingLearning;
                        var immunity = stage.statOffsets.FirstOrDefault(s => s.stat == StatDefOf.ImmunityGainSpeed);
                        if (immunity != null) immunity.value = MiaSettings.soloBlessingImmunity;
                    }
                    if (stage.capMods != null)
                    {
                        var consciousness = stage.capMods.FirstOrDefault(s => s.capacity == PawnCapacityDefOf.Consciousness);
                        if (consciousness != null) consciousness.offset = MiaSettings.soloBlessingConsciousness;
                        var manipulation = stage.capMods.FirstOrDefault(s => s.capacity == PawnCapacityDefOf.Manipulation);
                        if (manipulation != null) manipulation.offset = MiaSettings.soloBlessingManipulation;
                        var moving = stage.capMods.FirstOrDefault(s => s.capacity == PawnCapacityDefOf.Moving);
                        if (moving != null) moving.offset = MiaSettings.soloBlessingMoving;
                    }
                }
            }
            HediffDef punishDef = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_KidnapPunish");
            if (punishDef != null)
            {
                var compDisappears = punishDef.CompProps<HediffCompProperties_Disappears>();
                if (compDisappears != null)
                {
                    int ticks = (int)(MiaSettings.kidnapPunishDurationDays * 60000);
                    compDisappears.disappearsAfterTicks = new IntRange(ticks, ticks);
                }
                if (punishDef.stages != null && punishDef.stages.Count > 0)
                {
                    var stage = punishDef.stages[0];
                    if (stage.statOffsets != null)
                    {
                        var moveSpeed = stage.statOffsets.FirstOrDefault(s => s.stat == StatDefOf.MoveSpeed);
                        if (moveSpeed != null) moveSpeed.value = MiaSettings.kidnapPunishMoveSpeed;
                        var shooting = stage.statOffsets.FirstOrDefault(s => s.stat == StatDefOf.ShootingAccuracyPawn);
                        if (shooting != null) shooting.value = MiaSettings.kidnapPunishShooting;
                        var melee = stage.statOffsets.FirstOrDefault(s => s.stat == StatDefOf.MeleeHitChance);
                        if (melee != null) melee.value = MiaSettings.kidnapPunishMelee;
                        var workSpeed = stage.statOffsets.FirstOrDefault(s => s.stat == StatDefOf.WorkSpeedGlobal);
                        if (workSpeed != null) workSpeed.value = MiaSettings.kidnapPunishWorkSpeed;
                    }
                }
            }
            DeduplicateMiaStorytellerComps();
            ApplyMiaStorytellerPortrait();
        }
        private static void DeduplicateMiaStorytellerComps()
        {
            StorytellerDef def = DefDatabase<StorytellerDef>.GetNamedSilentFail("Mia");
            if (def == null || def.comps == null || def.comps.Count == 0) return;
            var seen = new HashSet<string>();
            for (int i = def.comps.Count - 1; i >= 0; i--)
            {
                var comp = def.comps[i];
                if (comp == null) continue;
                string key = BuildCompKey(comp);
                if (key == null) continue;
                if (!seen.Add(key))
                {
                    def.comps.RemoveAt(i);
                }
            }
        }
        private static string BuildCompKey(StorytellerCompProperties comp)
        {
            if (comp == null) return null;
            var type = comp.GetType();
            string key = type.FullName;
            var categoryField = type.GetField("category");
            if (categoryField != null && categoryField.FieldType == typeof(IncidentCategoryDef))
            {
                var category = categoryField.GetValue(comp) as IncidentCategoryDef;
                return key + ":category:" + category?.defName;
            }
            var incidentField = type.GetField("incident");
            if (incidentField != null && typeof(IncidentDef).IsAssignableFrom(incidentField.FieldType))
            {
                var incident = incidentField.GetValue(comp) as IncidentDef;
                return key + ":incident:" + incident?.defName;
            }
            return key;
        }
        public static List<string> GetMiaStorytellerPortraitPaths()
        {
            var list = new List<string>();
            StorytellerDef def = DefDatabase<StorytellerDef>.GetNamedSilentFail("Mia");
            ModContentPack mod = def?.modContentPack;
            if (mod == null)
            {
                mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m =>
                    m.PackageId != null && m.PackageId.IndexOf("mia.storyteller", StringComparison.OrdinalIgnoreCase) >= 0);
            }
            if (mod != null)
            {
                string commonDir = Path.Combine(mod.RootDir, "Common", "Textures", "Mia", "UI", "Storyteller");
                string texturesRoot = Path.Combine(mod.RootDir, "Common", "Textures");
                if (!Directory.Exists(commonDir))
                {
                    string oldDir = Path.Combine(mod.RootDir, "Textures", "Mia", "UI", "Storyteller");
                    if (Directory.Exists(oldDir))
                    {
                        commonDir = oldDir;
                        texturesRoot = Path.Combine(mod.RootDir, "Textures");
                    }
                }
                if (Directory.Exists(commonDir))
                {
                    foreach (string file in Directory.GetFiles(commonDir, "*.png", SearchOption.TopDirectoryOnly))
                    {
                        if (!file.StartsWith(texturesRoot, StringComparison.OrdinalIgnoreCase)) continue;
                        string relative = file.Substring(texturesRoot.Length + 1).Replace('\\', '/');
                        if (relative.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                        {
                            relative = relative.Substring(0, relative.Length - 4);
                        }
                        list.Add(relative);
                    }
                }
            }
            if (list.Count == 0)
            {
                list.Add("Mia/UI/Storyteller/MiaStoryteller");
            }
            return list.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
        }
        public static void ApplyMiaStorytellerPortrait()
        {
            StorytellerDef def = DefDatabase<StorytellerDef>.GetNamedSilentFail("Mia");
            if (def == null) return;
            List<string> paths = GetMiaStorytellerPortraitPaths();
            if (paths == null || paths.Count == 0) return;
            int index = MiaSettings.storytellerPortraitIndex;
            if (index < 0) index = 0;
            if (index > paths.Count - 1) index = paths.Count - 1;
            MiaSettings.storytellerPortraitIndex = index;
            string path = paths[index];
            if (!path.NullOrEmpty())
            {
                SetPortraitPath(def, "portraitLarge", path);
                SetPortraitPath(def, "portraitTiny", path);
                ClearPortraitCache(def, "portraitLarge");
                ClearPortraitCache(def, "portraitTiny");
                Texture2D tex = ContentFinder<Texture2D>.Get(path, false);
                if (tex != null)
                {
                    SetPortraitTexture(def, "portraitLarge", tex);
                    SetPortraitTexture(def, "portraitTiny", tex);
                }
            }
        }
        private static void SetPortraitPath(StorytellerDef def, string baseName, string path)
        {
            if (def == null || path.NullOrEmpty()) return;
            Type type = def.GetType();
            string[] names = new[] { baseName, baseName + "Path", baseName + "TexPath" };
            foreach (string name in names)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null && field.FieldType == typeof(string))
                {
                    field.SetValue(def, path);
                    return;
                }
                PropertyInfo prop = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (prop != null && prop.CanWrite && prop.PropertyType == typeof(string))
                {
                    prop.SetValue(def, path, null);
                    return;
                }
            }
            FieldInfo[] allFields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (FieldInfo field in allFields)
            {
                if (field.FieldType != typeof(string)) continue;
                if (field.Name.IndexOf(baseName, StringComparison.OrdinalIgnoreCase) < 0) continue;
                field.SetValue(def, path);
                return;
            }
            PropertyInfo[] allProps = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (PropertyInfo prop in allProps)
            {
                if (!prop.CanWrite || prop.PropertyType != typeof(string)) continue;
                if (prop.Name.IndexOf(baseName, StringComparison.OrdinalIgnoreCase) < 0) continue;
                prop.SetValue(def, path, null);
                return;
            }
            Log.Warning($"[Mia] Failed to find portrait path field/property for '{baseName}' in StorytellerDef. Custom portraits may not work correctly.");
        }
        private static void ClearPortraitCache(StorytellerDef def, string baseName)
        {
            if (def == null) return;
            Type type = def.GetType();
            FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            bool found = false;
            foreach (FieldInfo field in fields)
            {
                if (field.FieldType != typeof(Texture2D)) continue;
                if (field.Name.IndexOf(baseName, StringComparison.OrdinalIgnoreCase) < 0) continue;
                field.SetValue(def, null);
                found = true;
            }
            if (!found)
            {
            }
        }
        private static void SetPortraitTexture(StorytellerDef def, string baseName, Texture2D tex)
        {
            if (def == null || tex == null) return;
            Type type = def.GetType();
            FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (FieldInfo field in fields)
            {
                if (field.FieldType != typeof(Texture2D)) continue;
                if (field.Name.IndexOf(baseName, StringComparison.OrdinalIgnoreCase) < 0) continue;
                field.SetValue(def, tex);
                return;
            }
            PropertyInfo[] props = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (PropertyInfo prop in props)
            {
                if (!prop.CanWrite || prop.PropertyType != typeof(Texture2D)) continue;
                if (prop.Name.IndexOf(baseName, StringComparison.OrdinalIgnoreCase) < 0) continue;
                prop.SetValue(def, tex, null);
                return;
            }
            Log.Warning($"[Mia] Failed to find portrait texture field/property for '{baseName}' in StorytellerDef. Custom portraits may not work correctly.");
        }
    }
}

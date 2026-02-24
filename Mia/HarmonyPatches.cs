using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
namespace Mia
{
    internal static class MiaAvatarRenderUtility
    {
        public const string BodyGraphicPath = "Mia/Avatar/Body/Female";
        public const string HeadGraphicPath = "Mia/Avatar/Head/Female";

        public static bool IsMiaAvatar(Pawn pawn)
        {
            if (pawn?.story?.traits == null) return false;
            TraitDef avatarTrait = DefDatabase<TraitDef>.GetNamedSilentFail("Mia_Avatar");
            return avatarTrait != null && pawn.story.traits.HasTrait(avatarTrait);
        }

        public static bool IsAllowedRenderNode(PawnRenderNode node)
        {
            if (node == null) return false;
            if (node is PawnRenderNode_Body || node is PawnRenderNode_Head) return true;
            return node.Worker is PawnRenderNodeWorker_Carried;
        }

        public static Pawn TryExtractPawnFromObject(object value)
        {
            if (value == null) return null;
            if (value is Pawn pawn) return pawn;

            Type type = value.GetType();
            FieldInfo pawnField = AccessTools.Field(type, "pawn");
            if (pawnField != null && pawnField.GetValue(value) is Pawn fieldPawn)
            {
                return fieldPawn;
            }

            PropertyInfo pawnProp = AccessTools.Property(type, "pawn") ?? AccessTools.Property(type, "Pawn");
            if (pawnProp != null)
            {
                MethodInfo getter = pawnProp.GetGetMethod(true);
                if (getter != null && getter.GetParameters().Length == 0)
                {
                    object propValue = getter.Invoke(value, null);
                    if (propValue is Pawn propPawn) return propPawn;
                }
            }

            return null;
        }
    }
    [HarmonyPatch(typeof(Pawn), "GetGizmos")]
    public static class Patch_Pawn_GetGizmos_WeaponSkill
    {
        [HarmonyPostfix]
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            foreach (Gizmo g in __result) yield return g;
            if (__instance.IsColonistPlayerControlled && __instance.equipment != null)
            {
                var weapon = __instance.equipment.Primary;
                if (weapon != null && weapon.def.defName == "Weapon_MiaAvatar_Bombard")
                {
                    foreach (var comp in weapon.AllComps)
                    {
                        if (comp.GetType().Namespace == "Mia" && (comp is CompMiaWeaponSkill || comp is CompMiaWeaponAngrySkill || comp is CompMiaWeaponModes))
                        {
                            foreach (var gizmo in comp.CompGetGizmosExtra())
                            {
                                yield return gizmo;
                            }
                        }
                    }
                }
            }
        }
    }
    [HarmonyPatch(typeof(ThingWithComps), "InitializeComps")]
    public static class Patch_InjectWeaponSkill
    {
        [HarmonyPostfix]
        public static void Postfix(ThingWithComps __instance)
        {
            if (__instance.def.defName == "Weapon_MiaAvatar_Bombard")
            {
                if (!__instance.AllComps.Any(c => c is CompMiaWeaponSkill))
                {
                    CompMiaWeaponSkill comp = new CompMiaWeaponSkill();
                    comp.parent = __instance;
                    __instance.AllComps.Add(comp);
                    comp.Initialize(new CompProperties_MiaWeaponSkill());
                }
                if (!__instance.AllComps.Any(c => c is CompMiaWeaponAngrySkill))
                {
                    CompMiaWeaponAngrySkill comp = new CompMiaWeaponAngrySkill();
                    comp.parent = __instance;
                    __instance.AllComps.Add(comp);
                    comp.Initialize(new CompProperties_MiaWeaponAngrySkill());
                }
                if (!__instance.AllComps.Any(c => c is CompMiaWeaponModes))
                {
                    CompMiaWeaponModes comp = new CompMiaWeaponModes();
                    comp.parent = __instance;
                    __instance.AllComps.Add(comp);
                    comp.Initialize(new CompProperties_MiaWeaponModes());
                }
            }
        }
    }
    [HarmonyPatch(typeof(PawnRenderNode_Body), "GraphicFor")]
    public static class Patch_MiaAvatar_BodyGraphic
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn pawn, ref Graphic __result)
        {
            if (MiaAvatarRenderUtility.IsMiaAvatar(pawn))
            {
                __result = GraphicDatabase.Get<Graphic_Multi>(MiaAvatarRenderUtility.BodyGraphicPath, ShaderDatabase.Cutout, Vector2.one, Color.white);
            }
        }
    }
    [HarmonyPatch(typeof(PawnRenderNode_Head), "GraphicFor")]
    public static class Patch_MiaAvatar_HeadGraphic
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn pawn, ref Graphic __result)
        {
            if (MiaAvatarRenderUtility.IsMiaAvatar(pawn))
            {
                __result = GraphicDatabase.Get<Graphic_Multi>(MiaAvatarRenderUtility.HeadGraphicPath, ShaderDatabase.Cutout, Vector2.one, Color.white);
            }
        }
    }
    [HarmonyPatch(typeof(PawnRenderNode_Hair), "GraphicFor")]
    public static class Patch_MiaAvatar_HairGraphic
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn pawn, ref Graphic __result)
        {
            if (MiaAvatarRenderUtility.IsMiaAvatar(pawn))
            {
                __result = null;
            }
        }
    }
    [HarmonyPatch(typeof(PawnRenderNodeWorker_Head), nameof(PawnRenderNodeWorker_Head.OffsetFor))]
    public static class Patch_MiaAvatar_HeadOffset
    {
        [HarmonyPostfix]
        public static void Postfix(PawnRenderNode node, PawnDrawParms parms, ref Vector3 __result)
        {
            Pawn pawn = parms.pawn;
            if (!MiaAvatarRenderUtility.IsMiaAvatar(pawn)) return;
            // Use split head/body textures for Mia by canceling vanilla head offsets.
            Vector3 vanillaHeadOffset = pawn.Drawer?.renderer?.BaseHeadOffsetAt(parms.facing) ?? Vector3.zero;
            __result -= vanillaHeadOffset;

            // Also cancel narrow-crown horizontal offset used by vanilla head worker.
            if (pawn.story?.headType?.narrow == true && node?.Props != null && node.Props.narrowCrownHorizontalOffset != 0f && parms.facing.IsHorizontal)
            {
                float narrowOffset = node.Props.narrowCrownHorizontalOffset;
                if (parms.facing == Rot4.East)
                {
                    __result.x += narrowOffset;
                }
                else if (parms.facing == Rot4.West)
                {
                    __result.x -= narrowOffset;
                }
                __result.z += narrowOffset;
            }
        }
    }
    [HarmonyPatch(typeof(PawnRenderNode), nameof(PawnRenderNode.AppendRequests))]
    public static class Patch_MiaAvatar_RenderNodeWhitelist
    {
        [HarmonyPrefix]
        public static bool Prefix(PawnRenderNode __instance, PawnDrawParms parms, List<PawnGraphicDrawRequest> requests)
        {
            Pawn pawn = parms.pawn;
            if (!MiaAvatarRenderUtility.IsMiaAvatar(pawn))
            {
                return true;
            }

            if (MiaAvatarRenderUtility.IsAllowedRenderNode(__instance))
            {
                return true;
            }

            PawnRenderNode[] children = __instance?.children;
            if (children == null)
            {
                return false;
            }

            for (int i = 0; i < children.Length; i++)
            {
                PawnRenderNode child = children[i];
                if (child?.Worker == null) continue;
                if (child.Worker.CanDrawNow(child, parms))
                {
                    child.AppendRequests(parms, requests);
                }
            }

            return false;
        }
    }
    [HarmonyPatch(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))]
    public static class Patch_MiaAvatar_ApparelGraphic
    {
        [HarmonyPrefix]
        public static bool Prefix(Apparel apparel, ref ApparelGraphicRecord rec, ref bool __result)
        {
            Pawn wearer = apparel?.Wearer;
            if (!MiaAvatarRenderUtility.IsMiaAvatar(wearer)) return true;
            rec = new ApparelGraphicRecord(null, apparel);
            __result = false;
            return false;
        }
    }
    [HarmonyPatch(typeof(Apparel), nameof(Apparel.DrawWornExtras))]
    public static class Patch_MiaAvatar_BlockWornExtras
    {
        [HarmonyPrefix]
        public static bool Prefix(Apparel __instance)
        {
            Pawn wearer = __instance?.Wearer;
            return !MiaAvatarRenderUtility.IsMiaAvatar(wearer);
        }
    }
    [HarmonyPatch]
    public static class Patch_MiaAvatar_BlockHARBodyAddons
    {
        private static List<MethodBase> cachedTargets;

        private static IEnumerable<MethodBase> TargetMethods()
        {
            if (cachedTargets != null) return cachedTargets;
            cachedTargets = new List<MethodBase>();

            Type bodyAddonType = ReflectionHelper.GetTypeByName("AlienRace.AlienPartGenerator+BodyAddon", false);
            if (bodyAddonType == null)
            {
                return cachedTargets;
            }

            AddBoolMethodTargetsByName(bodyAddonType, "CanDrawAddon", cachedTargets);
            AddBoolMethodTargetsByName(bodyAddonType, "CanDrawAddonStatic", cachedTargets);

            return cachedTargets;
        }

        private static bool Prepare()
        {
            return TargetMethods().Any();
        }

        [HarmonyPrefix]
        public static bool Prefix(object[] __args, ref bool __result)
        {
            Pawn pawn = TryExtractPawnFromArgs(__args);
            if (!MiaAvatarRenderUtility.IsMiaAvatar(pawn))
            {
                return true;
            }

            __result = false;
            return false;
        }

        private static void AddBoolMethodTargetsByName(Type type, string methodName, List<MethodBase> targets)
        {
            if (type == null || methodName.NullOrEmpty() || targets == null) return;
            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            MethodInfo[] methods = type.GetMethods(flags);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                if (method == null) continue;
                if (method.IsGenericMethodDefinition) continue;
                if (method.ReturnType != typeof(bool)) continue;
                if (!string.Equals(method.Name, methodName, StringComparison.Ordinal)) continue;
                if (!targets.Contains(method))
                {
                    targets.Add(method);
                }
            }
        }

        private static Pawn TryExtractPawnFromArgs(object[] args)
        {
            if (args == null) return null;

            for (int i = 0; i < args.Length; i++)
            {
                object arg = args[i];
                Pawn pawn = MiaAvatarRenderUtility.TryExtractPawnFromObject(arg);
                if (pawn != null) return pawn;

                if (arg == null) continue;
                Type argType = arg.GetType();
                FieldInfo alienCompField = AccessTools.Field(argType, "alienComp");
                if (alienCompField != null)
                {
                    pawn = MiaAvatarRenderUtility.TryExtractPawnFromObject(alienCompField.GetValue(arg));
                    if (pawn != null) return pawn;
                }

                PropertyInfo alienCompProp = AccessTools.Property(argType, "alienComp");
                if (alienCompProp != null)
                {
                    MethodInfo getter = alienCompProp.GetGetMethod(true);
                    if (getter != null && getter.GetParameters().Length == 0)
                    {
                        pawn = MiaAvatarRenderUtility.TryExtractPawnFromObject(getter.Invoke(arg, null));
                        if (pawn != null) return pawn;
                    }
                }
            }

            return null;
        }
    }
    [HarmonyPatch(typeof(ScenPart_StartingAnimal), "PossibleAnimals")]
    public static class Patch_ScenPart_StartingAnimal_PossibleAnimals_ExcludeAnimeNpc
    {
        [HarmonyPostfix]
        public static IEnumerable<PawnKindDef> Postfix(IEnumerable<PawnKindDef> __result)
        {
            if (__result == null) yield break;
            foreach (PawnKindDef kind in __result)
            {
                if (kind == null) continue;
                string defName = kind.defName;
                if (defName == "Mia_Anime_BlueTradeCat" || defName == "Mia_Anime_GreenLegendRabbit")
                {
                    continue;
                }
                yield return kind;
            }
        }
    }
    [StaticConstructorOnStartup]
    public static class HarmonyPatches
    {
        public static bool isCalculatingVoidProvocation = false;
        public static int voidProvocationGraceUntilTick = -1;
        static HarmonyPatches()
        {
            var harmony = new Harmony("User.Mia.Storyteller");
            PatchAllSafely(harmony, typeof(HarmonyPatches).Assembly);
        }

        private static void PatchAllSafely(Harmony harmony, Assembly assembly)
        {
            if (harmony == null || assembly == null) return;
            Type patchAttr = typeof(HarmonyPatch);
            foreach (Type type in AccessTools.GetTypesFromAssembly(assembly))
            {
                if (type == null) continue;
                if (type.GetCustomAttributes(patchAttr, false).Length == 0) continue;
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception ex)
                {
                    Log.Error($"[Mia] Failed to patch {type.FullName}: {ex}");
                }
            }
        }
    }
    public static class PersonaActionHelper
    {
        private static readonly FieldInfo pawnField = AccessTools.Field(typeof(Pawn_HealthTracker), "pawn");
        public static void TriggerGoodAction(Pawn actor, object[] args = null)
        {
            if (actor == null) return;
            if (Current.Game == null) return;
            if (Find.Storyteller?.def?.defName != "Mia") return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            var persona = comp.GetPersona(actor);
            if (persona == null) return;
            persona.Worker.OnEvent(actor, PersonaEvent.GoodAction, args);
        }
        public static void TriggerBadAction(Pawn actor, object[] args = null)
        {
            if (actor == null) return;
            if (Current.Game == null) return;
            if (Find.Storyteller?.def?.defName != "Mia") return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            var persona = comp.GetPersona(actor);
            if (persona == null) return;
            persona.Worker.OnEvent(actor, PersonaEvent.BadAction, args);
        }
        public static Pawn GetPawn(Pawn_HealthTracker tracker)
        {
            return tracker == null ? null : pawnField?.GetValue(tracker) as Pawn;
        }
        public static bool IsAggroMentalState(Pawn pawn)
        {
            return pawn != null && pawn.InMentalState && pawn.MentalStateDef != null && pawn.MentalStateDef.IsAggro;
        }
        public static bool IsPlayerAnimalOrBonded(Pawn pawn)
        {
            if (pawn == null || pawn.RaceProps == null || !pawn.RaceProps.Animal) return false;
            if (pawn.Faction == Faction.OfPlayer) return true;
            var relations = pawn.relations;
            if (relations?.DirectRelations == null) return false;
            for (int i = 0; i < relations.DirectRelations.Count; i++)
            {
                var rel = relations.DirectRelations[i];
                if (rel != null && rel.def == PawnRelationDefOf.Bond) return true;
            }
            return false;
        }
        public static bool IsFriendlyOrNeutralPawn(Pawn pawn)
        {
            if (pawn == null) return false;
            if (pawn.IsColonist || pawn.IsSlaveOfColony || pawn.IsPrisonerOfColony) return true;
            if (pawn.Faction == null) return false;
            return !pawn.Faction.HostileTo(Faction.OfPlayer);
        }
    }
    [HarmonyPatch] 
    public static class Patch_VoidProvocation_Apply 
    { 
        private static MethodBase targetMethod;
        static bool Prepare()
        {
            if (targetMethod != null) return true;
            Type type = ReflectionHelper.GetTypeByName("Verse.AI.Group.PsychicRitualToil_VoidProvocation", false)
                ?? ReflectionHelper.GetTypeByName("PsychicRitualToil_VoidProvocation", false);
            if (type != null)
            {
                targetMethod = ReflectionHelper.GetMethod(type, "ApplyOutcome", new[] { typeof(PsychicRitual), typeof(Pawn) }, false);
                if (targetMethod != null) return true;
            }
            type = ReflectionHelper.GetTypeByName("RimWorld.PsychicRitualOutcomeEffectWorker_VoidProvocation", false)
                ?? ReflectionHelper.GetTypeByName("PsychicRitualOutcomeEffectWorker_VoidProvocation", false);
            if (type != null)
            {
                targetMethod = ReflectionHelper.GetMethod(type, "Apply", null, false);
                if (targetMethod != null) return true;
            }
            if (ModsConfig.AnomalyActive)
            {
                Log.Warning("[Mia] Failed to find target method for VoidProvocation patch even though Anomaly DLC is active. This patch will be disabled.");
            }
            return false;
        }
        static MethodBase TargetMethod()
        {
            return targetMethod;
        }
        [HarmonyPrefix] 
        public static void Prefix() 
        { 
            if (Find.Storyteller?.def?.defName != "Mia") return;
            HarmonyPatches.isCalculatingVoidProvocation = true; 
            if (Find.TickManager != null)
            {
                int until = Find.TickManager.TicksGame + 12000;
                if (until > HarmonyPatches.voidProvocationGraceUntilTick)
                    HarmonyPatches.voidProvocationGraceUntilTick = until;
            }
            if (Prefs.DevMode)
            {
                Log.Message($"[Mia] VoidProvocation grace until tick {HarmonyPatches.voidProvocationGraceUntilTick}");
            }
        } 
        [HarmonyPostfix] 
        public static void Postfix() 
        { 
            HarmonyPatches.isCalculatingVoidProvocation = false; 
        } 
    }
    [HarmonyPatch(typeof(IncidentQueue), "Add", new[] { typeof(IncidentDef), typeof(int), typeof(IncidentParms), typeof(int) })]
    public static class Patch_IncidentQueue_Add_VoidProvocation
    {
        [HarmonyPrefix]
        public static void Prefix(IncidentDef def, int fireTick, IncidentParms parms, int retryDurationTicks)
        {
            if (Find.Storyteller?.def?.defName != "Mia") return;
            if (!HarmonyPatches.isCalculatingVoidProvocation) return;
            if (parms != null) parms.forced = true;
            if (Prefs.DevMode && def != null && parms != null)
            {
                Log.Message($"[Mia] VoidProvocation queued {def.defName} fireTick={fireTick} points={parms.points:F1} forced={parms.forced}");
            }
        }
    }
    [HarmonyPatch(typeof(IncidentQueue), "Add", new[] { typeof(QueuedIncident) })]
    public static class Patch_IncidentQueue_AddQueued_VoidProvocation
    {
        [HarmonyPrefix]
        public static void Prefix(QueuedIncident qi)
        {
            if (Find.Storyteller?.def?.defName != "Mia") return;
            if (!HarmonyPatches.isCalculatingVoidProvocation) return;
            var fi = qi?.FiringIncident;
            if (fi?.parms != null) fi.parms.forced = true;
            if (Prefs.DevMode && fi?.def != null && fi.parms != null)
            {
                Log.Message($"[Mia] VoidProvocation queued {fi.def.defName} fireTick={qi.FireTick} points={fi.parms.points:F1} forced={fi.parms.forced}");
            }
        }
    }
    [HarmonyPatch(typeof(Page_SelectStoryteller), "DoWindowContents")]
    public static class Patch_Page_SelectStoryteller_DoWindowContents
    {
        private static readonly FieldInfo StorytellerField = AccessTools.Field(typeof(Page_SelectStoryteller), "storyteller");
        private static readonly MethodInfo GetMainRectMethod = AccessTools.Method(typeof(Page), "GetMainRect");

        [HarmonyPostfix]
        public static void Postfix(Page_SelectStoryteller __instance, Rect rect)
        {
            StorytellerDef chosenStoryteller = StorytellerField?.GetValue(__instance) as StorytellerDef;
            if (chosenStoryteller?.defName != "Mia") return;
            Rect mainRect = ResolveMainRect(__instance, rect);
            Rect buttonRect = new Rect(mainRect.x + 190f, mainRect.y + 55f, 180f, 35f);
            MiaPortraitSwitcher.DrawPortraitSwitcher(buttonRect);
        }

        private static Rect ResolveMainRect(Page page, Rect rect)
        {
            if (GetMainRectMethod != null)
            {
                try
                {
                    object result = GetMainRectMethod.Invoke(page, new object[] { rect });
                    if (result is Rect outRect) return outRect;
                }
                catch
                {
                }
            }

            return rect;
        }
    }
    [HarmonyPatch(typeof(Page_SelectStorytellerInGame), "DoWindowContents")]
    public static class Patch_Page_SelectStorytellerInGame_DoWindowContents
    {
        private static readonly MethodInfo GetMainRectMethod = AccessTools.Method(typeof(Page), "GetMainRect");

        [HarmonyPostfix]
        public static void Postfix(Page_SelectStorytellerInGame __instance, Rect rect)
        {
            StorytellerDef chosenStoryteller = Current.Game?.storyteller?.def;
            if (chosenStoryteller?.defName != "Mia") return;
            Rect mainRect = ResolveMainRect(__instance, rect);
            Rect buttonRect = new Rect(mainRect.x + 190f, mainRect.y + 55f, 180f, 35f);
            MiaPortraitSwitcher.DrawPortraitSwitcher(buttonRect);
        }

        private static Rect ResolveMainRect(Page page, Rect rect)
        {
            if (GetMainRectMethod != null)
            {
                try
                {
                    object result = GetMainRectMethod.Invoke(page, new object[] { rect });
                    if (result is Rect outRect) return outRect;
                }
                catch
                {
                }
            }

            return rect;
        }
    }
    public static class MiaPortraitSwitcher
    {
        public static void DrawPortraitSwitcher(Rect rect)
        {
            List<string> paths = MiaStartup.GetMiaStorytellerPortraitPaths();
            int count = paths?.Count ?? 0;
            int index = MiaSettings.storytellerPortraitIndex;
            if (index < 0 || index >= count) index = 0;
            string label = count > 0 
                ? "Mia_StorytellerPortraitToggle".Translate(index + 1, count)
                : "No Portraits Found";
            TooltipHandler.TipRegion(rect, "Mia_StorytellerPortraitToggleDesc".Translate());
            bool prevEnabled = GUI.enabled;
            GUI.enabled = count > 1;
            if (Widgets.ButtonText(rect, label))
            {
                if (count > 0)
                {
                    MiaSettings.storytellerPortraitIndex = (index + 1) % count;
                    MiaStartup.ApplyMiaStorytellerPortrait();
                    LoadedModManager.GetMod<MiaMod>()?.WriteSettings();
                }
            }
            GUI.enabled = prevEnabled;
        }
    }
    [HarmonyPatch(typeof(Pawn_HealthTracker), "MakeDowned")]
    public static class Patch_MakeDowned
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn_HealthTracker __instance, DamageInfo? dinfo, Hediff hediff, Pawn ___pawn)
        {
            if (Current.Game == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
            Pawn pawn = ___pawn;
            if (pawn == null) return;
            if ((pawn.DevelopmentalStage & (DevelopmentalStage.Baby | DevelopmentalStage.Newborn)) != 0) return;
            if (!dinfo.HasValue && hediff == null) return;
            if (Find.TickManager != null && Find.TickManager.TicksGame < 100) return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            if (MiaSettings.enablePostZoomiesRestStatus && comp.currentStatus == MiaStatusType.PostZoomiesRest)
            {
                return;
            }
            if (pawn.IsColonist)
            {
                comp.AddInterest(8f, "Mia_History_ColonistDowned".Translate());
            }
            else if (pawn.RaceProps.Humanlike && !pawn.IsMutant && !pawn.RaceProps.IsAnomalyEntity) 
            {
                comp.AddInterest(3f, "Mia_History_HumanDowned".Translate());
            }
        }
    }
    [HarmonyPatch(typeof(GenRecipe), "PostProcessProduct")]
    public static class Patch_PostProcessProduct
    {
        [HarmonyPostfix]
        public static void Postfix(Thing product, RecipeDef recipeDef, Pawn worker)
        {
            if (Current.Game == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
            if (product.TryGetQuality(out QualityCategory quality))
            {
                var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                if (comp == null) return;
                if (quality >= QualityCategory.Excellent)
                {
                    float gain = 0;
                    switch (quality)
                    {
                        case QualityCategory.Excellent: gain = 2f; break;
                        case QualityCategory.Masterwork: gain = 5f; break;
                        case QualityCategory.Legendary: gain = 10f; break;
                    }
                    comp.AddInterest(gain, "Mia_History_ArtCreation".Translate());
                }
            }
        }
    }
    [HarmonyPatch(typeof(MentalState), "PostStart")]
    public static class Patch_MentalStateStart
    {
        [HarmonyPostfix]
        public static void Postfix(MentalState __instance)
        {
            if (Current.Game == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
            Pawn pawn = __instance.pawn;
            if (pawn != null && pawn.IsColonist)
            {
                if ((pawn.DevelopmentalStage & (DevelopmentalStage.Baby | DevelopmentalStage.Newborn)) != 0) return;
                if (__instance.def.defName == "Crying" || __instance.def.defName == "Giggling") return;
                if (__instance.def.defName == "SocialFighting") return;
                var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                if (comp != null)
                {
                     if (__instance.def.IsAggro || __instance.def.IsExtreme)
                     {
                         comp.AddInterest(10f, "Mia_History_MentalBreakMajor".Translate());
                     }
                     else
                     {
                         comp.AddInterest(5f, "Mia_History_MentalBreak".Translate());
                     }
                }
            }
        }
    }
    [HarmonyPatch(typeof(StatPart_Quality), "TransformValue")]
    public static class Patch_StatPart_Quality_TransformValue
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        public static bool Prefix(StatRequest req, ref float val)
        {
            if (req.HasThing && req.Thing.def != null)
            {
                if (req.Thing.def.defName == "Apparel_MiaAvatar_Armor" || req.Thing.def.defName == "Weapon_MiaAvatar_Bombard")
                {
                    return false;
                }
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(QualityUtility), nameof(QualityUtility.GenerateQualityCreatedByPawn), new[] { typeof(Pawn), typeof(SkillDef), typeof(bool) })]
    public static class Patch_QualityUtility_GenerateQualityCreatedByPawn_MiaLegendary
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn pawn, ref QualityCategory __result)
        {
            if (Current.Game == null || pawn == null) return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            if (!comp.TryConsumeLegendaryCraftCharge(pawn)) return;
            __result = QualityCategory.Legendary;
            Messages.Message("Mia_Reward_LegendaryCraft_Triggered".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
        }
    }
    public static class MiaCalmMindHelper
    {
        private static readonly FieldInfo mentalBreakerPawnField = AccessTools.Field(typeof(MentalBreaker), "pawn");
        public static bool ShouldForceBreakThreshold(MentalBreaker breaker)
        {
            if (Current.Game == null || breaker == null) return false;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return false;
            Pawn pawn = mentalBreakerPawnField?.GetValue(breaker) as Pawn;
            return comp.IsCalmMindActiveFor(pawn);
        }
    }
    [HarmonyPatch(typeof(MentalBreaker), "get_BreakThresholdMinor")]
    public static class Patch_MentalBreaker_BreakThresholdMinor_MiaCalmMind
    {
        [HarmonyPostfix]
        public static void Postfix(MentalBreaker __instance, ref float __result)
        {
            if (MiaCalmMindHelper.ShouldForceBreakThreshold(__instance))
            {
                __result = 0.01f;
            }
        }
    }
    [HarmonyPatch(typeof(MentalBreaker), "get_BreakThresholdMajor")]
    public static class Patch_MentalBreaker_BreakThresholdMajor_MiaCalmMind
    {
        [HarmonyPostfix]
        public static void Postfix(MentalBreaker __instance, ref float __result)
        {
            if (MiaCalmMindHelper.ShouldForceBreakThreshold(__instance))
            {
                __result = 0.01f * 0.5714286f;
            }
        }
    }
    [HarmonyPatch(typeof(MentalBreaker), "get_BreakThresholdExtreme")]
    public static class Patch_MentalBreaker_BreakThresholdExtreme_MiaCalmMind
    {
        [HarmonyPostfix]
        public static void Postfix(MentalBreaker __instance, ref float __result)
        {
            if (MiaCalmMindHelper.ShouldForceBreakThreshold(__instance))
            {
                __result = 0.01f / 7f;
            }
        }
    }
    [HarmonyPatch(typeof(Pawn), "Kill")]
    public static class Patch_PawnKill
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        public static bool Prefix(Pawn __instance, DamageInfo? dinfo)
        {
            if (dinfo.HasValue && dinfo.Value.Instigator is Pawn killer && killer.equipment != null)
            {
                var weapon = killer.equipment.Primary;
                if (weapon != null)
                {
                    var modeComp = weapon.GetComp<CompMiaWeaponModes>();
                    if (modeComp != null)
                    {
                        modeComp.Notify_KilledEnemy(__instance);
                    }
                }
            }
            return true;
        }
        [HarmonyPostfix]
        public static void Postfix(Pawn __instance, DamageInfo? dinfo, Hediff exactCulprit = null)
        {
            ActionArtExplosionUtility.TryExplodeOnDeath(__instance);
            if (__instance?.story != null)
            {
                TraitDef avatarTrait = TraitDef.Named("Mia_Avatar");
                if (avatarTrait != null && __instance.story.traits.HasTrait(avatarTrait)) return;
            }
            if (Current.Game == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            var gazeDef = DefDatabase<HediffDef>.GetNamed("MiasGaze", false);
            if (gazeDef != null && __instance.health != null && __instance.health.hediffSet != null)
            {
                var gaze = __instance.health.hediffSet.GetFirstHediffOfDef(gazeDef);
                if (gaze != null)
                {
                    __instance.health.RemoveHediff(gaze);
                }
            }
            if (__instance == comp.favoredPawn)
            {
                comp.StartFuryMode();
            }
            else if (comp.isFuryMode && !comp.isCrazyMode && ((__instance.IsColonist || __instance.IsSlaveOfColony) && !__instance.IsPrisonerOfColony))
            {
                comp.EndFuryMode("Mia_History_Sacrifice".Translate());
            }
            Pawn killer = dinfo?.Instigator as Pawn;
            if (killer != null && killer.RaceProps.Humanlike)
            {
                var killerPersona = comp.GetPersona(killer);
                if (killerPersona != null)
                {
                    if (__instance.RaceProps.Humanlike)
                    {
                        killerPersona.Worker.OnEvent(killer, PersonaEvent.Kill, new object[] { __instance });
                    }
                }
            }
            if (__instance.RaceProps.Humanlike)
            {
                var victimPersona = comp.GetPersona(__instance);
                if (victimPersona != null)
                {
                    victimPersona.Worker.OnEvent(__instance, PersonaEvent.Death, null);
                }
            }
        }
    }
    [HarmonyPatch(typeof(Pawn_HealthTracker), "PostApplyDamage")]
    public static class Patch_PostApplyDamage_BadActions
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn_HealthTracker __instance, DamageInfo dinfo, float totalDamageDealt)
        {
            Pawn victim = PersonaActionHelper.GetPawn(__instance);
            Pawn instigator = dinfo.Instigator as Pawn;
            if (victim == null || instigator == null) return;
            if (instigator == victim) return;
            bool triggered = false;
            if (PersonaActionHelper.IsAggroMentalState(instigator) && (victim.IsPrisonerOfColony || (victim.RaceProps != null && victim.RaceProps.Animal)))
            {
                PersonaActionHelper.TriggerBadAction(instigator, new object[] { victim });
                triggered = true;
            }
            if (!triggered && PersonaActionHelper.IsPlayerAnimalOrBonded(victim))
            {
                PersonaActionHelper.TriggerBadAction(instigator, new object[] { victim });
                triggered = true;
            }
            if (!triggered && victim.RaceProps != null && victim.RaceProps.Humanlike && PersonaActionHelper.IsFriendlyOrNeutralPawn(victim))
            {
                PersonaActionHelper.TriggerBadAction(instigator, new object[] { victim });
            }
        }
    }
    [HarmonyPatch(typeof(Thing), "TakeDamage")]
    public static class Patch_Thing_TakeDamage_BadActions
    {
        [HarmonyPostfix]
        public static void Postfix(Thing __instance, DamageInfo dinfo)
        {
            if (__instance == null || !__instance.Destroyed) return;
            if (__instance.def == null || __instance.def.category != ThingCategory.Building) return;
            Pawn instigator = dinfo.Instigator as Pawn;
            if (instigator == null) return;
            if (__instance.Faction != Faction.OfPlayer) return;
            if (__instance.def.building != null && __instance.def.building.isNaturalRock) return;
            PersonaActionHelper.TriggerBadAction(instigator, new object[] { __instance });
        }
    }
    [HarmonyPatch(typeof(Thing), "TakeDamage")]
    public static class Patch_Thing_TakeDamage_ActionModifiers
    {
        [HarmonyPrefix]
        public static void Prefix(Thing __instance, ref DamageInfo dinfo)
        {
            Pawn pawn = __instance as Pawn;
            if (pawn == null) return;

            Map map = pawn.Map ?? pawn.MapHeld;
            if (map == null) return;

            float multiplier = 1f;
            float oneShot = ActionOneShotUtility.GetDamageMultiplier(map);
            if (oneShot > 1f) multiplier *= oneShot;

            float family = ActionFamilyHeroUtility.GetDamageMultiplier(pawn);
            if (family < 1f) multiplier *= family;

            if (multiplier == 1f) return;

            dinfo.SetAmount(dinfo.Amount * multiplier);
        }
    }
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetInspectString))]
    public static class Patch_GetInspectString_ActionDamageMultipliers
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn __instance, ref string __result)
        {
            Pawn pawn = __instance;
            if (pawn == null || pawn.Dead) return;

            Map map = pawn.Map ?? pawn.MapHeld;
            if (map == null) return;

            bool familyActive = ActionFamilyHeroUtility.IsFamilyHeroActive(map);
            bool oneShotActive = ActionOneShotUtility.IsOneShotActive(map);
            if (!familyActive && !oneShotActive) return;

            string familyLine = null;
            string oneShotLine = null;
            bool showFamily = familyActive && pawn.IsColonist && !pawn.IsPrisonerOfColony;
            if (showFamily)
            {
                float familyMult = ActionFamilyHeroUtility.GetDamageMultiplier(pawn);
                familyLine = "Mia_Action_FamilyHero_DamageMultiplier".Translate(FormatMultiplier(familyMult));
            }
            if (oneShotActive)
            {
                float oneShotMult = ActionOneShotUtility.GetDamageMultiplier(map);
                oneShotLine = "Mia_Action_OneShot_DamageMultiplier".Translate(FormatMultiplier(oneShotMult));
            }

            List<string> lines = new List<string>();
            if (!string.IsNullOrEmpty(__result)) lines.Add(__result);
            if (!string.IsNullOrEmpty(familyLine) && (string.IsNullOrEmpty(__result) || !__result.Contains(familyLine)))
            {
                lines.Add(familyLine);
            }
            if (!string.IsNullOrEmpty(oneShotLine) && (string.IsNullOrEmpty(__result) || !__result.Contains(oneShotLine)))
            {
                lines.Add(oneShotLine);
            }

            __result = string.Join("\n", lines);
        }

        private static string FormatMultiplier(float value)
        {
            return $"{value:0.##}x";
        }
    }
    [HarmonyPatch]
    public static class Patch_InteractionWorker_Insult_BadActions
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(InteractionWorker_Insult), "Interacted");
        }
        private static bool Prepare()
        {
            return TargetMethod() != null;
        }
        [HarmonyPostfix]
        public static void Postfix(Pawn initiator, Pawn recipient)
        {
            if (initiator == null || recipient == null) return;
            if (!initiator.InMentalState) return;
            if (initiator.MentalStateDef == null || initiator.MentalStateDef.defName != "InsultingSpree") return;
            if (!(recipient.IsColonist || recipient.IsSlaveOfColony)) return;
            PersonaActionHelper.TriggerBadAction(initiator, new object[] { recipient });
        }
    }
    [HarmonyPatch]
    public static class Patch_InteractionWorker_KindWords_TruthOrDare
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(InteractionWorker_KindWords), "Interacted");
        }
        private static bool Prepare()
        {
            return TargetMethod() != null;
        }
        [HarmonyPostfix]
        public static void Postfix(Pawn initiator, Pawn recipient)
        {
            TruthOrDareUtility.ApplyOpinionBoost(initiator, recipient, true);
        }
    }
    [HarmonyPatch]
    public static class Patch_InteractionWorker_Insult_TruthOrDare
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(InteractionWorker_Insult), "Interacted");
        }
        private static bool Prepare()
        {
            return TargetMethod() != null;
        }
        [HarmonyPostfix]
        public static void Postfix(Pawn initiator, Pawn recipient)
        {
            TruthOrDareUtility.ApplyOpinionBoost(initiator, recipient, false);
        }
    }
    [HarmonyPatch(typeof(CoverUtility), "CalculateOverallBlockChance")]
    public static class Patch_CoverUtility_CalculateOverallBlockChance_ActionHighNoon
    {
        [HarmonyPostfix]
        public static void Postfix(Map map, ref float __result)
        {
            float multiplier = ActionHighNoonUtility.GetCoverMultiplier(map);
            if (multiplier <= 1f) return;
            __result = Mathf.Clamp01(__result * multiplier);
        }
    }
    [HarmonyPatch(typeof(GenExplosion), "DoExplosion")]
    public static class Patch_GenExplosion_DoExplosion_ActionArtExplosion
    {
        [HarmonyPrefix]
        public static void Prefix(Map map, ref float radius, ThingDef weapon, ThingDef projectile)
        {
            float multiplier = ActionArtExplosionUtility.GetExplosionRadiusMultiplier(map, weapon, projectile);
            if (multiplier <= 1f) return;
            radius *= multiplier;
        }
    }
    [HarmonyPatch]
    public static class Patch_JobDriver_Execute_BadActions
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(JobDriver_Execute), "DoExecution");
        }
        private static bool Prepare()
        {
            return TargetMethod() != null;
        }
        [HarmonyPostfix]
        public static void Postfix(JobDriver_Execute __instance)
        {
            Pawn executor = __instance?.pawn;
            if (executor == null) return;
            Pawn victim = __instance.job?.GetTarget(TargetIndex.A).Thing as Pawn;
            if (victim == null || !victim.IsPrisonerOfColony) return;
            PersonaActionHelper.TriggerBadAction(executor, new object[] { victim });
        }
    }
    [HarmonyPatch(typeof(Recipe_RemoveBodyPart), "ApplyOnPawn")]
    public static class Patch_Recipe_RemoveBodyPart_BadActions
    {
        [HarmonyPostfix]
        public static void Postfix(Recipe_RemoveBodyPart __instance, Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            if (billDoer == null || pawn == null) return;
            string defName = __instance?.recipe?.defName;
            if (defName == null || !defName.StartsWith("Harvest")) return;
            PersonaActionHelper.TriggerBadAction(billDoer, new object[] { pawn, part });
        }
    }
    [HarmonyPatch(typeof(Pawn), "GetGizmos")]
    public static class Patch_Pawn_GetGizmos
    {
        [HarmonyPostfix]
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            foreach (var g in __result) yield return g;
            if (__instance.IsColonistPlayerControlled)
            {
                if (Find.Storyteller != null && Find.Storyteller.def != null && Find.Storyteller.def.defName == "Mia")
                {
                    yield return new Command_Action
                    {
                        defaultLabel = "Mia_Command_AssignPersona_Label".Translate(),
                        defaultDesc = "Mia_Command_AssignPersona_Desc".Translate(),
                        icon = ContentFinder<Texture2D>.Get("UI/Commands/AssignOwner", false) ?? BaseContent.BadTex, 
                        action = delegate
                        {
                            Find.WindowStack.Add(new Dialog_AssignPersona(__instance));
                        }
                    };
                }
            }
        }
    }
    [HarmonyPatch(typeof(KidnapAIUtility), "TryFindGoodKidnapVictim")]
    public static class Patch_KidnapAIUtility_TryFindGoodKidnapVictim
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn kidnapper, ref bool __result, ref Pawn victim)
        {
            if (kidnapper == null || kidnapper.Map == null)
            {
                victim = null;
                __result = false;
                return false;
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(TendUtility), "DoTend")]
    public static class Patch_TendUtility_DoTend
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn doctor, Pawn patient, Medicine medicine)
        {
            if (doctor != null && doctor.RaceProps.Humanlike)
            {
                if (Current.Game == null) return;
                if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
                var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                if (comp == null) return;
                var persona = comp.GetPersona(doctor);
                if (persona != null)
                {
                    PersonaActionHelper.TriggerGoodAction(doctor, new object[]{ patient });
                }
            }
        }
    }
    [HarmonyPatch]
    public static class Patch_ToilsIngest_FinalizeIngest_GoodAction
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(Toils_Ingest), "FinalizeIngest");
        }
        private static bool Prepare()
        {
            return TargetMethod() != null;
        }
        [HarmonyPostfix]
        public static void Postfix(object[] __args)
        {
            if (__args == null) return;
            Pawn pawn = null;
            for (int i = 0; i < __args.Length; i++)
            {
                pawn = __args[i] as Pawn;
                if (pawn != null) break;
            }
            if (pawn == null) return;
            string jobDefName = pawn.CurJob?.def?.defName;
            if (jobDefName == "FeedPatient" || jobDefName == "FeedPatientAnimal" || jobDefName == "FeedPatientPrisoner")
            {
                PersonaActionHelper.TriggerGoodAction(pawn, new object[] { pawn.CurJob?.GetTarget(TargetIndex.A).Thing });
            }
        }
    }
    [HarmonyPatch(typeof(ResurrectionUtility), "TryResurrect")]
    public static class Patch_TryResurrect
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn pawn, bool __result)
        {
            if (!__result) return;
            if (Current.Game == null) return;
            if (pawn == null) return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null) return;
            if (Find.Storyteller.def.defName != "Mia") return;
            comp.CalmFromFavoredResurrection(pawn);
        }
    }
    [HarmonyPatch(typeof(ResurrectionUtility), "TryResurrectWithSideEffects")]
    public static class Patch_TryResurrectWithSideEffects
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn pawn, bool __result)
        {
            if (!__result) return;
            if (Current.Game == null) return;
            if (pawn == null) return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null) return;
            if (Find.Storyteller.def.defName != "Mia") return;
            comp.CalmFromFavoredResurrection(pawn);
        }
    }
    [HarmonyPatch(typeof(Corpse), "Destroy")]
    public static class Patch_CorpseDestroy
    {
        [HarmonyPrefix]
        public static void Prefix(Corpse __instance)
        {
            if (Current.Game == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null) return;
            if (Find.Storyteller.def.defName != "Mia") return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            if (!comp.isFuryMode) return;
            if (comp.favoredPawn == null) return;
            Pawn inner = __instance?.InnerPawn;
            if (inner == null) return;
            if (comp.favoredPawn != null && inner == comp.favoredPawn)
            {
                comp.StartCrazyMode();
                return;
            }
            if (!comp.isFuryMode) return;
            if (comp.favoredPawn == null) return;
            if (inner != comp.favoredPawn) return;
            comp.StartCrazyMode();
        }
    }
    [HarmonyPatch(typeof(Thing), "Destroy")]
    public static class Patch_ThingDestroy_BlockMiaAvatarGear
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        public static bool Prefix(Thing __instance)
        {
            if (__instance?.def == null) return true;
            string defName = __instance.def.defName;
            if (defName == "Apparel_MiaAvatar_Armor" || defName == "Weapon_MiaAvatar_Bombard")
            {
                return false;
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(Thing), "Destroy")]
    public static class Patch_ThingDestroy
    {
        [HarmonyPrefix]
        public static void Prefix(Thing __instance, DestroyMode mode)
        {
            if (Current.Game == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
            if (__instance is MinifiedThing mt && mt.InnerThing == null) return;
            if (__instance.MarketValue < 500f) return;
            if (__instance.def.category != ThingCategory.Item && __instance.def.category != ThingCategory.Building) return;
            if (mode == DestroyMode.KillFinalize)
            {
                 var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                 if (comp == null) return;
                 if (__instance.def.category == ThingCategory.Building && __instance.MarketValue < 1000f) return;
                 float points = __instance.MarketValue / 500f; 
                 points = Mathf.Clamp(points, 1f, 20f);
                 comp.AddInterest(points, "Mia_History_ItemDestroyed".Translate());
            }
        }
    }
    [HarmonyPatch(typeof(IncidentWorker_WandererJoin), "TryExecuteWorker")]
    public static class Patch_WandererJoin
    {
        [HarmonyPostfix]
        public static void Postfix(bool __result)
        {
            if (__result && Current.Game != null)
            {
                if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
                var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                if (comp != null)
                {
                    comp.UpdateLastNewColonist();
                }
            }
        }
    }
    public static class MiaRaidRewardTracker
    {
        private static Dictionary<Lord, RaidInfo> lordInfo => Current.Game?.GetComponent<GameComponent_MiaInterest>()?.lordInfo;
        private static HashSet<int> rewardedIncidentIds => Current.Game?.GetComponent<GameComponent_MiaInterest>()?.rewardedZoomiesIncidentIds;
        private static List<ThingDef> cachedRaw;
        private static List<ThingDef> cachedTextiles;
        private static List<ThingDef> cachedMetals;
        private static List<ThingDef> cachedPrecious;
        private static List<ThingDef> cachedMedicine;
        private static List<ThingDef> cachedFood;
        public class RaidInfo : IExposable
        {
            public float points;
            public List<Pawn> originalPawns = new List<Pawn>();
            public bool startedDuringZoomies;
            public int incidentID;
            public void ExposeData()
            {
                Scribe_Values.Look(ref points, "points", 0f);
                Scribe_Collections.Look(ref originalPawns, "originalPawns", LookMode.Reference);
                Scribe_Values.Look(ref startedDuringZoomies, "startedDuringZoomies", false);
                Scribe_Values.Look(ref incidentID, "incidentID", 0);
                if (Scribe.mode == LoadSaveMode.PostLoadInit && originalPawns == null)
                {
                    originalPawns = new List<Pawn>();
                }
            }
        }
        public static int GetNextIncidentID()
        {
            var comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return 1;
            return comp.nextIncidentID++;
        }
        public static void Register(Lord lord, float points, int incidentID)
        {
            if (lord == null || lordInfo == null) return;
            float totalPower = 0f;
            List<Pawn> pawns = new List<Pawn>();
            if (lord.ownedPawns != null)
            {
                foreach (var p in lord.ownedPawns)
                {
                    if (p != null)
                    {
                        totalPower += p.kindDef.combatPower;
                        pawns.Add(p);
                    }
                }
            }
            if (totalPower <= 0f) totalPower = points; 
            bool startedDuringZoomies = false;
            if (Current.Game != null)
            {
                var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                if (comp != null)
                {
                    startedDuringZoomies = comp.CurrentStage == InterestStage.Zoomies || comp.zoomiesQueuedRaids > 0 || comp.currentWavePoints > 0 || comp.IsZoomiesCarryoverActive;
                }
            }
            lordInfo[lord] = new RaidInfo 
            { 
                points = totalPower,
                originalPawns = pawns,
                startedDuringZoomies = startedDuringZoomies,
                incidentID = incidentID
            };
        }
        public static bool IsIncidentDefeated(int incidentID, Map map)
        {
            if (lordInfo == null) return true;
            var allPawns = new HashSet<Pawn>();
            bool hasAnyLordActive = false;
            foreach (var kvp in lordInfo)
            {
                if (kvp.Value.incidentID == incidentID)
                {
                    if (kvp.Key.Map == map && map.lordManager.lords.Contains(kvp.Key))
                    {
                        hasAnyLordActive = true;
                    }
                    foreach (var p in kvp.Value.originalPawns) allPawns.Add(p);
                }
            }
            if (hasAnyLordActive) return false;
            foreach (var p in allPawns)
            {
                if (p == null || p.Dead || p.Destroyed) continue;
                if (p.MapHeld == map && !p.Downed && !p.IsPrisoner && p.HostileTo(Faction.OfPlayer) && !IsPawnFleeing(p))
                {
                    return false;
                }
            }
            return true;
        }
        public static bool TryGetInfo(Lord lord, out RaidInfo info)
        {
            if (lord != null && lordInfo != null && lordInfo.TryGetValue(lord, out info)) return true;
            info = null;
            return false;
        }
        public static float GetIncidentTotalPoints(int incidentID)
        {
            if (lordInfo == null) return 0f;
            float total = 0f;
            foreach (var kvp in lordInfo)
            {
                if (kvp.Value != null && kvp.Value.incidentID == incidentID)
                {
                    total += Mathf.Max(0f, kvp.Value.points);
                }
            }
            return total;
        }
        public static bool TryMarkIncidentRewarded(int incidentID)
        {
            if (incidentID <= 0) return true;
            if (rewardedIncidentIds == null) return true;
            return rewardedIncidentIds.Add(incidentID);
        }
        public static void UnregisterIncident(int incidentID)
        {
            if (lordInfo == null) return;
            List<Lord> toRemove = null;
            foreach (var kvp in lordInfo)
            {
                if (kvp.Value != null && kvp.Value.incidentID == incidentID)
                {
                    toRemove ??= new List<Lord>();
                    toRemove.Add(kvp.Key);
                }
            }
            if (toRemove == null) return;
            for (int i = 0; i < toRemove.Count; i++)
            {
                lordInfo.Remove(toRemove[i]);
            }
            rewardedIncidentIds?.Remove(incidentID);
        }
        public static void Unregister(Lord lord)
        {
            if (lord == null || lordInfo == null) return;
            lordInfo.Remove(lord);
        }
        public static bool IsPawnFleeing(Pawn p)
        {
            if (p == null) return false;
            if (p.MentalStateDef == MentalStateDefOf.PanicFlee) return true;
            if (p.mindState?.duty?.def != null)
            {
                var def = p.mindState.duty.def;
                if (def == DutyDefOf.ExitMapBest || def == DutyDefOf.ExitMapRandom || def == DutyDefOf.TravelOrLeave)
                    return true;
            }
            return false;
        }
        public static List<Thing> MakeRewardThings(float marketValue)
        {
            EnsureRewardDefsCached();
            var result = new List<Thing>();
            if (marketValue <= 0f) return result;
            float remaining = marketValue;
            int maxStacks = Mathf.Clamp(Mathf.CeilToInt(marketValue / 250f) + 1, 1, 6);
            for (int i = 0; i < maxStacks && remaining > marketValue * 0.15f; i++)
            {
                ThingDef def = TryPickRewardDef();
                if (def == null) break;
                float unitValue = def.BaseMarketValue;
                if (unitValue <= 0f) continue;
                int maxByValue = Mathf.FloorToInt(remaining / unitValue);
                int maxCount = Mathf.Clamp(maxByValue, 1, def.stackLimit);
                int count = Rand.RangeInclusive(1, maxCount);
                Thing thing = ThingMaker.MakeThing(def);
                thing.stackCount = count;
                result.Add(thing);
                remaining -= count * unitValue;
            }
            if (result.Count == 0)
            {
                ThingDef fallback = DefDatabase<ThingDef>.GetNamedSilentFail("Steel");
                if (fallback != null && fallback.BaseMarketValue > 0f && IsItemAllowed(fallback))
                {
                    int count = Mathf.Clamp(Mathf.CeilToInt(marketValue / fallback.BaseMarketValue), 1, fallback.stackLimit);
                    Thing thing = ThingMaker.MakeThing(fallback);
                    thing.stackCount = count;
                    result.Add(thing);
                }
                else
                {
                    ThingDef silver = ThingDefOf.Silver;
                    if (silver != null && IsItemAllowed(silver))
                    {
                        int count = Mathf.Clamp(Mathf.CeilToInt(marketValue / silver.BaseMarketValue), 1, silver.stackLimit);
                        Thing thing = ThingMaker.MakeThing(silver);
                        thing.stackCount = count;
                        result.Add(thing);
                    }
                }
            }
            return result;
        }
        private static void EnsureRewardDefsCached()
        {
            if (cachedRaw != null && cachedRaw.Count > 0) return;
            cachedRaw = new List<ThingDef>();
            cachedTextiles = new List<ThingDef>();
            cachedMetals = new List<ThingDef>();
            cachedPrecious = new List<ThingDef>();
            cachedMedicine = new List<ThingDef>();
            cachedFood = new List<ThingDef>();
            HashSet<ThingCategoryDef> rawCategories = GetCategories(new[]
            {
                "WoodLog",
            });
            HashSet<ThingCategoryDef> textileCategories = GetCategories(new[]
            {
                "Cloth"
            });
            HashSet<ThingCategoryDef> metalCategories = GetCategories(new[]
            {
                "Steel",
                "Plasteel",
                "Uranium"
            });
            HashSet<ThingCategoryDef> preciousCategories = GetCategories(new[]
            {
                "Silver",
                "Gold",
                "Jade"
            });
            HashSet<ThingCategoryDef> medicineCategories = GetCategories(new[]
            {
                "MedicineHerbal"
            });
            HashSet<ThingCategoryDef> foodCategories = GetCategories(new[]
            {
                "PackagedSurvivalMeal",
                "Pemmican"
            });
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def == null) continue;
                if (def.category != ThingCategory.Item) continue;
                if (def.BaseMarketValue <= 0f) continue;
                if (def.thingCategories == null || def.thingCategories.Count == 0) continue;
                if (!IsItemAllowed(def)) continue;
                if (def.defName == "Neutroamine" || def.defName == "Chemfuel" || def.defName == "Chocolate") continue;
                if (HasAnyCategory(def.thingCategories, rawCategories))
                {
                    cachedRaw.Add(def);
                }
                if (HasAnyCategory(def.thingCategories, textileCategories))
                {
                    cachedTextiles.Add(def);
                }
                if (HasAnyCategory(def.thingCategories, metalCategories))
                {
                    cachedMetals.Add(def);
                }
                if (HasAnyCategory(def.thingCategories, preciousCategories))
                {
                    cachedPrecious.Add(def);
                }
                if (HasAnyCategory(def.thingCategories, medicineCategories))
                {
                    cachedMedicine.Add(def);
                }
                if (HasAnyCategory(def.thingCategories, foodCategories))
                {
                    cachedFood.Add(def);
                }
            }
        }
        public static void ClearCaches()
        {
            cachedRaw = null;
            cachedTextiles = null;
            cachedMetals = null;
            cachedPrecious = null;
            cachedMedicine = null;
            cachedFood = null;
        }
        private static HashSet<ThingCategoryDef> GetCategories(IEnumerable<string> defNames)
        {
            HashSet<ThingCategoryDef> set = new HashSet<ThingCategoryDef>();
            foreach (string defName in defNames)
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
                if (def?.thingCategories == null) continue;
                for (int i = 0; i < def.thingCategories.Count; i++)
                {
                    ThingCategoryDef cat = def.thingCategories[i];
                    if (cat != null) set.Add(cat);
                }
            }
            return set;
        }
        private static bool HasAnyCategory(List<ThingCategoryDef> categories, HashSet<ThingCategoryDef> match)
        {
            if (categories == null || match == null || match.Count == 0) return false;
            for (int i = 0; i < categories.Count; i++)
            {
                if (match.Contains(categories[i])) return true;
            }
            return false;
        }
        private static bool IsItemAllowed(ThingDef def)
        {
            return MiaRewardWorker.IsItemAllowed(def);
        }
        private static ThingDef TryPickRewardDef()
        {
            List<ThingDef> pool = PickPool();
            if (pool == null || pool.Count == 0) return null;
            var validCandidates = pool.Where(d => IsItemAllowed(d));
            return validCandidates.RandomElementByWeightWithFallback(GetDefWeight, null);
        }
        private static List<ThingDef> PickPool()
        {
            List<(List<ThingDef> pool, float weight)> pools = new List<(List<ThingDef> pool, float weight)>
            {
                (cachedRaw, 0.25f),
                (cachedTextiles, 0.20f),
                (cachedMetals, 0.25f),
                (cachedPrecious, 0.10f),
                (cachedMedicine, 0.10f),
                (cachedFood, 0.10f)
            };
            float total = 0f;
            for (int i = 0; i < pools.Count; i++)
            {
                if (pools[i].pool != null && pools[i].pool.Count > 0)
                {
                    total += pools[i].weight;
                }
            }
            if (total <= 0f) return null;
            float roll = Rand.Value * total;
            float acc = 0f;
            for (int i = 0; i < pools.Count; i++)
            {
                if (pools[i].pool == null || pools[i].pool.Count == 0) continue;
                acc += pools[i].weight;
                if (roll <= acc) return pools[i].pool;
            }
            return null;
        }
        private static float GetDefWeight(ThingDef def)
        {
            if (def == null) return 0f;
            float value = Mathf.Max(1f, def.BaseMarketValue);
            float exponent = Mathf.Max(0.01f, MiaSettings.dropValueWeightExponent);
            float valueWeight = Mathf.Pow(value, -exponent);
            bool isOfficial = def.modContentPack != null && def.modContentPack.IsOfficialMod;
            float officialBonus = isOfficial ? MiaSettings.dropOfficialWeightBonus : 1f;
            return valueWeight * officialBonus;
        }
    }
    [HarmonyPatch(typeof(IncidentWorker_RaidEnemy), nameof(IncidentWorker_RaidEnemy.ResolveRaidStrategy))]
    public static class Patch_RaidEnemy_ResolveRaidStrategy_FilterZoomiesSpecialStrategies
    {
        private static readonly HashSet<string> ZoomiesAllowedStrategyDefNames = new HashSet<string>
        {
            "ImmediateAttack",
            "StageThenAttack",
            "ImmediateAttackSmart"
        };
        [HarmonyPostfix]
        public static void Postfix(IncidentParms parms, PawnGroupKindDef groupKind)
        {
            if (Find.Storyteller?.def?.defName != "Mia") return;
            if (MiaSettings.enableZoomiesSpecialRaidStrategies) return;
            if (parms?.raidStrategy == null) return;
            var comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            if (comp == null || !comp.isRegisteringZoomiesRaid) return;
            if (ZoomiesAllowedStrategyDefNames.Contains(parms.raidStrategy.defName)) return;
            RaidStrategyDef replacement = PickAllowedStrategy(parms, groupKind);
            if (replacement != null)
            {
                parms.raidStrategy = replacement;
            }
        }
        private static RaidStrategyDef PickAllowedStrategy(IncidentParms parms, PawnGroupKindDef groupKind)
        {
            Map map = parms.target as Map;
            List<RaidStrategyDef> candidates = DefDatabase<RaidStrategyDef>.AllDefsListForReading
                .Where(def => def != null
                              && ZoomiesAllowedStrategyDefNames.Contains(def.defName)
                              && def.Worker.CanUseWith(parms, groupKind)
                              && CanUseArrivalMode(def, parms))
                .ToList();
            if (candidates.Count == 0) return null;
            if (map != null && candidates.TryRandomElementByWeight(def => def.Worker.SelectionWeightForFaction(map, parms.faction, parms.points), out RaidStrategyDef selected))
            {
                return selected;
            }
            return candidates[0];
        }
        private static bool CanUseArrivalMode(RaidStrategyDef strategy, IncidentParms parms)
        {
            if (strategy.arriveModes == null || strategy.arriveModes.Count == 0) return false;
            if (parms.raidArrivalMode != null)
            {
                return strategy.arriveModes.Contains(parms.raidArrivalMode)
                    && parms.raidArrivalMode.Worker.CanUseWith(parms)
                    && !IsDisallowedArrivalMode(parms.raidArrivalMode);
            }
            return strategy.arriveModes.Any(mode => mode != null && mode.Worker.CanUseWith(parms) && !IsDisallowedArrivalMode(mode));
        }
        private static bool IsDisallowedArrivalMode(PawnsArrivalModeDef mode)
        {
            return mode == PawnsArrivalModeDefOf.CenterDrop;
        }
    }
    [HarmonyPatch(typeof(IncidentWorker_Raid), nameof(IncidentWorker_Raid.TryResolveRaidArriveMode))]
    public static class Patch_Raid_TryResolveRaidArriveMode_FilterZoomiesCenterDrop
    {
        [HarmonyPostfix]
        public static void Postfix(IncidentParms parms, ref bool __result)
        {
            if (!__result || parms == null) return;
            if (Find.Storyteller?.def?.defName != "Mia") return;
            if (MiaSettings.enableZoomiesSpecialRaidStrategies) return;
            if (parms.raidArrivalMode != PawnsArrivalModeDefOf.CenterDrop) return;
            var comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            if (comp == null || !comp.isRegisteringZoomiesRaid) return;
            if (TryPickNonCenterArrivalMode(parms, out PawnsArrivalModeDef replacement))
            {
                parms.raidArrivalMode = replacement;
                return;
            }
            parms.raidArrivalMode = null;
            __result = false;
        }
        private static bool TryPickNonCenterArrivalMode(IncidentParms parms, out PawnsArrivalModeDef replacement)
        {
            replacement = null;
            List<PawnsArrivalModeDef> candidates = parms.raidStrategy?.arriveModes?
                .Where(mode => mode != null
                               && mode != PawnsArrivalModeDefOf.CenterDrop
                               && mode.Worker.CanUseWith(parms))
                .ToList();
            if (candidates == null || candidates.Count == 0) return false;
            if (candidates.TryRandomElementByWeight(mode => mode.Worker.GetSelectionWeight(parms), out replacement))
            {
                return true;
            }
            replacement = candidates[0];
            return true;
        }
    }
    [HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "TryExecuteWorker")]
    public static class Patch_RaidEnemy_TryExecuteWorker_MiaReward
    {
        [HarmonyPrefix]
        public static void Prefix(IncidentParms parms, out (List<Lord> lords, GameComponent_MiaInterest comp, int incidentID) __state)
        {
            __state = (null, null, 0);
            Map map = parms?.target as Map;
            if (map != null && Find.Storyteller?.def?.defName == "Mia")
            {
                var mapComp = map.GetComponent<MapComponent_MiaSetType>();
                if (mapComp != null && mapComp.currentSetType == MiaSetType.SciFi)
                {
                    if (Faction.OfMechanoids != null)
                    {
                        parms.faction = Faction.OfMechanoids;
                    }
                }
                int incidentID = MiaRaidRewardTracker.GetNextIncidentID();
                var comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
                bool isZoomiesRaid = comp != null && (comp.CurrentStage == InterestStage.Zoomies || comp.zoomiesQueuedRaids > 0 || comp.currentWavePoints > 0 || comp.IsZoomiesCarryoverActive);
                if (isZoomiesRaid)
                {
                    if (!MiaSettings.enableZoomiesSpecialRaidStrategies && parms.raidArrivalMode == PawnsArrivalModeDefOf.CenterDrop)
                    {
                        parms.raidArrivalMode = null;
                    }
                    comp.isRegisteringZoomiesRaid = true;
                    __state = (map.lordManager.lords.ToList(), comp, incidentID);
                }
                else
                {
                    __state = (map.lordManager.lords.ToList(), null, incidentID);
                }
            }
        }
        [HarmonyPostfix]
        public static void Postfix(bool __result, IncidentParms parms, (List<Lord> lords, GameComponent_MiaInterest comp, int incidentID) __state)
        {
            if (__state.comp != null)
            {
                __state.comp.isRegisteringZoomiesRaid = false;
                if (__result)
                {
                    __state.comp.currentWavePoints += parms.points;
                }
            }
            if (!__result) return;
            Map map = parms?.target as Map;
            if (map?.lordManager?.lords == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
            var comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.UpdateLastMajorEvent();
                comp.RegisterRaidFaction(parms.faction);
            }
            if (__state.lords == null) __state.lords = new List<Lord>();
            var before = new HashSet<Lord>(__state.lords);
            List<Lord> lordsNow = map.lordManager.lords;
            for (int i = 0; i < lordsNow.Count; i++)
            {
                Lord lord = lordsNow[i];
                if (lord == null) continue;
                if (before.Contains(lord)) continue;
                if (lord.faction == null) continue;
                if (parms.faction != null && lord.faction != parms.faction) continue;
                if (!lord.faction.HostileTo(Faction.OfPlayer)) continue;
                MiaRaidRewardTracker.Register(lord, parms.points, __state.incidentID);
                if (comp != null && (comp.CurrentStage == InterestStage.Zoomies || comp.zoomiesQueuedRaids > 0 || comp.currentWavePoints > 0 || comp.IsZoomiesCarryoverActive) && lord.ownedPawns != null)
                {
                    foreach (var p in lord.ownedPawns)
                    {
                        if (p != null) comp.currentWavePawns.Add(p);
                    }
                }
                comp?.TryApplyKidnapPunish(lord);
            }
        }
    }
    [HarmonyPatch(typeof(LordManager), "RemoveLord")]
    public static class Patch_LordManager_RemoveLord_MiaReward
    {
        [HarmonyPostfix]
        public static void Postfix(Lord oldLord)
        {
            if (oldLord == null) return;
            if (Current.Game == null) return;
            if (Find.Storyteller?.def?.defName != "Mia") return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            if (!MiaRaidRewardTracker.TryGetInfo(oldLord, out var info)) return;
            int incidentID = info.incidentID;
            if (comp.isFuryMode || comp.isCrazyMode)
            {
                MiaRaidRewardTracker.Unregister(oldLord);
                return;
            }
            if (comp.CurrentStage != InterestStage.Zoomies && !info.startedDuringZoomies)
            {
                MiaRaidRewardTracker.Unregister(oldLord);
                return;
            }
            Map map = oldLord.Map;
            if (map == null || !map.IsPlayerHome)
            {
                MiaRaidRewardTracker.Unregister(oldLord);
                return;
            }
            if (!MiaRaidRewardTracker.IsIncidentDefeated(incidentID, map))
            {
                return;
            }
            if (!MiaRaidRewardTracker.TryMarkIncidentRewarded(incidentID))
            {
                MiaRaidRewardTracker.UnregisterIncident(incidentID);
                return;
            }

            if (MiaSettings.enableZoomiesMaterialReward)
            {
                float totalPoints = MiaRaidRewardTracker.GetIncidentTotalPoints(incidentID);
                float marketValue = totalPoints / MiaSettings.materialRewardMultiplier;
                List<Thing> reward = MiaRaidRewardTracker.MakeRewardThings(marketValue);
                if (reward != null && reward.Count > 0)
                {
                    IntVec3 dropSpot = DropSafetyUtility.GetSafeDropCenter(map);
                    DropPodUtility.DropThingsNear(dropSpot, map, reward);
                    foreach (Thing t in reward)
                    {
                        t.SetForbidden(false, false);
                    }
                    string itemsText = string.Join("\n", reward.Select(t => $"{t.def.LabelCap} x{t.stackCount}"));
                    Find.LetterStack.ReceiveLetter("Mia_Letter_ZoomiesReward".Translate(), "Mia_Letter_ZoomiesRewardDesc".Translate(itemsText), LetterDefOf.PositiveEvent, new LookTargets(reward));
                }
            }
            comp.QueueZoomiesRewardEnvelope(map);
            if (MiaSettings.zoomiesRaidStrategy == ZoomiesRaidStrategy.Consecutive)
            {
                comp.ResetZoomiesWave();
                comp.NotifyZoomiesRaidDefeated();
            }
            else
            {
                if (info.originalPawns != null)
                {
                    foreach(var p in info.originalPawns) comp.currentWavePawns.Remove(p);
                }
                if (comp.currentWavePawns.Count == 0) comp.ResetZoomiesWave();
            }
            MiaRaidRewardTracker.UnregisterIncident(incidentID);
        }
    }
    [HarmonyPatch(typeof(IncidentWorker), "CanFireNow")]
    public static class Patch_IncidentWorker_CanFireNow
    {
        [HarmonyPostfix]
        public static void Postfix(IncidentWorker __instance, ref bool __result)
        {
             if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
             if (__result && MiaSettings.disabledIncidents != null && MiaSettings.disabledIncidents.Contains(__instance.def.defName))
             {
                 __result = false;
             }
        }
    }
    [HarmonyPatch(typeof(IncidentWorker), "TryExecute")]
    public static class Patch_IncidentWorker_TryExecute
    {
        [HarmonyPrefix]
        public static bool Prefix(IncidentWorker __instance, IncidentParms parms, ref bool __result)
        {
            if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia")
                return true;
            if (MiaSettings.disabledIncidents != null && MiaSettings.disabledIncidents.Contains(__instance.def.defName) &&
                (parms == null || !parms.forced))
            {
                __result = false;
                return false;
            }
            if (HarmonyPatches.isCalculatingVoidProvocation) return true;
            bool isAnomaly = false;
            if (__instance.def.modContentPack != null && 
                !__instance.def.modContentPack.PackageIdPlayerFacing.NullOrEmpty() && 
                __instance.def.modContentPack.PackageIdPlayerFacing.ToLowerInvariant().Contains("anomaly"))
            {
                isAnomaly = true;
            }
            else if (__instance.def.defName.Contains("Void") || __instance.def.defName.Contains("Anomaly"))
            {
                isAnomaly = true;
            }
            if (parms != null && isAnomaly)
            {
                var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                if (comp != null)
                {
                    switch (comp.CurrentStage)
                    {
                        case InterestStage.DeepSleep:
                            parms.points /= 0.1f;
                            break;
                        case InterestStage.Drowsy:
                            parms.points /= 0.5f;
                            break;
                    }
                    Map map = parms.target as Map;
                    if (map != null)
                    {
                        var mapComp = map.GetComponent<MapComponent_MiaSetType>();
                        if (mapComp != null)
                        {
                            if (mapComp.currentSetType == MiaSetType.Romance) parms.points /= 0.5f;
                            else if (mapComp.currentSetType == MiaSetType.Horror) parms.points /= 0.8f;
                        }
                    }
                }
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(KidnappedPawnsTracker), "Kidnap")]
    public static class Patch_KidnappedPawnsTracker_Kidnap
    {
        public static bool isSuppressingLetter = false;
        [HarmonyPrefix]
        public static bool Prefix(Pawn pawn)
        {
            if (Find.Storyteller?.def?.defName != "Mia") return true;
            if (pawn != null && (pawn.IsColonist || pawn.IsSlaveOfColony))
            {
                isSuppressingLetter = true;
            }
            return true;
        }
        [HarmonyPostfix]
        public static void Postfix(Pawn pawn, Pawn kidnapper)
        {
            isSuppressingLetter = false;
            if (Find.Storyteller?.def?.defName != "Mia") return;
            if (pawn != null && (pawn.IsColonist || pawn.IsSlaveOfColony))
            {
                var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                if (comp != null)
                {
                    comp.Notify_Kidnapped(pawn, kidnapper);
                    comp.Notify_KidnapEnded(pawn);
                }
            }
        }
    }
    [HarmonyPatch(typeof(PawnUtility), "ShouldSendNotificationAbout")]
    public static class Patch_PawnUtility_ShouldSendNotificationAbout
    {
        [HarmonyPrefix]
        public static bool Prefix(ref bool __result)
        {
            if (Patch_KidnappedPawnsTracker_Kidnap.isSuppressingLetter)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(Pawn_CarryTracker), "TryStartCarry", new[] { typeof(Thing), typeof(int), typeof(bool) })]
    public static class Patch_TryStartCarry
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn_CarryTracker __instance, Thing item, int __result)
        {
            if (__result <= 0) return; 
            if (Find.Storyteller?.def?.defName != "Mia") return;
            Pawn carrier = __instance.pawn;
            Pawn victim = item as Pawn;
            if (carrier == null || victim == null) return;
            if (victim.IsColonist || victim.IsSlaveOfColony)
            {
                if (carrier.HostileTo(Faction.OfPlayer))
                {
                    if (carrier.CurJob != null && carrier.CurJob.def == JobDefOf.Kidnap)
                    {
                        var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                        comp?.Notify_KidnapAttempt(victim, carrier);
                    }
                }
            }
        }
    }
    [HarmonyPatch(typeof(Pawn_CarryTracker), "TryDropCarriedThing", new[] { typeof(IntVec3), typeof(ThingPlaceMode), typeof(Thing), typeof(Action<Thing, int>) }, new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out, ArgumentType.Normal })]
    public static class Patch_TryDropCarriedThing
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn_CarryTracker __instance, Thing resultingThing, bool __result)
        {
            if (!__result || resultingThing == null) return; 
            if (Find.Storyteller?.def?.defName != "Mia") return;
            Pawn victim = resultingThing as Pawn;
            if (victim == null) return;
            if (victim.IsColonist || victim.IsSlaveOfColony)
            {
                var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                if (comp != null && comp.IsBeingKidnapped(victim))
                {
                    comp.Notify_RescueSuccess(victim);
                }
            }
            Pawn carrier = __instance?.pawn;
            if (carrier == null) return;
            string jobDefName = carrier.CurJob?.def?.defName;
            if (jobDefName == "Rescue" && (carrier.IsColonist || carrier.IsSlaveOfColony))
            {
                PersonaActionHelper.TriggerGoodAction(carrier, new object[] { victim });
            }
        }
    }
    [HarmonyPatch(typeof(Pawn_ApparelTracker), "TryDrop", new[] { typeof(Apparel), typeof(Apparel), typeof(IntVec3), typeof(bool) }, new[] { ArgumentType.Normal, ArgumentType.Out, ArgumentType.Normal, ArgumentType.Normal })]
    public static class Patch_ApparelTracker_TryDrop_LockMiaGear
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn_ApparelTracker __instance, Apparel ap)
        {
            if (ap != null && ap.def.defName == "Apparel_MiaAvatar_Armor")
            {
                Pawn pawn = __instance.pawn;
                if (pawn != null && pawn.story != null)
                {
                    TraitDef avatarTrait = TraitDef.Named("Mia_Avatar");
                    if (avatarTrait != null && pawn.story.traits.HasTrait(avatarTrait))
                    {
                        return false;
                    }
                }
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(Pawn_EquipmentTracker), "TryDropEquipment")]
    public static class Patch_EquipmentTracker_TryDropEquipment_LockMiaGear
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn_EquipmentTracker __instance, ThingWithComps eq)
        {
            if (eq != null && eq.def.defName == "Weapon_MiaAvatar_Bombard")
            {
                Pawn pawn = __instance.pawn;
                if (pawn != null && pawn.story != null)
                {
                    TraitDef avatarTrait = TraitDef.Named("Mia_Avatar");
                    if (avatarTrait != null && pawn.story.traits.HasTrait(avatarTrait))
                    {
                        return false;
                    }
                }
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(Pawn_EquipmentTracker), "EquipmentTrackerTick")]
    public static class Patch_EquipmentTrackerTick
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn_EquipmentTracker __instance)
        {
            if (__instance.pawn.Spawned && !__instance.pawn.Dead)
            {
                var weapon = __instance.Primary;
                if (weapon != null)
                {
                    if (weapon.def.defName == "Weapon_MiaAvatar_Bombard")
                    {
                        var modeComp = weapon.GetComp<CompMiaWeaponModes>();
                        modeComp?.CompTick();
                    }
                }
            }
        }
    }
    [HarmonyPatch(typeof(Pawn), "SpawnSetup")]
    public static class Patch_Pawn_SpawnSetup_FixBodyType
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn __instance)
        {
            if (__instance == null || __instance.story == null) return;
            TraitDef avatarTrait = TraitDef.Named("Mia_Avatar");
            if (avatarTrait != null && __instance.story.traits.HasTrait(avatarTrait))
            {
                if (__instance.story.bodyType != BodyTypeDefOf.Female)
                {
                    __instance.story.bodyType = BodyTypeDefOf.Female;
                    if (__instance.Drawer != null && __instance.Drawer.renderer != null)
                    {
                        __instance.Drawer.renderer.SetAllGraphicsDirty();
                    }
                }
                HediffDef healDef = DefDatabase<HediffDef>.GetNamed("Mia_FastHealing", false);
                if (healDef != null && !__instance.health.hediffSet.HasHediff(healDef))
                {
                    __instance.health.AddHediff(healDef);
                }
            }
        }
    }
    [HarmonyPatch(typeof(Pawn), "SpawnSetup")]
    public static class Patch_Pawn_SpawnSetup_MiaZoomies
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn __instance)
        {
            if (Current.Game == null) return;
            if (Find.Storyteller?.def?.defName != "Mia") return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null && comp.isRegisteringZoomiesRaid && __instance != null)
            {
                comp.currentWavePawns.Add(__instance);
            }
        }
    }
    [HarmonyPatch(typeof(OutfitDatabase), "MakeNewOutfit")]
    public static class Patch_OutfitDatabase_MakeNewOutfit_LockMiaGear
    {
        [HarmonyPostfix]
        public static void Postfix(ApparelPolicy __result)
        {
            if (__result != null && __result.filter != null)
            {
                ThingDef armorDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_MiaAvatar_Armor");
                if (armorDef != null)
                {
                    __result.filter.SetAllow(armorDef, true);
                }
            }
        }
    }
    [HarmonyPatch(typeof(JobGiver_OptimizeApparel), "TryGiveJob")]
    public static class Patch_JobGiver_OptimizeApparel_LockMiaGear
    {
        [HarmonyPostfix]
        public static void Postfix(ref Job __result, Pawn pawn)
        {
            if (__result != null && __result.def == JobDefOf.RemoveApparel)
            {
                Apparel apparel = __result.targetA.Thing as Apparel;
                if (apparel != null && apparel.def.defName == "Apparel_MiaAvatar_Armor")
                {
                    TraitDef avatarTrait = TraitDef.Named("Mia_Avatar");
                    if (avatarTrait != null && pawn.story != null && pawn.story.traits.HasTrait(avatarTrait))
                    {
                        __result = null; 
                    }
                }
            }
        }
    }
    [HarmonyPatch(typeof(Game), "FinalizeInit")]
    public static class Patch_Game_FinalizeInit_ClearCaches
    {
        [HarmonyPostfix]
        public static void Postfix()
        {
            MiaRaidRewardTracker.ClearCaches();
            TryAllowMiaAvatarDressInOutfits();
        }
        private static void TryAllowMiaAvatarDressInOutfits()
        {
            if (Current.Game?.outfitDatabase == null) return;
            ThingDef armorDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_MiaAvatar_Armor");
            var allOutfits = Current.Game.outfitDatabase.AllOutfits;
            if (allOutfits == null) return;
            foreach (var outfit in allOutfits)
            {
                if (outfit == null || outfit.filter == null) continue;
                if (armorDef != null)
                {
                    outfit.filter.SetAllow(armorDef, true);
                }
            }
        }
    }

    [HarmonyPatch(typeof(FleckMaker), "ThrowAirPuffUp")]
    public static class Patch_FleckMaker_ThrowAirPuffUp
    {
        private static GameConditionDef cachedConditionDef;

        [HarmonyPrefix]
        public static bool Prefix(Vector3 loc, Map map)
        {
            if (map == null) return true;
            
            if (cachedConditionDef == null)
            {
                cachedConditionDef = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_TerrazineEruption");
            }
            if (cachedConditionDef == null) return true;

            if (!map.gameConditionManager.ConditionIsActive(cachedConditionDef)) return true;

            // Simple check: Is there a SteamGeyser at this location?
            IntVec3 cell = loc.ToIntVec3();
            if (!cell.InBounds(map)) return true;

            List<Thing> things = map.thingGrid.ThingsListAt(cell);
            bool isGeyser = false;
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i].def == ThingDefOf.SteamGeyser)
                {
                    isGeyser = true;
                    break;
                }
            }

            if (!isGeyser) return true;

            // Replace with purple AirPuff
            FleckCreationData fcd = FleckMaker.GetDataStatic(loc, map, FleckDefOf.AirPuff, Rand.Range(1.5f, 2.5f));
            fcd.rotation = Rand.Range(0f, 360f);
            fcd.velocityAngle = Rand.Range(0, 360);
            fcd.velocitySpeed = Rand.Range(0.2f, 0.5f);
            fcd.instanceColor = new Color(0.8f, 0.2f, 1.0f, 0.9f); // Bright Purple
            map.flecks.CreateFleck(fcd);

            return false; // Skip original
        }
    }

    [HarmonyPatch(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.LovePartnerRelationExists))]
    public static class Patch_LovePartnerRelationUtility_CupidNight
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn __0, Pawn __1, ref bool __result)
        {
            if (__result) return;
            if (MapComponent_MiaSetType.IsCupidPairActive(__0, __1))
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(Pawn), "Kill")]
    public static class Patch_MiaAnimeLettuce_DropRiceOnDeath
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn __instance)
        {
            if (__instance?.kindDef?.defName != "Mia_Anime_LettuceGiant")
            {
                return;
            }

            ThingDef riceDef = DefDatabase<ThingDef>.GetNamedSilentFail("RawRice");
            if (riceDef == null)
            {
                return;
            }

            Map map = __instance.Corpse?.Map ?? __instance.MapHeld;
            if (map == null)
            {
                return;
            }

            IntVec3 cell = (__instance.Corpse != null && __instance.Corpse.Spawned)
                ? __instance.Corpse.Position
                : __instance.PositionHeld;
            if (!cell.IsValid || !cell.InBounds(map))
            {
                cell = DropCellFinder.TradeDropSpot(map);
            }

            Thing rice = ThingMaker.MakeThing(riceDef);
            rice.stackCount = Rand.RangeInclusive(100, 200);
            GenPlace.TryPlaceThing(rice, cell, map, ThingPlaceMode.Near);

            if (__instance.Corpse != null && !__instance.Corpse.Destroyed)
            {
                __instance.Corpse.Destroy(DestroyMode.Vanish);
            }
        }
    }

    [HarmonyPatch(typeof(Thing), "TakeDamage")]
    public static class Patch_Thing_TakeDamage_StoryFoodPirate
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        public static bool Prefix(Thing __instance, DamageInfo dinfo, ref DamageWorker.DamageResult __result)
        {
            if (__instance is not Pawn pawn)
            {
                return true;
            }

            MapComponent_MiaSetType comp = pawn.MapHeld?.GetComponent<MapComponent_MiaSetType>();
            if (comp == null || !comp.IsStoryFoodPiratePawn(pawn))
            {
                return true;
            }

            if (IsMeleeHit(dinfo))
            {
                comp.NotifyStoryFoodPirateMeleeHit(pawn);
            }
            else
            {
                comp.NotifyStoryFoodPirateRangedDodge(pawn);
            }

            __result = new DamageWorker.DamageResult();
            return false;
        }

        private static bool IsMeleeHit(DamageInfo dinfo)
        {
            ThingDef weapon = dinfo.Weapon;
            if (weapon != null)
            {
                if (weapon.IsMeleeWeapon) return true;
                if (weapon.IsRangedWeapon) return false;
            }

            if (dinfo.Instigator is Pawn attacker && attacker.equipment?.Primary == null)
            {
                return dinfo.Def == DamageDefOf.Blunt || dinfo.Def == DamageDefOf.Cut || dinfo.Def == DamageDefOf.Stab;
            }

            return false;
        }
    }

    [HarmonyPatch(typeof(Thing), "TakeDamage")]
    public static class Patch_Thing_TakeDamage_ProtectAnimeNpc
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        public static bool Prefix(Thing __instance, ref DamageWorker.DamageResult __result)
        {
            if (__instance is Pawn pawn && AnimeSetUtility.IsAnimeInteractionNpc(pawn))
            {
                __result = new DamageWorker.DamageResult();
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Pawn), "Kill")]
    public static class Patch_Pawn_Kill_ProtectAnimeNpc
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        public static bool Prefix(Pawn __instance)
        {
            return !AnimeSetUtility.IsAnimeInteractionNpc(__instance);
        }
    }

    internal static class StoryFoodPirateCaptureBlocker
    {
        public static bool IsStoryFoodPirate(Pawn target)
        {
            if (target == null) return false;
            MapComponent_MiaSetType comp = target.MapHeld?.GetComponent<MapComponent_MiaSetType>();
            return comp != null && comp.IsStoryFoodPiratePawn(target);
        }

        public static bool ShouldBlock(Pawn actor, Pawn target)
        {
            if (!IsStoryFoodPirate(target)) return false;
            if (actor == null) return true;
            return actor.Faction == Faction.OfPlayer;
        }

        public static Pawn ResolveActor(FloatMenuContext context)
        {
            return context?.FirstSelectedPawn;
        }

        public static Pawn ResolveTarget(FloatMenuContext context, Pawn clickedPawn)
        {
            if (clickedPawn != null) return clickedPawn;
            List<Pawn> clickedPawns = context?.ClickedPawns;
            if (clickedPawns == null || clickedPawns.Count == 0) return null;
            for (int i = 0; i < clickedPawns.Count; i++)
            {
                Pawn pawn = clickedPawns[i];
                if (pawn != null) return pawn;
            }

            return null;
        }
    }

    [HarmonyPatch(typeof(FloatMenuOptionProvider_Arrest), "GetSingleOptionFor")]
    public static class Patch_FloatMenuOptionProvider_Arrest_BlockStoryFoodPirate
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn clickedPawn, FloatMenuContext context, ref FloatMenuOption __result)
        {
            Pawn actor = StoryFoodPirateCaptureBlocker.ResolveActor(context);
            Pawn target = StoryFoodPirateCaptureBlocker.ResolveTarget(context, clickedPawn);
            if (!StoryFoodPirateCaptureBlocker.ShouldBlock(actor, target))
            {
                return true;
            }

            __result = null;
            return false;
        }
    }

    [HarmonyPatch(typeof(FloatMenuOptionProvider_CapturePawn), "GetSingleOptionFor")]
    public static class Patch_FloatMenuOptionProvider_CapturePawn_BlockStoryFoodPirate
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn clickedPawn, FloatMenuContext context, ref FloatMenuOption __result)
        {
            Pawn actor = StoryFoodPirateCaptureBlocker.ResolveActor(context);
            Pawn target = StoryFoodPirateCaptureBlocker.ResolveTarget(context, clickedPawn);
            if (!StoryFoodPirateCaptureBlocker.ShouldBlock(actor, target))
            {
                return true;
            }

            __result = null;
            return false;
        }
    }

    [HarmonyPatch(typeof(CaptureUtility), nameof(CaptureUtility.CanArrest))]
    public static class Patch_CaptureUtility_CanArrest_BlockStoryFoodPirate
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn __0, Pawn __1, ref string reason, ref bool __result)
        {
            if (!StoryFoodPirateCaptureBlocker.ShouldBlock(__0, __1))
            {
                return true;
            }

            reason = "Mia_Event_Story_MeatSmell".Translate();
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(CaptureUtility), nameof(CaptureUtility.OrderArrest))]
    public static class Patch_CaptureUtility_OrderArrest_BlockStoryFoodPirate
    {
        [HarmonyPrefix]
        public static bool Prefix(Pawn __0, Pawn __1)
        {
            return !StoryFoodPirateCaptureBlocker.ShouldBlock(__0, __1);
        }
    }

    [HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.TryTakeOrderedJob))]
    public static class Patch_Pawn_JobTracker_TryTakeOrderedJob_BlockStoryFoodPirateCapture
    {
        private static readonly FieldInfo PawnField = AccessTools.Field(typeof(Pawn_JobTracker), "pawn");

        [HarmonyPrefix]
        public static bool Prefix(Pawn_JobTracker __instance, Job __0, ref bool __result)
        {
            if (__0?.def == null)
            {
                return true;
            }

            if (__0.def != JobDefOf.Arrest && __0.def != JobDefOf.Capture)
            {
                return true;
            }

            Pawn actor = PawnField?.GetValue(__instance) as Pawn;
            Pawn target = __0.targetA.Thing as Pawn ?? __0.targetB.Thing as Pawn;
            if (!StoryFoodPirateCaptureBlocker.ShouldBlock(actor, target))
            {
                return true;
            }

            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(Designator_Hunt), nameof(Designator_Hunt.CanDesignateThing))]
    public static class Patch_Designator_Hunt_BlockAnimeNpc
    {
        [HarmonyPostfix]
        public static void Postfix(Thing t, ref AcceptanceReport __result)
        {
            if (__result.Accepted && t is Pawn pawn && AnimeSetUtility.IsAnimeInteractionNpc(pawn))
            {
                __result = "Mia_Anime_Npc_Protected".Translate();
            }
        }
    }

    [HarmonyPatch(typeof(Designator_Tame), nameof(Designator_Tame.CanDesignateThing))]
    public static class Patch_Designator_Tame_BlockAnimeNpc
    {
        [HarmonyPostfix]
        public static void Postfix(Thing t, ref AcceptanceReport __result)
        {
            if (__result.Accepted && t is Pawn pawn && AnimeSetUtility.IsAnimeInteractionNpc(pawn))
            {
                __result = "Mia_Anime_Npc_Protected".Translate();
            }
        }
    }

    [HarmonyPatch]
    public static class Patch_AnyGetStatValue_AnimeJourneyWestSpeed
    {
        private static List<MethodBase> cachedTargets;

        private static IEnumerable<MethodBase> TargetMethods()
        {
            if (cachedTargets != null) return cachedTargets;
            cachedTargets = new List<MethodBase>();

            Type statExtensionType = AccessTools.TypeByName("Verse.StatExtension") ?? typeof(StatExtension);
            if (statExtensionType != null)
            {
                MethodBase[] methods = statExtensionType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodBase method = methods[i];
                    if (method == null || method.Name != "GetStatValue" || method is not MethodInfo info) continue;
                    if (info.ReturnType != typeof(float)) continue;

                    ParameterInfo[] parameters = info.GetParameters();
                    if (parameters.Length < 2) continue;
                    if (!typeof(Thing).IsAssignableFrom(parameters[0].ParameterType)) continue;
                    if (parameters[1].ParameterType != typeof(StatDef)) continue;

                    cachedTargets.Add(method);
                }
            }

            MethodInfo thingGetStatValue = AccessTools.Method(typeof(Thing), "GetStatValue", new[] { typeof(StatDef), typeof(bool) })
                                           ?? AccessTools.Method(typeof(Thing), "GetStatValue", new[] { typeof(StatDef) });
            if (thingGetStatValue != null)
            {
                cachedTargets.Add(thingGetStatValue);
            }
            return cachedTargets;
        }

        private static bool Prepare()
        {
            return TargetMethods().Any();
        }

        [HarmonyPostfix]
        public static void Postfix(Thing __instance, object[] __args, ref float __result)
        {
            Thing thing = __instance;
            StatDef stat = null;

            if (__args != null)
            {
                for (int i = 0; i < __args.Length; i++)
                {
                    object arg = __args[i];
                    if (thing == null && arg is Thing argThing)
                    {
                        thing = argThing;
                    }
                    if (stat == null && arg is StatDef argStat)
                    {
                        stat = argStat;
                    }
                }
            }

            if (stat != StatDefOf.MoveSpeed) return;
            if (thing is not Pawn pawn) return;
            if (MapComponent_MiaSetType.IsJourneyWestPawnActive(pawn))
            {
                __result = MapComponent_MiaSetType.AnimeJourneyWestMoveSpeed;
                return;
            }

            MapComponent_MiaSetType comp = pawn.MapHeld?.GetComponent<MapComponent_MiaSetType>();
            if (comp != null && comp.IsStoryFoodPiratePawn(pawn))
            {
                __result = MapComponent_MiaSetType.StoryFoodPirateMoveSpeed;
            }
        }
    }
}

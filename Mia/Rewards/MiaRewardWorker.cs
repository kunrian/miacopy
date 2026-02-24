﻿﻿﻿using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using Verse;
using UnityEngine;
namespace Mia
{
    public class MiaRewardOption
    {
        public string label;
        public string description;
        public Action worker;
        public float weight;
    }
    public static class MiaRewardWorker
    {
        public static List<MiaRewardOption> GenerateOptions(int count)
        {
            count = Mathf.Max(1, count);
            Map map = Find.AnyPlayerHomeMap;
            ResourceCounter resourceCounter = map?.resourceCounter;
            resourceCounter?.UpdateResourceCounts();
            GameComponent_MiaInterest comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            List<Pawn> eligibleColonists = GetEligibleRewardColonistsGlobal();
            int colonyPopulation = GetColonyPopulation();
            float foodDays = EstimateFoodDays(resourceCounter, colonyPopulation);
            int medicineStock = resourceCounter?.GetCountIn(ThingRequestGroup.Medicine) ?? 0;
            bool hasHealableColonist = eligibleColonists.Any(CanBeHealedByReward);
            bool hasStoneChunks = HasStoneChunksOnMap(map);
            bool hasReforgeTarget = eligibleColonists.Any(HasUpgradeableGear);
            bool hasSkillFocusTarget = eligibleColonists.Any(CanGainPassion);
            bool hasSkillBoostTarget = eligibleColonists.Any(CanGainSkillLevel);
            bool hasInspirationTarget = eligibleColonists.Any(CanReceiveInspiration);
            bool hasAnyEligibleColonist = eligibleColonists.Count > 0;
            bool hasPsylinkColonist = eligibleColonists.Any(p => p.HasPsylink && p.psychicEntropy != null);
            bool hasActiveResearch = GetResearchProjectForBurst() != null;
            bool hasDiplomaticTarget = HasDiplomaticTarget();
            bool hasDeepDrilling = IsResearchFinished("DeepDrilling");
            bool hasLongRangeScanner = IsResearchFinished("LongRangeMineralScanner");
            bool canUnknownGift = comp != null && !comp.miaAvatarJoined;
            bool hasHomeMap = map != null;
            bool canNewRecruit = hasHomeMap;
            bool canMealDrop = hasHomeMap && GetMealDropDef() != null;
            bool canMedicineDrop = hasHomeMap && GetMedicineDropDef() != null;
            bool canInsomniac = hasAnyEligibleColonist && DefDatabase<HediffDef>.GetNamedSilentFail("Mia_InsomniacRush") != null;
            bool canGroupBuff = hasAnyEligibleColonist && DefDatabase<HediffDef>.GetNamedSilentFail("Mia_GroupBlessing") != null;
            bool canSingleBuff = hasAnyEligibleColonist && DefDatabase<HediffDef>.GetNamedSilentFail("Mia_SoloBlessing") != null;
            bool canMeteorWindfall = hasHomeMap;
            bool canAlchemy = hasHomeMap && hasStoneChunks;
            bool canMiningTycoon = hasDeepDrilling && CanRunMiningTycoon(map);
            bool canStarScanSupport = hasLongRangeScanner && CanRunStarScanSupport(map);

            var allOptions = new List<MiaRewardOption>();

            // 单池加权：按概率直接抽，不再分稀有度池。
            AddOptionToPool(allOptions, "Mia_Reward_UnknownGift_Label", "Mia_Reward_UnknownGift_Desc", Reward_UnknownGift, canUnknownGift ? 1f : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_Reforge_Label", "Mia_Reward_Reforge_Desc", Reward_Reforge, hasReforgeTarget ? ScaleBySetting(3f, MiaSettings.weightReforge, 8f) : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_FreshBlood_Label", "Mia_Reward_FreshBlood_Desc", Reward_NewRecruit, canNewRecruit ? ScaleBySetting(2f, MiaSettings.weightNewRecruit, 5f) : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_LegendaryCraft_Label", "Mia_Reward_LegendaryCraft_Desc", Reward_LegendaryCraft, 4f);
            AddOptionToPool(allOptions, "Mia_Reward_ResearchBurst_Label", "Mia_Reward_ResearchBurst_Desc", Reward_ResearchBurst, hasActiveResearch ? 6f : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_GestaltMind_Label", "Mia_Reward_GestaltMind_Desc", Reward_GestaltMind, 4f);
            AddOptionToPool(allOptions, "Mia_Reward_CalmMind_Label", "Mia_Reward_CalmMind_Desc", Reward_CalmMind, 4f);
            AddOptionToPool(allOptions, "Mia_Reward_PsychicField_Label", "Mia_Reward_PsychicField_Desc", Reward_PsychicField, hasPsylinkColonist ? 4f : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_DiplomaticImmunity_Label", "Mia_Reward_DiplomaticImmunity_Desc", Reward_DiplomaticImmunity, hasDiplomaticTarget ? 7f : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_StarScanSupport_Label", "Mia_Reward_StarScanSupport_Desc", Reward_StarScanSupport, canStarScanSupport ? 6f : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_MiningTycoon_Label", "Mia_Reward_MiningTycoon_Desc", Reward_MiningTycoon, canMiningTycoon ? 6f : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_MeteorWindfall_Label", "Mia_Reward_MeteorWindfall_Desc", Reward_MeteorWindfall, canMeteorWindfall ? 6f : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_InsomniacRush_Label", "Mia_Reward_InsomniacRush_Desc", Reward_InsomniacRush, canInsomniac ? 6f : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_Heal_Label", "Mia_Reward_Heal_Desc", Reward_Heal, hasHealableColonist ? ScaleBySetting(8f, MiaSettings.weightHeal, 10f) : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_Alchemy_Label", "Mia_Reward_Alchemy_Desc", Reward_Alchemy, canAlchemy ? ScaleBySetting(7f, MiaSettings.weightAlchemy, 25f) : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_MealDrop_Label", "Mia_Reward_MealDrop_Desc", Reward_MealDrop, canMealDrop ? 12f * GetMealDropUrgency(foodDays) : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_MedicineDrop_Label", "Mia_Reward_MedicineDrop_Desc", Reward_MedicineDrop, canMedicineDrop ? 10f * GetMedicineDropUrgency(medicineStock, colonyPopulation) : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_Buff_Label", "Mia_Reward_Buff_Desc", Reward_Buff, canGroupBuff ? ScaleBySetting(10f, MiaSettings.weightBuff, 15f) : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_SingleBuff_Label", "Mia_Reward_SingleBuff_Desc", Reward_SingleBuff, canSingleBuff ? ScaleBySetting(9f, MiaSettings.weightSingleBuff, 25f) : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_SkillFocus_Label", "Mia_Reward_SkillFocus_Desc", Reward_SkillFocus, hasSkillFocusTarget ? ScaleBySetting(9f, MiaSettings.weightSkillFocus, 20f) : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_SkillBoost_Label", "Mia_Reward_SkillBoost_Desc", Reward_SkillBoost, hasSkillBoostTarget ? ScaleBySetting(9f, MiaSettings.weightSkillBoost, 20f) : 0f);
            AddOptionToPool(allOptions, "Mia_Reward_Inspiration_Label", "Mia_Reward_Inspiration_Desc", Reward_Inspiration, hasInspirationTarget ? ScaleBySetting(8f, MiaSettings.weightInspiration, 12f) : 0f);

            var result = new List<MiaRewardOption>();
            var uniquePool = new List<MiaRewardOption>(allOptions);
            while (result.Count < count && uniquePool.Count > 0)
            {
                if (!uniquePool.TryRandomElementByWeight(o => Mathf.Max(0.01f, o.weight), out MiaRewardOption chosen))
                {
                    chosen = uniquePool.RandomElement();
                }
                result.Add(chosen);
                uniquePool.Remove(chosen);
            }
            while (result.Count < count && allOptions.Count > 0)
            {
                if (!allOptions.TryRandomElementByWeight(o => Mathf.Max(0.01f, o.weight), out MiaRewardOption fallback))
                {
                    fallback = allOptions.RandomElement();
                }
                result.Add(fallback);
            }
            return result;
        }
        private static void AddOptionToPool(List<MiaRewardOption> pool, string labelKey, string descKey, Action worker, float weight)
        {
            if (pool == null || worker == null || weight <= 0f) return;
            pool.Add(new MiaRewardOption
            {
                label = labelKey.Translate(),
                description = descKey.Translate(),
                worker = worker,
                weight = weight
            });
        }
        private static float ScaleBySetting(float baseWeight, float settingWeight, float defaultWeight)
        {
            if (baseWeight <= 0f || settingWeight <= 0f) return 0f;
            if (defaultWeight <= 0f) return baseWeight;
            float scale = Mathf.Clamp(settingWeight / defaultWeight, 0.25f, 3f);
            return baseWeight * scale;
        }
        private static float EstimateFoodDays(ResourceCounter counter, int colonyPopulation)
        {
            if (counter == null) return 999f;
            float dailyNeed = Mathf.Max(1f, colonyPopulation) * 1.6f;
            if (dailyNeed <= 0.01f) return 999f;
            return counter.TotalHumanEdibleNutrition / dailyNeed;
        }
        private static float GetMealDropUrgency(float foodDays)
        {
            if (foodDays < 1.5f) return 3.2f;
            if (foodDays < 3f) return 2.4f;
            if (foodDays < 5f) return 1.6f;
            return 1f;
        }
        private static float GetMedicineDropUrgency(int medicineStock, int colonyPopulation)
        {
            int pop = Mathf.Max(1, colonyPopulation);
            if (medicineStock <= Mathf.Max(2, pop / 2)) return 3f;
            if (medicineStock <= pop) return 2.2f;
            if (medicineStock <= pop * 2) return 1.5f;
            return 1f;
        }
        private static ThingDef GetMealDropDef()
        {
            return DefDatabase<ThingDef>.GetNamedSilentFail("MealSurvivalPack");
        }
        private static ThingDef GetMedicineDropDef()
        {
            return DefDatabase<ThingDef>.GetNamedSilentFail("MedicineIndustrial")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("MedicineHerbal");
        }
        private static bool CanGainSkillLevel(Pawn pawn)
        {
            if (pawn?.skills?.skills == null) return false;
            return pawn.skills.skills.Any(s => s != null && !s.TotallyDisabled && s.Level < 20);
        }
        private static bool TryFindSkillBoostTarget(IEnumerable<Pawn> candidates, out Pawn pawn, out SkillRecord skill)
        {
            pawn = null;
            skill = null;
            if (candidates == null) return false;
            List<Pawn> shuffled = candidates
                .Where(p => p != null)
                .Distinct()
                .InRandomOrder()
                .ToList();
            for (int i = 0; i < shuffled.Count; i++)
            {
                Pawn candidate = shuffled[i];
                if (candidate?.skills?.skills == null) continue;
                List<SkillRecord> upgradableSkills = candidate.skills.skills
                    .Where(s => s != null && !s.TotallyDisabled && s.Level < 20)
                    .ToList();
                if (upgradableSkills.Count == 0) continue;
                pawn = candidate;
                skill = upgradableSkills.RandomElement();
                return true;
            }
            return false;
        }
        private static bool CanGainPassion(Pawn pawn)
        {
            if (pawn?.skills?.skills == null) return false;
            return pawn.skills.skills.Any(s => s != null && !s.TotallyDisabled && s.passion < Passion.Major);
        }
        private static bool CanReceiveInspiration(Pawn pawn)
        {
            InspirationHandler handler = pawn?.mindState?.inspirationHandler;
            if (handler == null || handler.Inspired) return false;
            return handler.GetRandomAvailableInspirationDef() != null;
        }
        private static bool CanBeHealedByReward(Pawn pawn)
        {
            if (pawn?.health?.hediffSet?.hediffs == null) return false;
            for (int i = 0; i < pawn.health.hediffSet.hediffs.Count; i++)
            {
                Hediff hediff = pawn.health.hediffSet.hediffs[i];
                if (hediff?.def != null && hediff.def.isBad)
                {
                    return true;
                }
            }
            return false;
        }
        private static int RemoveBadHediffs(Pawn pawn)
        {
            if (pawn?.health?.hediffSet?.hediffs == null) return 0;
            int removedCount = 0;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs.ToList();
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff hediff = hediffs[i];
                if (hediff?.def == null || !hediff.def.isBad) continue;
                bool existed = pawn.health.hediffSet.hediffs.Contains(hediff);
                pawn.health.RemoveHediff(hediff);
                if (existed && !pawn.health.hediffSet.hediffs.Contains(hediff))
                {
                    removedCount++;
                }
            }
            return removedCount;
        }
        private static bool HasStoneChunksOnMap(Map map)
        {
            if (map?.listerThings?.AllThings == null) return false;
            return map.listerThings.AllThings.Any(t => t?.def?.thingCategories != null && t.def.thingCategories.Contains(ThingCategoryDefOf.StoneChunks));
        }
        private static List<ThingDef> GetDeepResourceDefs()
        {
            return DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null
                    && def.deepCommonality > 0f
                    && def.deepLumpSizeRange.TrueMax > 0f
                    && def.deepCountPerCell > 0)
                .ToList();
        }
        private static bool CanRunMiningTycoon(Map map)
        {
            if (map?.deepResourceGrid == null) return false;
            if (map.Biome == null || !map.Biome.hasBedrock) return false;
            if (GetDeepResourceDefs().Count == 0) return false;
            IntVec3 anchor = DropSafetyUtility.GetSafeDropCenter(map);
            if (!anchor.IsValid)
            {
                anchor = DropCellFinder.TradeDropSpot(map);
            }
            return TryFindDeepVeinCenterNear(map, anchor, out _);
        }
        private static bool CanRunStarScanSupport(Map map)
        {
            if (map == null) return false;
            QuestScriptDef script = QuestScriptDefOf.LongRangeMineralScannerLump;
            if (script == null || GenStepDefOf.PreciousLump?.genStep is not GenStep_PreciousLump preciousLump || preciousLump.mineables.NullOrEmpty())
            {
                return false;
            }
            List<ThingDef> mineables = preciousLump.mineables
                .Where(def => def?.building?.mineableThing != null)
                .ToList();
            if (mineables.Count == 0) return false;
            Pawn worker = GetEligibleRewardColonists(map).RandomElementWithFallback();
            for (int i = 0; i < mineables.Count; i++)
            {
                ThingDef targetMineable = mineables[i];
                Slate slate = new Slate();
                slate.Set("map", map);
                slate.Set("targetMineable", targetMineable);
                slate.Set("targetMineableThing", targetMineable.building.mineableThing);
                if (worker != null)
                {
                    slate.Set("worker", worker);
                }
                if (script.CanRun(slate, map))
                {
                    return true;
                }
            }
            return false;
        }
        private static ResearchProjectDef GetResearchProjectForBurst()
        {
            ResearchManager manager = Find.ResearchManager;
            if (manager == null) return null;
            ResearchProjectDef current = manager.GetProject();
            if (current != null && !current.IsFinished)
            {
                return current;
            }
            return DefDatabase<ResearchProjectDef>.AllDefsListForReading
                .Where(p => p != null && !p.IsFinished && p.CanStartNow)
                .OrderByDescending(p => manager.GetProgress(p))
                .ThenBy(p => p.Cost)
                .FirstOrDefault();
        }
        private static LookTargets MakeLookTargetsFromCells(Map map, IEnumerable<IntVec3> cells)
        {
            var targets = new List<TargetInfo>();
            if (map != null && cells != null)
            {
                foreach (IntVec3 cell in cells)
                {
                    if (cell.IsValid && cell.InBounds(map))
                    {
                        targets.Add(new TargetInfo(cell, map));
                    }
                }
            }
            if (targets.Count == 0 && map != null)
            {
                targets.Add(new TargetInfo(map.Center, map));
            }
            return new LookTargets(targets);
        }
        private static bool HasDiplomaticTarget()
        {
            Faction playerFaction = Faction.OfPlayer;
            if (playerFaction == null || Find.FactionManager == null) return false;
            return Find.FactionManager.AllFactionsListForReading
                .Any(f => f != null && !f.IsPlayer && !f.def.hidden && !f.defeated && f.HasGoodwill && f.CanChangeGoodwillFor(playerFaction, 10));
        }
        private static void Reward_Reforge()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            Pawn target = comp?.favoredPawn;
            if (!IsEligibleRewardColonist(target) || !HasUpgradeableGear(target))
            {
                target = GetEligibleRewardColonistsGlobal().Where(HasUpgradeableGear).RandomElementWithFallback();
            }
            if (target != null)
            {
                UpgradeGear(target);
                Messages.Message("Mia_Reward_Reforge_Success".Translate(target.LabelShort), target, MessageTypeDefOf.PositiveEvent);
            }
            else
            {
                 Messages.Message("Mia_Reward_Reforge_Fail".Translate(), MessageTypeDefOf.RejectInput);
            }
        }
        private static bool HasUpgradeableGear(Pawn p)
        {
            if (p == null || p.Dead) return false;
            if (p.equipment?.Primary != null && p.equipment.Primary.TryGetQuality(out var q) && q < QualityCategory.Legendary) return true;
            if (p.apparel?.WornApparel != null && p.apparel.WornApparel.Any(a => a.TryGetQuality(out var qa) && qa < QualityCategory.Legendary)) return true;
            return false;
        }
        private static void UpgradeGear(Pawn p)
        {
            var items = new List<Thing>();
            if (p.equipment?.Primary != null) items.Add(p.equipment.Primary);
            if (p.apparel?.WornApparel != null) items.AddRange(p.apparel.WornApparel);
            foreach (var item in items)
            {
                if (item.TryGetComp<CompQuality>() is CompQuality comp)
                {
                    if (comp.Quality < QualityCategory.Legendary)
                    {
                        comp.SetQuality(comp.Quality + 1, ArtGenerationContext.Colony);
                    }
                }
                item.HitPoints = item.MaxHitPoints;
            }
        }
        private static void Reward_Inspiration()
        {
            List<Pawn> candidates = GetEligibleRewardColonistsGlobal()
                .Where(CanReceiveInspiration)
                .ToList();
            while (candidates.Count > 0)
            {
                Pawn pawn = candidates.RandomElement();
                candidates.Remove(pawn);
                InspirationHandler handler = pawn?.mindState?.inspirationHandler;
                InspirationDef def = handler?.GetRandomAvailableInspirationDef();
                if (handler != null && def != null && handler.TryStartInspiration(def))
                {
                    Messages.Message("Mia_Reward_Inspiration_Success".Translate(pawn.LabelShort, def.LabelCap), pawn, MessageTypeDefOf.PositiveEvent);
                    return;
                }
            }
            Messages.Message("Mia_Reward_Inspiration_Fail".Translate(), MessageTypeDefOf.RejectInput);
        }
        private static void Reward_Buff()
        {
            var pawns = GetEligibleRewardColonistsGlobal();
            if (pawns.Count == 0) return;
            var def = DefDatabase<HediffDef>.GetNamed("Mia_GroupBlessing", false);
            if (def == null) return;
            foreach (var p in pawns)
            {
                p.health.AddHediff(def);
            }
            Messages.Message("Mia_Reward_Buff_Success".Translate(), MessageTypeDefOf.PositiveEvent);
        }
        private static void Reward_Heal()
        {
            List<Pawn> candidates = GetEligibleRewardColonistsGlobal()
                .Where(CanBeHealedByReward)
                .ToList();
            while (candidates.Count > 0)
            {
                Pawn pawn = candidates.RandomElement();
                candidates.Remove(pawn);
                int removed = RemoveBadHediffs(pawn);
                if (removed > 0)
                {
                    Messages.Message("Mia_Reward_Heal_Success".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
                    return;
                }
            }
            Messages.Message("Mia_Reward_Heal_Fail".Translate(), MessageTypeDefOf.RejectInput);
        }
        private static void Reward_Alchemy()
        {
            if (Find.AnyPlayerHomeMap == null) return;
            Map map = Find.AnyPlayerHomeMap;
            var chunks = map.listerThings.AllThings.Where(t => t.def.thingCategories != null && t.def.thingCategories.Contains(ThingCategoryDefOf.StoneChunks)).ToList();
            if (chunks.Count == 0) return;
            int count = Mathf.Min(chunks.Count, Rand.Range(MiaSettings.alchemyMinChunks, MiaSettings.alchemyMaxChunks));
            Thing seed = chunks.RandomElement();
            var toConvert = chunks.OrderBy(c => c.Position.DistanceToSquared(seed.Position)).Take(count).ToList();
            var mineables = new List<ThingDef>
            {
                ThingDefOf.MineableGold,
                ThingDefOf.MineableSteel,
                DefDatabase<ThingDef>.GetNamed("MineableSilver"),
                DefDatabase<ThingDef>.GetNamed("MineablePlasteel"),
                DefDatabase<ThingDef>.GetNamed("MineableUranium"),
                DefDatabase<ThingDef>.GetNamedSilentFail("MineableJade")
            };
            mineables.RemoveAll(x => x == null || !IsItemAllowed(x));
            if (mineables.Count == 0) return;
            foreach (var chunk in toConvert)
            {
                IntVec3 pos = chunk.Position;
                chunk.Destroy();
                ThingDef target = mineables.RandomElement();
                GenSpawn.Spawn(target, pos, map);
            }
            Messages.Message("Mia_Reward_Alchemy_Success".Translate(count), MakeLookTargetsFromCells(map, toConvert.Select(t => t.Position)), MessageTypeDefOf.PositiveEvent);
        }
        private static void Reward_NewRecruit()
        {
            Map map = Find.AnyPlayerHomeMap;
            if (map == null) return;
            Faction playerFaction = Faction.OfPlayer;
            Ideo playerIdeo = null;
            if (ModsConfig.IdeologyActive && playerFaction.ideos != null)
            {
                playerIdeo = playerFaction.ideos.PrimaryIdeo;
            }
            PawnGenerationRequest request = new PawnGenerationRequest(
                kind: PawnKindDefOf.Colonist,
                faction: Faction.OfPlayer,
                context: PawnGenerationContext.NonPlayer,
                fixedIdeo: playerIdeo,
                forceGenerateNewPawn: true,
                mustBeCapableOfViolence: true
            );
            Pawn pawn = PawnGenerator.GeneratePawn(request);
            if (pawn != null)
            {
                GenSpawn.Spawn(pawn, DropCellFinder.TradeDropSpot(map), map);
                Find.LetterStack.ReceiveLetter("Mia_Reward_NewRecruit_Label".Translate(), "Mia_Reward_NewRecruit_Desc".Translate(), LetterDefOf.PositiveEvent, pawn);
            }
        }
        private static void Reward_UnknownGift()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.AddMiaAvatarToken();
            }
        }
        private static void Reward_SkillFocus()
        {
            List<Pawn> candidates = GetEligibleRewardColonistsGlobal()
                .Where(CanGainPassion)
                .ToList();
            if (candidates.Count == 0)
            {
                Messages.Message("Mia_Reward_SkillFocus_NoEligible".Translate(), MessageTypeDefOf.NeutralEvent);
                return;
            }
            Pawn pawn = candidates.RandomElement();
            List<SkillRecord> skills = pawn.skills.skills
                .Where(s => s != null && !s.TotallyDisabled && s.passion < Passion.Major)
                .ToList();
            if (skills.Count == 0)
            {
                Messages.Message("Mia_Reward_SkillFocus_NoEligible".Translate(), MessageTypeDefOf.NeutralEvent);
                return;
            }
            SkillRecord skill = skills.RandomElement();
            skill.passion = skill.passion == Passion.None ? Passion.Minor : Passion.Major;
            Messages.Message("Mia_Reward_SkillFocus_Success".Translate(pawn.LabelShort, skill.def.LabelCap), pawn, MessageTypeDefOf.PositiveEvent);
        }
        private static void Reward_SkillBoost()
        {
            List<Pawn> mapCandidates = GetEligibleRewardColonists(Find.AnyPlayerHomeMap);
            if (!TryFindSkillBoostTarget(mapCandidates, out Pawn p, out SkillRecord skill) &&
                !TryFindSkillBoostTarget(GetEligibleRewardColonistsGlobal(), out p, out skill))
            { 
                Messages.Message("Mia_Reward_SkillBoost_NoEligible".Translate(), MessageTypeDefOf.NeutralEvent);
                return;
            }
            int before = skill.Level;
            skill.Level = Mathf.Min(20, skill.Level + 3);
            int delta = skill.Level - before;
            if (delta > 0)
            {
                Messages.Message("Mia_Reward_SkillBoost_Success".Translate(p.LabelShort, skill.def.LabelCap, delta), p, MessageTypeDefOf.PositiveEvent);
            }
            else
            {
                Messages.Message("Mia_Reward_SkillBoost_NoEligible".Translate(), MessageTypeDefOf.NeutralEvent);
            }
        }
        private static void Reward_SingleBuff()
        {
            var pawns = GetEligibleRewardColonistsGlobal();
            if (pawns.Count == 0) return;
            Pawn p = pawns.RandomElement();
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_SoloBlessing");
            if (def == null) return;
            var existing = p.health.hediffSet.GetFirstHediffOfDef(def);
            if (existing != null) p.health.RemoveHediff(existing);
            p.health.AddHediff(def);
            Messages.Message("Mia_Reward_SingleBuff_Success".Translate(p.LabelShort), p, MessageTypeDefOf.PositiveEvent);
        }
        private static void Reward_MealDrop()
        {
            Map map = Find.AnyPlayerHomeMap;
            if (map == null) return;
            ThingDef mealDef = GetMealDropDef();
            if (mealDef == null) return;
            int colonistCount = GetColonyPopulation();
            int totalMeals = Mathf.Max(10, colonistCount * 10);
            List<Thing> things = MakeStackedThings(mealDef, totalMeals);
            if (things.Count == 0) return;
            IntVec3 dropCell = DropSafetyUtility.GetSafeDropCenter(map);
            DropPodUtility.DropThingsNear(dropCell, map, things, 1, false, false);
            IntVec3 focusCell = dropCell.IsValid && dropCell.InBounds(map) ? dropCell : map.Center;
            Messages.Message("Mia_Reward_MealDrop_Success".Translate(totalMeals), new TargetInfo(focusCell, map), MessageTypeDefOf.PositiveEvent);
        }
        private static void Reward_MedicineDrop()
        {
            Map map = Find.AnyPlayerHomeMap;
            if (map == null) return;
            ThingDef medicineDef = GetMedicineDropDef();
            if (medicineDef == null) return;
            int colonistCount = GetColonyPopulation();
            int totalMedicine = Mathf.Max(5, colonistCount * 5);
            List<Thing> things = MakeStackedThings(medicineDef, totalMedicine);
            if (things.Count == 0) return;
            IntVec3 dropCell = DropSafetyUtility.GetSafeDropCenter(map);
            DropPodUtility.DropThingsNear(dropCell, map, things, 1, false, false);
            IntVec3 focusCell = dropCell.IsValid && dropCell.InBounds(map) ? dropCell : map.Center;
            Messages.Message("Mia_Reward_MedicineDrop_Success".Translate(totalMedicine), new TargetInfo(focusCell, map), MessageTypeDefOf.PositiveEvent);
        }
        private static void Reward_InsomniacRush()
        {
            List<Pawn> pawns = GetEligibleRewardColonistsGlobal();
            if (pawns.Count == 0) return;
            Pawn pawn = pawns.RandomElement();
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_InsomniacRush");
            if (def == null) return;
            Hediff existing = pawn.health?.hediffSet?.GetFirstHediffOfDef(def);
            if (existing != null)
            {
                pawn.health.RemoveHediff(existing);
            }
            pawn.health?.AddHediff(def);
            Messages.Message("Mia_Reward_InsomniacRush_Success".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
        }
        private static void Reward_LegendaryCraft()
        {
            GameComponent_MiaInterest comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            comp.AddLegendaryCraftCharge(1);
            Messages.Message("Mia_Reward_LegendaryCraft_Success".Translate(), MessageTypeDefOf.PositiveEvent);
        }
        private static void Reward_CalmMind()
        {
            GameComponent_MiaInterest comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            comp.ActivateCalmMind(Mathf.RoundToInt(3f * 60000f));
            Messages.Message("Mia_Reward_CalmMind_Success".Translate(), MessageTypeDefOf.PositiveEvent);
        }
        private static void Reward_DiplomaticImmunity()
        {
            Faction playerFaction = Faction.OfPlayer;
            if (playerFaction == null || Find.FactionManager == null) return;
            List<Faction> candidates = Find.FactionManager.AllFactionsListForReading
                .Where(f => f != null && !f.IsPlayer && !f.def.hidden && !f.defeated && f.HasGoodwill && f.CanChangeGoodwillFor(playerFaction, 10))
                .ToList();
            if (candidates.Count == 0)
            {
                Messages.Message("Mia_Reward_DiplomaticImmunity_Fail".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            Faction target = candidates.RandomElement();
            int goodwillBefore = target.GoodwillWith(playerFaction);
            target.TryAffectGoodwillWith(playerFaction, 10, canSendMessage: false, canSendHostilityLetter: true);
            int goodwillAfter = target.GoodwillWith(playerFaction);
            Messages.Message("Mia_Reward_DiplomaticImmunity_Success".Translate(target.Name, goodwillBefore, goodwillAfter), MessageTypeDefOf.PositiveEvent, false);
        }
        private static void Reward_MeteorWindfall()
        {
            Map map = Find.AnyPlayerHomeMap;
            if (map == null) return;
            int meteorCount = Rand.RangeInclusive(1, 3);
            int spawned = 0;
            var impactCells = new List<IntVec3>();
            IntRange mineableCountRange = new IntRange(12, 18);
            for (int i = 0; i < meteorCount; i++)
            {
                if (!TryFindMeteorImpactCell(map, mineableCountRange.max, out IntVec3 cell))
                {
                    continue;
                }
                List<Thing> contents = GenerateMeteorMineableContents(mineableCountRange);
                if (contents.NullOrEmpty())
                {
                    continue;
                }
                SkyfallerMaker.SpawnSkyfaller(ThingDefOf.MeteoriteIncoming, contents, cell, map);
                impactCells.Add(cell);
                spawned++;
            }
            if (spawned > 0)
            {
                Messages.Message("Mia_Reward_MeteorWindfall_Success".Translate(spawned), MakeLookTargetsFromCells(map, impactCells), MessageTypeDefOf.PositiveEvent);
            }
        }
        private static bool TryFindMeteorImpactCell(Map map, int minStandableCells, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map == null) return false;
            int requiredCells = Mathf.Max(1, minStandableCells);
            return CellFinderLoose.TryFindSkyfallerCell(
                ThingDefOf.MeteoriteIncoming,
                map,
                TerrainAffordanceDefOf.Light,
                out cell,
                10,
                default(IntVec3),
                -1,
                allowRoofedCells: true,
                allowCellsWithItems: false,
                allowCellsWithBuildings: false,
                colonyReachable: false,
                avoidColonistsIfExplosive: true,
                alwaysAvoidColonists: true,
                delegate (IntVec3 x)
                {
                    int span = Mathf.CeilToInt(Mathf.Sqrt(requiredCells)) + 2;
                    CellRect rect = CellRect.CenteredOn(x, span, span);
                    int standableCount = 0;
                    foreach (IntVec3 c in rect)
                    {
                        if (c.InBounds(map) && c.Standable(map))
                        {
                            standableCount++;
                        }
                    }
                    return standableCount >= requiredCells;
                });
        }
        private static List<Thing> GenerateMeteorMineableContents(IntRange countRange)
        {
            ThingSetMaker maker = ThingSetMakerDefOf.Meteorite?.root;
            if (maker != null)
            {
                ThingSetMakerParams parms = default(ThingSetMakerParams);
                parms.countRange = countRange;
                List<Thing> generated = maker.Generate(parms);
                if (!generated.NullOrEmpty())
                {
                    return generated;
                }
            }
            List<ThingDef> mineableDefs = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && def.mineable && def.building != null && !def.building.mineablePreventMeteorite && !def.IsSmoothed)
                .ToList();
            if (mineableDefs.Count == 0)
            {
                return new List<Thing>();
            }
            ThingDef selected = mineableDefs.RandomElement();
            int count = Mathf.Max(1, countRange.RandomInRange);
            List<Thing> fallback = new List<Thing>(count);
            for (int i = 0; i < count; i++)
            {
                Building mineable = ThingMaker.MakeThing(selected) as Building;
                if (mineable == null) continue;
                mineable.canChangeTerrainOnDestroyed = false;
                fallback.Add(mineable);
            }
            return fallback;
        }
        private static void Reward_GestaltMind()
        {
            GameComponent_MiaInterest comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            comp.ActivateGestaltMind(Mathf.RoundToInt(5f * 60000f));
            Messages.Message("Mia_Reward_GestaltMind_Success".Translate(), MessageTypeDefOf.PositiveEvent);
        }
        private static void Reward_MiningTycoon()
        {
            if (!IsResearchFinished("DeepDrilling")) return;
            Map map = Find.AnyPlayerHomeMap;
            if (map?.deepResourceGrid == null)
            {
                return;
            }
            if (map.Biome == null || !map.Biome.hasBedrock)
            {
                Messages.Message("Mia_Reward_MiningTycoon_Fail".Translate(), new TargetInfo(map.Center, map), MessageTypeDefOf.RejectInput);
                return;
            }
            List<ThingDef> deepDefs = GetDeepResourceDefs();
            if (deepDefs.Count == 0)
            {
                Messages.Message("Mia_Reward_MiningTycoon_Fail".Translate(), MessageTypeDefOf.RejectInput);
                return;
            }
            IntVec3 anchor = DropSafetyUtility.GetSafeDropCenter(map);
            if (!anchor.IsValid)
            {
                anchor = DropCellFinder.TradeDropSpot(map);
            }
            int veinCount = Rand.RangeInclusive(2, 4);
            int generated = 0;
            var generatedCenters = new List<IntVec3>();
            for (int i = 0; i < veinCount; i++)
            {
                if (!TryFindDeepVeinCenterNear(map, anchor, out IntVec3 center))
                {
                    continue;
                }
                if (!deepDefs.TryRandomElementByWeight(def => def.deepCommonality, out ThingDef deepDef))
                {
                    deepDef = deepDefs.RandomElement();
                }
                if (GenerateDeepVeinAt(map, center, deepDef))
                {
                    generatedCenters.Add(center);
                    generated++;
                }
            }
            if (generated > 0)
            {
                map.deepResourceGrid.MarkForDraw();
                Messages.Message("Mia_Reward_MiningTycoon_Success".Translate(generated), MakeLookTargetsFromCells(map, generatedCenters), MessageTypeDefOf.PositiveEvent);
            }
            else
            {
                IntVec3 messageCell = anchor.IsValid && anchor.InBounds(map) ? anchor : map.Center;
                Messages.Message("Mia_Reward_MiningTycoon_Fail".Translate(), new TargetInfo(messageCell, map), MessageTypeDefOf.RejectInput);
            }
        }
        private static void Reward_StarScanSupport()
        {
            if (!IsResearchFinished("LongRangeMineralScanner")) return;
            Map map = Find.AnyPlayerHomeMap;
            if (map == null) return;
            QuestScriptDef script = QuestScriptDefOf.LongRangeMineralScannerLump;
            if (script == null || GenStepDefOf.PreciousLump?.genStep is not GenStep_PreciousLump preciousLump || preciousLump.mineables.NullOrEmpty())
            {
                Messages.Message("Mia_Reward_StarScanSupport_Fail".Translate(), new TargetInfo(map.Center, map), MessageTypeDefOf.RejectInput);
                return;
            }
            List<ThingDef> mineables = preciousLump.mineables
                .Where(def => def?.building?.mineableThing != null)
                .ToList();
            if (mineables.Count == 0)
            {
                Messages.Message("Mia_Reward_StarScanSupport_Fail".Translate(), new TargetInfo(map.Center, map), MessageTypeDefOf.RejectInput);
                return;
            }
            Pawn worker = GetEligibleRewardColonists(map).RandomElementWithFallback();
            int scanCount = Rand.RangeInclusive(1, 3);
            int successCount = 0;
            var scanTargets = new List<GlobalTargetInfo>();
            for (int i = 0; i < scanCount; i++)
            {
                ThingDef targetMineable = mineables.RandomElement();
                Slate slate = new Slate();
                slate.Set("map", map);
                slate.Set("targetMineable", targetMineable);
                slate.Set("targetMineableThing", targetMineable.building.mineableThing);
                if (worker != null)
                {
                    slate.Set("worker", worker);
                }
                if (!script.CanRun(slate, map))
                {
                    continue;
                }
                Quest quest = QuestUtility.GenerateQuestAndMakeAvailable(script, slate);
                Find.LetterStack.ReceiveLetter(quest.name, quest.description, LetterDefOf.PositiveEvent, null, null, quest);
                if (quest != null)
                {
                    scanTargets.AddRange(quest.QuestLookTargets.Where(t => t.IsValid));
                }
                successCount++;
            }
            if (successCount > 0)
            {
                LookTargets targets = scanTargets.Count > 0 ? new LookTargets(scanTargets.Distinct()) : new LookTargets(map.Center, map);
                Messages.Message("Mia_Reward_StarScanSupport_Success".Translate(successCount), targets, MessageTypeDefOf.PositiveEvent);
            }
            else
            {
                Messages.Message("Mia_Reward_StarScanSupport_Fail".Translate(), new TargetInfo(map.Center, map), MessageTypeDefOf.RejectInput);
            }
        }
        private static void Reward_ResearchBurst()
        {
            ResearchManager manager = Find.ResearchManager;
            ResearchProjectDef project = GetResearchProjectForBurst();
            if (manager == null || project == null || project.IsFinished)
            {
                Messages.Message("Mia_Reward_ResearchBurst_Fail".Translate(), MessageTypeDefOf.RejectInput);
                return;
            }
            float addAmount = Mathf.Max(1f, project.Cost * 0.5f);
            float before = manager.GetProgress(project);
            manager.AddProgress(project, addAmount);
            float after = manager.GetProgress(project);
            int added = Mathf.Max(0, Mathf.RoundToInt(after - before));
            int total = Mathf.Max(1, Mathf.RoundToInt(project.Cost));
            Messages.Message("Mia_Reward_ResearchBurst_Success".Translate(project.LabelCap, added, total), MessageTypeDefOf.PositiveEvent);
        }
        private static void Reward_PsychicField()
        {
            List<Pawn> psyPawns = GetEligibleRewardColonistsGlobal()
                .Where(p => p.HasPsylink && p.psychicEntropy != null)
                .ToList();
            if (psyPawns.Count == 0)
            {
                Messages.Message("Mia_Reward_PsychicField_Fail".Translate(), MessageTypeDefOf.RejectInput);
                return;
            }
            for (int i = 0; i < psyPawns.Count; i++)
            {
                Pawn_PsychicEntropyTracker tracker = psyPawns[i].psychicEntropy;
                tracker.RemoveAllEntropy();
                tracker.RechargePsyfocus();
            }
            Messages.Message("Mia_Reward_PsychicField_Success".Translate(psyPawns.Count), new LookTargets(psyPawns), MessageTypeDefOf.PositiveEvent);
        }
        private static List<Pawn> GetEligibleRewardColonists(Map map)
        {
            if (map?.mapPawns == null) return new List<Pawn>();
            return map.mapPawns.FreeColonists.Where(IsEligibleRewardColonist).ToList();
        }
        private static List<Pawn> GetEligibleRewardColonistsGlobal()
        {
            return PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists
                .Where(IsEligibleRewardColonist)
                .ToList();
        }
        private static int GetColonyPopulation()
        {
            int count = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists_NoLodgers?.Count ?? 0;
            return Mathf.Max(1, count);
        }
        private static List<Thing> MakeStackedThings(ThingDef def, int totalCount)
        {
            List<Thing> result = new List<Thing>();
            if (def == null || totalCount <= 0) return result;
            int remaining = totalCount;
            int stackLimit = Mathf.Max(1, def.stackLimit);
            while (remaining > 0)
            {
                Thing thing = ThingMaker.MakeThing(def);
                if (thing == null) break;
                int stack = Mathf.Min(stackLimit, remaining);
                thing.stackCount = stack;
                result.Add(thing);
                remaining -= stack;
            }
            return result;
        }
        private static bool IsResearchFinished(string researchDefName)
        {
            if (researchDefName.NullOrEmpty()) return false;
            ResearchProjectDef project = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(researchDefName);
            return project != null && project.IsFinished;
        }
        private static bool TryFindDeepVeinCenterNear(Map map, IntVec3 anchor, out IntVec3 center)
        {
            center = IntVec3.Invalid;
            if (map == null) return false;
            if (!anchor.IsValid) anchor = DropCellFinder.TradeDropSpot(map);
            for (int i = 0; i < 120; i++)
            {
                IntVec3 candidate = CellFinder.RandomClosewalkCellNear(anchor, map, Rand.RangeInclusive(10, 35));
                if (CanPlaceDeepResourceAt(candidate, map))
                {
                    center = candidate;
                    return true;
                }
            }
            return CellFinderLoose.TryFindRandomNotEdgeCellWith(12, c => CanPlaceDeepResourceAt(c, map), map, out center);
        }
        private static bool GenerateDeepVeinAt(Map map, IntVec3 center, ThingDef deepDef)
        {
            if (map == null || !center.IsValid || deepDef == null) return false;
            int perCellCount = Mathf.Max(1, deepDef.deepCountPerCell);
            int cellCount = Mathf.Max(4, Mathf.CeilToInt(deepDef.deepLumpSizeRange.RandomInRange));
            bool anyPlaced = false;
            foreach (IntVec3 cell in GridShapeMaker.IrregularLump(center, map, cellCount))
            {
                if (!CanPlaceDeepResourceAt(cell, map)) continue;
                map.deepResourceGrid.SetAt(cell, deepDef, perCellCount);
                anyPlaced = true;
            }
            return anyPlaced;
        }
        private static bool CanPlaceDeepResourceAt(IntVec3 cell, Map map)
        {
            if (map == null || !cell.InBounds(map) || cell.InNoBuildEdgeArea(map))
            {
                return false;
            }
            TerrainDef terrain = map.terrainGrid.BaseTerrainAt(cell);
            if (terrain != null && terrain.IsWater && terrain.passability == Traversability.Impassable)
            {
                return false;
            }
            if (ThingDefOf.DeepDrill?.terrainAffordanceNeeded != null &&
                !cell.GetAffordances(map).Contains(ThingDefOf.DeepDrill.terrainAffordanceNeeded))
            {
                return false;
            }
            return map.deepResourceGrid.ThingDefAt(cell) == null;
        }
        private static bool IsEligibleRewardColonist(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return false;
            if (pawn.IsQuestLodger()) return false;
            return true;
        }
        public static bool IsItemAllowed(ThingDef def)
        {
            if (def == null) return false;
            if (Faction.OfPlayer != null && Faction.OfPlayer.def != null)
            {
                if (def.techLevel > Faction.OfPlayer.def.techLevel && def.techLevel != TechLevel.Undefined) return false;
            }
            if (def.researchPrerequisites != null)
            {
                foreach (var research in def.researchPrerequisites)
                {
                    if (research != null && !research.IsFinished) return false;
                }
            }
            if (Find.Scenario != null)
            {
                foreach (var part in Find.Scenario.AllParts)
                {
                    if (part != null && part.def != null && part.def.defName == "DisableThing")
                    {
                        var field = part.GetType().GetField("thingDef", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (field != null && field.GetValue(part) as ThingDef == def)
                        {
                            return false;
                        }
                    }
                }
            }
            if (def.category == ThingCategory.None) return false;
            if (def.destroyOnDrop) return false;
            if (def.category == ThingCategory.Item)
            {
                if (def.generateCommonality <= 0f && def.tradeTags.NullOrEmpty()) return false;
                if (def.tradeability == Tradeability.None) return false;
            }
            return true;
        }
    }
}

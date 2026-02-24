using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Mia
{
    public class IngestionOutcomeDoer_DorayakiEffect : IngestionOutcomeDoer
    {
        private static readonly string[] BuffDefs =
        {
            "Mia_GroupBlessing",
            "Mia_TrainingRangeBoost",
            "Mia_SciFiResearchBoost",
            "Mia_PsychicStormBoost",
            "Mia_SoloBlessing"
        };

        private static readonly string[] RewardDefs =
        {
            "Silver",
            "Steel",
            "WoodLog",
            "Cloth",
            "Rice",
            "Corn",
            "Potato",
            "Pemmican",
            "MealSurvivalPack",
            "MedicineHerbal",
            "MedicineIndustrial",
            "Chocolate",
            "Beer",
            "SmokeleafJoint",
            "PsychiteTea",
            "Neutroamine",
            "Chemfuel",
            "Plasteel",
            "Uranium",
            "Gold",
            "Jade"
        };

        protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
        {
            if (pawn == null)
            {
                return;
            }

            bool gotResult = false;
            bool chooseBuff = Rand.Chance(0.5f);
            if (chooseBuff)
            {
                gotResult = TryGrantRandomBuff(pawn);
                if (!gotResult)
                {
                    gotResult = TryDropRandomReward(pawn);
                }
            }
            else
            {
                gotResult = TryDropRandomReward(pawn);
                if (!gotResult)
                {
                    gotResult = TryGrantRandomBuff(pawn);
                }
            }

            ApplyIntellectualPenalty(pawn);
            if (!gotResult)
            {
                Messages.Message("Mia_Dorayaki_NoEffect".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.NeutralEvent);
            }
        }

        private static bool TryGrantRandomBuff(Pawn pawn)
        {
            if (pawn?.health == null)
            {
                return false;
            }

            List<HediffDef> candidates = new List<HediffDef>();
            for (int i = 0; i < BuffDefs.Length; i++)
            {
                HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(BuffDefs[i]);
                if (def != null)
                {
                    candidates.Add(def);
                }
            }

            if (candidates.Count == 0)
            {
                return false;
            }

            HediffDef picked = candidates.RandomElement();
            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(picked);
            if (existing != null)
            {
                pawn.health.RemoveHediff(existing);
            }
            pawn.health.AddHediff(picked);
            Messages.Message("Mia_Dorayaki_Buff".Translate(pawn.LabelShort, picked.label ?? picked.defName), pawn, MessageTypeDefOf.PositiveEvent);
            return true;
        }

        private static bool TryDropRandomReward(Pawn pawn)
        {
            Map map = pawn?.MapHeld;
            if (map == null)
            {
                return false;
            }

            List<ThingDef> candidates = new List<ThingDef>();
            for (int i = 0; i < RewardDefs.Length; i++)
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(RewardDefs[i]);
                if (def != null && def.BaseMarketValue > 0f)
                {
                    candidates.Add(def);
                }
            }

            if (candidates.Count == 0)
            {
                return false;
            }

            ThingDef dorayakiDef = DefDatabase<ThingDef>.GetNamedSilentFail("Mia_Dorayaki");
            float dorayakiValue = Mathf.Max(1f, dorayakiDef?.BaseMarketValue ?? 22f);
            float targetValue = dorayakiValue * Rand.Range(1.0f, 1.2f);
            float maxUnitValue = dorayakiValue * 1.2f;

            List<ThingDef> valueMatched = candidates.Where(d => d.BaseMarketValue > 0f && d.BaseMarketValue <= maxUnitValue).ToList();
            if (valueMatched.Count == 0)
            {
                valueMatched = candidates;
            }

            ThingDef picked = valueMatched.RandomElementByWeight(d => Mathf.Max(0.1f, 50f / Mathf.Max(1f, d.BaseMarketValue)));
            int count = CalculateRewardCount(picked, targetValue, dorayakiValue * 1.2f);
            Thing reward = ThingMaker.MakeThing(picked);
            reward.stackCount = Mathf.Max(1, Mathf.Min(count, picked.stackLimit));
            IntVec3 dropCell = pawn.Spawned ? pawn.Position : DropSafetyUtility.GetSafeDropCenter(map);
            GenPlace.TryPlaceThing(reward, dropCell, map, ThingPlaceMode.Near);
            Messages.Message("Mia_Dorayaki_Item".Translate(pawn.LabelShort, reward.LabelCap), pawn, MessageTypeDefOf.PositiveEvent);
            return true;
        }

        private static int CalculateRewardCount(ThingDef def, float targetValue, float maxTotalValue)
        {
            if (def == null)
            {
                return 1;
            }

            float unitValue = Mathf.Max(1f, def.BaseMarketValue);
            int count = Mathf.Max(1, Mathf.RoundToInt(targetValue / unitValue));
            int maxCountByValue = Mathf.Max(1, Mathf.FloorToInt(maxTotalValue / unitValue));
            return Mathf.Clamp(count, 1, maxCountByValue);
        }

        private static void ApplyIntellectualPenalty(Pawn pawn)
        {
            if (pawn?.skills == null)
            {
                return;
            }

            SkillRecord intellectual = pawn.skills.GetSkill(SkillDefOf.Intellectual);
            if (intellectual == null || intellectual.Level <= 0)
            {
                return;
            }

            float oldLevel = GetFractionalLevel(intellectual);
            float dropLevels = Rand.Range(0.25f, 0.5f);
            ApplyFractionalLevelLoss(intellectual, dropLevels);
            float newLevel = GetFractionalLevel(intellectual);

            if (newLevel >= oldLevel - 0.001f)
            {
                return;
            }

            Messages.Message("Mia_Dorayaki_IntellectDown".Translate(pawn.LabelShort, oldLevel.ToString("F2"), newLevel.ToString("F2")), pawn, MessageTypeDefOf.NegativeEvent);
        }

        private static float GetFractionalLevel(SkillRecord skill)
        {
            if (skill == null)
            {
                return 0f;
            }

            if (skill.levelInt >= 20)
            {
                return 20f;
            }

            float xpRequired = Mathf.Max(1f, skill.XpRequiredForLevelUp);
            float progress = Mathf.Clamp01(skill.xpSinceLastLevel / xpRequired);
            return skill.levelInt + progress;
        }

        private static void ApplyFractionalLevelLoss(SkillRecord skill, float lossLevels)
        {
            if (skill == null || lossLevels <= 0f)
            {
                return;
            }

            float remaining = lossLevels;
            int safety = 0;
            while (remaining > 0.0001f && safety++ < 80)
            {
                float xpRequired = Mathf.Max(1f, SkillRecord.XpRequiredToLevelUpFrom(skill.levelInt));
                float progress = Mathf.Clamp01(skill.xpSinceLastLevel / xpRequired);
                if (progress > remaining)
                {
                    skill.xpSinceLastLevel = Mathf.Max(0f, skill.xpSinceLastLevel - remaining * xpRequired);
                    return;
                }

                remaining -= progress;
                if (skill.levelInt <= 0)
                {
                    skill.levelInt = 0;
                    skill.xpSinceLastLevel = 0f;
                    return;
                }

                skill.levelInt--;
                float prevRequired = Mathf.Max(1f, SkillRecord.XpRequiredToLevelUpFrom(skill.levelInt));
                skill.xpSinceLastLevel = Mathf.Max(0f, prevRequired - 0.01f);

                if (remaining <= 0.0001f)
                {
                    return;
                }
            }
        }
    }
}

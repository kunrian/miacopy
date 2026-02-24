using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Mia
{
    public static class AnimeSetUtility
    {
        private const int DoraFundingMinValue = 500;
        private const int DoraFundingMaxValue = 3000;

        private struct DoraFundingRequest
        {
            public ThingDef currencyDef;
            public int requestedValue;
            public int requiredCount;
        }

        public static bool TryOpenDoraTradeDialog(Map map, Pawn catPawn, Pawn preferredNegotiator = null)
        {
            if (!CanOpenDoraTradeDialog(map, catPawn, out string failReason, preferredNegotiator))
            {
                if (!failReason.NullOrEmpty())
                {
                    Messages.Message(failReason, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }

            Pawn talker = ResolveTalker(map, catPawn, preferredNegotiator);
            if (talker == null)
            {
                Messages.Message("Mia_Anime_Trade_NoNegotiator".Translate(), MessageTypeDefOf.RejectInput, false);
                return false;
            }

            DoraFundingRequest request = CreateFundingRequest();
            ShowFundingRequestMenu(map, catPawn, talker, request);
            return true;
        }

        public static bool CanOpenDoraTradeDialog(Map map, Pawn catPawn, out string failReason, Pawn preferredNegotiator = null)
        {
            failReason = string.Empty;
            if (map == null || !IsDoraTradeCat(catPawn) || catPawn.Dead || catPawn.Destroyed || !catPawn.Spawned || catPawn.Map != map)
            {
                failReason = "Mia_Anime_Trade_CatUnavailable".Translate();
                return false;
            }

            if (ResolveTalker(map, catPawn, preferredNegotiator) == null)
            {
                failReason = "Mia_Anime_Trade_NoNegotiator".Translate();
                return false;
            }

            return true;
        }

        public static bool IsDoraTradeCat(Pawn pawn)
        {
            return pawn?.kindDef?.defName == "Mia_Anime_BlueTradeCat";
        }

        public static bool IsLegendaryTrendRabbit(Pawn pawn)
        {
            if (pawn == null)
            {
                return false;
            }

            if (pawn.kindDef?.defName == "Mia_Anime_GreenLegendRabbit")
            {
                return true;
            }

            // Backward compatibility for saves where this event still spawned a vanilla hare/rabbit.
            if (pawn.kindDef?.defName == "Hare" || pawn.kindDef?.defName == "Rabbit")
            {
                string expectedName = "Mia_Event_Anime_GreenLightDance_RabbitName".Translate().Resolve();
                string pawnName = pawn.Name?.ToStringShort;
                if (!expectedName.NullOrEmpty() && pawnName == expectedName)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsAnimeInteractionNpc(Pawn pawn)
        {
            return IsDoraTradeCat(pawn) || IsLegendaryTrendRabbit(pawn);
        }

        private static DoraFundingRequest CreateFundingRequest()
        {
            ThingDef silver = ThingDefOf.Silver ?? DefDatabase<ThingDef>.GetNamedSilentFail("Silver");
            ThingDef gold = ThingDefOf.Gold ?? DefDatabase<ThingDef>.GetNamedSilentFail("Gold");
            ThingDef currency = Rand.Bool ? silver : gold;
            if (currency == null)
            {
                currency = silver ?? gold;
            }

            int requestedValue = Rand.RangeInclusive(DoraFundingMinValue, DoraFundingMaxValue);
            float unitValue = Mathf.Max(1f, currency?.BaseMarketValue ?? 1f);
            int requiredCount = Mathf.Max(1, Mathf.CeilToInt(requestedValue / unitValue));
            return new DoraFundingRequest
            {
                currencyDef = currency,
                requestedValue = requestedValue,
                requiredCount = requiredCount
            };
        }

        private static void ShowFundingRequestMenu(Map map, Pawn catPawn, Pawn talker, DoraFundingRequest request)
        {
            if (map == null || talker == null || request.currencyDef == null)
            {
                return;
            }

            string currencyLabel = request.currencyDef.label?.CapitalizeFirst() ?? request.currencyDef.defName;
            string question = "Mia_Anime_Dora_Funding_Request".Translate(
                catPawn?.LabelShort ?? "Mia_Anime_Trade_CatName".Translate().Resolve(),
                request.requiredCount.ToString(),
                currencyLabel,
                request.requestedValue.ToString());

            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(question, null)
            };

            int available = CountAvailableThing(map, request.currencyDef);
            string payLabel = "Mia_Anime_Dora_Funding_Pay".Translate(
                request.requiredCount.ToString(),
                currencyLabel,
                request.requestedValue.ToString());
            if (available < request.requiredCount)
            {
                string disabled = payLabel + " (" + "Mia_Anime_Dora_Funding_NotEnough".Translate(
                    available.ToString(),
                    request.requiredCount.ToString()) + ")";
                options.Add(new FloatMenuOption(disabled, null));
            }
            else
            {
                options.Add(new FloatMenuOption(payLabel, delegate
                {
                    TryResolveFundingDeal(map, catPawn, talker, request);
                }));
            }

            options.Add(new FloatMenuOption("Mia_Anime_Dora_Funding_Leave".Translate(), null));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static void TryResolveFundingDeal(Map map, Pawn catPawn, Pawn talker, DoraFundingRequest request)
        {
            if (map == null || request.currencyDef == null || talker == null)
            {
                return;
            }

            if (!CanOpenDoraTradeDialog(map, catPawn, out string failReason, talker))
            {
                if (!failReason.NullOrEmpty())
                {
                    Messages.Message(failReason, MessageTypeDefOf.RejectInput, false);
                }
                return;
            }

            float paidUnitValue = Mathf.Max(1f, request.currencyDef.BaseMarketValue);
            int paidValue = Mathf.CeilToInt(request.requiredCount * paidUnitValue);
            if (!TryGenerateReward(paidValue, out Thing reward, out int rewardValue))
            {
                Messages.Message("Mia_Anime_Dora_Funding_NoReward".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }

            if (!TryConsumeThing(map, request.currencyDef, request.requiredCount))
            {
                reward.Destroy(DestroyMode.Vanish);
                int available = CountAvailableThing(map, request.currencyDef);
                Messages.Message("Mia_Anime_Dora_Funding_NotEnough".Translate(
                    available.ToString(),
                    request.requiredCount.ToString()), MessageTypeDefOf.RejectInput, false);
                return;
            }

            IntVec3 dropCell = catPawn != null && catPawn.Spawned && catPawn.Map == map
                ? catPawn.Position
                : DropCellFinder.TradeDropSpot(map);
            GenPlace.TryPlaceThing(reward, dropCell, map, ThingPlaceMode.Near);

            ApplyIntellectualPenalty(talker);

            string currencyLabel = request.currencyDef.label?.CapitalizeFirst() ?? request.currencyDef.defName;
            Messages.Message("Mia_Anime_Dora_Funding_Success".Translate(
                talker.LabelShort,
                request.requiredCount.ToString(),
                currencyLabel,
                paidValue.ToString(),
                reward.LabelCap,
                rewardValue.ToString()), talker, MessageTypeDefOf.PositiveEvent);
        }

        private static bool TryGenerateReward(int paidValue, out Thing reward, out int rewardValue)
        {
            reward = null;
            rewardValue = 0;

            if (paidValue <= 0)
            {
                return false;
            }

            List<ThingDef> candidates = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => IsValidRewardDef(def, paidValue))
                .ToList();
            if (candidates.Count == 0)
            {
                return false;
            }

            for (int attempt = 0; attempt < 200; attempt++)
            {
                ThingDef def = candidates.RandomElement();
                if (!TryMakeThing(def, out Thing thing))
                {
                    continue;
                }

                float unitValue = Mathf.Max(0.01f, thing.MarketValue);
                int minCount = Mathf.Max(1, Mathf.FloorToInt(paidValue / unitValue) + 1);
                if (minCount > def.stackLimit)
                {
                    thing.Destroy(DestroyMode.Vanish);
                    continue;
                }

                int maxCount = Mathf.Min(def.stackLimit, minCount + Mathf.Max(1, minCount / 2));
                int count = Rand.RangeInclusive(minCount, Mathf.Max(minCount, maxCount));
                thing.stackCount = Mathf.Clamp(count, 1, def.stackLimit);

                float totalValue = thing.MarketValue * thing.stackCount;
                if (totalValue <= paidValue)
                {
                    thing.Destroy(DestroyMode.Vanish);
                    continue;
                }

                reward = thing;
                rewardValue = Mathf.CeilToInt(totalValue);
                return true;
            }

            return false;
        }

        private static bool IsValidRewardDef(ThingDef def, int paidValue)
        {
            if (def == null || def.category != ThingCategory.Item)
            {
                return false;
            }

            if (!MiaRewardWorker.IsItemAllowed(def))
            {
                return false;
            }

            if (def.tradeability == Tradeability.None || def.BaseMarketValue <= 0f || def.destroyOnDrop)
            {
                return false;
            }

            float maxPotentialValue = def.BaseMarketValue * Mathf.Max(1, def.stackLimit);
            return maxPotentialValue > paidValue;
        }

        private static bool TryMakeThing(ThingDef def, out Thing thing)
        {
            thing = null;
            if (def == null)
            {
                return false;
            }

            try
            {
                if (def.MadeFromStuff)
                {
                    List<ThingDef> allowedStuffs = GenStuff.AllowedStuffsFor(def)
                        .Where(s => s != null && MiaRewardWorker.IsItemAllowed(s))
                        .ToList();
                    if (allowedStuffs.Count == 0)
                    {
                        return false;
                    }

                    ThingDef stuff = allowedStuffs.RandomElementByWeight(s => Mathf.Max(0.1f, s.stuffProps?.commonality ?? 0.1f));
                    if (stuff == null)
                    {
                        return false;
                    }
                    thing = ThingMaker.MakeThing(def, stuff);
                }
                else
                {
                    thing = ThingMaker.MakeThing(def);
                }
            }
            catch
            {
                thing = null;
            }

            if (thing == null ||
                thing.def.tradeability == Tradeability.None ||
                thing.MarketValue <= 0f ||
                !MiaRewardWorker.IsItemAllowed(thing.def) ||
                (thing.Stuff != null && !MiaRewardWorker.IsItemAllowed(thing.Stuff)))
            {
                thing?.Destroy(DestroyMode.Vanish);
                return false;
            }

            return true;
        }

        private static int CountAvailableThing(Map map, ThingDef def)
        {
            if (map?.listerThings == null || def == null)
            {
                return 0;
            }

            int total = 0;
            List<Thing> things = map.listerThings.ThingsOfDef(def);
            for (int i = 0; i < things.Count; i++)
            {
                Thing thing = things[i];
                if (thing == null || thing.Destroyed || !thing.Spawned || thing.IsForbidden(Faction.OfPlayer))
                {
                    continue;
                }

                total += thing.stackCount;
            }

            return total;
        }

        private static bool TryConsumeThing(Map map, ThingDef def, int count)
        {
            if (count <= 0)
            {
                return true;
            }

            if (CountAvailableThing(map, def) < count)
            {
                return false;
            }

            int remaining = count;
            List<Thing> things = map.listerThings.ThingsOfDef(def)
                .Where(t => t != null && !t.Destroyed && t.Spawned && !t.IsForbidden(Faction.OfPlayer))
                .OrderByDescending(t => t.stackCount)
                .ToList();

            for (int i = 0; i < things.Count && remaining > 0; i++)
            {
                Thing thing = things[i];
                int take = Mathf.Min(remaining, thing.stackCount);
                Thing split = take == thing.stackCount ? thing : thing.SplitOff(take);
                split.Destroy(DestroyMode.Vanish);
                remaining -= take;
            }

            return remaining <= 0;
        }

        private static void ApplyIntellectualPenalty(Pawn talker)
        {
            SkillRecord intellectual = talker?.skills?.GetSkill(SkillDefOf.Intellectual);
            if (intellectual == null)
            {
                return;
            }

            int oldLevel = intellectual.Level;
            int newLevel = Mathf.Max(0, oldLevel - 1);
            if (newLevel >= oldLevel)
            {
                return;
            }

            intellectual.Level = newLevel;
            intellectual.xpSinceLastLevel = 0f;

            Messages.Message("Mia_Anime_Dora_Funding_IntellectDown".Translate(
                talker.LabelShort,
                oldLevel.ToString(),
                newLevel.ToString()), talker, MessageTypeDefOf.NegativeEvent);
        }

        private static Pawn ResolveTalker(Map map, Pawn catPawn, Pawn preferredTalker)
        {
            if (IsTalkerValid(preferredTalker, map, catPawn))
            {
                return preferredTalker;
            }

            return FindBestTalker(map, catPawn);
        }

        private static bool IsTalkerValid(Pawn pawn, Map map, Pawn catPawn)
        {
            if (pawn == null || map == null || catPawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map != map)
            {
                return false;
            }

            if (!pawn.RaceProps.Humanlike || pawn.Faction != Faction.OfPlayer)
            {
                return false;
            }

            return pawn.CanReach(catPawn, PathEndMode.Touch, Danger.Deadly);
        }

        private static Pawn FindBestTalker(Map map, Pawn catPawn)
        {
            if (map?.mapPawns?.FreeColonistsSpawned == null)
            {
                return null;
            }

            return map.mapPawns.FreeColonistsSpawned
                .Where(p => IsTalkerValid(p, map, catPawn))
                .OrderByDescending(p => p.GetStatValue(StatDefOf.TradePriceImprovement))
                .ThenByDescending(p => p.skills.GetSkill(SkillDefOf.Social).Level)
                .FirstOrDefault();
        }
    }
}

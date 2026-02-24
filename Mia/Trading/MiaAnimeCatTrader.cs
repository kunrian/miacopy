using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Mia
{
    public class MiaAnimeCatTrader : ITrader
    {
        private readonly Map map;
        private readonly Pawn catPawn;
        private readonly List<Thing> goods = new List<Thing>();
        private readonly TraderKindDef traderKind;
        private readonly int randomPriceFactorSeed;

        public TraderKindDef TraderKind => traderKind;
        public IEnumerable<Thing> Goods => goods;
        public int RandomPriceFactorSeed => randomPriceFactorSeed;
        public string TraderName => catPawn?.LabelShortCap ?? "Mia_Anime_Trade_CatName".Translate().Resolve();
        public bool CanTradeNow => map != null && catPawn != null && catPawn.Spawned && !catPawn.Dead && catPawn.Map == map;
        public float TradePriceImprovementOffsetForPlayer => 0f;
        public Faction Faction => catPawn?.Faction;
        public TradeCurrency TradeCurrency => TradeCurrency.Silver;

        public MiaAnimeCatTrader(Map map, Pawn catPawn)
        {
            this.map = map;
            this.catPawn = catPawn;
            traderKind = DefDatabase<TraderKindDef>.GetNamedSilentFail("Caravan_Outlander_BulkGoods")
                         ?? DefDatabase<TraderKindDef>.GetNamedSilentFail("Caravan_Neolithic_BulkGoods")
                         ?? DefDatabase<TraderKindDef>.AllDefsListForReading.FirstOrDefault();
            randomPriceFactorSeed = Gen.HashCombineInt(catPawn?.thingIDNumber ?? Rand.Int, 418947);
            GenerateStock();
        }

        public IEnumerable<Thing> ColonyThingsWillingToBuy(Pawn playerNegotiator)
        {
            if (map == null)
            {
                yield break;
            }

            HashSet<Thing> yielded = new HashSet<Thing>();

            foreach (Thing item in map.listerThings.AllThings)
            {
                if (item == null || item.def.category != ThingCategory.Item)
                {
                    continue;
                }
                if (!TradeUtility.PlayerSellableNow(item, this))
                {
                    continue;
                }
                if (item.Position.Fogged(map))
                {
                    continue;
                }
                if (!map.areaManager.Home[item.Position] && !item.IsInAnyStorage())
                {
                    continue;
                }
                if (!ReachableForTrade(item))
                {
                    continue;
                }
                if (yielded.Add(item))
                {
                    yield return item;
                }
            }

            foreach (Pawn pawn in TradeUtility.AllSellableColonyPawns(map, checkAcceptableTemperatureOfAnimals: false))
            {
                if (pawn == null || !pawn.Spawned)
                {
                    continue;
                }
                if (!ReachableForTrade(pawn))
                {
                    continue;
                }
                if (yielded.Add(pawn))
                {
                    yield return pawn;
                }
            }
        }

        public void GiveSoldThingToTrader(Thing toGive, int countToGive, Pawn playerNegotiator)
        {
            if (toGive == null || countToGive <= 0)
            {
                return;
            }

            Thing thing = toGive.SplitOff(countToGive);
            if (thing == null)
            {
                return;
            }

            thing.PreTraded(TradeAction.PlayerSells, playerNegotiator, this);
            Thing merge = TradeUtility.ThingFromStockToMergeWith(this, thing);
            if (merge != null)
            {
                if (!merge.TryAbsorbStack(thing, respectStackLimit: false))
                {
                    thing.Destroy();
                }
                return;
            }

            goods.Add(thing);
        }

        public void GiveSoldThingToPlayer(Thing toGive, int countToGive, Pawn playerNegotiator)
        {
            if (toGive == null || countToGive <= 0)
            {
                return;
            }

            Thing thing;
            if (countToGive >= toGive.stackCount)
            {
                thing = toGive;
                goods.Remove(toGive);
            }
            else
            {
                thing = toGive.SplitOff(countToGive);
            }

            if (thing == null)
            {
                return;
            }

            thing.PreTraded(TradeAction.PlayerBuys, playerNegotiator, this);
            if (map == null)
            {
                thing.Destroy();
                return;
            }

            IntVec3 dropCell = catPawn != null && catPawn.Spawned && catPawn.Map == map
                ? catPawn.Position
                : DropCellFinder.TradeDropSpot(map);
            GenPlace.TryPlaceThing(thing, dropCell, map, ThingPlaceMode.Near);
        }

        private void GenerateStock()
        {
            AddStock("Mia_Dorayaki", Rand.RangeInclusive(8, 18));
            AddStock("Silver", Rand.RangeInclusive(350, 900));

            string[] extras =
            {
                "Chocolate",
                "Pemmican",
                "MealSurvivalPack",
                "MedicineHerbal",
                "MedicineIndustrial",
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

            int extraTypes = Rand.RangeInclusive(3, 5);
            for (int i = 0; i < extraTypes; i++)
            {
                string defName = extras.RandomElement();
                AddStock(defName, Rand.RangeInclusive(2, 14));
            }
        }

        private void AddStock(string defName, int count)
        {
            if (count <= 0)
            {
                return;
            }

            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null || def.BaseMarketValue <= 0f || def.tradeability == Tradeability.None)
            {
                return;
            }

            Thing thing = ThingMaker.MakeThing(def);
            thing.stackCount = Mathf.Clamp(count, 1, def.stackLimit);
            goods.Add(thing);
        }

        private bool ReachableForTrade(Thing thing)
        {
            if (thing == null || map == null)
            {
                return false;
            }

            if (catPawn == null || !catPawn.Spawned || catPawn.Map != map)
            {
                return true;
            }

            Thing target = HaulAIUtility.IsInHaulableInventory(thing) ? thing.SpawnedParentOrMe : thing;
            if (target == null || target.MapHeld != map)
            {
                return false;
            }

            return map.reachability.CanReach(catPawn.Position, target, PathEndMode.Touch, TraverseMode.PassDoors, Danger.Some);
        }
    }
}


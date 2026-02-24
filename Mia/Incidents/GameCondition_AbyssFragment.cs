using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Mia
{
    public class GameCondition_AbyssFragment : GameCondition
    {
        private const int SpawnIntervalTicks = 6000;
        private const int MaxActiveEntities = 10;
        private const int SpawnRadius = 8;
        private const int MinEdgeDistance = 6;
        private const int MaxEdgeDistance = 18;

        private Thing fragment;
        private IntVec3 fragmentCell = IntVec3.Invalid;
        private int nextSpawnTick = -1;
        private bool letterSent;
        private bool endingEarly;
        private bool shardsDropped;
        private bool fragmentSpawned;
        private List<Pawn> spawnedEntities = new List<Pawn>();

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref fragment, "fragment");
            Scribe_Values.Look(ref fragmentCell, "fragmentCell");
            Scribe_Values.Look(ref nextSpawnTick, "nextSpawnTick", -1);
            Scribe_Values.Look(ref letterSent, "letterSent", false);
            Scribe_Values.Look(ref endingEarly, "endingEarly", false);
            Scribe_Values.Look(ref shardsDropped, "shardsDropped", false);
            Scribe_Values.Look(ref fragmentSpawned, "fragmentSpawned", false);
            Scribe_Collections.Look(ref spawnedEntities, "spawnedEntities", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                spawnedEntities ??= new List<Pawn>();
                spawnedEntities.RemoveAll(p => p == null || p.Destroyed || p.Dead);
            }
        }

        public override void Init()
        {
            base.Init();
            if (!ModsConfig.AnomalyActive || !MiaSettings.enableHorrorAnomaly)
            {
                EndEarly(false);
                return;
            }
            SpawnFragmentIfNeeded();
            SendLetterIfNeeded();
            if (fragment == null || fragment.Destroyed)
            {
                EndEarly(false);
                return;
            }
            if (nextSpawnTick < 0)
            {
                nextSpawnTick = Find.TickManager.TicksGame + Rand.RangeInclusive(1200, SpawnIntervalTicks);
            }
        }

        public override void End()
        {
            base.End();
            if (fragment != null && !fragment.Destroyed)
            {
                fragment.Destroy(DestroyMode.Vanish);
            }
            fragment = null;
        }

        public override void GameConditionTick()
        {
            base.GameConditionTick();
            Map map = SingleMap;
            if (map == null) return;

            if (fragment == null || fragment.Destroyed || !fragment.Spawned)
            {
                EndEarly(fragmentSpawned);
                return;
            }

            CleanupSpawnedEntities();

            int ticksNow = Find.TickManager.TicksGame;
            if (ticksNow < nextSpawnTick) return;
            nextSpawnTick = ticksNow + SpawnIntervalTicks;

            SpawnAnomalyEntities();
        }

        private void SpawnFragmentIfNeeded()
        {
            if (SingleMap == null) return;
            if (fragment != null && fragment.Spawned) return;

            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail("Mia_Horror_VoidFragment");
            if (def == null) return;

            if (!TryFindNearEdgeSpawnCell(def, out IntVec3 cell)) return;

            fragment = GenSpawn.Spawn(def, cell, SingleMap, WipeMode.Vanish);
            fragment.SetFaction(null);
            fragmentCell = cell;
            fragmentSpawned = true;

            FleckMaker.ThrowDustPuffThick(cell.ToVector3Shifted(), SingleMap, 3.2f, new Color(0.35f, 0.1f, 0.45f));
        }

        private bool TryFindNearEdgeSpawnCell(ThingDef def, out IntVec3 cell)
        {
            Map map = SingleMap;
            cell = IntVec3.Invalid;
            if (map == null || def == null) return false;

            bool Validator(IntVec3 c)
            {
                if (!c.InBounds(map) || c.Fogged(map)) return false;
                int edgeDist = Mathf.Min(c.x, c.z, map.Size.x - 1 - c.x, map.Size.z - 1 - c.z);
                if (edgeDist < MinEdgeDistance || edgeDist > MaxEdgeDistance) return false;
                return GenSpawn.CanSpawnAt(def, c, map, Rot4.North);
            }

            return CellFinder.TryFindRandomCell(map, Validator, out cell);
        }

        private void SpawnAnomalyEntities()
        {
            Map map = SingleMap;
            if (map == null || fragment == null || !fragment.Spawned) return;
            if (spawnedEntities.Count >= MaxActiveEntities) return;

            List<PawnKindDef> weightedKinds = BuildWeightedKinds();
            if (weightedKinds.Count == 0) return;

            Faction faction = GetEntitiesFaction();
            int colonists = map.mapPawns?.FreeColonistsCount ?? 0;
            int count = colonists >= 6 ? 2 : 1;
            if (colonists >= 10 && Rand.Value < 0.35f) count++;
            count = Mathf.Min(count, MaxActiveEntities - spawnedEntities.Count);

            for (int i = 0; i < count; i++)
            {
                PawnKindDef kind = weightedKinds.RandomElement();
                Pawn pawn = GenerateEntityPawn(kind, faction, map);
                if (pawn == null) continue;

                if (!TryFindSpawnCellNear(fragment.Position, map, out IntVec3 cell))
                {
                    pawn.Destroy();
                    continue;
                }
                GenSpawn.Spawn(pawn, cell, map);
                spawnedEntities.Add(pawn);
            }
        }

        private static List<PawnKindDef> BuildWeightedKinds()
        {
            var result = new List<PawnKindDef>();
            PawnKindDef swarmer = DefDatabase<PawnKindDef>.GetNamedSilentFail("ShamblerSwarmer");
            PawnKindDef soldier = DefDatabase<PawnKindDef>.GetNamedSilentFail("ShamblerSoldier");
            PawnKindDef gorehulk = DefDatabase<PawnKindDef>.GetNamedSilentFail("ShamblerGorehulk");

            if (swarmer != null) result.AddRange(Enumerable.Repeat(swarmer, 6));
            if (soldier != null) result.AddRange(Enumerable.Repeat(soldier, 3));
            if (gorehulk != null) result.Add(gorehulk);

            return result;
        }

        private static Pawn GenerateEntityPawn(PawnKindDef kind, Faction faction, Map map)
        {
            if (kind == null || map == null) return null;
            PawnGenerationRequest req = new PawnGenerationRequest(
                kind: kind,
                faction: faction,
                context: PawnGenerationContext.NonPlayer,
                tile: map.Tile,
                forceGenerateNewPawn: true,
                allowDead: false,
                allowDowned: true,
                canGeneratePawnRelations: false
            );
            return PawnGenerator.GeneratePawn(req);
        }

        private static Faction GetEntitiesFaction()
        {
            FactionDef entitiesDef = DefDatabase<FactionDef>.GetNamedSilentFail("Entities");
            if (entitiesDef == null) return null;
            return Find.FactionManager.FirstFactionOfDef(entitiesDef);
        }

        private static bool TryFindSpawnCellNear(IntVec3 origin, Map map, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map == null || !origin.IsValid) return false;

            bool Validator(IntVec3 c)
            {
                if (!c.InBounds(map) || c.Fogged(map)) return false;
                return c.Standable(map);
            }

            return CellFinder.TryFindRandomCellNear(origin, map, SpawnRadius, Validator, out cell);
        }

        private void CleanupSpawnedEntities()
        {
            if (spawnedEntities == null) return;
            for (int i = spawnedEntities.Count - 1; i >= 0; i--)
            {
                Pawn p = spawnedEntities[i];
                if (p == null || p.Destroyed || p.Dead)
                {
                    spawnedEntities.RemoveAt(i);
                }
            }
        }

        private LookTargets MapCenterLookTargets()
        {
            Map map = SingleMap;
            return map != null ? new LookTargets(new TargetInfo(map.Center, map)) : LookTargets.Invalid;
        }

        private void SendLetterIfNeeded()
        {
            if (letterSent || SingleMap == null) return;
            Find.LetterStack.ReceiveLetter(
                "Mia_Event_Horror_Abyss".Translate(),
                "Mia_Event_Horror_AbyssDesc".Translate(),
                LetterDefOf.NegativeEvent,
                fragment != null && fragment.Spawned ? new LookTargets(fragment) : MapCenterLookTargets());
            letterSent = true;
        }

        private void EndEarly(bool dropShards)
        {
            Map map = SingleMap;
            if (map == null) return;
            if (endingEarly) return;
            endingEarly = true;

            if (dropShards)
            {
                DropShards(map);
            }

            if (letterSent)
            {
                SendEndLetter();
            }
            string oldEndMessage = def?.endMessage;
            if (def != null) def.endMessage = null;
            End();
            map.gameConditionManager.OnConditionEnd(this);
            if (def != null) def.endMessage = oldEndMessage;
        }

        private void DropShards(Map map)
        {
            if (shardsDropped || map == null || !fragmentCell.IsValid) return;
            ThingDef shardDef = DefDatabase<ThingDef>.GetNamedSilentFail("Shard");
            if (shardDef == null) return;

            Thing shard = ThingMaker.MakeThing(shardDef);
            shard.stackCount = 3;
            GenPlace.TryPlaceThing(shard, fragmentCell, map, ThingPlaceMode.Near);
            shardsDropped = true;
        }

        private void SendEndLetter()
        {
            if (def == null || def.endMessage.NullOrEmpty()) return;
            string label = def.label.NullOrEmpty() ? "Mia_Event_Horror_Abyss".Translate() : def.label.CapitalizeFirst();
            Find.LetterStack.ReceiveLetter(label, def.endMessage, LetterDefOf.NeutralEvent, MapCenterLookTargets());
        }
    }
}

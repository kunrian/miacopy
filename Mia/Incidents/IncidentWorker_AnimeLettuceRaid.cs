using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Mia
{
    public class IncidentWorker_AnimeLettuceRaid : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null)
            {
                return false;
            }

            PawnKindDef kindDef = DefDatabase<PawnKindDef>.GetNamedSilentFail("Mia_Anime_LettuceGiant");
            if (kindDef == null)
            {
                return false;
            }

            Faction faction = GetRaidFaction();
            if (faction == null)
            {
                return false;
            }

            return CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map), map, 0f, out _);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null)
            {
                return false;
            }

            PawnKindDef kindDef = DefDatabase<PawnKindDef>.GetNamedSilentFail("Mia_Anime_LettuceGiant");
            if (kindDef == null)
            {
                return false;
            }

            Faction faction = GetRaidFaction();
            if (faction == null)
            {
                return false;
            }

            int spawnCount = CalculateSpawnCount(map, parms, kindDef);
            List<Pawn> spawned = new List<Pawn>();

            for (int i = 0; i < spawnCount; i++)
            {
                PawnGenerationRequest req = new PawnGenerationRequest(
                    kind: kindDef,
                    faction: faction,
                    context: PawnGenerationContext.NonPlayer,
                    tile: map.Tile,
                    forceGenerateNewPawn: true,
                    allowDead: false,
                    allowDowned: true,
                    canGeneratePawnRelations: false
                );

                Pawn pawn = PawnGenerator.GeneratePawn(req);
                if (pawn == null)
                {
                    continue;
                }

                if (!CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map), map, 0f, out IntVec3 spawnCell))
                {
                    pawn.Destroy();
                    continue;
                }

                GenSpawn.Spawn(pawn, spawnCell, map);
                spawned.Add(pawn);
            }

            if (spawned.Count == 0)
            {
                return false;
            }

            LordMaker.MakeNewLord(
                faction,
                new LordJob_AssaultColony(faction, canKidnap: false, canTimeoutOrFlee: false, sappers: true, useAvoidGridSmart: true, canSteal: false),
                map,
                spawned);

            return true;
        }

        private static int CalculateSpawnCount(Map map, IncidentParms parms, PawnKindDef kindDef)
        {
            float wealthRaidPoints = 0f;
            if (map != null)
            {
                IncidentParms wealthParms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, map);
                wealthRaidPoints = Mathf.Max(0f, wealthParms?.points ?? 0f);
            }
            if (wealthRaidPoints <= 0f)
            {
                wealthRaidPoints = Mathf.Max(0f, parms?.points ?? 0f);
            }

            float quarterPoints = wealthRaidPoints * 0.25f;
            float combatPower = Mathf.Max(1f, kindDef?.combatPower ?? 1f);
            int count = Mathf.CeilToInt(quarterPoints / combatPower);
            return Mathf.Max(1, count);
        }

        private static Faction GetRaidFaction()
        {
            FactionDef entitiesDef = DefDatabase<FactionDef>.GetNamedSilentFail("Entities");
            if (entitiesDef != null)
            {
                Faction entities = Find.FactionManager.FirstFactionOfDef(entitiesDef);
                if (entities != null && entities.HostileTo(Faction.OfPlayer))
                {
                    return entities;
                }
            }

            List<Faction> hostileFactions = new List<Faction>();
            IEnumerable<Faction> all = Find.FactionManager.AllFactionsVisible;
            foreach (Faction faction in all)
            {
                if (faction == null || faction.IsPlayer)
                {
                    continue;
                }

                if (faction.HostileTo(Faction.OfPlayer) && !faction.def.hidden)
                {
                    hostileFactions.Add(faction);
                }
            }

            return hostileFactions.RandomElementWithFallback();
        }
    }
}

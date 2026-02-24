using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Mia
{
    public class GameCondition_ObeliskArrival : GameCondition
    {
        private const int EffectInterval = 250;
        private const float LearnXpPerPulse = 120f;
        private const float VomitChance = 0.45f;
        private const float EffectRadius = 6.9f;

        private Thing obelisk;
        private IntVec3 obeliskCell = IntVec3.Invalid;
        private bool letterSent;
        private bool endingEarly;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref obelisk, "obelisk");
            Scribe_Values.Look(ref obeliskCell, "obeliskCell");
            Scribe_Values.Look(ref letterSent, "letterSent", false);
            Scribe_Values.Look(ref endingEarly, "endingEarly", false);
        }

        public override void Init()
        {
            base.Init();
            SpawnObeliskIfNeeded();
            SendLetterIfNeeded();
            if (obelisk == null || obelisk.Destroyed)
            {
                EndEarly();
            }
        }

        public override void End()
        {
            base.End();
            if (obelisk != null && !obelisk.Destroyed)
            {
                obelisk.Destroy(DestroyMode.Vanish);
            }
            obelisk = null;
        }

        public override void GameConditionTick()
        {
            base.GameConditionTick();

            Map map = SingleMap;
            if (map == null) return;
            if (obelisk == null || obelisk.Destroyed || !obelisk.Spawned)
            {
                EndEarly();
                return;
            }
            if (Find.TickManager.TicksGame % EffectInterval != 0) return;

            IReadOnlyList<Pawn> pawns = map.mapPawns?.AllPawnsSpawned;
            if (pawns == null || pawns.Count == 0) return;

            IntVec3 pos = obelisk.Position;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn p = pawns[i];
                if (p == null || p.Dead || p.Downed) continue;
                if (!p.RaceProps.Humanlike) continue;
                if (!p.Position.InHorDistOf(pos, EffectRadius)) continue;

                if (p.skills != null)
                {
                    p.skills.Learn(SkillDefOf.Intellectual, LearnXpPerPulse);
                }

                TryVomit(p);
            }
        }

        private void SpawnObeliskIfNeeded()
        {
            if (SingleMap == null) return;
            if (obelisk != null && obelisk.Spawned) return;

            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail("Mia_SciFi_Obelisk");
            if (def == null) return;

            if (!TryFindSpawnCell(def, out IntVec3 cell)) return;

            obelisk = GenSpawn.Spawn(def, cell, SingleMap, WipeMode.Vanish);
            obelisk.SetFaction(null);
            obeliskCell = cell;

            FleckMaker.ThrowDustPuffThick(cell.ToVector3Shifted(), SingleMap, 4.5f, new Color(0.7f, 0.7f, 0.75f));
        }

        private bool TryFindSpawnCell(ThingDef def, out IntVec3 cell)
        {
            Map map = SingleMap;
            cell = IntVec3.Invalid;
            if (map == null || def == null) return false;

            bool Validator(IntVec3 c)
            {
                if (!c.InBounds(map) || c.Fogged(map)) return false;
                return GenSpawn.CanSpawnAt(def, c, map, Rot4.North);
            }

            Area home = map.areaManager?.Home;
            if (home != null && home.TrueCount > 0)
            {
                for (int i = 0; i < 20; i++)
                {
                    IntVec3 center = home.ActiveCells.RandomElement();
                    if (CellFinder.TryFindRandomCellNear(center, map, 12, Validator, out cell))
                    {
                        return true;
                    }
                }
            }

            return CellFinder.TryFindRandomCell(map, Validator, out cell);
        }

        private void TryVomit(Pawn pawn)
        {
            if (pawn?.jobs == null) return;
            if (Rand.Value > VomitChance) return;

            JobDef vomitDef = DefDatabase<JobDef>.GetNamedSilentFail("Vomit");
            if (vomitDef == null) return;
            if (pawn.jobs.curJob?.def == vomitDef) return;

            Job job = JobMaker.MakeJob(vomitDef);
            job.count = 1;
            pawn.jobs.TryTakeOrderedJob(job);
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
                "Mia_Event_SciFi_ObeliskArrival".Translate(),
                "Mia_Event_SciFi_ObeliskArrivalDesc".Translate(),
                LetterDefOf.NeutralEvent,
                obelisk != null && obelisk.Spawned ? new LookTargets(obelisk) : MapCenterLookTargets());
            letterSent = true;
        }

        private void EndEarly()
        {
            Map map = SingleMap;
            if (map == null) return;
            if (endingEarly) return;
            endingEarly = true;
            SendEndLetter();
            string oldEndMessage = def?.endMessage;
            if (def != null) def.endMessage = null;
            End();
            map.gameConditionManager.OnConditionEnd(this);
            if (def != null) def.endMessage = oldEndMessage;
        }

        private void SendEndLetter()
        {
            if (def == null || def.endMessage.NullOrEmpty()) return;
            string label = def.label.NullOrEmpty() ? "Mia_Event_SciFi_ObeliskArrival".Translate() : def.label.CapitalizeFirst();
            Find.LetterStack.ReceiveLetter(label, def.endMessage, LetterDefOf.NeutralEvent, MapCenterLookTargets());
        }
    }
}

using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using UnityEngine;
namespace Mia
{
    public class JobDriver_CastHeavenlyPunishment : JobDriver
    {
        private const int CastTicks = 60; 
        private Mote magicCircleMote;
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            Toil cast = new Toil();
            cast.defaultCompleteMode = ToilCompleteMode.Delay;
            cast.defaultDuration = CastTicks;
            cast.tickAction = delegate
            {
                pawn.pather.StopDead();
                if (magicCircleMote == null || magicCircleMote.Destroyed)
                {
                    magicCircleMote = MoteMaker.MakeStaticMote(pawn.TrueCenter(), pawn.Map, ThingDef.Named("Mia_Mote_MagicCircle"));
                }
                if (magicCircleMote != null)
                {
                    magicCircleMote.Maintain();
                    magicCircleMote.exactRotation += 2f;
                }
            };
            cast.WithProgressBarToilDelay(TargetIndex.A);
            cast.AddFinishAction(delegate
            {
                if (ticksLeftThisToil <= 0)
                {
                    IntVec3 targetCell = job.targetA.Cell;
                    Verb_MiaMeteorShower.TriggerMeteorShower(targetCell, pawn.Map);
                    var weapon = pawn.equipment?.Primary;
                    if (weapon != null)
                    {
                        var comp = weapon.GetComp<CompMiaWeaponSkill>();
                        if (comp != null)
                        {
                            comp.lastUsedTick = Find.TickManager.TicksGame;
                        }
                    }
                }
            });
            yield return cast;
        }
    }
}

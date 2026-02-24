using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.Sound;
using UnityEngine;
namespace Mia
{
    public class JobDriver_CastAngryMeow : JobDriver
    {
        private const int CastTicks = 60; 
        private const float Radius = 10f;
        private Mote angryEmojiMote;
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
                if (angryEmojiMote == null || angryEmojiMote.Destroyed)
                {
                    angryEmojiMote = MoteMaker.MakeStaticMote(pawn.TrueCenter(), pawn.Map, ThingDef.Named("Mia_Mote_AngryEmoji"));
                }
                if (angryEmojiMote != null)
                {
                    angryEmojiMote.Maintain();
                    Vector3 pos = pawn.TrueCenter();
                    pos.y = Altitudes.AltitudeFor(AltitudeLayer.MoteOverhead);
                    angryEmojiMote.exactPosition = pos;
                }
            };
            cast.WithProgressBarToilDelay(TargetIndex.A);
            cast.AddFinishAction(delegate
            {
                if (ticksLeftThisToil <= 0)
                {
                    ApplyEffect();
                }
            });
            yield return cast;
        }
        private void ApplyEffect()
        {
            Map map = pawn.Map;
            if (map == null) return;
            ApplyKnockback(pawn, Radius);
            Hediff angryHediff = HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("Mia_AngryBuff"), pawn);
            pawn.health.AddHediff(angryHediff);
            SoundDef.Named("Pawn_Psychic_Shock").PlayOneShot(new TargetInfo(pawn.Position, map));
            var weapon = pawn.equipment?.Primary;
            if (weapon != null)
            {
                var comp = weapon.GetComp<CompMiaWeaponAngrySkill>();
                if (comp != null)
                {
                    comp.lastUsedTick = Find.TickManager.TicksGame;
                }
            }
            Messages.Message("Mia_Command_AngryMeow_Message".Translate(), pawn, MessageTypeDefOf.PositiveEvent);
        }
        private void ApplyKnockback(Pawn caster, float radius)
        {
            Map map = caster.Map;
            IntVec3 center = caster.Position;
            var targets = map.mapPawns.AllPawnsSpawned
                .Where(p => p != caster && p.Position.InHorDistOf(center, radius))
                .ToList();
            foreach (var t in targets)
            {
                Vector3 dir = (t.Position - center).ToVector3().normalized;
                if (dir == Vector3.zero) dir = Vector3.right;
                int pushDist = 8; 
                IntVec3 finalCell = t.Position;
                for (int i = 1; i <= pushDist; i++)
                {
                    IntVec3 checkCell = (t.Position.ToVector3() + dir * i).ToIntVec3();
                    if (checkCell.InBounds(map) && checkCell.Walkable(map) && !checkCell.Impassable(map))
                    {
                        finalCell = checkCell;
                    }
                    else
                    {
                        break;
                    }
                }
                if (finalCell != t.Position)
                {
                    PawnFlyer flyer = PawnFlyer.MakeFlyer(ThingDef.Named("PawnFlyer"), t, finalCell, null, null);
                    if (flyer != null)
                    {
                        GenSpawn.Spawn(flyer, t.Position, map);
                    }
                    else
                    {
                        t.Position = finalCell;
                        t.pather.StopDead();
                        t.Notify_Teleported();
                    }
                }
                t.stances.stunner.StunFor(180, caster);
            }
        }
    }
}

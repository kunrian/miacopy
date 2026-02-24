using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
namespace Mia
{
    public class CompMiaWeaponSkill : ThingComp
    {
        public int lastUsedTick = -999999;
        public const int CooldownTicks = 30000; 
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref lastUsedTick, "lastUsedTick", -999999);
        }
        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            Pawn pawn = null;
            if (parent.ParentHolder is Pawn_EquipmentTracker eq) pawn = eq.pawn;
            else if (parent.ParentHolder is Pawn p) pawn = p;
            if (pawn != null && pawn.IsColonistPlayerControlled && pawn.Drafted)
            {
                Command_Target command = new Command_Target();
                command.defaultLabel = "Mia_Command_HeavenlyPunishment_Label".Translate();
                command.defaultDesc = "Mia_Command_HeavenlyPunishment_Desc".Translate();
                command.icon = ContentFinder<Texture2D>.Get("Mia/UI/Skills/Attack", false) 
                              ?? ContentFinder<Texture2D>.Get("UI/Abilities/Meteor", false)
                              ?? Widgets.GetIconFor(ThingDefOf.MeteoriteIncoming);
                command.targetingParams = new TargetingParameters
                {
                    canTargetLocations = true,
                    canTargetPawns = true,
                    canTargetBuildings = true,
                    canTargetSelf = true
                };
                int ticksLeft = (lastUsedTick + CooldownTicks) - Find.TickManager.TicksGame;
                if (ticksLeft > 0)
                {
                    command.Disable("Mia_Command_HeavenlyPunishment_Cooldown".Translate(ticksLeft.ToStringTicksToPeriod()));
                }
                command.action = delegate (LocalTargetInfo target)
                {
                    Job castJob = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("Mia_Job_CastHeavenlyPunishment"), target);
                    pawn.jobs.TryTakeOrderedJob(castJob, JobTag.Misc);
                };
                yield return command;
            }
        }
    }
    public class CompProperties_MiaWeaponSkill : CompProperties
    {
        public CompProperties_MiaWeaponSkill()
        {
            this.compClass = typeof(CompMiaWeaponSkill);
        }
    }
}

using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
namespace Mia
{
    public class CompMiaWeaponAngrySkill : ThingComp
    {
        public int lastUsedTick = -999999;
        public const int CooldownTicks = 15000; 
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
                Command_Action command = new Command_Action();
                command.defaultLabel = "Mia_Command_AngryMeow_Label".Translate();
                command.defaultDesc = "Mia_Command_AngryMeow_Desc".Translate();
                command.icon = ContentFinder<Texture2D>.Get("Mia/UI/Skills/AngryMeow", false) 
                              ?? ContentFinder<Texture2D>.Get("UI/Abilities/AnimalWarcall", false);
                int ticksLeft = (lastUsedTick + CooldownTicks) - Find.TickManager.TicksGame;
                if (ticksLeft > 0)
                {
                    command.Disable("Mia_Command_AngryMeow_Cooldown".Translate(ticksLeft.ToStringTicksToPeriod()));
                }
                command.action = delegate ()
                {
                    Job castJob = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("Mia_Job_AngryMeow"), pawn.Position);
                    pawn.jobs.TryTakeOrderedJob(castJob, JobTag.Misc);
                };
                yield return command;
            }
        }
    }
    public class CompProperties_MiaWeaponAngrySkill : CompProperties
    {
        public CompProperties_MiaWeaponAngrySkill()
        {
            this.compClass = typeof(CompMiaWeaponAngrySkill);
        }
    }
}

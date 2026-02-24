using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;
namespace Mia
{
    public enum MiaWeaponMode
    {
        Normal,
        Angry,
        Calm
    }
    public class CompMiaWeaponModes : ThingComp
    {
        public MiaWeaponMode currentMode = MiaWeaponMode.Normal;
        private int lastShieldTick = -9999;
        private const int ShieldInterval = 1200; 
        private const int ShieldDuration = 300; 
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref currentMode, "currentMode", MiaWeaponMode.Normal);
            Scribe_Values.Look(ref lastShieldTick, "lastShieldTick", -9999);
        }
        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            Pawn pawn = GetPawn();
            if (pawn == null || !pawn.IsColonistPlayerControlled) yield break;
            Command_Action cycleMode = new Command_Action();
            switch (currentMode)
            {
                case MiaWeaponMode.Normal:
                    cycleMode.defaultLabel = "Mia_Mode_Normal_Label".Translate();
                    cycleMode.defaultDesc = "Mia_Mode_Normal_Desc".Translate() + "\n\n" + "Mia_Mode_Cycle_Hint".Translate();
                    cycleMode.icon = ContentFinder<Texture2D>.Get("Mia/UI/Modes/Normal", false) ?? ContentFinder<Texture2D>.Get("UI/Icons/Basic", false);
                    break;
                case MiaWeaponMode.Angry:
                    cycleMode.defaultLabel = "Mia_Mode_Angry_Label".Translate();
                    cycleMode.defaultDesc = "Mia_Mode_Angry_Desc".Translate() + "\n\n" + "Mia_Mode_Cycle_Hint".Translate();
                    cycleMode.icon = ContentFinder<Texture2D>.Get("Mia/UI/Modes/Angry", false) ?? ContentFinder<Texture2D>.Get("UI/Abilities/AnimalWarcall", false);
                    break;
                case MiaWeaponMode.Calm:
                    cycleMode.defaultLabel = "Mia_Mode_Calm_Label".Translate();
                    cycleMode.defaultDesc = "Mia_Mode_Calm_Desc".Translate() + "\n\n" + "Mia_Mode_Cycle_Hint".Translate();
                    cycleMode.icon = ContentFinder<Texture2D>.Get("Mia/UI/Modes/Calm", false) ?? ContentFinder<Texture2D>.Get("UI/Abilities/GuardianSkip", false);
                    break;
            }
            cycleMode.action = delegate
            {
                if (currentMode == MiaWeaponMode.Normal) currentMode = MiaWeaponMode.Angry;
                else if (currentMode == MiaWeaponMode.Angry) currentMode = MiaWeaponMode.Calm;
                else currentMode = MiaWeaponMode.Normal;
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
            };
            yield return cycleMode;
        }
        public override void CompTick()
        {
            base.CompTick();
            if (currentMode == MiaWeaponMode.Calm)
            {
                Pawn pawn = GetPawn();
                if (pawn != null && pawn.Spawned && !pawn.Dead && Find.TickManager.TicksGame - lastShieldTick >= ShieldInterval)
                {
                    DeployShield(pawn);
                    lastShieldTick = Find.TickManager.TicksGame;
                }
            }
        }
        private void DeployShield(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || !pawn.Spawned || pawn.Dead) return;
            if (pawn.InBed() || pawn.GetPosture() != PawnPosture.Standing) return;

            Thing shield = ThingMaker.MakeThing(ThingDef.Named("Mia_TemporaryShield"));
            if (!TryPlaceShieldNearPawn(shield, pawn))
            {
                shield.Destroy(DestroyMode.Vanish);
                return;
            }
            SoundDef.Named("Pawn_Psychic_Shock").PlayOneShot(new TargetInfo(pawn.Position, pawn.Map));
        }
        private static bool TryPlaceShieldNearPawn(Thing shield, Pawn pawn)
        {
            if (shield == null || pawn == null || pawn.Map == null || !pawn.Spawned) return false;
            if (!IsShieldCellSafe(pawn.Map, pawn.Position)) return GenPlace.TryPlaceThing(shield, pawn.Position, pawn.Map, ThingPlaceMode.Near);
            return GenPlace.TryPlaceThing(shield, pawn.Position, pawn.Map, ThingPlaceMode.Direct);
        }
        private static bool IsShieldCellSafe(Map map, IntVec3 cell)
        {
            if (map == null || !cell.InBounds(map) || !cell.Standable(map)) return false;
            List<Thing> things = map.thingGrid.ThingsListAt(cell);
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (t is Building && !t.Destroyed)
                {
                    return false;
                }
            }
            return true;
        }
        public void Notify_KilledEnemy(Pawn victim)
        {
            Pawn pawn = GetPawn();
            if (pawn == null) return;
            var interestComp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (interestComp == null) return;
            if (currentMode == MiaWeaponMode.Angry)
            {
                interestComp.AddInterest(1f, "Mia_InterestSource_KillAngry".Translate());
                RestoreRandomBodyPart(pawn);
            }
            else if (currentMode == MiaWeaponMode.Calm)
            {
                interestComp.AddInterest(-8f, "Mia_InterestSource_KillCalm".Translate());
            }
        }
        private void RestoreRandomBodyPart(Pawn pawn)
        {
            var missingPart = pawn.health.hediffSet.GetMissingPartsCommonAncestors().RandomElementWithFallback();
            if (missingPart != null)
            {
                pawn.health.RestorePart(missingPart.Part);
                Messages.Message("Mia_BodyPartRestored".Translate(pawn.LabelShort, missingPart.Part.Label), pawn, MessageTypeDefOf.PositiveEvent);
            }
        }
        private Pawn GetPawn()
        {
            if (parent.ParentHolder is Pawn_EquipmentTracker eq) return eq.pawn;
            if (parent.ParentHolder is Pawn p) return p;
            return null;
        }
    }
    public class CompProperties_MiaWeaponModes : CompProperties
    {
        public CompProperties_MiaWeaponModes()
        {
            this.compClass = typeof(CompMiaWeaponModes);
        }
    }
}

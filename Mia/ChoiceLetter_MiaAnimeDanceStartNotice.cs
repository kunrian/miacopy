using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Mia
{
    public class ChoiceLetter_MiaAnimeDanceStartNotice : ChoiceLetter
    {
        public Map map;
        public Pawn focusPawn;

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly)
                {
                    yield return Option_Close;
                    yield break;
                }

                if (focusPawn != null && focusPawn.Spawned && focusPawn.MapHeld != null && Option_JumpToLocation != null)
                {
                    yield return Option_JumpToLocation;
                }

                DiaOption ok = new DiaOption("OK".Translate());
                ok.action = delegate
                {
                    Find.LetterStack.RemoveLetter(this);
                };
                ok.resolveTree = true;
                yield return ok;
            }
        }

        public override void OpenLetter()
        {
            if (focusPawn != null && focusPawn.Spawned && focusPawn.Map != null)
            {
                CameraJumper.TryJumpAndSelect(focusPawn);
            }
            base.OpenLetter();
        }

        public override bool CanShowInLetterStack
        {
            get
            {
                if (!base.CanShowInLetterStack)
                {
                    return false;
                }
                if (map != null && !Find.Maps.Contains(map))
                {
                    return false;
                }
                return true;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref map, "map");
            Scribe_References.Look(ref focusPawn, "focusPawn");
            MiaLetterIdUtility.EnsureValidIdForLoad(this);
        }
    }
}

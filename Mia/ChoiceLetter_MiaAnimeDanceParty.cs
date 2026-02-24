using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Mia
{
    public class ChoiceLetter_MiaAnimeDanceParty : ChoiceLetter
    {
        public Map map;
        public Pawn rabbitPawn;

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly)
                {
                    yield return Option_Close;
                    yield break;
                }

                if (Option_JumpToLocation != null)
                {
                    yield return Option_JumpToLocation;
                }

                DiaOption cancel = new DiaOption("Cancel".Translate());
                cancel.action = delegate
                {
                    map?.GetComponent<MapComponent_MiaSetType>()?.CancelAnimeGreenLightDance(rabbitPawn);
                    Find.LetterStack.RemoveLetter(this);
                };
                cancel.resolveTree = true;
                yield return cancel;
            }
        }

        public override void OpenLetter()
        {
            if (rabbitPawn != null && rabbitPawn.Spawned && rabbitPawn.Map != null)
            {
                CameraJumper.TryJumpAndSelect(rabbitPawn);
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
                if (map == null || !Find.Maps.Contains(map))
                {
                    return false;
                }
                if (rabbitPawn != null && (rabbitPawn.Destroyed || rabbitPawn.Dead))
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
            Scribe_References.Look(ref rabbitPawn, "rabbitPawn");
            MiaLetterIdUtility.EnsureValidIdForLoad(this);
        }
    }
}

using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Mia
{
    public class ChoiceLetter_MiaAnimeCatTrade : ChoiceLetter
    {
        public Map map;
        public Pawn catPawn;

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

                yield return Option_Postpone;
            }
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

                if (catPawn != null && (catPawn.Destroyed || catPawn.Dead))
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
            Scribe_References.Look(ref catPawn, "catPawn");
            MiaLetterIdUtility.EnsureValidIdForLoad(this);
        }
    }
}

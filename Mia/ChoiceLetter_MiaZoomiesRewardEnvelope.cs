using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Mia
{
    public class ChoiceLetter_MiaZoomiesRewardEnvelope : ChoiceLetter
    {
        public Map map;
        public int forceOpenTick = -1; // Legacy save field, no longer used.

        public override bool CanDismissWithRightClick => false;

        public override bool ShouldAutomaticallyOpenLetter => false;

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly)
                {
                    yield return Option_Close;
                    yield break;
                }

                DiaOption openReward = new DiaOption("Mia_Letter_ZoomiesRewardEnvelope_Open".Translate());
                openReward.action = delegate
                {
                    GameComponent_MiaInterest comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
                    if (comp != null && comp.TryOpenZoomiesRewardChoiceDialog())
                    {
                        Find.LetterStack.RemoveLetter(this);
                    }
                };
                openReward.resolveTree = true;
                yield return openReward;

                yield return Option_Postpone;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref map, "map");
            Scribe_Values.Look(ref forceOpenTick, "forceOpenTick", -1);
            MiaLetterIdUtility.EnsureValidIdForLoad(this);
        }
    }
}

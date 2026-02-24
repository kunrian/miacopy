using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Mia
{
    public class GameCondition_Darkness : GameCondition
    {
        // Smooth fade in/out over 5000 ticks (approx 2 in-game hours)
        public override float SkyTargetLerpFactor(Map map)
        {
            return GameConditionUtility.LerpInOutValue(this, 5000f, 1f);
        }

        public override SkyTarget? SkyTarget(Map map)
        {
            // Dark gray instead of pure black, similar to Eclipse but slightly darker
            return new SkyTarget(0f, new SkyColorSet(new Color(0.1f, 0.1f, 0.1f), Color.white, new Color(0.22f, 0.22f, 0.22f), 1f), 1f, 0f);
        }
        
        public override int TransitionTicks => 5000;
    }
}

using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
namespace Mia
{
    public class MiaAvatarDef : Def
    {
        public PawnKindDef basePawnKind;
        public ThingDef raceDef;
        public Gender gender = Gender.Female;
        [MustTranslate] public string firstName;
        [MustTranslate] public string nickName;
        [MustTranslate] public string lastName;
        public Color skinColor = Color.white;
        public Color hairColor = Color.white;
        public HairDef forcedHair; 
        public List<SkillLevelSetting> skills = new List<SkillLevelSetting>();
        public int defaultSkillLevel = 0;
        public Passion defaultSkillPassion = Passion.None;
        public List<TraitSetting> forcedTraits = new List<TraitSetting>();
        public List<ThingDef> forcedApparel = new List<ThingDef>();
        public ThingDef forcedWeapon;
        public BackstoryDef childhood;
        public BackstoryDef adulthood;
        public class SkillLevelSetting
        {
            public SkillDef skill;
            public int level;
            public Passion passion = Passion.None;
        }
        public class TraitSetting
        {
            public TraitDef trait;
            public int degree = 0;
        }
        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var err in base.ConfigErrors()) yield return err;
            if (basePawnKind == null)
                yield return "MiaAvatarDef: basePawnKind is null! Needs a base PawnKindDef.";
            if (raceDef == null)
                yield return "MiaAvatarDef: raceDef is null! Needs a race ThingDef.";
            if (forcedWeapon == null)
                yield return "MiaAvatarDef: forcedWeapon is null! She needs a weapon.";
            if (childhood == null || adulthood == null)
                yield return "MiaAvatarDef: Backstories are missing.";
            if (forcedApparel.NullOrEmpty())
                yield return "MiaAvatarDef: forcedApparel is empty! She should at least wear her dress.";
            if (skills.NullOrEmpty())
                yield return "MiaAvatarDef: No skills configured.";
            if (forcedTraits.NullOrEmpty())
                yield return "MiaAvatarDef: No traits configured.";
        }
    }
}

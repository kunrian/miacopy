using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
namespace Mia
{
    public static class MiaAvatarSpawner
    {
        public static void SpawnMia(Map map, MiaAvatarDef def)
        {
            if (map == null || def == null) return;
            Faction playerFaction = Faction.OfPlayer;
            PawnGenerationRequest request = new PawnGenerationRequest(
                kind: def.basePawnKind,
                faction: playerFaction,
                context: PawnGenerationContext.NonPlayer,
                forceGenerateNewPawn: true,
                fixedGender: def.gender,
                fixedBiologicalAge: 21,
                fixedChronologicalAge: 21
            );
            Pawn pawn = PawnGenerator.GeneratePawn(request);
            int tries = 0;
            while (pawn.def != def.raceDef && tries < 50)
            {
                pawn.Destroy();
                pawn = PawnGenerator.GeneratePawn(request);
                tries++;
            }
            string firstName = "Mia_Avatar_FirstName".Translate();
            string nickName = "Mia_Avatar_NickName".Translate();
            string lastName = (pawn.Name as NameTriple)?.Last ?? "";
            pawn.Name = new NameTriple(firstName, nickName, lastName);
            if (def.childhood != null) pawn.story.Childhood = def.childhood;
            if (def.adulthood != null) pawn.story.Adulthood = def.adulthood;
            pawn.story.skinColorOverride = def.skinColor;
            pawn.story.HairColor = def.hairColor;
            if (def.forcedHair != null) pawn.story.hairDef = def.forcedHair;
            pawn.story.bodyType = BodyTypeDefOf.Female; 
            foreach (var sk in pawn.skills.skills)
            {
                sk.Level = def.defaultSkillLevel;
                sk.passion = def.defaultSkillPassion;
            }
            foreach (var skillSet in def.skills)
            {
                var sk = pawn.skills.GetSkill(skillSet.skill);
                if (sk != null)
                {
                    sk.Level = skillSet.level;
                    sk.passion = skillSet.passion;
                }
            }
            pawn.story.traits.allTraits.Clear();
            foreach (var traitSetting in def.forcedTraits)
            {
                pawn.story.traits.GainTrait(new Trait(traitSetting.trait, traitSetting.degree));
            }
            pawn.equipment.DestroyAllEquipment();
            pawn.apparel.DestroyAll();
            if (def.forcedWeapon != null)
            {
                ThingWithComps weapon = (ThingWithComps)ThingMaker.MakeThing(def.forcedWeapon);
                weapon.TryGetComp<CompBiocodable>()?.CodeFor(pawn);
                weapon.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Legendary, ArtGenerationContext.Colony);
                pawn.equipment.AddEquipment(weapon);
            }
            foreach (var appDef in def.forcedApparel)
            {
                Apparel app = (Apparel)ThingMaker.MakeThing(appDef);
                app.TryGetComp<CompBiocodable>()?.CodeFor(pawn);
                app.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Legendary, ArtGenerationContext.Colony);
                pawn.apparel.Wear(app, false);
            }
            ClearNegativeHealthStates(pawn);
            pawn.health.AddHediff(DefDatabase<HediffDef>.GetNamed("Mia_FastHealing"));
            GenSpawn.Spawn(pawn, DropCellFinder.TradeDropSpot(map), map);
            Find.LetterStack.ReceiveLetter("Mia_AvatarJoined_Label".Translate(), "Mia_AvatarJoined_Desc".Translate(), LetterDefOf.PositiveEvent, pawn);
        }

        private static void ClearNegativeHealthStates(Pawn pawn)
        {
            if (pawn?.health?.hediffSet?.hediffs == null) return;

            List<Hediff> badHediffs = pawn.health.hediffSet.hediffs
                .Where(h => h?.def != null && h.def.isBad)
                .ToList();

            for (int i = 0; i < badHediffs.Count; i++)
            {
                Hediff hediff = badHediffs[i];
                if (hediff == null || !pawn.health.hediffSet.hediffs.Contains(hediff)) continue;

                if (hediff is Hediff_MissingPart missingPart && missingPart.Part != null)
                {
                    pawn.health.RestorePart(missingPart.Part);
                    continue;
                }

                pawn.health.RemoveHediff(hediff);
            }
        }
    }
}

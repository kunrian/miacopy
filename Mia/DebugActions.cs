using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using LudeonTK;
namespace Mia
{
    public static class DebugActions
    {
        [DebugAction("Mia", "Set Interest: 0", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void SetInterest0()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.interestLevel = 0f;
                Messages.Message("Mia_Debug_InterestSet".Translate(0), MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Set Interest: 50", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void SetInterest50()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.interestLevel = 50f;
                Messages.Message("Mia_Debug_InterestSet".Translate(50), MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Set Interest: 100", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void SetInterest100()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.interestLevel = 100f;
                Messages.Message("Mia_Debug_InterestSet".Translate(100), MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Start Fury Mode", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void StartFury()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.StartFuryMode();
                Messages.Message("Mia_Debug_FuryStarted".Translate(), MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Start Crazy Mode", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void StartCrazy()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.StartCrazyMode();
                Messages.Message("Mia_Debug_CrazyStarted".Translate(), MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Spawn Mia Avatar (Tokens=5)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void SpawnMiaAvatar()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                if (comp.miaAvatarJoined)
                {
                    Messages.Message("Mia avatar already joined.", MessageTypeDefOf.RejectInput, false);
                    return;
                }
                comp.miaAvatarTokens = 5;
                comp.TriggerMiaAvatarJoin();
                Messages.Message("Mia avatar spawned via debug.", MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Set Status: Slacking", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void SetStatusSlacking()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.currentStatus = MiaStatusType.Slacking;
                comp.statusEndTick = Find.TickManager.TicksGame + 60000;
                Messages.Message("Mia Status Set: Slacking (24h)", MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Set Status: Tipsy", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void SetStatusTipsy()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.currentStatus = MiaStatusType.Tipsy;
                comp.statusEndTick = Find.TickManager.TicksGame + 60000;
                Messages.Message("Mia Status Set: Tipsy (24h)", MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Set Status: Excited", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void SetStatusExcited()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.currentStatus = MiaStatusType.Excited;
                comp.statusEndTick = Find.TickManager.TicksGame + 60000;
                Messages.Message("Mia Status Set: Excited (24h)", MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Set Status: Bored", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void SetStatusBored()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.currentStatus = MiaStatusType.Bored;
                comp.statusEndTick = Find.TickManager.TicksGame + 60000;
                Messages.Message("Mia Status Set: Bored (24h)", MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Set Status: Generous", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void SetStatusGenerous()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.currentStatus = MiaStatusType.Generous;
                comp.statusEndTick = Find.TickManager.TicksGame + 60000;
                Messages.Message("Mia Status Set: Generous (24h)", MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Set Status: Sleepy", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void SetStatusSleepy()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.currentStatus = MiaStatusType.Sleepy;
                comp.statusEndTick = Find.TickManager.TicksGame + 60000;
                Messages.Message("Mia Status Set: Sleepy (24h)", MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Set Status: None", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void SetStatusNone()
        {
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp != null)
            {
                comp.currentStatus = MiaStatusType.None;
                comp.statusEndTick = 0;
                Messages.Message("Mia Status Cleared", MessageTypeDefOf.TaskCompletion, false);
            }
        }
        [DebugAction("Mia", "Trigger Set Event (List)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void TriggerSetEventList()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            var setComp = Find.CurrentMap?.GetComponent<MapComponent_MiaSetType>();
            
            if (setComp == null) return;

            // Standard
            options.Add(new FloatMenuOption("Standard: Fire Fading", () =>
            {
                var parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.Misc, Find.CurrentMap);
                IncidentDef.Named("Mia_Incident_FireFading").Worker.TryExecute(parms);
            }));
            options.Add(new FloatMenuOption("Standard: Utopia", () =>
            {
                var parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.Misc, Find.CurrentMap);
                IncidentDef.Named("Mia_Incident_Utopia").Worker.TryExecute(parms);
            }));
            options.Add(new FloatMenuOption("Standard: Harvest Festival", () =>
            {
                setComp.DebugTriggerStandardHarvestFestival();
            }));
            options.Add(new FloatMenuOption("Standard: Mia's Gift", () =>
            {
                setComp.DebugTriggerStandardGift();
            }));
            options.Add(new FloatMenuOption("Standard: Wildlife Migration", () =>
            {
                setComp.DebugTriggerStandardMigration();
            }));

            // Action
            options.Add(new FloatMenuOption("Action: Training Range", () =>
            {
                setComp.DebugTriggerActionTraining();
            }));
            options.Add(new FloatMenuOption("Action: Action Scene", () =>
            {
                setComp.DebugTriggerActionThreat();
            }));
            options.Add(new FloatMenuOption("Action: High Noon", () =>
            {
                setComp.DebugTriggerActionHighNoon();
            }));
            options.Add(new FloatMenuOption("Action: Not Yet", () =>
            {
                setComp.DebugTriggerActionNotYet();
            }));
            options.Add(new FloatMenuOption("Action: Art Is Explosion", () =>
            {
                setComp.DebugTriggerActionArtExplosion();
            }));
            options.Add(new FloatMenuOption("Action: Bullet Time", () =>
            {
                setComp.DebugTriggerActionBulletTime();
            }));
            options.Add(new FloatMenuOption("Action: Family Hero", () =>
            {
                setComp.DebugTriggerActionFamilyHero();
            }));
            options.Add(new FloatMenuOption("Action: 1SHOT", () =>
            {
                setComp.DebugTriggerActionOneShot();
            }));

            // Horror
            options.Add(new FloatMenuOption("Horror: Ghost Story", () =>
            {
                setComp.DebugTriggerHorrorMentalBreak();
            }));
            options.Add(new FloatMenuOption("Horror: Eerie Mist", () =>
            {
                setComp.DebugTriggerHorrorMist();
            }));
            options.Add(new FloatMenuOption("Horror: Who's There?", () =>
            {
                setComp.DebugTriggerHorrorWhosThere();
            }));
            options.Add(new FloatMenuOption("Horror: Flesh Mutation", () =>
            {
                setComp.DebugTriggerHorrorFleshMutation();
            }));
            options.Add(new FloatMenuOption("Horror: From the Abyss", () =>
            {
                setComp.DebugTriggerHorrorAbyss();
            }));
            options.Add(new FloatMenuOption("Horror: Night of the Dead", () =>
            {
                setComp.DebugTriggerHorrorNightOfDead();
            }));

            // Romance
            options.Add(new FloatMenuOption("Romance: Love Letter", () =>
            {
                setComp.DebugTriggerRomanceLoveLetter();
            }));
            options.Add(new FloatMenuOption("Romance: Drama", () =>
            {
                setComp.DebugTriggerRomanceBreakup();
            }));
            options.Add(new FloatMenuOption("Romance: Inspiration Burst", () =>
            {
                setComp.DebugTriggerRomanceInspiration();
            }));
            options.Add(new FloatMenuOption("Romance: Rain Song", () =>
            {
                setComp.DebugTriggerRomanceRainSong();
            }));
            options.Add(new FloatMenuOption("Romance: Lantern Festival", () =>
            {
                setComp.DebugTriggerRomanceLanternFestival();
            }));
            options.Add(new FloatMenuOption("Romance: Truth or Dare", () =>
            {
                setComp.DebugTriggerRomanceTruthOrDare();
            }));

            // SciFi
            options.Add(new FloatMenuOption("SciFi: Mechanoid Raid", () =>
            {
                setComp.DebugTriggerSciFiThreat();
            }));
            options.Add(new FloatMenuOption("SciFi: Ship Wreckage", () =>
            {
                setComp.DebugTriggerSciFiWreck();
            }));
            options.Add(new FloatMenuOption("SciFi: Terrazine Eruption", () =>
            {
                setComp.DebugTriggerSciFiTerrazine();
            }));
            options.Add(new FloatMenuOption("SciFi: Psychic Storm", () =>
            {
                setComp.DebugTriggerSciFiPsychicStorm();
            }));
            options.Add(new FloatMenuOption("SciFi: Dyson Sphere Eclipse", () =>
            {
                setComp.DebugTriggerSciFiDysonEclipse();
            }));
            options.Add(new FloatMenuOption("SciFi: Obelisk Arrival", () =>
            {
                setComp.DebugTriggerSciFiObeliskArrival();
            }));

            // Story
            options.Add(new FloatMenuOption("Story: Mysterious Cat", () =>
            {
                setComp.DebugTriggerAnimeDoraCat();
            }));
            options.Add(new FloatMenuOption("Story: Attack of the Lettuce Giants", () =>
            {
                setComp.DebugTriggerAnimeLettuceRaid();
            }));
            options.Add(new FloatMenuOption("Story: Green Light Dance", () =>
            {
                setComp.DebugTriggerAnimeGreenLightDance();
            }));
            options.Add(new FloatMenuOption("Story: Smell of Meat!", () =>
            {
                setComp.DebugTriggerStoryFoodPirate();
            }));
            options.Add(new FloatMenuOption("Story: Journey to the West", () =>
            {
                setComp.DebugTriggerAnimeJourneyWest();
            }));
            options.Add(new FloatMenuOption("Comedy: Pain Sphere...?", () =>
            {
                setComp.DebugTriggerComedyPainSphere();
            }));
            options.Add(new FloatMenuOption("Comedy: Slippery!", () =>
            {
                setComp.DebugTriggerComedySlip();
            }));
            options.Add(new FloatMenuOption("Comedy: Toe Stub", () =>
            {
                setComp.DebugTriggerComedyToeStub();
            }));
            options.Add(new FloatMenuOption("Comedy: Iron Chef", () =>
            {
                setComp.DebugTriggerComedyIronChef();
            }));
            options.Add(new FloatMenuOption("Comedy: Cupid Night", () =>
            {
                setComp.DebugTriggerComedyCupidNight();
            }));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        [DebugAction("Mia", "Story: Trigger Mysterious Cat", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugTriggerAnimeDoraCat()
        {
            var setComp = Find.CurrentMap?.GetComponent<MapComponent_MiaSetType>();
            if (setComp == null)
            {
                Messages.Message("Mia_Debug_NoMapComponent".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            setComp.DebugTriggerAnimeDoraCat();
        }

        [DebugAction("Mia", "Story: Trigger Lettuce Giant Raid", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugTriggerAnimeLettuceRaid()
        {
            var setComp = Find.CurrentMap?.GetComponent<MapComponent_MiaSetType>();
            if (setComp == null)
            {
                Messages.Message("Mia_Debug_NoMapComponent".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            setComp.DebugTriggerAnimeLettuceRaid();
        }
        [DebugAction("Mia", "Story: Trigger Green Light Dance", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugTriggerAnimeGreenLightDance()
        {
            var setComp = Find.CurrentMap?.GetComponent<MapComponent_MiaSetType>();
            if (setComp == null)
            {
                Messages.Message("Mia_Debug_NoMapComponent".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            setComp.DebugTriggerAnimeGreenLightDance();
        }
        [DebugAction("Mia", "Story: Trigger Journey to the West", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugTriggerAnimeJourneyWest()
        {
            var setComp = Find.CurrentMap?.GetComponent<MapComponent_MiaSetType>();
            if (setComp == null)
            {
                Messages.Message("Mia_Debug_NoMapComponent".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            setComp.DebugTriggerAnimeJourneyWest();
        }

        [DebugAction("Mia", "Comedy: Trigger Pain Sphere", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugTriggerComedyPainSphere()
        {
            var setComp = Find.CurrentMap?.GetComponent<MapComponent_MiaSetType>();
            if (setComp == null)
            {
                Messages.Message("Mia_Debug_NoMapComponent".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            setComp.DebugTriggerComedyPainSphere();
        }
        [DebugAction("Mia", "Comedy: Trigger Slippery", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugTriggerComedySlip()
        {
            var setComp = Find.CurrentMap?.GetComponent<MapComponent_MiaSetType>();
            if (setComp == null)
            {
                Messages.Message("Mia_Debug_NoMapComponent".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            setComp.DebugTriggerComedySlip();
        }
        [DebugAction("Mia", "Comedy: Trigger Toe Stub", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugTriggerComedyToeStub()
        {
            var setComp = Find.CurrentMap?.GetComponent<MapComponent_MiaSetType>();
            if (setComp == null)
            {
                Messages.Message("Mia_Debug_NoMapComponent".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            setComp.DebugTriggerComedyToeStub();
        }
        [DebugAction("Mia", "Comedy: Trigger Iron Chef", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugTriggerComedyIronChef()
        {
            var setComp = Find.CurrentMap?.GetComponent<MapComponent_MiaSetType>();
            if (setComp == null)
            {
                Messages.Message("Mia_Debug_NoMapComponent".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            setComp.DebugTriggerComedyIronChef();
        }
        [DebugAction("Mia", "Comedy: Trigger Cupid Night", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugTriggerComedyCupidNight()
        {
            var setComp = Find.CurrentMap?.GetComponent<MapComponent_MiaSetType>();
            if (setComp == null)
            {
                Messages.Message("Mia_Debug_NoMapComponent".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            setComp.DebugTriggerComedyCupidNight();
        }
        [DebugAction("Mia", "Story: Trigger Smell of Meat", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugTriggerStoryFoodPirate()
        {
            var setComp = Find.CurrentMap?.GetComponent<MapComponent_MiaSetType>();
            if (setComp == null)
            {
                Messages.Message("Mia_Debug_NoMapComponent".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            setComp.DebugTriggerStoryFoodPirate();
        }

        [DebugAction("Mia", "Kidnap Return: Miracle (Favored)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugKidnapReturnMiracleZh()
        {
            if (!TryGetKidnapDebugContext(out GameComponent_MiaInterest comp, out Pawn pawn)) return;
            comp.DebugKidnapPawn(pawn, true);
            comp.DebugReturnPawn(pawn, GameComponent_MiaInterest.KidnapReturnType.Miracle);
            Messages.Message($"Triggered miracle return: {pawn.LabelShort}", MessageTypeDefOf.TaskCompletion, false);
        }

        [DebugAction("Mia", "Kidnap Return: Guided Escape", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugKidnapReturnGuidedEscapeZh()
        {
            if (!TryGetKidnapDebugContext(out GameComponent_MiaInterest comp, out Pawn pawn)) return;
            comp.DebugKidnapPawn(pawn, false);
            comp.DebugReturnPawn(pawn, GameComponent_MiaInterest.KidnapReturnType.GuidedEscape);
            Messages.Message($"Triggered guided escape: {pawn.LabelShort}", MessageTypeDefOf.TaskCompletion, false);
        }

        [DebugAction("Mia", "Kidnap Return: Transaction Ransom", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugKidnapReturnTransactionRansomZh()
        {
            if (!TryGetKidnapDebugContext(out GameComponent_MiaInterest comp, out Pawn pawn)) return;
            comp.DebugKidnapPawn(pawn, false);
            comp.DebugReturnPawn(pawn, GameComponent_MiaInterest.KidnapReturnType.TransactionRansom);
            Messages.Message($"Triggered transaction ransom return: {pawn.LabelShort}", MessageTypeDefOf.TaskCompletion, false);
        }

        [DebugAction("Mia", "Kidnap Return: Transaction Flesh", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
        public static void DebugKidnapReturnTransactionFleshZh()
        {
            if (!TryGetKidnapDebugContext(out GameComponent_MiaInterest comp, out Pawn pawn)) return;
            comp.DebugKidnapPawn(pawn, false);
            comp.DebugReturnPawn(pawn, GameComponent_MiaInterest.KidnapReturnType.TransactionFlesh);
            Messages.Message($"Triggered transaction flesh return: {pawn.LabelShort}", MessageTypeDefOf.TaskCompletion, false);
        }

        private static bool TryGetKidnapDebugContext(out GameComponent_MiaInterest comp, out Pawn pawn)
        {
            comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            pawn = ResolveDebugColonist();
            if (comp != null && pawn != null)
            {
                return true;
            }

            if (comp == null)
            {
                Messages.Message("Mia_Debug_NoMiaComponent".Translate(), MessageTypeDefOf.RejectInput, false);
            }
            else
            {
                Messages.Message("Mia_Debug_NoValidColonist".Translate(), MessageTypeDefOf.RejectInput, false);
            }
            return false;
        }

        private static Pawn ResolveDebugColonist()
        {
            Pawn selectedPawn = Find.Selector?.SingleSelectedThing as Pawn;
            if (IsDebugColonistCandidate(selectedPawn))
            {
                return selectedPawn;
            }

            Map map = Find.AnyPlayerHomeMap;
            if (map?.mapPawns?.FreeColonistsSpawned != null)
            {
                Pawn spawnedPawn = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(IsDebugColonistCandidate);
                if (spawnedPawn != null)
                {
                    return spawnedPawn;
                }
            }

            List<Pawn> colonyPawns = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists;
            if (colonyPawns != null)
            {
                Pawn pawn = colonyPawns.FirstOrDefault(IsDebugColonistCandidate);
                if (pawn != null)
                {
                    return pawn;
                }
            }

            return null;
        }

        private static bool IsDebugColonistCandidate(Pawn pawn)
        {
            return pawn != null && pawn.Faction == Faction.OfPlayer && pawn.RaceProps?.Humanlike == true;
        }

    }
}


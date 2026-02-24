using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;
namespace Mia
{
    public class Dialog_AssignPersona : Window
    {
        private Pawn pawn;
        private GameComponent_MiaInterest comp;
        private Vector2 scrollPosition;
        public override Vector2 InitialSize => new Vector2(600f, 700f);
        public Dialog_AssignPersona(Pawn pawn)
        {
            this.pawn = pawn;
            this.comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            this.doCloseX = true;
            this.forcePause = true;
            this.absorbInputAroundWindow = true;
        }
        public override void DoWindowContents(Rect inRect)
        {
            Rect titleRect = new Rect(inRect.x, inRect.y, inRect.width, 40f);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(titleRect, "Mia_Persona_AssignTitle".Translate(pawn.LabelShort));
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            Widgets.DrawLineHorizontal(inRect.x, titleRect.yMax + 5f, inRect.width);
            Rect outRect = new Rect(inRect.x, titleRect.yMax + 15f, inRect.width, inRect.height - titleRect.height - 20f);
            var currentPersona = comp.GetPersona(pawn);
            List<MiaPersonaDef> availablePersonas = new List<MiaPersonaDef>();
            foreach (var def in DefDatabase<MiaPersonaDef>.AllDefs)
            {
                if (def != currentPersona)
                {
                    availablePersonas.Add(def);
                }
            }
            float viewHeight = 0f;
            if (currentPersona != null)
            {
                viewHeight += 30f; 
                viewHeight += 5f;  
                viewHeight += 100f; 
                viewHeight += 20f; 
                viewHeight += 12f; 
                viewHeight += 10f; 
            }
            viewHeight += 30f; 
            viewHeight += 5f; 
            viewHeight += availablePersonas.Count * 110f; 
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, viewHeight);
            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);
            Listing_Standard list = new Listing_Standard();
            list.Begin(viewRect);
            if (currentPersona != null)
            {
                list.Label("Mia_Persona_Current".Translate());
                list.Gap(5f);
                DrawPersonaCard(list, currentPersona, true);
                list.Gap(20f);
                list.GapLine();
                list.Gap(10f);
            }
            list.Label("Mia_Persona_Available".Translate());
            list.Gap(5f);
            foreach (var def in availablePersonas)
            {
                DrawPersonaCard(list, def, false);
                list.Gap(10f);
            }
            list.End();
            Widgets.EndScrollView();
        }
        private void DrawPersonaCard(Listing_Standard list, MiaPersonaDef def, bool isCurrent)
        {
            float height = 100f;
            Rect cardRect = list.GetRect(height);
            Widgets.DrawOptionBackground(cardRect, isCurrent);
            if (Mouse.IsOver(cardRect))
            {
                Widgets.DrawHighlight(cardRect);
            }
            float padding = 10f;
            Rect iconRect = new Rect(cardRect.x + padding, cardRect.y + padding, height - 2 * padding, height - 2 * padding);
            if (def.Icon != null && def.Icon != BaseContent.BadTex)
            {
                Widgets.DrawTextureFitted(iconRect, def.Icon, 1f);
            }
            else
            {
                Widgets.DrawTextureFitted(iconRect, BaseContent.BadTex, 1f); 
            }
            float textLeft = iconRect.xMax + padding;
            float textWidth = cardRect.width - textLeft - 120f; 
            Rect textRect = new Rect(textLeft, cardRect.y + padding, textWidth, height - 2 * padding);
            Rect titleRect = new Rect(textRect.x, textRect.y, textRect.width, 30f);
            Text.Font = GameFont.Medium;
            if (isCurrent) GUI.color = Color.yellow;
            Widgets.Label(titleRect, def.LabelCap);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Rect descRect = new Rect(textRect.x, titleRect.yMax, textRect.width, textRect.height - titleRect.height);
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.8f, 0.8f, 0.8f);
            Pawn owner = comp.GetPersonaOwner(def);
            string description = def.description;
            if (owner != null)
            {
                string roleLabel = owner.IsSlaveOfColony ? "Mia_Persona_Role_Slave".Translate() : "Mia_Persona_Role_Colonist".Translate();
                description += "\n" + "Mia_Persona_AssignedTo".Translate(owner.LabelShort, roleLabel);
            }
            Widgets.Label(descRect, description);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Rect btnRect = new Rect(cardRect.xMax - 110f, cardRect.y + (height - 30f) / 2f, 100f, 30f);
            if (isCurrent)
            {
                if (Widgets.ButtonText(btnRect, "Mia_Persona_Remove".Translate()))
                {
                    comp.RemovePersona(pawn);
                    Close();
                }
            }
            else
            {
                bool assignedToOther = owner != null && owner != pawn;
                bool prevEnabled = GUI.enabled;
                GUI.enabled = !assignedToOther;
                string label = assignedToOther ? "Mia_Persona_Assigned".Translate() : "Mia_Persona_Assign".Translate();
                if (Widgets.ButtonText(btnRect, label))
                {
                    comp.AssignPersona(pawn, def);
                    Close();
                }
                GUI.enabled = prevEnabled;
            }
            if (Widgets.ButtonInvisible(cardRect))
            {
                if (isCurrent)
                {
                }
                else
                {
                    if (owner == null || owner == pawn)
                    {
                        comp.AssignPersona(pawn, def);
                        Close();
                    }
                }
            }
        }
    }
}

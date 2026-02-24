using UnityEngine;
using Verse;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
namespace Mia
{
    public class Dialog_IncidentConfig : Window
    {
        private Vector2 scrollPosition;
        private string searchString = "";
        private List<IncidentDef> allIncidents;
        private List<IncidentDef> filteredIncidents;
        public override Vector2 InitialSize => new Vector2(800f, 600f);
        public Dialog_IncidentConfig()
        {
            doCloseX = true;
            forcePause = true;
            absorbInputAroundWindow = true;
            allIncidents = DefDatabase<IncidentDef>.AllDefs.OrderBy(d => d.label).ToList();
            filteredIncidents = allIncidents;
        }
        public override void DoWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);
            Text.Font = GameFont.Medium;
            listing.Label("Mia_Settings_IncidentConfigTitle".Translate());
            Text.Font = GameFont.Small;
            listing.Gap();
            string newSearch = listing.TextEntry(searchString);
            if (newSearch != searchString)
            {
                searchString = newSearch;
                FilterIncidents();
            }
            listing.Gap();
            if (listing.ButtonText("Enable All"))
            {
                MiaSettings.disabledIncidents.Clear();
            }
            listing.Gap();
            float listHeight = listing.CurHeight;
            Rect listRect = new Rect(0f, listHeight, inRect.width, inRect.height - listHeight - 40f);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, filteredIncidents.Count * 24f);
            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);
            Rect rowRect = new Rect(0f, 0f, viewRect.width, 24f);
            for (int i = 0; i < filteredIncidents.Count; i++)
            {
                IncidentDef def = filteredIncidents[i];
                bool disabled = MiaSettings.disabledIncidents.Contains(def.defName);
                bool active = !disabled;
                bool originalActive = active;
                string label = def.LabelCap;
                if (string.IsNullOrEmpty(label)) label = def.defName;
                string source = "Core";
                if (def.modContentPack != null)
                {
                    source = def.modContentPack.Name;
                }
                label += $" ({source})";
                Widgets.CheckboxLabeled(rowRect, label, ref active);
                if (active != originalActive)
                {
                    if (active)
                    {
                        if (MiaSettings.disabledIncidents.Contains(def.defName))
                        {
                            MiaSettings.disabledIncidents.Remove(def.defName);
                        }
                    }
                    else
                    {
                        if (!MiaSettings.disabledIncidents.Contains(def.defName))
                        {
                            MiaSettings.disabledIncidents.Add(def.defName);
                        }
                    }
                }
                rowRect.y += 24f;
            }
            Widgets.EndScrollView();
            listing.End();
            Rect closeRect = new Rect(inRect.width / 2f - 60f, inRect.height - 35f, 120f, 30f);
            if (Widgets.ButtonText(closeRect, "Close".Translate()))
            {
                Close();
            }
        }
        private void FilterIncidents()
        {
            if (string.IsNullOrEmpty(searchString))
            {
                filteredIncidents = allIncidents;
                return;
            }
            filteredIncidents = allIncidents.Where(d => 
                (d.label != null && d.label.IndexOf(searchString, System.StringComparison.OrdinalIgnoreCase) >= 0) ||
                d.defName.IndexOf(searchString, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                (d.modContentPack != null && d.modContentPack.Name.IndexOf(searchString, System.StringComparison.OrdinalIgnoreCase) >= 0)
            ).ToList();
        }
    }
}

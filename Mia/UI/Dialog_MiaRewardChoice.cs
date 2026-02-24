﻿﻿﻿﻿using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;
namespace Mia
{
    public class Dialog_MiaRewardChoice : Window
    {
        private List<MiaRewardOption> options;
        private int selectedIndex = -1;
        private bool refreshUsed = false;
        public override Vector2 InitialSize => new Vector2(650f, 360f);
        public Dialog_MiaRewardChoice(List<MiaRewardOption> options)
        {
            this.options = options;
            this.forcePause = true;
            this.closeOnClickedOutside = false;
            this.absorbInputAroundWindow = true;
            this.preventCameraMotion = true;
            this.doCloseX = false;
            this.doCloseButton = false;
        }
        public override void DoWindowContents(Rect inRect)
        {
            if (options == null || options.Count < 2) 
            {
                Close();
                return;
            }
            float buttonHeight = 40f;
            float hintHeight = 24f;
            float optionsHeight = inRect.height - buttonHeight - hintHeight - 10f;
            float gap = 20f;
            float btnWidth = (inRect.width - gap) / 2;
            Rect rectLeft = new Rect(0, 0, btnWidth, optionsHeight);
            Rect rectRight = new Rect(btnWidth + gap, 0, btnWidth, optionsHeight);
            DrawOption(rectLeft, options[0], 0);
            DrawOption(rectRight, options[1], 1);

            float bottomGap = 12f;
            float singleButtonWidth = 170f;
            float totalWidth = singleButtonWidth * 3f + bottomGap * 2f;
            float startX = (inRect.width - totalWidth) / 2f;
            float buttonsY = inRect.height - buttonHeight;
            Rect hintRect = new Rect(0f, buttonsY - hintHeight, inRect.width, hintHeight);
            Rect confirmRect = new Rect(startX, buttonsY, singleButtonWidth, buttonHeight);
            Rect refreshRect = new Rect(startX + singleButtonWidth + bottomGap, buttonsY, singleButtonWidth, buttonHeight);
            Rect skipRect = new Rect(startX + (singleButtonWidth + bottomGap) * 2f, buttonsY, singleButtonWidth, buttonHeight);

            if (selectedIndex == -1)
            {
                GUI.color = Color.gray;
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(hintRect, "Mia_Reward_SelectFirst".Translate());
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }

            if (Widgets.ButtonText(confirmRect, "Mia_Reward_Confirm".Translate(), true, true, selectedIndex != -1))
            {
                if (selectedIndex != -1)
                {
                    options[selectedIndex].worker?.Invoke();
                    Close();
                }
            }

            string refreshLabel = refreshUsed ? "Mia_Reward_Refresh_Used".Translate() : "Mia_Reward_Refresh".Translate();
            if (Widgets.ButtonText(refreshRect, refreshLabel, true, true, !refreshUsed))
            {
                refreshUsed = true;
                List<MiaRewardOption> refreshed = MiaRewardWorker.GenerateOptions(2);
                if (refreshed != null && refreshed.Count >= 2)
                {
                    options = refreshed;
                    selectedIndex = -1;
                }
            }

            if (Widgets.ButtonText(skipRect, "Mia_Reward_Skip".Translate()))
            {
                Close();
            }
        }
        private void DrawOption(Rect rect, MiaRewardOption option, int index)
        {
            if (index == selectedIndex)
            {
                Widgets.DrawOptionBackground(rect, true);
                Widgets.DrawBox(rect, 2); 
            }
            else
            {
                Widgets.DrawOptionBackground(rect, false);
            }
            if (Mouse.IsOver(rect))
            {
                Widgets.DrawHighlight(rect);
            }
            if (Widgets.ButtonInvisible(rect))
            {
                selectedIndex = index;
            }
            Rect contentRect = rect.ContractedBy(15f);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.UpperCenter;
            Rect labelRect = new Rect(contentRect.x, contentRect.y + 10, contentRect.width, 35);
            Widgets.Label(labelRect, option.label);
            GUI.color = new Color(1f, 1f, 1f, 0.5f);
            Widgets.DrawLineHorizontal(contentRect.x + 10, contentRect.y + 50, contentRect.width - 20);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            Rect descRect = new Rect(contentRect.x, contentRect.y + 65, contentRect.width, contentRect.height - 65);
            Widgets.Label(descRect, option.description);
        }
    }
}

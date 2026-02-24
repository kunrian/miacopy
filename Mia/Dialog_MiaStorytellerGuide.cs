using UnityEngine;
using Verse;

namespace Mia
{
    public class Dialog_MiaStorytellerGuide : Window
    {
        private Vector2 scrollPosition;

        public Dialog_MiaStorytellerGuide()
        {
            doCloseX = true;
            doCloseButton = false;
            draggable = true;
            absorbInputAroundWindow = true;
            forcePause = true;
        }

        public override Vector2 InitialSize => new Vector2(760f, 700f);

        public override void DoWindowContents(Rect inRect)
        {
            const float titleHeight = 32f;
            const float topOffset = 36f;
            const float bottomGap = 8f;
            const float scrollbarWidth = 16f;
            const float widthSafetyPadding = 12f;
            const float extraLinesForSafety = 12f;

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width, titleHeight), "Mia_StorytellerGuide_Title".Translate());
            Text.Font = GameFont.Small;

            float closeAreaHeight = Window.CloseButSize.y + bottomGap;
            Rect outRect = new Rect(0f, topOffset, inRect.width, inRect.height - topOffset - closeAreaHeight);

            TaggedString body = "Mia_StorytellerGuide_Body".Translate();
            float viewWidth = Mathf.Max(100f, outRect.width - scrollbarWidth);
            float textWidth = Mathf.Max(100f, viewWidth - widthSafetyPadding);
            float safetyPadding = Text.LineHeight * extraLinesForSafety;
            float textHeight = Text.CalcHeight(body, textWidth);
            float viewHeight = Mathf.Max(textHeight + safetyPadding, outRect.height + 1f);
            Rect viewRect = new Rect(0f, 0f, viewWidth, viewHeight);

            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);
            Widgets.Label(new Rect(0f, 0f, textWidth, textHeight + safetyPadding), body);
            Widgets.EndScrollView();

            Rect closeRect = new Rect(
                (inRect.width - Window.CloseButSize.x) / 2f,
                inRect.height - Window.CloseButSize.y,
                Window.CloseButSize.x,
                Window.CloseButSize.y
            );

            if (Widgets.ButtonText(closeRect, "Close".Translate()))
            {
                Close();
            }
        }
    }
}

using System;
using UnityEngine;
using Verse;
namespace Mia
{
    public class Mote_PulsingEmoji : Mote
    {
        private float pulseSpeed = 0.1f; 
        private float pulseScale = 0.3f; 
        private float baseScale = 0.8f;
        private Thing attachedThing;
        private Vector3 attachedOffset = Vector3.zero;

        public void AttachTo(Thing thing, Vector3 offset)
        {
            attachedThing = thing;
            attachedOffset = offset;
            if (attachedThing != null)
            {
                exactPosition = attachedThing.DrawPos + attachedOffset;
                exactPosition.y = AltitudeLayer.MetaOverlays.AltitudeFor();
            }
        }

        protected override void Tick()
        {
            bool isQuestionHint = def?.defName == "Mia_Mote_QuestionEmoji";
            if (!isQuestionHint)
            {
                base.Tick();
            }
            if (Destroyed) return;
            if (attachedThing == null) return;
            if (!isQuestionHint && (attachedThing.Destroyed || !attachedThing.Spawned || attachedThing.Map != Map))
            {
                if (!Destroyed)
                {
                    Destroy(DestroyMode.Vanish);
                }
                return;
            }

            if (isQuestionHint && attachedThing.Destroyed)
            {
                if (!Destroyed)
                {
                    Destroy(DestroyMode.Vanish);
                }
                return;
            }

            if (attachedThing.Map == null || !attachedThing.Spawned)
            {
                return;
            }

            exactPosition = attachedThing.DrawPos + attachedOffset;
            exactPosition.y = AltitudeLayer.MetaOverlays.AltitudeFor();
        }

        protected override void DrawAt(Vector3 drawPos, bool flip = false)
        {
            bool isQuestionHint = def?.defName == "Mia_Mote_QuestionEmoji";
            float pulse = 1f + Mathf.Sin(Find.TickManager.TicksGame * pulseSpeed) * pulseScale;
            float currentScale = (isQuestionHint ? 1.15f : baseScale) * pulse;
            Vector3 finalPos = drawPos;
            finalPos.y = AltitudeLayer.MetaOverlays.AltitudeFor();
            finalPos.x += isQuestionHint ? 0f : 0.4f;
            finalPos.z += isQuestionHint ? 1.35f : 0.7f;
            Matrix4x4 matrix = default(Matrix4x4);
            matrix.SetTRS(finalPos, Quaternion.identity, new Vector3(currentScale, 1f, currentScale));
            Graphics.DrawMesh(MeshPool.plane10, matrix, this.Graphic.MatSingle, 0);
        }
    }
}

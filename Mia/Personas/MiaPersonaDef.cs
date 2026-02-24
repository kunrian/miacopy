using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;
namespace Mia
{
    public class MiaPersonaDef : Def
    {
        public Type workerClass = typeof(MiaPersonaWorker);
        public HediffDef associatedHediff;
        public string iconPath;
        [Unsaved]
        private Texture2D iconInt;
        public Texture2D Icon
        {
            get
            {
                if (iconInt == null)
                {
                    if (!string.IsNullOrEmpty(iconPath))
                    {
                        iconInt = ContentFinder<Texture2D>.Get(iconPath, true);
                    }
                    else if (associatedHediff != null)
                    {
                         iconInt = BaseContent.BadTex; 
                    }
                }
                return iconInt;
            }
        }
        [Unsaved]
        private MiaPersonaWorker workerInt;
        public MiaPersonaWorker Worker
        {
            get
            {
                if (workerInt == null)
                {
                    workerInt = (MiaPersonaWorker)Activator.CreateInstance(workerClass);
                    workerInt.def = this;
                }
                return workerInt;
            }
        }
    }
}

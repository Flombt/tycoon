using System;
using System.IO;
using UnityEngine;

namespace Snowlift
{
    // État de la station et préférences du même portefeuille. Pas de références
    // de scène ni de geste actif dans le format de stockage.
    [Serializable]
    public sealed class ValleyPreferences
    {
        public string name="Val des Pins";
        public bool hintSeen, reduced, largeText;
        public int guideFlags;
        public long guideStartTick;
        public int visitor;
        public Vector3 returnCenter;
        public float returnWidth, followWidth;
        public bool music=true, effects=true, particles=true;
        public float musicVolume=.4f, effectsVolume=.7f;

        public ValleyPreferences Copy()=>(ValleyPreferences)MemberwiseClone();
        internal void Validate()
        {
            if(visitor<0 || !(returnCenter.sqrMagnitude<1000000f) ||
               !(returnWidth>=0 && returnWidth<=90 && followWidth>=0 && followWidth<=90))
                throw new InvalidDataException("Cadrage de visite illisible");
            if(!HudText.TryName(name,out string clean,out _) || clean!=name ||
                !(musicVolume>=0 && musicVolume<=1 && effectsVolume>=0 && effectsVolume<=1))
                throw new InvalidDataException("Préférences de station illisibles");
        }
    }

    [Serializable]
    public sealed class ValleyRecord
    {
        public const int Format=1;
        public int format=Format;
        public long revision;
        // Le lecteur JSON peut arrondir un double d'un bit. Une phase
        // voisine du seuil de débarquement doit rester strictement identique.
        public long[] cablePhase;
        public StationSave state;
        public ValleyPreferences options;
        public ValleyRecord Copy()=>new ValleyRecord
        {
            format=format,revision=revision,state=state.Copy(),options=options.Copy(),
            cablePhase=cablePhase==null?null:(long[])cablePhase.Clone()
        };
        public static ValleyRecord Capture(StationSimulation game,ValleyPreferences options,long utc)
        {
            var state=game.Export();
            state.lastUtc=Math.Max(state.lastUtc,utc);
            return new ValleyRecord{state=state,options=options.Copy()};
        }
    }

    public interface IValleyClock { long Seconds {get;} }
    public sealed class ValleyClock : IValleyClock
    {
        public long Seconds=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    public sealed class LoadedValley
    {
        public readonly StationSimulation Game;
        public readonly ValleyPreferences Options;
        public readonly long Credit,Revision;
        public readonly bool Recovered, Migrated;
        internal LoadedValley(StationSimulation game,ValleyPreferences options,long amount,long revision,bool recovered,bool migrated)
        {
            Game=game; Options=options; Credit=amount; Revision=revision; Recovered=recovered; Migrated=migrated;
        }
    }

    public sealed class ArchiveException : IOException
    {
        public readonly bool Newer;
        internal ArchiveException(string reason,bool newer=false):base(reason){Newer=newer;}
    }
}

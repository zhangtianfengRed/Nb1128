using System;
using UnityEngine;

namespace BadNorthReusable.Editor
{
    // Visual rules from PC MonoHero.MakeHero, HeroLevelDependent.SetLevel,
    // Agent.SetLevel and serialized Hero_Trait_Giant (not its C# defaults).
    internal static class BadNorthCharacterVariantRules
    {
        internal static readonly float[] GiantScales={1.2f,1.225f,1.245f,1.255f};
        internal static bool LevelVisible(int min,int max,int squadLevel,bool hero)
        {
            if(min<0)return true;
            if(hero && max==0)return false;
            int value=Mathf.Max(0,squadLevel-1);
            return value>=(hero?min-1:min) && value<=max;
        }
        internal static float NormalScale(int squadLevel)
        {
            // All four exported English SquadTemplate assets serialize level=1.
            return 1f+(squadLevel+1-2)*.06f;
        }
        internal static float Scale(int mode,int squadLevel,float native)
        {
            if(squadLevel<0 || squadLevel>3)throw new ArgumentOutOfRangeException(nameof(squadLevel));
            if(mode==0)return native;
            if(mode==1)return NormalScale(squadLevel);
            if(mode==2)return GiantScales[squadLevel];
            throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }
}

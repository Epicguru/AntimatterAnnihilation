using AntimatterAnnihilation.Effects;
using UnityEngine;
using Verse;

namespace AntimatterAnnihilation
{
    [StaticConstructorOnStartup]
    public static class Content
    {
        public static Texture2D Expand, Collapse;
        public static Texture2D PowerNetGraph;
        public static Texture2D PowerLevelLow, PowerLevelMedium, PowerLevelHigh;
        public static Texture2D AutoAttackIcon, CancelIcon, ArrowIcon, GlobalStrikeIcon;

        static Content()
        {
            // Effect shaders, textures, meshes and materials (no asset bundle since 1.7).
            EffectAssets.Load();

            Expand = ContentFinder<Texture2D>.Get("AntimatterAnnihilation/UI/Expand");
            Collapse = ContentFinder<Texture2D>.Get("AntimatterAnnihilation/UI/Collapse");
            PowerNetGraph = ContentFinder<Texture2D>.Get("AntimatterAnnihilation/UI/PowerNetConsole Graph");
            PowerLevelLow = ContentFinder<Texture2D>.Get("AntimatterAnnihilation/UI/PowerLevelLowIcon");
            PowerLevelMedium = ContentFinder<Texture2D>.Get("AntimatterAnnihilation/UI/PowerLevelMediumIcon");
            PowerLevelHigh = ContentFinder<Texture2D>.Get("AntimatterAnnihilation/UI/PowerLevelHighIcon");
            AutoAttackIcon = ContentFinder<Texture2D>.Get("AntimatterAnnihilation/UI/AutoAttackIcon");
            CancelIcon = ContentFinder<Texture2D>.Get("AntimatterAnnihilation/UI/CancelIcon");
            ArrowIcon = ContentFinder<Texture2D>.Get("AntimatterAnnihilation/UI/ArrowIcon");
            GlobalStrikeIcon = ContentFinder<Texture2D>.Get("AntimatterAnnihilation/UI/GlobalStrikeIcon");

            ModCore.Trace("Loaded content.");
        }
    }
}

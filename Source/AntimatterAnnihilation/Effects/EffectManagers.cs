using UnityEngine;
using Verse;

namespace AntimatterAnnihilation.Effects
{
    static class ExplosionEffectManager
    {
        public static ExplosionEffect Spawn(Map map, Vector3 pos, float size)
        {
            if (map == null || !EffectAssets.Loaded)
                return null;

            var spawned = EffectPool<ExplosionEffect>.Get(() => new ExplosionEffect());
            spawned.Play(map, pos, size);
            return spawned;
        }
    }

    static class RailgunEffectSpawner
    {
        public static RailgunEffect Spawn(Map map)
        {
            if (map == null || !EffectAssets.Loaded)
                return null;

            return new RailgunEffect(map);
        }
    }
}

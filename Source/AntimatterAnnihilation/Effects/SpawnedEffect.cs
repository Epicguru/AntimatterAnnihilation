using System;
using Verse;

namespace AntimatterAnnihilation.Effects
{
    /// <summary>
    /// An effect that belongs to a building: the building calls <see cref="Tick"/> every game tick,
    /// and <see cref="EffectDrawer"/> calls <see cref="Draw"/> every frame while the map is visible.
    /// </summary>
    public abstract class SpawnedEffect : IFrameEffect, IDisposable
    {
        public Map Map { get; }

        protected SpawnedEffect(Map map)
        {
            this.Map = map;
            EffectDrawer.Register(this);
        }

        public virtual void Tick()
        {
        }

        public virtual void FrameUpdate(float deltaTime, bool visible)
        {
            if (visible)
                Draw();
        }

        protected abstract void Draw();

        public virtual void Dispose()
        {
            EffectDrawer.Unregister(this);
        }
    }
}

using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace DeadSignal
{
    public struct NoiseEvent
    {
        public Vector2 Position;
        public float Radius;
        public string Source;
        public float Time;
    }

    /// <summary>
    /// Global, event-based sound propagation. Zombies subscribe; the player emits.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class NoiseSystem
    {
        public static event Action<NoiseEvent> NoiseEmitted;

        public static NoiseEvent LastNoise { get; private set; }

        public static void Emit(Vector2 position, float radius, string source)
        {
            if (radius <= 0f)
            {
                return;
            }

            NoiseEvent noise = new NoiseEvent
            {
                Position = position,
                Radius = radius,
                Source = string.IsNullOrEmpty(source) ? "noise" : source,
                Time = Time.time
            };

            LastNoise = noise;
            NoiseEmitted?.Invoke(noise);
        }

        public static void ClearSubscribers()
        {
            NoiseEmitted = null;
        }
    }
}

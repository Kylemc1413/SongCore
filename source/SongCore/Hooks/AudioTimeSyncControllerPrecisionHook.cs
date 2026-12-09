using System;
using System.Reflection;
using MonoMod.RuntimeDetour;
using UnityEngine;
using Zenject;

namespace SongCore.Hooks
{
    /// <summary>
    /// Fixes the song time stuttering more the longer the game runs. <see cref="AudioTimeSyncController"/> computes the
    /// song time by subtracting a sync offset from its time since start, both large floats derived from
    /// <see cref="Time.timeSinceLevelLoad"/>, which never resets, so the result loses precision as they grow.
    /// This makes its time since start count from the level start instead, computed from
    /// <see cref="Time.timeSinceLevelLoadAsDouble"/>, so these floats stay small.
    /// </summary>
    internal sealed class AudioTimeSyncControllerPrecisionHook : IInitializable, IDisposable
    {
        private Hook _timeSinceStartHook = null!;
        private double _startTime;

        public void Initialize()
        {
            _timeSinceStartHook = new Hook(typeof(AudioTimeSyncController).GetProperty(nameof(AudioTimeSyncController.timeSinceStart), BindingFlags.Instance | BindingFlags.NonPublic)!.GetGetMethod(true)!, GetTimeSinceStart, true);
            _startTime = Time.timeSinceLevelLoadAsDouble;
        }

        public void Dispose()
        {
            _timeSinceStartHook.Dispose();
        }

        private float GetTimeSinceStart(Func<AudioTimeSyncController, float> original, AudioTimeSyncController instance)
        {
            return (float)((Time.timeSinceLevelLoadAsDouble - _startTime) * instance._timeScale);
        }
    }
}

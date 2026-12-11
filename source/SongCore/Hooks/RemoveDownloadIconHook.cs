using System;
using System.Reflection;
using MonoMod.RuntimeDetour;
using SongCore.OverrideClasses;
using Zenject;

namespace SongCore.Hooks
{
    /// <summary>
    /// This removes the download icon from empty SongCore level packs, which the game shows on any pack with no owned levels.
    /// </summary>
    internal sealed class RemoveDownloadIconHook : IInitializable, IDisposable
    {
        private Hook _setDownloadIconVisibleHook = null!;

        public void Initialize()
        {
            _setDownloadIconVisibleHook = new Hook(typeof(AnnotatedBeatmapLevelCollectionCell).GetMethod(nameof(AnnotatedBeatmapLevelCollectionCell.SetDownloadIconVisible), BindingFlags.Instance | BindingFlags.NonPublic)!, HideDownloadIcon, true);
        }

        public void Dispose()
        {
            _setDownloadIconVisibleHook.Dispose();
        }

        private void HideDownloadIcon(Action<AnnotatedBeatmapLevelCollectionCell, bool> original, AnnotatedBeatmapLevelCollectionCell instance, bool visible)
        {
            if (instance._beatmapLevelPack is SongCoreCustomBeatmapLevelPack)
            {
                visible = false;
            }

            original(instance, visible);
        }
    }
}

using System;
using MonoMod.RuntimeDetour;
using MonoMod.Utils;
using Zenject;

namespace SongCore.Hooks.BeatmapLevelCache
{
    internal class EventProxyHooks : IInitializable, IDisposable
    {
        private IDetour[] _hooks = null!;
        private Delegate? _levelCollectionTableViewDidSelectLevelDelegate;
        private Delegate? _levelCollectionViewControllerDidSelectLevelDelegate;
        private Delegate? _standardLevelDetailViewControllerDidChangeContentDelegate;

        public Delegate? LevelCollectionTableViewDidSelectLevelDelegate => _levelCollectionTableViewDidSelectLevelDelegate;
        public Delegate? LevelCollectionViewControllerDidSelectLevelDelegate => _levelCollectionViewControllerDidSelectLevelDelegate;
        public Delegate? StandardLevelDetailViewControllerDidChangeContentDelegate => _standardLevelDetailViewControllerDidChangeContentDelegate;

        public void Initialize()
        {
            _hooks =
            [
                new Hook(typeof(LevelCollectionTableView).GetMethod($"add_{nameof(LevelCollectionTableView.didSelectLevelEvent)}")!, AddLevelCollectionTableViewDidSelectLevelEvent, true),
                new Hook(typeof(LevelCollectionTableView).GetMethod($"remove_{nameof(LevelCollectionTableView.didSelectLevelEvent)}")!, RemoveLevelCollectionTableViewDidSelectLevelEvent, true),
                new Hook(typeof(LevelCollectionViewController).GetMethod($"add_{nameof(LevelCollectionViewController.didSelectLevelEvent)}")!, AddLevelCollectionViewControllerDidSelectLevelEvent, true),
                new Hook(typeof(LevelCollectionViewController).GetMethod($"remove_{nameof(LevelCollectionViewController.didSelectLevelEvent)}")!, RemoveLevelCollectionViewControllerDidSelectLevelEvent, true),
                new Hook(typeof(StandardLevelDetailViewController).GetMethod($"add_{nameof(StandardLevelDetailViewController.didChangeContentEvent)}")!, AddDidChangeContentEvent, true),
                new Hook(typeof(StandardLevelDetailViewController).GetMethod($"remove_{nameof(StandardLevelDetailViewController.didChangeContentEvent)}")!, RemoveDidChangeContentEvent, true),
            ];
        }

        public void Dispose()
        {
            foreach (var hook in _hooks)
            {
                hook.Dispose();
            }
        }

        private void AddLevelCollectionTableViewDidSelectLevelEvent(Action<LevelCollectionTableView, Delegate> original, LevelCollectionTableView instance, Delegate value)
        {
            Helpers.EventAdd(ref _levelCollectionTableViewDidSelectLevelDelegate, value);
        }

        private void RemoveLevelCollectionTableViewDidSelectLevelEvent(Action<LevelCollectionTableView, Delegate> original, LevelCollectionTableView instance, Delegate value)
        {
            Helpers.EventRemove(ref _levelCollectionTableViewDidSelectLevelDelegate, value);
        }

        private void AddLevelCollectionViewControllerDidSelectLevelEvent(Action<LevelCollectionViewController, Delegate> original, LevelCollectionViewController instance, Delegate value)
        {
            Helpers.EventAdd(ref _levelCollectionViewControllerDidSelectLevelDelegate, value);
        }

        private void RemoveLevelCollectionViewControllerDidSelectLevelEvent(Action<LevelCollectionViewController, Delegate> original, LevelCollectionViewController instance, Delegate value)
        {
            Helpers.EventRemove(ref _levelCollectionViewControllerDidSelectLevelDelegate, value);
        }

        private void AddDidChangeContentEvent(Action<StandardLevelDetailViewController, Delegate> original, StandardLevelDetailViewController instance, Delegate value)
        {
            Helpers.EventAdd(ref _standardLevelDetailViewControllerDidChangeContentDelegate, value);
        }

        private void RemoveDidChangeContentEvent(Action<StandardLevelDetailViewController, Delegate> original, StandardLevelDetailViewController instance, Delegate value)
        {
            Helpers.EventRemove(ref _standardLevelDetailViewControllerDidChangeContentDelegate, value);
        }
    }
}

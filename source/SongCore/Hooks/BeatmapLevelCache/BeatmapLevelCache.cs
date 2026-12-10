using System;
using System.Threading;
using System.Threading.Tasks;
using IPA.Utilities;
using ModestTree;

namespace SongCore.Hooks.BeatmapLevelCache
{
    internal class BeatmapLevelCache
    {
        private static readonly int BeatmapDataTypeCount = Enum.GetValues(typeof(BeatmapDataType)).Length;

        private readonly string?[] _jsonData = new string?[BeatmapDataTypeCount];
        private readonly bool[] _hasJsonData = new bool[BeatmapDataTypeCount];
        private readonly Task<string?>?[] _jsonTasks = new Task<string?>?[BeatmapDataTypeCount];

        public CancellationTokenSource? CancellationTokenSource { get; private set; }
        public BeatmapLevel? BeatmapLevel { get; private set; }
        public TaskCompletionSource<bool>? BeatmapKeyTaskCompletionSource { get; private set; }
        public Task<IBeatmapLevelData?>? BeatmapLevelDataLoadingTask { get; private set; }
        public IBeatmapLevelData? BeatmapLevelData { get; set; }
        public BeatmapKey BeatmapKey { get; set; }
        public BeatmapDataRequest? BeatmapDataRequest { get; set; }
        public Task<IReadonlyBeatmapData?>? BeatmapDataLoadingTask { get; set; }

        public void Init(BeatmapLevel beatmapLevel, Func<BeatmapLevel, CancellationToken, Task<IBeatmapLevelData?>> loadBeatmapLevelDataFunc)
        {
            CancellationTokenSource?.Cancel();
            InvalidateLevel();
            CancellationTokenSource = new CancellationTokenSource();
            BeatmapKeyTaskCompletionSource = new TaskCompletionSource<bool>();
            BeatmapLevel = beatmapLevel;
            BeatmapLevelDataLoadingTask = loadBeatmapLevelDataFunc(beatmapLevel, CancellationTokenSource.Token);
        }

        public async Task WaitUntilReadyAsync(CancellationToken cancellationToken)
        {
            Plugin.Log.Debug("Delaying mod event handlers until beatmap level cache is ready");

            if (cancellationToken.IsCancellationRequested)
            {
                await Task.CompletedTask;
                return;
            }

            await BeatmapLevelDataLoadingTask!;

            if (cancellationToken.IsCancellationRequested)
            {
                await Task.CompletedTask;
                return;
            }

            await BeatmapKeyTaskCompletionSource!.Task;
        }

        public bool Matches(IBeatmapLevelData beatmapLevelData, BeatmapKey beatmapKey, BeatmapDataType beatmapDataType)
        {
            Assert.That(UnityGame.OnMainThread, "This method must be called on the main thread.");
            return LevelMatches(beatmapLevelData) && (beatmapDataType == BeatmapDataType.Audio || DifficultyMatches(beatmapKey));
        }

        public bool DifficultyMatches(BeatmapKey beatmapKey)
        {
            return beatmapKey.IsValid() && beatmapKey == BeatmapKey;
        }

        public void InvalidateDifficulty()
        {
            BeatmapKey = new BeatmapKey();
            BeatmapDataRequest = null;
            BeatmapDataLoadingTask = null;

            Array.Clear(_jsonData, 1, BeatmapDataTypeCount - 1);
            Array.Clear(_hasJsonData, 1, BeatmapDataTypeCount - 1);
            Array.Clear(_jsonTasks, 1, BeatmapDataTypeCount - 1);
        }

        public string? GetJsonData(IBeatmapLevelData beatmapLevelData, BeatmapKey beatmapKey, BeatmapDataType beatmapDataType, Func<string?> original)
        {
            if (!Matches(beatmapLevelData, beatmapKey, beatmapDataType))
            {
                Plugin.Log.Debug($"Bypassing cache for {beatmapDataType} JSON data of unselected difficulty {beatmapKey}");

                using (IOBlacklistHook.Bypass())
                {
                    return original();
                }
            }

            if (TryGetCachedJsonData(beatmapDataType, out var data))
            {
                return data;
            }

            using (IOBlacklistHook.Bypass())
            {
                data = original();
            }

            CacheJsonData(beatmapDataType, beatmapKey, data);

            return data;
        }

        public async Task<string?> GetJsonDataAsync(IBeatmapLevelData beatmapLevelData, BeatmapKey beatmapKey, BeatmapDataType beatmapDataType, Func<Task<string?>> original)
        {
            if (!Matches(beatmapLevelData, beatmapKey, beatmapDataType))
            {
                Plugin.Log.Debug($"Bypassing cache for {beatmapDataType} JSON data of unselected difficulty {beatmapKey}");

                using (IOBlacklistHook.Bypass())
                {
                    return await original();
                }
            }

            if (TryGetCachedJsonData(beatmapDataType, out var data))
            {
                return data;
            }

            var idx = (int)beatmapDataType;

            var cachedTask = _jsonTasks[idx];
            if (cachedTask != null)
            {
                Plugin.Log.Debug($"Reusing {beatmapDataType} JSON data task, as read is already in progress");
                return await cachedTask;
            }

            Task<string?>? originalTask = null;

            try
            {
                using (IOBlacklistHook.Bypass())
                {
                    originalTask = original();
                }

                _jsonTasks[idx] = originalTask;
                data = await originalTask;

                if (originalTask == _jsonTasks[idx])
                {
                    CacheJsonData(beatmapDataType, beatmapKey, data);
                }
                else
                {
                    Plugin.Log.Debug($"Not caching {beatmapDataType} JSON data of {beatmapKey}, as selection changed while reading");
                }

                return data;
            }
            finally
            {
                if (originalTask != null && originalTask == _jsonTasks[idx])
                {
                    _jsonTasks[idx] = null;
                }
            }
        }

        private bool LevelMatches(IBeatmapLevelData beatmapLevelData)
        {
            return beatmapLevelData == BeatmapLevelData;
        }

        private void InvalidateLevel()
        {
            BeatmapLevelData = null;
            _jsonData[0] = null;
            _hasJsonData[0] = false;
            _jsonTasks[0] = null;
            InvalidateDifficulty();
        }

        private bool TryGetCachedJsonData(BeatmapDataType beatmapDataType, out string? value)
        {
            var idx = (int)beatmapDataType;
            if (_hasJsonData[idx])
            {
                Plugin.Log.Debug($"Returning {beatmapDataType} JSON data from cache");
                value = _jsonData[idx];
                return true;
            }

            value = null;
            return false;
        }

        private void CacheJsonData(BeatmapDataType beatmapDataType, BeatmapKey beatmapKey, string? data)
        {
            Plugin.Log.Debug($"Caching {beatmapDataType} JSON data of {beatmapKey}{(data == null ? " (null)" : string.Empty)}");
            _jsonData[(int)beatmapDataType] = data;
            _hasJsonData[(int)beatmapDataType] = true;
        }
    }
}

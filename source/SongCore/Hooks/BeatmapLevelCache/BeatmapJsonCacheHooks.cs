using System;
using System.Threading.Tasks;
using MonoMod.RuntimeDetour;
using Zenject;

namespace SongCore.Hooks.BeatmapLevelCache
{
    /// <summary>
    /// This is caching beatmap JSON to avoid doing unnecessary I/O.
    /// </summary>
    internal class BeatmapJsonCacheHooks : IInitializable, IDisposable
    {
        private readonly BeatmapLevelCache _beatmapLevelCache;

        private IDetour[] _hooks = null!;

        private BeatmapJsonCacheHooks(BeatmapLevelCache beatmapLevelCache)
        {
            _beatmapLevelCache = beatmapLevelCache;
        }

        private delegate Task<string?> GetStringAsyncDelegate(FileSystemBeatmapLevelData self, in BeatmapKey beatmapKey);
        private delegate string? GetStringDelegate(FileSystemBeatmapLevelData self, in BeatmapKey beatmapKey);
        private delegate Task<string?> GetOstStringAsyncDelegate(BeatmapLevelDataSO self, in BeatmapKey beatmapKey);
        private delegate string? GetOstStringDelegate(BeatmapLevelDataSO self, in BeatmapKey beatmapKey);

        public void Initialize()
        {
            _hooks =
            [
                new Hook(typeof(FileSystemBeatmapLevelData).GetMethod(nameof(FileSystemBeatmapLevelData.GetAudioDataStringAsync))!, GetAudioDataJsonAsync, true),
                new Hook(typeof(FileSystemBeatmapLevelData).GetMethod(nameof(FileSystemBeatmapLevelData.GetBeatmapStringAsync))!, GetBeatmapDataJsonAsync, true),
                new Hook(typeof(FileSystemBeatmapLevelData).GetMethod(nameof(FileSystemBeatmapLevelData.GetLightshowStringAsync))!, GetLightshowDataJsonAsync, true),
                new Hook(typeof(FileSystemBeatmapLevelData).GetMethod(nameof(FileSystemBeatmapLevelData.GetAudioDataString))!, GetAudioDataJson, true),
                new Hook(typeof(FileSystemBeatmapLevelData).GetMethod(nameof(FileSystemBeatmapLevelData.GetBeatmapString))!, GetBeatmapDataJson, true),
                new Hook(typeof(FileSystemBeatmapLevelData).GetMethod(nameof(FileSystemBeatmapLevelData.GetLightshowString))!, GetLightshowDataJson, true),
                new Hook(typeof(BeatmapLevelDataSO).GetMethod(nameof(BeatmapLevelDataSO.GetAudioDataStringAsync))!, GetOstAudioDataJsonAsync, true),
                new Hook(typeof(BeatmapLevelDataSO).GetMethod(nameof(BeatmapLevelDataSO.GetBeatmapStringAsync))!, GetOstBeatmapDataJsonAsync, true),
                new Hook(typeof(BeatmapLevelDataSO).GetMethod(nameof(BeatmapLevelDataSO.GetLightshowStringAsync))!, GetOstLightshowDataJsonAsync, true),
                new Hook(typeof(BeatmapLevelDataSO).GetMethod(nameof(BeatmapLevelDataSO.GetAudioDataString))!, GetOstAudioDataJson, true),
                new Hook(typeof(BeatmapLevelDataSO).GetMethod(nameof(BeatmapLevelDataSO.GetBeatmapString))!, GetOstBeatmapDataJson, true),
                new Hook(typeof(BeatmapLevelDataSO).GetMethod(nameof(BeatmapLevelDataSO.GetLightshowString))!, GetOstLightshowDataJson, true),
            ];
        }

        public void Dispose()
        {
            foreach (var hook in _hooks)
            {
                hook.Dispose();
            }
        }

        private Task<string?> GetAudioDataJsonAsync(Func<FileSystemBeatmapLevelData, Task<string?>> original, FileSystemBeatmapLevelData instance)
        {
            return _beatmapLevelCache.GetJsonDataAsync(instance, new BeatmapKey(), BeatmapDataType.Audio, () => original(instance));
        }

        private Task<string?> GetOstAudioDataJsonAsync(Func<BeatmapLevelDataSO, Task<string?>> original, BeatmapLevelDataSO instance)
        {
            return _beatmapLevelCache.GetJsonDataAsync(instance, new BeatmapKey(), BeatmapDataType.Audio, () => original(instance));
        }

        private Task<string?> GetBeatmapDataJsonAsync(GetStringAsyncDelegate original, FileSystemBeatmapLevelData instance, in BeatmapKey beatmapKey)
        {
            var key = beatmapKey;
            return _beatmapLevelCache.GetJsonDataAsync(instance, beatmapKey, BeatmapDataType.Beatmap, () => original(instance, key));
        }

        private Task<string?> GetOstBeatmapDataJsonAsync(GetOstStringAsyncDelegate original, BeatmapLevelDataSO instance, in BeatmapKey beatmapKey)
        {
            var key = beatmapKey;
            return _beatmapLevelCache.GetJsonDataAsync(instance, beatmapKey, BeatmapDataType.Beatmap, () => original(instance, key));
        }

        private Task<string?> GetLightshowDataJsonAsync(GetStringAsyncDelegate original, FileSystemBeatmapLevelData instance, in BeatmapKey beatmapKey)
        {
            var key = beatmapKey;
            return _beatmapLevelCache.GetJsonDataAsync(instance, beatmapKey, BeatmapDataType.Lightshow, () => original(instance, key));
        }

        private Task<string?> GetOstLightshowDataJsonAsync(GetOstStringAsyncDelegate original, BeatmapLevelDataSO instance, in BeatmapKey beatmapKey)
        {
            var key = beatmapKey;
            return _beatmapLevelCache.GetJsonDataAsync(instance, beatmapKey, BeatmapDataType.Lightshow, () => original(instance, key));
        }

        private string? GetAudioDataJson(Func<FileSystemBeatmapLevelData, string?> original, FileSystemBeatmapLevelData instance)
        {
            return _beatmapLevelCache.GetJsonData(instance, new BeatmapKey(), BeatmapDataType.Audio, () => original(instance));
        }

        private string? GetOstAudioDataJson(Func<BeatmapLevelDataSO, string?> original, BeatmapLevelDataSO instance)
        {
            return _beatmapLevelCache.GetJsonData(instance, new BeatmapKey(), BeatmapDataType.Audio, () => original(instance));
        }

        private string? GetBeatmapDataJson(GetStringDelegate original, FileSystemBeatmapLevelData instance, in BeatmapKey beatmapKey)
        {
            var key = beatmapKey;
            return _beatmapLevelCache.GetJsonData(instance, beatmapKey, BeatmapDataType.Beatmap, () => original(instance, key));
        }

        private string? GetOstBeatmapDataJson(GetOstStringDelegate original, BeatmapLevelDataSO instance, in BeatmapKey beatmapKey)
        {
            var key = beatmapKey;
            return _beatmapLevelCache.GetJsonData(instance, beatmapKey, BeatmapDataType.Beatmap, () => original(instance, key));
        }

        private string? GetLightshowDataJson(GetStringDelegate original, FileSystemBeatmapLevelData instance, in BeatmapKey beatmapKey)
        {
            var key = beatmapKey;
            return _beatmapLevelCache.GetJsonData(instance, beatmapKey, BeatmapDataType.Lightshow, () => original(instance, key));
        }

        private string? GetOstLightshowDataJson(GetOstStringDelegate original, BeatmapLevelDataSO instance, in BeatmapKey beatmapKey)
        {
            var key = beatmapKey;
            return _beatmapLevelCache.GetJsonData(instance, beatmapKey, BeatmapDataType.Lightshow, () => original(instance, key));
        }
    }
}

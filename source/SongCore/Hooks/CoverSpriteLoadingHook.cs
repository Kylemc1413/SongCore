using System;
using System.Threading;
using System.Threading.Tasks;
using BGLib.UnityExtension;
using MonoMod.RuntimeDetour;
using UnityEngine;
using UnityEngine.Networking;
using Zenject;

namespace SongCore.Hooks
{
    /// <summary>
    /// The base game copies every cover's pixels through a managed <see cref="Color"/> array (16 bytes per pixel) only to build mipmaps,
    /// causing garbage collection pauses while scrolling a large library. Downloaded textures already have mipmaps since Unity 2022.3.6f1
    /// (<see href="https://issuetracker.unity3d.com/issues/no-mipmaps-are-created-when-using-unitywebrequesttexture-dot-gettexture"/>),
    /// so this uses the downloaded texture as is.
    /// </summary>
    internal sealed class CoverSpriteLoadingHook : IInitializable, IDisposable
    {
        private Hook _loadSpriteAsyncHook = null!;

        public void Initialize()
        {
            _loadSpriteAsyncHook = new Hook(typeof(MediaAsyncLoader).GetMethod(nameof(MediaAsyncLoader.LoadSpriteAsync))!, LoadSpriteAsync, true);
        }

        public void Dispose()
        {
            _loadSpriteAsyncHook.Dispose();
        }

        private static async Task<Sprite?> LoadSpriteAsync(Func<string, CancellationToken, Task<Sprite?>> original, string path, CancellationToken cancellationToken)
        {
            using var www = UnityWebRequestTexture.GetTexture(FileHelpers.GetEscapedURLForFilePath(path), true);

            if (await www.SendWebRequestAsync(cancellationToken) != UnityWebRequest.Result.Success)
            {
                return null;
            }

            var texture = DownloadHandlerTexture.GetContent(www);
            texture.hideFlags = HideFlags.DontSave;

            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 256f, 0U, SpriteMeshType.FullRect);
        }
    }
}

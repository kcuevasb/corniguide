using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using UnityEngine;

namespace Guide.Plugin
{
    /// <summary>The mod's PNG files. A missing one is null and the overlay does without it.</summary>
    internal sealed class Art
    {
        private readonly Dictionary<string, Texture2D> loaded = new Dictionary<string, Texture2D>();
        private readonly string folder;
        private readonly ManualLogSource log;

        public Art(string folder, ManualLogSource log)
        {
            this.folder = folder;
            this.log = log;
        }

        public Texture2D Get(string name)
        {
            if (loaded.TryGetValue(name, out var texture)) return texture;
            var path = Path.Combine(folder, name + ".png");
            if (File.Exists(path))
            {
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, true)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Trilinear
                };
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path))) texture = null;
            }

            if (texture == null) log.LogWarning("Cannot load art: " + path);
            loaded[name] = texture;
            return texture;
        }
    }
}

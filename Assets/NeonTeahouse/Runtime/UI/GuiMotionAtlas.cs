using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.UI
{
    /// <summary>Plays the actual transparent frame atlases rendered by the shared Remotion project.</summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class GuiMotionAtlas : MonoBehaviour
    {
        [Serializable] public sealed class Clip
        {
            public string id, resource;
            public int frameWidth, frameHeight, columns, rows, frameCount;
            public float fps;
            public bool loop, holdLast;
        }
        [Serializable] private sealed class Catalog { public Clip[] entries; }
        private static Dictionary<string, Clip> catalog;
        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private Clip clip;
        private RawImage image;
        private float elapsed;
        private bool playing;
        public string ClipId => clip?.id;
        public bool IsPlaying => playing;
        public int Frame { get; private set; }
        public static int LoadedClipCount { get { LoadCatalog(); return catalog.Count; } }
        public static bool HasClip(string id) { LoadCatalog(); return catalog.ContainsKey(id); }

        private static void LoadCatalog()
        {
            if (catalog != null) return;
            catalog = new Dictionary<string, Clip>(StringComparer.Ordinal);
            var json = Resources.Load<TextAsset>("GuiMotion/manifest");
            if (json == null) return;
            var data = JsonUtility.FromJson<Catalog>(json.text);
            foreach (var entry in data?.entries ?? Array.Empty<Clip>())
            {
                if (entry == null || string.IsNullOrEmpty(entry.id) || string.IsNullOrEmpty(entry.resource) ||
                    entry.frameWidth <= 0 || entry.frameHeight <= 0 || entry.columns <= 0 || entry.rows <= 0 ||
                    entry.frameCount <= 0 || entry.frameCount > entry.columns * entry.rows || entry.fps <= 0) continue;
                catalog[entry.id] = entry;
            }
        }

        public bool Play(string id, bool? loop = null)
        {
            LoadCatalog();
            if (!catalog.TryGetValue(id, out var found)) return false;
            if (!textures.TryGetValue(found.resource, out var texture))
            {
                texture = Resources.Load<Texture2D>(found.resource);
                if (texture == null) return false;
                textures[found.resource] = texture;
            }
            clip = new Clip { id=found.id, resource=found.resource, frameWidth=found.frameWidth, frameHeight=found.frameHeight,
                columns=found.columns, rows=found.rows, frameCount=found.frameCount, fps=found.fps,
                loop=loop ?? found.loop, holdLast=found.holdLast };
            if (image == null) image = GetComponent<RawImage>();
            image.texture = texture; image.raycastTarget = false; image.color = Color.white;
            elapsed = 0; Frame = 0; playing = true;
            gameObject.SetActive(true);
            if (GuiMotionPreferences.ReducedMotion)
            {
                DrawFrame(Mathf.Max(0, clip.frameCount / 2));
                // Preserve a brief confirmation without the frame animation.
            }
            else DrawFrame(0);
            return true;
        }

        private void Update()
        {
            if (!playing || clip == null) return;
            elapsed += Time.unscaledDeltaTime;
            var duration = GuiMotionPreferences.ReducedMotion ? .16f : clip.frameCount / clip.fps;
            if (GuiMotionPreferences.ReducedMotion && clip.loop) { Stop(); return; }
            if (elapsed >= duration && !clip.loop)
            {
                if (clip.holdLast && !GuiMotionPreferences.ReducedMotion)
                {
                    DrawFrame(clip.frameCount - 1);
                    // A selected stroke settles briefly and then clears; it never leaks to another line.
                    if (elapsed < duration + .15f) return;
                }
                Stop(); return;
            }
            if (!GuiMotionPreferences.ReducedMotion)
                DrawFrame(Mathf.FloorToInt(elapsed * clip.fps) % clip.frameCount);
        }

        private void DrawFrame(int index)
        {
            Frame = Mathf.Clamp(index, 0, clip.frameCount - 1);
            var texture = image.texture;
            var x = (Frame % clip.columns) * clip.frameWidth;
            var y = (Frame / clip.columns) * clip.frameHeight;
            image.uvRect = new Rect(x / (float)texture.width,
                1 - (y + clip.frameHeight) / (float)texture.height,
                clip.frameWidth / (float)texture.width, clip.frameHeight / (float)texture.height);
        }
        public void Stop() { playing = false; gameObject.SetActive(false); }
        private void OnDisable() { playing = false; }
    }
}

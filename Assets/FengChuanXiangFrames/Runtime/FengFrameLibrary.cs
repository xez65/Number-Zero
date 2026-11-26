using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FengChuanXiangFrames
{
    /// <summary>
    /// Which kind of baked sequence a group belongs to. Motions and expressions
    /// share one name space on disk but 204 names collide across the two kinds,
    /// so every lookup has to carry the kind.
    /// </summary>
    public enum FengFrameKind
    {
        Motion = 0,
        Expression = 1
    }

    [Serializable]
    public sealed class FengFrameViewData
    {
        public float scale;
        public float tx;
        public float ty;
    }

    /// <summary>
    /// One baked sequence as described by unity_index.json. Field names mirror
    /// the JSON keys; the "params" key is deliberately absent because it is a
    /// C# keyword and is only informational.
    /// </summary>
    [Serializable]
    public sealed class FengFrameGroupData
    {
        public string name;
        public string slug;
        public string source;
        public string framesDir;
        public string sourceDir;
        public string localFramesDir;
        public string manifest;
        public int frames;
        public int fps;
        public float durationSec;
        public string fileNamePattern;
        public bool baked;
        public bool loop;
        public bool nameMatchesPath;
        public int rampFrames;
        public int fadeInMs;
        public int fadeOutMs;
    }

    [Serializable]
    public sealed class FengFrameIndexData
    {
        public string generatedAt;
        public string source;
        public int[] canvas;
        public FengFrameViewData view;
        public int fps;
        public List<FengFrameGroupData> motionGroups;
        public List<FengFrameGroupData> expressions;
        public List<string> nameDiffersFromPath;
    }

    /// <summary>
    /// A resolved group: index metadata plus the absolute directory the frames
    /// are read from and the stable id the cache keys on.
    /// </summary>
    public sealed class FengFrameGroup
    {
        internal FengFrameGroup(
            FengFrameGroupData data, FengFrameKind kind, int index, string absoluteDir)
        {
            Data = data;
            Kind = kind;
            Index = index;
            AbsoluteDir = absoluteDir;
        }

        public FengFrameGroupData Data { get; private set; }
        public FengFrameKind Kind { get; private set; }
        public int Index { get; private set; }
        public string AbsoluteDir { get; private set; }

        public string Name { get { return Data.name; } }
        public string Slug { get { return Data.slug; } }
        public bool IsExpression { get { return Kind == FengFrameKind.Expression; } }
        public int FrameCount { get { return Data.frames; } }
        public int Fps { get { return Data.fps > 0 ? Data.fps : 30; } }

        public string FramePath(int frame)
        {
            return Path.Combine(AbsoluteDir, frame.ToString("0000") + ".png");
        }

        public string Key
        {
            get { return FengFrameLibrary.BuildKey(Kind, Data.name); }
        }
    }

    /// <summary>
    /// Reads the offline-baked FengChuanXiang frame library straight off disk.
    /// The library
    /// lives outside Assets/ on purpose: 63,750 PNGs (26.78 GB) must never enter
    /// the AssetDatabase, so this class only ever uses System.IO.
    /// </summary>
    public sealed class FengFrameLibrary
    {
        // The bake library sits in a folder whose name is not ASCII. Building it
        // from char codes keeps this file pure ASCII, so no compiler code page
        // can garble the path. The value is the folder name followed by
        // /_bake/out/unity_index.json, relative to the project root.
        public static readonly string BakeLibraryFolderName =
            new string(new char[] { (char)0x51E4, (char)0x5DDD, (char)0x7965 });
        public const string DefaultIndexPathSuffix = "/_bake/out/unity_index.json";

        public static string DefaultIndexProjectRelativePath
        {
            get { return BakeLibraryFolderName + DefaultIndexPathSuffix; }
        }

        public const string IndexOverrideEnvironmentVariable = "FENG_FRAME_INDEX";
        public const string IndexOverrideCommandLineSwitch = "--feng-frame-index=";

        private readonly List<FengFrameGroup> _groups = new List<FengFrameGroup>();
        private readonly Dictionary<string, FengFrameGroup> _byKey =
            new Dictionary<string, FengFrameGroup>(StringComparer.Ordinal);
        private readonly Dictionary<long, LinkedListNode<FengFrameCacheEntry>> _cacheMap =
            new Dictionary<long, LinkedListNode<FengFrameCacheEntry>>();
        private readonly LinkedList<FengFrameCacheEntry> _cacheOrder =
            new LinkedList<FengFrameCacheEntry>();
        private readonly HashSet<string> _reportedFailures = new HashSet<string>();
        private readonly HashSet<Texture2D> _pinned = new HashSet<Texture2D>();

        private int _cacheCapacity = 12;

        private FengFrameLibrary()
        {
        }

        public FengFrameIndexData Index { get; private set; }
        public string ProjectRoot { get; private set; }
        public string IndexPath { get; private set; }
        public string LibraryRoot { get; private set; }
        public IReadOnlyList<FengFrameGroup> Groups { get { return _groups; } }
        public int MotionCount { get; private set; }
        public int ExpressionCount { get; private set; }
        public double IndexLoadMilliseconds { get; private set; }

        public int CacheCapacity
        {
            get { return _cacheCapacity; }
            set { SetCacheCapacity(value); }
        }

        public int CachedFrameCount { get { return _cacheMap.Count; } }
        public long CacheHits { get; private set; }
        public long CacheMisses { get; private set; }
        public long CacheEvictions { get; private set; }
        public long LoadFailures { get; private set; }
        public double TotalDecodeMilliseconds { get; private set; }
        public int DecodedFrames { get { return (int)CacheMisses - (int)LoadFailures; } }

        public double AverageDecodeMilliseconds
        {
            get
            {
                int decoded = DecodedFrames;
                return decoded > 0 ? TotalDecodeMilliseconds / decoded : 0.0;
            }
        }

        public static string BuildKey(FengFrameKind kind, string name)
        {
            return (kind == FengFrameKind.Expression ? "e:" : "m:") + name;
        }

        /// <summary>
        /// Loads and parses the bake index. Resolution order is explicit override
        /// (command line, then environment variable), then the project-relative
        /// default, so a machine with the library elsewhere can still run.
        /// </summary>
        public static bool TryLoad(out FengFrameLibrary library, out string error)
        {
            library = null;

            string projectRoot = ResolveProjectRoot();
            string indexPath = ResolveIndexPath(projectRoot, out string overrideSource);
            if (string.IsNullOrEmpty(indexPath))
            {
                error = "frame index not found; tried " + overrideSource;
                return false;
            }
            if (!File.Exists(indexPath))
            {
                error = "frame index missing at " + indexPath;
                return false;
            }

            var candidate = new FengFrameLibrary
            {
                ProjectRoot = projectRoot,
                IndexPath = indexPath
            };

            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            string json;
            try
            {
                json = File.ReadAllText(indexPath);
            }
            catch (Exception exception)
            {
                error = "failed reading " + indexPath + ": " + exception.Message;
                return false;
            }

            watch.Stop();
            candidate.IndexLoadMilliseconds = watch.Elapsed.TotalMilliseconds;

            FengFrameIndexData parsed;
            try
            {
                parsed = JsonUtility.FromJson<FengFrameIndexData>(json);
            }
            catch (Exception exception)
            {
                error = "failed parsing " + indexPath + ": " + exception.Message;
                return false;
            }

            if (parsed == null || parsed.motionGroups == null || parsed.expressions == null)
            {
                error = "parsed index has no motionGroups/expressions: " + indexPath;
                return false;
            }

            parsed.motionGroups.RemoveAll(item => item == null);
            parsed.expressions.RemoveAll(item => item == null);

            candidate.Index = parsed;
            candidate.LibraryRoot = Path.GetDirectoryName(indexPath);
            candidate.AddGroups(parsed.motionGroups, FengFrameKind.Motion);
            candidate.AddGroups(parsed.expressions, FengFrameKind.Expression);
            candidate.MotionCount = parsed.motionGroups.Count;
            candidate.ExpressionCount = parsed.expressions.Count;

            if (candidate._groups.Count == 0)
            {
                error = "index lists zero baked groups: " + indexPath;
                return false;
            }

            library = candidate;
            error = null;
            return true;
        }

        public bool TryGetGroup(FengFrameKind kind, string key, out FengFrameGroup group)
        {
            group = null;
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            if (_byKey.TryGetValue(BuildKey(kind, key), out group))
            {
                return true;
            }

            // Fall back to the directory slug. In the current index the slug differs
            // from the logical name for all 216 expression groups (their slug carries
            // an "exp_" prefix) plus 10 motion groups, i.e. 226 of 613 - a number
            // FengFrameVerifier re-measures on every run.
            foreach (FengFrameGroup candidate in _groups)
            {
                if (candidate.Kind == kind &&
                    string.Equals(candidate.Slug, key, StringComparison.Ordinal))
                {
                    group = candidate;
                    return true;
                }
            }

            return false;
        }

        public FengFrameGroup FindGroup(FengFrameKind kind, string key)
        {
            FengFrameGroup group;
            return TryGetGroup(kind, key, out group) ? group : null;
        }

        /// <summary>
        /// Return the decoded frame, reading and decoding from disk only when the
        /// LRU window misses. Returns null when the PNG is missing or undecodable;
        /// the first failure per path is logged so a whole broken group cannot
        /// spam the log.
        /// </summary>
        public Texture2D GetFrame(FengFrameGroup group, int frame)
        {
            if (group == null || frame < 0 || frame >= group.FrameCount)
            {
                return null;
            }

            long key = ((long)group.Index << 32) | (uint)frame;
            LinkedListNode<FengFrameCacheEntry> node;
            if (_cacheMap.TryGetValue(key, out node))
            {
                CacheHits++;
                if (_cacheOrder.First != node)
                {
                    _cacheOrder.Remove(node);
                    _cacheOrder.AddFirst(node);
                }

                return node.Value.Texture;
            }

            CacheMisses++;
            string path = group.FramePath(frame);
            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(path);
            }
            catch (Exception exception)
            {
                ReportFailure(path, "read failed: " + exception.Message);
                return null;
            }

            if (bytes == null || bytes.Length == 0)
            {
                ReportFailure(path, "empty file");
                return null;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            bool decoded = ImageConversion.LoadImage(texture, bytes);
            watch.Stop();

            if (!decoded || texture.width < 2 || texture.height < 2)
            {
                ReportFailure(path, "decode failed");
                Release(texture);
                return null;
            }

            TotalDecodeMilliseconds += watch.Elapsed.TotalMilliseconds;
            texture.name = group.Kind + ":" + group.Name + ":" + frame;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Insert(key, frame, group.Index, texture);
            return texture;
        }

        /// <summary>
        /// Evict the least-recently-used frame that is not currently on screen.
        /// Returns false when the whole window is pinned, which Trim treats as a
        /// signal to allow a temporary overflow rather than destroying live memory.
        /// </summary>
        private bool RemoveOldest()
        {
            LinkedListNode<FengFrameCacheEntry> node = _cacheOrder.Last;
            while (node != null && _pinned.Contains(node.Value.Texture))
            {
                node = node.Previous;
            }

            if (node == null)
            {
                return false;
            }

            if (node == _cacheOrder.Last)
            {
                _cacheOrder.RemoveLast();
            }
            else
            {
                _cacheOrder.Remove(node);
            }

            _cacheMap.Remove(node.Value.Key);
            _pinned.Remove(node.Value.Texture);
            Release(node.Value.Texture);
            CacheEvictions++;
            return true;
        }

        public void Pin(Texture2D texture)
        {
            if (texture != null)
            {
                _pinned.Add(texture);
            }
        }

        public void Unpin(Texture2D texture)
        {
            if (texture != null)
            {
                _pinned.Remove(texture);
            }
        }

        public void SetCacheCapacity(int capacity)
        {
            _cacheCapacity = Mathf.Clamp(capacity, 1, 256);
            Trim();
        }

        public void ClearCache()
        {
            foreach (FengFrameCacheEntry entry in _cacheOrder)
            {
                Release(entry.Texture);
            }

            _cacheOrder.Clear();
            _cacheMap.Clear();
            _pinned.Clear();
        }

        private void Trim()
        {
            while (_cacheMap.Count > _cacheCapacity)
            {
                if (!RemoveOldest())
                {
                    // Everything in the window is on screen; temporarily allow the
                    // overflow instead of destroying a live texture or spinning.
                    return;
                }
            }
        }

        /// <summary>
        /// One grep-able line describing the whole library; used by the batch
        /// verifiers so the log alone is enough to review the run.
        /// </summary>
        public string BuildReport()
        {
            return "FENG_FRAME_LIBRARY root=\"" + LibraryRoot + "\" index=\"" + IndexPath +
                   "\" motions=" + MotionCount + " expressions=" + ExpressionCount +
                   " groups=" + _groups.Count + " indexMs=" +
                   IndexLoadMilliseconds.ToString("0.0") +
                   " cache=" + CachedFrameCount + "/" + _cacheCapacity +
                   " hits=" + CacheHits + " misses=" + CacheMisses +
                   " evictions=" + CacheEvictions + " failures=" + LoadFailures +
                   " avgDecodeMs=" + AverageDecodeMilliseconds.ToString("0.00");
        }

        public static string ResolveProjectRoot()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        }

        private static string ResolveIndexPath(string projectRoot, out string source)
        {
            string fromArgs = ReadCommandLineValue(IndexOverrideCommandLineSwitch);
            if (!string.IsNullOrEmpty(fromArgs))
            {
                source = "command line";
                return Path.GetFullPath(fromArgs);
            }

            string fromEnvironment = Environment.GetEnvironmentVariable(
                IndexOverrideEnvironmentVariable);
            if (!string.IsNullOrEmpty(fromEnvironment))
            {
                source = "environment";
                return Path.GetFullPath(fromEnvironment);
            }

            source = "project default";
            return Path.GetFullPath(Path.Combine(
                projectRoot, DefaultIndexProjectRelativePath));
        }

        private static string ReadCommandLineValue(string switchPrefix)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != null && args[i].StartsWith(switchPrefix, StringComparison.Ordinal))
                {
                    return args[i].Substring(switchPrefix.Length);
                }
            }

            return null;
        }

        private void AddGroups(List<FengFrameGroupData> entries, FengFrameKind kind)
        {
            foreach (FengFrameGroupData data in entries)
            {
                if (string.IsNullOrEmpty(data.localFramesDir))
                {
                    continue;
                }

                string absolute = Path.GetFullPath(Path.Combine(
                    ProjectRoot, data.localFramesDir.Replace('/', Path.DirectorySeparatorChar)));
                var group = new FengFrameGroup(data, kind, _groups.Count, absolute);
                _groups.Add(group);

                string key = group.Key;
                if (_byKey.ContainsKey(key))
                {
                    Debug.LogWarning("FengFrameLibrary: duplicate key " + key +
                                     " from " + data.source + "; first entry wins.");
                    continue;
                }

                _byKey.Add(key, group);
            }
        }

        private void Insert(long key, int frame, int groupIndex, Texture2D texture)
        {
            LinkedListNode<FengFrameCacheEntry> node = _cacheOrder.AddFirst(
                new FengFrameCacheEntry(key, frame, groupIndex, texture));
            _cacheMap.Add(key, node);

            Trim();
        }

        private void ReportFailure(string path, string reason)
        {
            LoadFailures++;
            if (_reportedFailures.Add(path))
            {
                Debug.LogError("FengFrameLibrary: " + reason + " for " + path);
            }
        }

        private static void Release(Texture2D texture)
        {
            if (texture == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.Object.Destroy(texture);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private sealed class FengFrameCacheEntry
        {
            public FengFrameCacheEntry(long key, int frame, int groupIndex, Texture2D texture)
            {
                Key = key;
                Frame = frame;
                GroupIndex = groupIndex;
                Texture = texture;
            }

            public long Key;
            public int Frame;
            public int GroupIndex;
            public Texture2D Texture;
        }
    }
}

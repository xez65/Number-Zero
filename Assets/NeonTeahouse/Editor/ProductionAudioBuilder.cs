using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NeonTeahouse.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace NeonTeahouse.Editor
{
    /// <summary>Installs reviewed candidate clips and routes the catalog through an editor-authored/copied mixer.</summary>
    public static class ProductionAudioBuilder
    {
        public const string MixerPath = "Assets/NeonTeahouse/Audio/Production/NeonTeahouse.mixer";
        public const string CatalogPath = "Assets/NeonTeahouse/Audio/Resources/ProductionAudioCueCatalog.asset";
        public const string ClipRoot = "Assets/NeonTeahouse/Audio/Production/Clips";
        public const string CandidateRoot = "Work/ReleaseReadiness20261113/audio/candidates";
        [Serializable] private sealed class Manifest { public int version; public Clip[] clips; }
        [Serializable] private sealed class Clip { public string id, file, kind; public bool loop; public Measurement measurement; }
        [Serializable] private sealed class Measurement { public string sha256; public int sampleRate, channels; public float durationSeconds; }
        [Serializable] private sealed class InstalledClip
        {
            public string id, path, sha256, loadType, compression;
            public int channels, sampleRate;
            public float duration;
        }
        [Serializable] private sealed class Report
        {
            public string dateUtc, unityVersion, mixer, catalog;
            public string[] groups, parameters;
            public InstalledClip[] clips;
            public bool playedInUnity, listened;
        }

        [MenuItem("Neon Teahouse/Audio/Install Reviewed Production Audio")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install audio in EditMode.");
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null) throw new InvalidOperationException("Create or copy the reviewed mixer in the Editor first: " + MixerPath);
            var groups = mixer.FindMatchingGroups("");
            AudioMixerGroup Group(string name)
            {
                var matches = groups.Where(group => group.name == name).ToArray();
                if (matches.Length != 1) throw new InvalidDataException("Expected one mixer group named " + name);
                return matches[0];
            }
            var music = Group("Music"); var ambience = Group("LobbyMusic"); var effects = Group("Sfx"); var voice = Group("Voice");
            Group("Master");
            var parameters = new[] { "Music", "LobbyMusic", "Sfx", "Voice" };
            foreach (var parameter in parameters)
                if (!mixer.GetFloat(parameter, out _)) throw new InvalidDataException("Missing exposed parameter: " + parameter);
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(CandidateRoot + "/production-audio-manifest.json", Encoding.UTF8));
            if (manifest == null || manifest.version != 1 || manifest.clips == null || manifest.clips.Length == 0)
                throw new InvalidDataException("Invalid production audio manifest.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in manifest.clips)
            {
                if (entry == null || !ids.Add(entry.id) || string.IsNullOrWhiteSpace(entry.file) ||
                    Path.GetFileName(entry.file) != entry.file || !entry.file.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ||
                    entry.measurement == null || (entry.kind != "music" && entry.kind != "ambience" && entry.kind != "sfx"))
                    throw new InvalidDataException("Invalid or duplicate candidate audio entry.");
                if (Hash(Path.Combine(CandidateRoot, entry.file)) != entry.measurement.sha256)
                    throw new InvalidDataException("Candidate audio changed since review: " + entry.file);
            }
            EnsureFolder(ClipRoot); EnsureFolder(Path.GetDirectoryName(CatalogPath).Replace('\\', '/'));
            var cues = new List<AudioClipCue>(); var installed = new List<InstalledClip>();
            foreach (var entry in manifest.clips)
            {
                var path = ClipRoot + "/" + entry.file;
                if (!File.Exists(path) || Hash(path) != entry.measurement.sha256)
                    File.Copy(Path.Combine(CandidateRoot, entry.file), path, true);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) throw new InvalidDataException("Missing audio importer: " + path);
                var settings = importer.defaultSampleSettings;
                var shortEffect = entry.kind == "sfx";
                settings.loadType = shortEffect ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming;
                settings.compressionFormat = shortEffect ? AudioCompressionFormat.PCM : AudioCompressionFormat.Vorbis;
                settings.quality = .75f;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = shortEffect;
                importer.loadInBackground = !shortEffect;
                importer.SaveAndReimport();
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null || clip.channels != entry.measurement.channels || clip.frequency != entry.measurement.sampleRate ||
                    Math.Abs(clip.length - entry.measurement.durationSeconds) > .05f)
                    throw new InvalidDataException("Imported audio parameters disagree with the reviewed WAV: " + path);
                cues.Add(new AudioClipCue { id = entry.id, clip = clip, loop = entry.loop,
                    gain = shortEffect ? .55f : entry.kind == "ambience" ? .7f : .8f,
                    maximumVoices = entry.id == "sfx.pour-water" || entry.id == "sfx.pour-out" ? 1 : 2,
                    minimumInterval = entry.id == "sfx.error" ? .25f : .09f });
                installed.Add(new InstalledClip { id = entry.id, path = path, sha256 = Hash(path), channels = clip.channels,
                    sampleRate = clip.frequency, duration = clip.length, loadType = clip.loadType.ToString(), compression = importer.defaultSampleSettings.compressionFormat.ToString() });
            }
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCueCatalog>(CatalogPath);
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<AudioCueCatalog>(); AssetDatabase.CreateAsset(catalog, CatalogPath); }
            catalog.mixer = mixer; catalog.musicGroup = music; catalog.ambienceGroup = ambience; catalog.sfxGroup = effects; catalog.voiceGroup = voice;
            catalog.masterParameter = ""; catalog.musicParameter = "Music"; catalog.ambienceParameter = "LobbyMusic";
            catalog.sfxParameter = "Sfx"; catalog.voiceParameter = "Voice"; catalog.musicCrossfadeSeconds = 1.6f; catalog.pauseBackgroundForMovies = true; catalog.clips = cues.ToArray();
            if (catalog.Validate().Count != 0) throw new InvalidDataException(string.Join(" ", catalog.Validate()));
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssetIfDirty(catalog);
            var report = new Report { dateUtc = DateTime.UtcNow.ToString("o"), unityVersion = Application.unityVersion,
                mixer = MixerPath, catalog = CatalogPath, groups = groups.Select(group => group.name).ToArray(), parameters = parameters,
                clips = installed.ToArray(), playedInUnity = false, listened = false };
            File.WriteAllText("Work/ReleaseReadiness20261113/audio/install-report.json", JsonUtility.ToJson(report, true), new UTF8Encoding(false));
            Debug.Log("Production audio catalog installed; real playback and listening review are separate checks.");
        }
        private static string Hash(string path)
        {
            using (var sha = SHA256.Create()) using (var stream = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (string.IsNullOrEmpty(parent)) throw new InvalidDataException("Invalid asset folder: " + path);
            EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}

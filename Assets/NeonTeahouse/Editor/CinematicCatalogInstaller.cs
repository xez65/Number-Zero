using System;
using System.IO;
using System.Linq;
using NeonTeahouse.Content;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Editor
{
    public static class CinematicCatalogInstaller
    {
        public const string CatalogPath = "Assets/NeonTeahouse/Cinematics/CinematicCatalog.asset";
        public const string ManifestPath = "Assets/NeonTeahouse/Cinematics/cinematic-bindings.json";
        [Serializable] private sealed class Manifest
        {
            public string narrativeRevision;
            public CinematicCue[] cues;
            public CinematicVoiceCue[] voices;
        }

        public static CinematicCatalog Install()
        {
            var authored = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            var media = AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CatalogPath);
            if (media == null)
            {
                media = ScriptableObject.CreateInstance<CinematicCatalog>();
                AssetDatabase.CreateAsset(media, CatalogPath);
            }
            foreach (var cue in authored.cues)
            {
                var existing = media.cues.FirstOrDefault(x => x.id == cue.id);
                if (existing == null) continue;
                cue.illustration = existing.illustration; cue.video = existing.video;
                foreach (var variant in cue.illustrationVariants ?? Array.Empty<CinematicIllustrationVariant>())
                    variant.illustration = existing.illustrationVariants?.FirstOrDefault(x =>
                        x != null && x.flag == variant.flag && x.equals == variant.equals)?.illustration;
            }
            foreach (var voice in authored.voices)
                voice.audio = media.voices.FirstOrDefault(x => x.id == voice.id)?.audio;
            media.narrativeRevision = authored.narrativeRevision; media.cues = authored.cues; media.voices = authored.voices;
            ApplyCurrentStoryIllustrations(media);
            foreach (var warning in MissingFallbackBackgrounds(media)) Debug.LogWarning(warning);
            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var errors = media.Validate(narrative);
            if (errors.Length > 0) throw new InvalidOperationException(string.Join("; ", errors));
            EditorUtility.SetDirty(media); AssetDatabase.SaveAssets();
            return media;
        }

        public static void ApplyCurrentStoryIllustrations(CinematicCatalog media)
        {
            Sprite Background(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/NeonTeahouse/Resources/NarrativeBackgrounds/" + name + ".png");
            Sprite TransitionCard(string id) => AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/NeonTeahouse/Cinematics/ProductionVideos20261129/TransitionCards/" + id + ".png");
            foreach (var cue in media.cues.Where(x => x.IsBoundary))
            {
                var formalCard = TransitionCard(cue.id);
                if (formalCard != null)
                {
                    cue.illustration = formalCard;
                    continue;
                }
                var path = cue.id == "film-epilogue-rescued" ? "cg-05-rescued" :
                    cue.id == "film-epilogue-missing" ? "cg-05-missing" : null;
                if (path != null) cue.illustration = AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/NeonTeahouse/Cinematics/ProductionCG20261024/" + path + ".png");
                else if (cue.id == "film-epilogue-fire" || cue.id == "film-04")
                    cue.illustration = Background("bg-qujiang-rain-missing");
                else if (cue.id.StartsWith("film-02-", StringComparison.Ordinal))
                    cue.illustration = Background("bg-memory-clearing-limited-view");
                else if (cue.id.StartsWith("film-03-", StringComparison.Ordinal))
                    cue.illustration = Background("bg-danfeng-outer-passage");
                else if (cue.id == "film-epilogue-partner")
                    cue.illustration = Background("bg-qujiang-cooling-fire");
                else if (cue.id == "film-epilogue-sheltered" ||
                    cue.id == "film-epilogue-fox" || cue.id == "film-epilogue-ashes")
                    cue.illustration = Background("teahouse-backroom-night");
                else if (cue.illustration == null) cue.illustration = Background("bg-teahouse-current");
            }
            foreach (var cue in media.cues.Where(x => x.id == "cg-ending-old-aroma" || x.id == "cg-ending-quiet-light"))
            {
                cue.illustration = AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/NeonTeahouse/Cinematics/ProductionCG20261024/" + cue.id + ".png");
                cue.illustrationVariants = Array.Empty<CinematicIllustrationVariant>();
            }
        }

        public static string[] MissingFallbackBackgrounds(CinematicCatalog media)
        {
            var missing = new System.Collections.Generic.List<string>();
            foreach (var cue in media.cues ?? Array.Empty<CinematicCue>())
            {
                var ids = cue?.fallbackBackgroundIds ?? Array.Empty<string>();
                for (var page = 0; page < ids.Length; page++)
                    if (!string.IsNullOrWhiteSpace(ids[page]) && AssetDatabase.LoadAssetAtPath<Sprite>(
                        "Assets/NeonTeahouse/Resources/NarrativeBackgrounds/" + ids[page] + ".png") == null)
                        missing.Add(cue.id + ": fallback page " + (page + 1) + " is missing " + ids[page] +
                            "; the original cue illustration will be used.");
            }
            return missing.ToArray();
        }

        [MenuItem("Neon Teahouse/Cinematics/Validate Bindings")]
        public static void ValidateBindings()
        {
            var media = AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CatalogPath);
            if (media == null) throw new InvalidOperationException("Install the cinematic catalog first.");
            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var errors = media.Validate(narrative);
            if (errors.Length > 0) throw new InvalidOperationException(string.Join("; ", errors));
            foreach (var warning in MissingFallbackBackgrounds(media)) Debug.LogWarning(warning);
            var report = new {
                cueCount = media.cues.Length, assignedImages = media.cues.Count(x => x.illustration != null),
                assignedVideos = media.cues.Count(x => x.video != null), voiceBindings = media.voices.Length,
                assignedVoices = media.voices.Count(x => x.audio != null)
            };
            Debug.Log("Cinematic bindings valid: " + JsonUtility.ToJson(new Readiness {
                cues = report.cueCount, images = report.assignedImages, videos = report.assignedVideos,
                voiceSlots = report.voiceBindings, voices = report.assignedVoices
            }));
            Selection.activeObject = media;
        }
        [Serializable] private sealed class Readiness { public int cues, images, videos, voiceSlots, voices; }

        [MenuItem("Neon Teahouse/Cinematics/Sync Fallback Captions Only")]
        public static void SyncFallbackCaptionsOnly()
        {
            var authored = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            var media = AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CatalogPath);
            if (media == null) throw new InvalidOperationException("Install the cinematic catalog first.");
            var updated = 0;
            foreach (var cue in media.cues ?? Array.Empty<CinematicCue>())
            {
                var src = authored.cues.FirstOrDefault(x => x != null && x.id == cue.id);
                if (src == null || src.fallbackCaptions == null || src.fallbackCaptions.Length == 0) continue;
                cue.fallbackCaptions = src.fallbackCaptions;
                updated++;
            }
            var narrative = FourDayNarrativeContent.Load(File.ReadAllText("Assets/NeonTeahouse/Data/four-day-narrative.json"));
            var errors = media.Validate(narrative);
            if (errors.Length > 0) throw new InvalidOperationException(string.Join("; ", errors));
            EditorUtility.SetDirty(media);
            AssetDatabase.SaveAssets();
            Debug.Log("Synced fallbackCaptions for " + updated + " cinematic cues without modifying media references.");
        }

        [MenuItem("Neon Teahouse/Cinematics/Open Catalog")]
        private static void OpenCatalog() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<CinematicCatalog>(CatalogPath);
    }
}

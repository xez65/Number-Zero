#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;
using Live2D.Cubism.Framework.Expression;
using Live2D.Cubism.Framework.Motion;
using Live2D.Cubism.Rendering;
using NeonTeahouse.Content;
using NeonTeahouse.Flow;
using NeonTeahouse.Tea;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NeonTeahouse.Tests
{
    [DefaultExecutionOrder(32000)]
    public sealed class CharacterStageVisualObservation : MonoBehaviour
    {
        public CubismModel Model;
        public int Frame = -1;
        [NonSerialized] public Dictionary<string, float> Values = new Dictionary<string, float>();
        public readonly List<PlaybackSample> Playback = new List<PlaybackSample>();
        public sealed class PlaybackSample
        {
            public int MotionVersion, ExpressionVersion;
            public string MotionTag;
            public CubismExpressionData Expression;
            public float Time, MotionEnd;
        }
        private void LateUpdate()
        {
            if (Model == null || !Model.IsRevived || Model.Parameters == null) return;
            Values = Model.Parameters.ToDictionary(p => p.Id, p => p.Value);
            Frame = Time.frameCount; // Read only, after normal Unity/Cubism updates.
            var presenter = GetComponentInParent<CubismCharacterPresenter>();
            if (presenter == null) return;
            var ec = Model.GetComponent<CubismExpressionController>();
            var mc = Model.GetComponent<CubismMotionController>();
            var expressions = ec?.ExpressionsList?.CubismExpressionObjects;
            int index = ec == null ? -1 : ec.CurrentExpressionIndex;
            var records = mc?.GetFadeStates()?.Where(s => s != null).SelectMany(s => s.GetPlayingMotions()).ToArray();
            Playback.Add(new PlaybackSample { MotionVersion = presenter.MotionRequestVersion,
                ExpressionVersion = presenter.ExpressionRequestVersion, MotionTag = presenter.CurrentMotionTag,
                Expression = expressions != null && index >= 0 && index < expressions.Length ? expressions[index] : null,
                Time = UnityEngine.Time.time, MotionEnd = records != null && records.Length > 0 ? records[records.Length - 1].EndTime : float.PositiveInfinity });
        }
    }

    public sealed class CharacterStageVisualTests
    {
        const string AssetsRoot = "Assets/NeonTeahouse/";
        const int Layer = 31, Width = 1920, Height = 1080;
        readonly List<string> failures = new List<string>();
        readonly List<Evidence> ledger = new List<Evidence>();
        readonly Day1Content[] nights = new Day1Content[4];
        readonly Day1CueTable[] tables = new Day1CueTable[4];
        readonly Dictionary<string, int> firstVisible = new Dictionary<string, int>();
        readonly Dictionary<string, int> feedbackExpressionVersions = new Dictionary<string, int>();
        readonly List<string> firstSpoken = new List<string>();
        readonly HashSet<string> observedFormalCues = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<CubismCharacterPresenter, (int motion, int expression)> beforeRenderVersions = new Dictionary<CubismCharacterPresenter, (int motion, int expression)>();
        readonly Dictionary<string, float> beforeRenderParameters = new Dictionary<string, float>();
        string expectedDialogueGuest, expectedStagePage;
        int expectedGuestNight;
        GameObject root;
        Scene scene;
        Canvas canvas;
        Camera camera;
        SpriteRenderer background;
        Material backgroundMaterial;
        CharacterStagePresenter stage;
        CharacterModelRegistry registry;
        Day1View view;
        Day1Content content;
        Day1Flow flow;
        TeaCatalog catalog;
        Day1Snapshot state;
        string directory, provenance = "uninitialized", backgroundPath, outcome = "incomplete";
        int commands, shots;
        float started, renderRequestTime;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            failures.Clear(); ledger.Clear(); firstVisible.Clear(); firstSpoken.Clear(); feedbackExpressionVersions.Clear();
            observedFormalCues.Clear(); beforeRenderVersions.Clear(); beforeRenderParameters.Clear();
            expectedDialogueGuest = expectedStagePage = null; expectedGuestNight = 0;
            flow = null; state = null; content = null; directory = null;
            root = null; stage = null; view = null; backgroundMaterial = null; scene = default;
            provenance = "uninitialized"; backgroundPath = null;
            commands = shots = 0; outcome = "incomplete"; started = Time.realtimeSinceStartup;
            // Refuse a loaded application instead of disabling its Bootstrap or touching saves.
            Assert.IsEmpty(Object.FindObjectsByType<NeonTeahouse.Day1Bootstrap>(FindObjectsInactive.Include));
            Assert.IsFalse(Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).Any(r => r.gameObject.layer == Layer), "Capture layer 31 must be unused.");
            Assert.That(Time.timeScale, Is.GreaterThan(0), "Natural playback needs an advancing clock.");
            var destination = Environment.GetEnvironmentVariable("DAY1_EVIDENCE_DIR");
            Assert.IsTrue(Path.IsPathRooted(destination ?? "") && Directory.Exists(destination), "Coordinator must supply an existing absolute DAY1_EVIDENCE_DIR.");
            directory = Path.Combine(destination, "CharacterStageVisual-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            registry = Load<CharacterModelRegistry>(AssetsRoot + "Characters/CharacterModelRegistry.asset");
            Assert.IsEmpty(registry.Validate());
            foreach (var n in Enumerable.Range(1, 4))
            {
                nights[n - 1] = Day1ContentLoader.Load(Data("day" + n + ".json"), DayContentShape.ForDay(n));
                tables[n - 1] = Day1CueTable.Load("day" + n + ".cues.json", Data("day" + n + ".cues.json"));
                Assert.IsEmpty(tables[n - 1].ValidateAgainst(nights[n - 1]));
            }
            catalog = TeaCatalog.Load(Data("tea.json"));
            scene = SceneManager.CreateScene("CharacterStageVisual-owned-" + Guid.NewGuid().ToString("N"));
            root = new GameObject("CharacterStageVisual owned objects");
            SceneManager.MoveGameObjectToScene(root, scene);
            camera = Child("CaptureCamera").AddComponent<Camera>();
            camera.enabled = false; camera.orthographic = true; camera.orthographicSize = 5.4f;
            camera.transform.position = new Vector3(0, 0, -10); camera.aspect = (float)Width / Height;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.04f, .04f, .08f, 1);
            camera.cullingMask = 1 << Layer;
            background = Child("Night background").AddComponent<SpriteRenderer>();
            backgroundMaterial = new Material(Load<Material>(AssetsRoot + "Art/Day1/background/day1-background-opaque.mat"));
            background.sharedMaterial = backgroundMaterial; background.sortingOrder = 0;
            Assert.That(backgroundMaterial.renderQueue, Is.LessThanOrEqualTo(2500), "Background must precede the Cubism URP pass.");
            stage = Child("CharacterSlot").AddComponent<CharacterStagePresenter>(); stage.Configure(registry);
            var ui = Child("Canvas"); canvas = ui.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = ui.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            ui.AddComponent<GraphicRaycaster>(); view = Day1View.Create(ui.transform);
            view.CommandRequested += Dispatch; // Existing AdvanceButton -> OnAdvanceClicked -> this event.
            view.MenuOpenRequested += () => { view.ShowMenu(true); stage.Suspend(); };
            view.ContinueRequested += () => { view.CloseMenu(); Render(); };
            view.GateAdvanceRequested += () => Dispatch(Day1Command.CommitDayAndAdvance());
            var eriSpeaker = registry.FindCustomer("eri")?.speaker ?? "要乐奈";
            foreach (var row in nights[1].introLines ?? Array.Empty<DialogueLine>())
                if (row.speaker == "绘里") row.speaker = eriSpeaker;
            foreach (var row in nights[1].departureLines ?? Array.Empty<DialogueLine>())
                if (row.speaker == "绘里") row.speaker = eriSpeaker;
            foreach (var row in nights[1].identityRevealLines ?? Array.Empty<DialogueLine>())
                if (row.speaker == "绘里") row.speaker = eriSpeaker;
            foreach (var row in nights[1].conversation?.previewLines ?? Array.Empty<DialogueLine>())
                if (row.speaker == "绘里") row.speaker = eriSpeaker;
            foreach (var row in nights[1].supportingBeatLines ?? Array.Empty<ConditionalDialogueLine>())
                if (row.speaker == "绘里") row.speaker = eriSpeaker;
            foreach (var row in nights[1].postConversationLines ?? Array.Empty<ConditionalDialogueLine>())
                if (row.speaker == "绘里") row.speaker = eriSpeaker;
            foreach (var variant in nights[1].departureVariants ?? Array.Empty<DepartureVariant>())
                foreach (var row in variant.lines ?? Array.Empty<DialogueLine>())
                    if (row.speaker == "绘里") row.speaker = eriSpeaker;
            view.CloseMenu();
            for (var d = Time.realtimeSinceStartup + 2f; view.ScreenTransitionBlocked && Time.realtimeSinceStartup < d;) yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ExceptionDispatchInfo failure = null;
            AsyncOperation unload = null;
            try
            {
                if (directory != null && Directory.Exists(directory))
                    File.WriteAllText(Path.Combine(directory, "ledger.json"), JsonUtility.ToJson(new Run {
                        test = TestContext.CurrentContext.Test.Name, status = outcome,
                        runnerStatus = TestContext.CurrentContext.Result.Outcome.Status.ToString(),
                        elapsedSeconds = Time.realtimeSinceStartup - started, errors = failures.ToArray(), entries = ledger.ToArray()
                    }, true));
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                if (root != null) Object.Destroy(root);
                if (backgroundMaterial != null) Object.Destroy(backgroundMaterial);
                if (scene.IsValid() && scene.isLoaded) unload = SceneManager.UnloadSceneAsync(scene);
                directory = null;
            }
            yield return null;
            if (unload != null) yield return unload;
            failure?.Throw();
        }

        [UnityTest] public IEnumerator Taki_OwnFormalProfile() => Identity("taki", 1);
        [UnityTest] public IEnumerator Suyo_OwnFormalProfile() => Identity("suyo", 1);
        [UnityTest] public IEnumerator Eri_OwnFormalProfile() => Identity("eri", 2);
        [UnityTest] public IEnumerator Tomori_OwnFormalProfile() => Identity("tomori", 3);
        [UnityTest] public IEnumerator Sakiko_OwnFormalProfile() => Identity("sakiko", 4);
        [UnityTest] public IEnumerator Anon_CONFIGURATION_ONLY() => Identity("anon", 1);

        [UnityTest]
        public IEnumerator DialogueModels_ContributePixelsInAssignedHalves()
        {
            content = nights[0];
            state = new Day1Snapshot { schema = content.saveSchemaVersion, day = 1 };
            state.settings.presenterMode = PresenterMode.CubismPrimary;
            var rows = DayLineSequences.OpeningWithCueKeys(content, state.flags, 1);
            state.openingLineIndex = Enumerable.Range(0, rows.Count).First(i => rows[i].Line.speaker == registry.FindCustomer("suyo").speaker);
            provenance = "CONFIGURATION RENDERING FIXTURE: authored day1 intro; Canvas disabled and clock frozen; same-frame render-controller subtraction with unchanged and restored framebuffer controls; no emotion or earned-route claim.";
            Render(); yield return SettleVisible();
            Visible("taki", "suyo");
            float clock = Time.timeScale;
            bool canvasEnabled = canvas.enabled;
            try
            {
                canvas.enabled = false;
                Time.timeScale = 0;
                for (int i = 0; i < 3; i++) yield return null;
                foreach (var id in new[] { "taki", "suyo" })
                {
                    var presenter = Presenter(id);
                    var controller = presenter.GetComponentInChildren<CubismRenderController>(true);
                    Assert.IsNotNull(controller); Assert.IsTrue(controller.enabled);
                    var baseline = Capture("render-contribution-" + id + "-visible");
                    var unchanged = Capture("render-contribution-" + id + "-unchanged");
                    Assert.IsTrue(baseline.SequenceEqual(unchanged), "Repeated same-frame rendering must be stable before attribution.");
                    Color32[] hidden;
                    try
                    {
                        controller.enabled = false;
                        hidden = Capture("render-contribution-" + id + "-disabled");
                    }
                    finally { controller.enabled = true; }
                    var restored = Capture("render-contribution-" + id + "-restored");
                    Assert.IsTrue(baseline.SequenceEqual(restored), "Restoring the controller in the same frame must restore the exact framebuffer.");
                    int count = 0, minX = Width, maxX = -1, minY = Height, maxY = -1;
                    for (int y = 0; y < Height; y++) for (int x = 0; x < Width; x++)
                    {
                        int index = y * Width + x;
                        var a = baseline[index]; var b = hidden[index];
                        if (Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b) <= 24) continue;
                        count++; minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                        minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                    }
                    Record("RENDER CONTRIBUTION " + id + ": pixels=" + count + "; bounds=" + minX + "," + minY + ".." + maxX + "," + maxY +
                        "; controller local position=" + controller.transform.localPosition + "; scale=" + controller.transform.localScale +
                        "; parent local position=" + controller.transform.parent.localPosition + "; scale=" + controller.transform.parent.localScale);
                    Check(count > 10000 && maxY - minY > 500, id + " must contribute a full-size character to the final camera output.");
                    Check(id == "taki" ? maxX < Width / 2 : minX >= Width / 2,
                        id + " must contribute pixels only within its assigned dialogue half.");
                    for (int i = 0; i < 3; i++) yield return null;
                }
            }
            finally { Time.timeScale = clock; canvas.enabled = canvasEnabled; }
            Finish();
        }

        IEnumerator Identity(string id, int night)
        {
            var profile = registry.characters.Single(p => p.characterId == id);
            content = nights[night - 1]; state = new Day1Snapshot { schema = content.saveSchemaVersion, day = night };
            state.settings.presenterMode = PresenterMode.CubismPrimary;
            provenance = "CONFIGURATION FIXTURE: public snapshot selects authored intro; no earned campaign claim; empty flags, no conditional rows.";
            if (id == "anon")
            {
                content = JsonUtility.FromJson<Day1Content>(JsonUtility.ToJson(content));
                // Deliberately disclosed speaker substitution, never formal plot evidence.
                content.introLines[2].speaker = profile.speaker;
                content.introLines[2].text = "CONFIGURATION FIXTURE ONLY — anon — " + content.introLines[2].text;
                provenance = "CONFIGURATION FIXTURE ONLY: cloned day1.intro[2] speaker replaced with 千早爱音; text prefixed; no formal appearance asserted.";
            }
            var rows = DayLineSequences.OpeningWithCueKeys(content, state.flags, night);
            state.openingLineIndex = Enumerable.Range(0, rows.Count).First(i => rows[i].Line.speaker == profile.speaker && rows[i].LineKey != null);
            Render(); yield return SettleVisible();
            var p = Presenter(id); Assert.IsNotNull(p); var model = p.GetComponentInChildren<CubismModel>(true);
            Assert.IsNotNull(model.Moc); Assert.IsTrue(model.IsRevived);
            Assert.AreSame(profile.modelPrefab.GetComponentInChildren<CubismModel>(true).Moc, model.Moc, "Stage-owned instance must use this formal prefab's own Moc asset.");
            Assert.AreSame(profile, p.Profile);
            // Exercise captures its first baseline only after neutral recovery and fade-out.
            foreach (var tag in new[] { profile.idleTag, profile.listenTag, profile.pressureTag, profile.resolveTag })
                yield return Exercise(p, tag, null, "CONFIGURATION-motion-" + tag);
            foreach (var tag in new[] { profile.concernedTag, profile.relievedTag })
            {
                yield return Exercise(p, profile.idleTag, tag, "CONFIGURATION-expression-" + tag);
                yield return IsolatedExpressionEffect(profile, tag);
            }
            Finish();
        }

        // Separate from Stage playback/captures: fresh, non-rendering instances isolate the
        // imported SDK expression operation. No presenter, plot, or emotion-semantic claim.
        IEnumerator IsolatedExpressionEffect(CharacterModelProfile profile, string tag)
        {
            Assert.IsTrue(profile.TryGetExpression(tag, out var binding));
            Assert.IsNotNull(binding.expression); Assert.IsNotNull(binding.expression.Parameters);
            Assert.IsNotNull(profile.neutralExpression, "Isolation needs this profile's real neutral asset.");
            Assert.IsNotNull(profile.neutralExpression.Parameters);
            Assert.IsEmpty(profile.neutralExpression.Parameters);
            float fadeIn = binding.expression.FadeInTime < 0 ? 1f : binding.expression.FadeInTime;
            float neutralFadeIn = profile.neutralExpression.FadeInTime < 0 ? 1f : profile.neutralExpression.FadeInTime;
            Assert.IsFalse(float.IsNaN(fadeIn) || float.IsInfinity(fadeIn) || float.IsNaN(neutralFadeIn) || float.IsInfinity(neutralFadeIn));
            const float tolerance = .0001f;
            string savedProvenance = provenance;
            var fixture = Child("CONFIGURATION isolated expression " + profile.characterId + "/" + tag);
            fixture.SetActive(false);
            var list = ScriptableObject.CreateInstance<CubismExpressionList>(); list.hideFlags = HideFlags.DontSave;
            list.CubismExpressionObjects = new[] { profile.neutralExpression, binding.expression };
            provenance += " | ISOLATION CONFIGURATION FIXTURE ONLY: two fresh formal-prefab instances; identical default parameters; imported expression versus profile neutral; other behaviours and rendering disabled on instances; no Stage dispatch, plot, visual, or semantic emotion proof.";
            try
            {
                Record("ISOLATION fixture starting: " + profile.characterId + "/" + tag + "; expression=" +
                    AssetDatabase.GetAssetPath(binding.expression) + "; neutral=" + AssetDatabase.GetAssetPath(profile.neutralExpression) + "; parameter effect pending.");
                var instances = new[] {
                    Object.Instantiate(profile.modelPrefab, fixture.transform, false),
                    Object.Instantiate(profile.modelPrefab, fixture.transform, false)
                };
                var models = instances.Select(x => x.GetComponentInChildren<CubismModel>(true)).ToArray();
                var controllers = instances.Select(x => x.GetComponentInChildren<CubismExpressionController>(true)).ToArray();
                var probes = new CharacterStageVisualObservation[2];
                var disabled = new HashSet<string>();
                for (int i = 0; i < instances.Length; i++)
                {
                    var model = models[i]; Assert.IsNotNull(model); Assert.IsNotNull(controllers[i]);
                    Assert.AreSame(profile.modelPrefab.GetComponentInChildren<CubismModel>(true).Moc, model.Moc);
                    Assert.AreEqual(1, instances[i].GetComponentsInChildren<CubismModel>(true).Length);
                    Assert.AreEqual(1, instances[i].GetComponentsInChildren<CubismExpressionController>(true).Length);
                    Assert.AreSame(model.gameObject, controllers[i].gameObject);
                    Assert.IsNotNull(model.GetComponent<CubismUpdateController>());
                    Assert.IsNotNull(model.GetComponent<CubismParameterStore>());
                    foreach (var behaviour in instances[i].GetComponentsInChildren<Behaviour>(true))
                    {
                        // Disabled SDK updatables guard enabled in OnLateUpdate even though
                        // CubismUpdateController still registers them. Disabling motion also
                        // prevents its PlayableGraph from writing parameters; disable Animator too.
                        bool keep = behaviour == model || behaviour == controllers[i] ||
                            behaviour is CubismUpdateController || behaviour is CubismParameterStore;
                        if (!keep && behaviour.enabled) disabled.Add(behaviour.GetType().FullName);
                        behaviour.enabled = keep;
                    }
                    foreach (var renderer in instances[i].GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
                    controllers[i].ExpressionsList = list; controllers[i].CurrentExpressionIndex = 0;
                    probes[i] = model.gameObject.AddComponent<CharacterStageVisualObservation>(); probes[i].Model = model;
                    instances[i].SetActive(true);
                }
                Assert.AreEqual(controllers[0].UseLegacyBlendCalculation, controllers[1].UseLegacyBlendCalculation);
                int enabledFrame = Time.frameCount; fixture.SetActive(true);
                yield return WaitFor(() => models.All(m => m.IsRevived) && probes.All(p => p.Frame > enabledFrame), "isolated models' natural initialization");
                var initial = models[0].Parameters.ToDictionary(p => p.Id, p => p.DefaultValue);
                foreach (var model in models)
                {
                    CollectionAssert.AreEquivalent(initial.Keys, model.Parameters.Select(p => p.Id));
                    foreach (var parameter in model.Parameters) parameter.Value = initial[parameter.Id];
                    // One initial seed, following existing playback tests. Subsequent restore,
                    // save, expression evaluation and Core updates are entirely SDK/Unity driven.
                    model.GetComponent<CubismParameterStore>().SaveParameters();
                }
                var targets = new HashSet<string>(binding.expression.Parameters.Select(p => p.Id));
                Assert.IsNotEmpty(targets, "An empty expression cannot establish a parameter effect.");
                foreach (var id in targets) Assert.IsTrue(initial.ContainsKey(id), "Imported expression destination missing: " + id);
                yield return WaitSeconds((neutralFadeIn + .15f) / Time.timeScale);
                for (int frame = 0; frame < 3; frame++)
                {
                    yield return null;
                    foreach (var probe in probes)
                    {
                        Assert.That(probe.Frame, Is.GreaterThanOrEqualTo(Time.frameCount - 1));
                        Assert.IsTrue(initial.All(v => probe.Values.TryGetValue(v.Key, out var value) &&
                            !float.IsNaN(value) && Mathf.Abs(value - v.Value) <= tolerance), "Both neutral instances must preserve the identical initial parameters.");
                    }
                }
                int requestedFrame = Time.frameCount, lastFrame = -1, effectSamples = 0;
                controllers[1].CurrentExpressionIndex = 1;
                float until = Time.realtimeSinceStartup + (fadeIn + neutralFadeIn + .5f) / Time.timeScale + 2f;
                while (Time.realtimeSinceStartup < until)
                {
                    yield return null;
                    Assert.That(probes[0].Frame, Is.GreaterThanOrEqualTo(Time.frameCount - 1));
                    Assert.AreEqual(probes[0].Frame, probes[1].Frame, "Compare the same completed LateUpdate frame.");
                    if (probes[0].Frame <= requestedFrame || probes[0].Frame == lastFrame) continue;
                    lastFrame = probes[0].Frame;
                    Assert.AreEqual(0, controllers[0].CurrentExpressionIndex);
                    Assert.AreEqual(1, controllers[1].CurrentExpressionIndex);
                    Assert.AreSame(binding.expression, controllers[1].ExpressionsList.CubismExpressionObjects[1]);
                    Assert.IsTrue(initial.All(v => probes[0].Values.TryGetValue(v.Key, out var value) &&
                        !float.IsNaN(value) && Mathf.Abs(value - v.Value) <= tolerance), "Neutral control drift invalidates expression attribution.");
                    Assert.IsTrue(initial.Where(v => !targets.Contains(v.Key)).All(v => probes[1].Values.TryGetValue(v.Key, out var value) &&
                        !float.IsNaN(value) && Mathf.Abs(value - v.Value) <= tolerance), "Non-target drift invalidates isolation.");
                    Assert.IsTrue(probes[1].Values.Values.All(v => !float.IsNaN(v) && !float.IsInfinity(v)));
                    bool changed = targets.Any(id => Mathf.Abs(probes[1].Values[id] - probes[0].Values[id]) > tolerance);
                    effectSamples = changed ? effectSamples + 1 : 0;
                    if (effectSamples >= 3) break;
                }
                var comparison = new ExpressionComparisonEvidence {
                    id = profile.characterId, tag = tag, profile = AssetDatabase.GetAssetPath(profile), prefab = AssetDatabase.GetAssetPath(profile.modelPrefab),
                    expression = AssetDatabase.GetAssetPath(binding.expression), neutral = AssetDatabase.GetAssetPath(profile.neutralExpression),
                    legacyBlend = controllers[1].UseLegacyBlendCalculation, requestedFrame = requestedFrame,
                    neutralObservedFrame = probes[0].Frame, expressionObservedFrame = probes[1].Frame, consecutiveEffectSamples = effectSamples,
                    tolerance = tolerance, disabledComponents = disabled.OrderBy(x => x).ToArray(),
                    initialParameters = initial.Select(v => new ParameterEvidence { id = v.Key, value = v.Value }).ToArray(),
                    targets = binding.expression.Parameters.Select(p => new ExpressionTargetEvidence {
                        id = p.Id, blend = p.Blend.ToString(), operationValue = p.Value, initial = initial[p.Id],
                        neutral = probes[0].Values[p.Id], expression = probes[1].Values[p.Id], delta = probes[1].Values[p.Id] - probes[0].Values[p.Id]
                    }).ToArray()
                };
                Record("ISOLATED PARAMETER EFFECT: " + profile.characterId + "/" + tag +
                    "; SDK expression selected directly on fixture; effect relative to stable neutral=" + (effectSamples >= 3) +
                    "; at least one imported target differs for three consecutive late observations; no per-target universal effect or production blend magnitude claimed; combined visual change not measured in this fixture; semantic emotion UNCONFIRMED.", comparison: comparison);
                Check(effectSamples >= 3, profile.characterId + "/" + tag + " isolated imported expression must change a mapped target relative to neutral; Stage idle/pixel deltas cannot satisfy this assertion");
            }
            finally
            {
                fixture.SetActive(false); Object.Destroy(fixture); Object.Destroy(list); provenance = savedProvenance;
            }
            yield return null;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator EarnedFourNights_AuthoredCues_Visibility_Retention_Menu()
        {
            BeginCampaign();
            var expectedCues = new HashSet<string>(StringComparer.Ordinal);
            for (int night = 1; night <= 4; night++)
            {
                foreach (var row in DayLineSequences.OpeningWithCueKeys(content, state.flags, night))
                    if (tables[night - 1].TryGet(row.LineKey, out _)) expectedCues.Add(row.LineKey);
                string retained = null; bool retainedOnTaki = false, retainedOnNarrator = false;
                while (flow.Snapshot.phase == Day1Phase.Intro)
                {
                    yield return SettleVisible();
                    var speaker = registry.FindSpeaker(view.CurrentDialogueLine?.speaker);
                    if (speaker != null && !firstSpoken.Contains(speaker.characterId)) firstSpoken.Add(speaker.characterId);
                    if (night == 2 && speaker?.characterId == "suyo") retained = "suyo";
                    if (night == 2 && retained != null && (speaker?.characterId == "taki" || view.CurrentDialogueLine?.speaker == "旁白"))
                    {
                        Visible("taki", retained); retainedOnTaki |= speaker?.characterId == "taki";
                        retainedOnNarrator |= view.CurrentDialogueLine?.speaker == "旁白";
                    }
                    if (night == 2 && speaker?.characterId == "eri") retained = null;
                    yield return AuthoredCue();
                    Capture("formal-night" + night + "-opening-" + state.openingLineIndex);
                    PressCommand(view.AdvanceButton, Day1CommandType.AdvanceOpening); yield return null;
                }
                if (night == 2) { Check(retainedOnTaki, "Branch suyo retained on protagonist line"); Check(retainedOnNarrator, "Branch suyo retained on narrator lines"); }
                yield return SettleVisible(); Visible(content.customer.id); Capture("formal-ready"); yield return MenuRoundTrip();
                PressCommand(view.ObserveButton, Day1CommandType.Observe); yield return WaitScreenReady();
                PressCommand(view.AdvanceButton, Day1CommandType.ReturnToReady); yield return WaitScreenReady();
                PressCommand(view.ConversationButton, Day1CommandType.OpenConversation); yield return WaitScreenReady();
                for (int i = 0; i < 40 && !view.ChoicesPanel.activeInHierarchy; i++)
                { yield return SettleVisible(); Capture("formal-conversation"); PressCommand(view.AdvanceButton, Day1CommandType.AdvanceConversation); yield return WaitScreenReady(); }
                Assert.IsTrue(view.ChoicesPanel.activeInHierarchy); PressCommand(view.ChoiceButtons[0], Day1CommandType.ChooseConversation);
                yield return WaitScreenReady();
                // First authored choices earn variants/kept/accountability/triangulate; no injected flags.
                yield return Brew(false); Assert.AreEqual("A", state.grade);
                yield return Feedback(); PressCommand(ButtonIn(view.FeedbackPanel, "ContinueButton"), Day1CommandType.ContinueFeedback); yield return WaitScreenReady();
                if (night == 4) { PressCommand(view.ChoiceButtons[0], Day1CommandType.ChoosePostTea); yield return WaitScreenReady(); }
                foreach (var row in DayLineSequences.DepartureWithCueKeys(content, state.flags, night))
                    if (tables[night - 1].TryGet(row.LineKey, out _)) expectedCues.Add(row.LineKey);
                if (night == 4)
                    foreach (var entry in tables[night - 1].Entries.Where(e => e.lineKey.StartsWith("4.identityReveal.", StringComparison.Ordinal)))
                        expectedCues.Add(entry.lineKey);
                for (int i = 0; i < 80 && (state.phase == Day1Phase.IdentityReveal || state.phase == Day1Phase.Departure); i++)
                { yield return SettleVisible(); yield return AuthoredCue(); Capture("formal-" + state.phase); PressCommand(view.AdvanceButton, state.phase == Day1Phase.IdentityReveal ? Day1CommandType.AdvanceIdentityReveal : Day1CommandType.AdvanceDeparture); yield return WaitScreenReady(); }
                Assert.AreEqual(Day1Phase.DayComplete, state.phase);
                yield return WaitScreenReady();
                PressCommand(view.AdvanceButton, Day1CommandType.OpenBackroom); yield return SettleVisible(); Visible("taki"); Capture("formal-backroom"); yield return MenuRoundTrip();
                view.JournalInput.text = "Isolated acceptance journal night " + night;
                PressCommand(view.SaveJournalButton, Day1CommandType.SaveJournal); yield return WaitScreenReady();
                Assert.AreEqual(Day1Phase.SliceComplete, state.phase);
                if (night < 4) { view.SetNextNightGate(nights[night].gate); Render(); yield return WaitScreenReady(); PressCommand(view.GateButton, Day1CommandType.CommitDayAndAdvance); yield return WaitScreenReady(); }
            }
            CollectionAssert.AreEqual(new[] { "taki", "suyo", "eri", "tomori", "sakiko" }, firstSpoken);
            foreach (var item in new[] { ("taki", 1), ("suyo", 1), ("eri", 2), ("tomori", 3), ("sakiko", 4) })
                Check(firstVisible.TryGetValue(item.Item1, out var day) && day == item.Item2, "First formal visibility " + item);
            Check(!firstVisible.ContainsKey("anon"), "anon never appears in formal campaign");
            Record("FORMAL cue coverage: expected=" + string.Join(",", expectedCues.OrderBy(k => k)) +
                "; observed=" + string.Join(",", observedFormalCues.OrderBy(k => k)) +
                "; unvisited authored cues=" + string.Join(",", tables.SelectMany(t => t.Entries).Select(e => e.lineKey).Where(k => !observedFormalCues.Contains(k))) +
                "; postConversation rows remain a combined response card without a current individual speaker; mutually exclusive branches are not covered by this route.");
            CollectionAssert.AreEquivalent(expectedCues, observedFormalCues, "Every authored cue reachable through this earned route must be observed without replay.");
            Finish();
        }

        [UnityTest]
        public IEnumerator EarnedNight1_CGrade_NoSpeaker_IdleNeutralFeedback()
        {
            BeginCampaign();
            yield return WaitScreenReady();
            for (int i = 0; i < 40 && state.phase == Day1Phase.Intro; i++) { PressCommand(view.AdvanceButton, Day1CommandType.AdvanceOpening); yield return WaitScreenReady(); }
            PressCommand(view.ObserveButton, Day1CommandType.Observe); yield return WaitScreenReady();
            PressCommand(view.AdvanceButton, Day1CommandType.ReturnToReady); yield return WaitScreenReady();
            PressCommand(view.ConversationButton, Day1CommandType.OpenConversation); yield return WaitScreenReady();
            for (int i = 0; i < 40 && !view.ChoicesPanel.activeInHierarchy; i++) { PressCommand(view.AdvanceButton, Day1CommandType.AdvanceConversation); yield return WaitScreenReady(); }
            PressCommand(view.ChoiceButtons[0], Day1CommandType.ChooseConversation); yield return WaitScreenReady();
            yield return Brew(true); Assert.AreEqual("C", state.grade); yield return Feedback(); Finish();
        }

        void BeginCampaign()
        {
            content = nights[0]; flow = new Day1Flow(content, catalog);
            Assert.IsTrue(flow.Dispatch(Day1Command.UpdateSettings(true, true, 1, PresenterMode.CubismPrimary)).Accepted);
            provenance = "FORMAL: isolated earned Day1Flow; real UI callbacks; choices[0] and actual tea grading; no shared save or Bootstrap."; Render();
        }
        void Dispatch(Day1Command command)
        {
            var result = flow.Dispatch(command); Assert.IsTrue(result.Accepted, command.Type + ": " + result.Message); commands++;
            if (command.Type == Day1CommandType.CommitDayAndAdvance)
            {
                var incoming = flow.Snapshot; content = nights[incoming.day - 1];
                incoming.trust = content.customer.initial.trust; incoming.stress = content.customer.initial.stress; incoming.nostalgia = content.customer.initial.nostalgia;
                flow = new Day1Flow(content, catalog, incoming); // Same incoming-customer reset as production gate.
            }
            Render(); Record("UI dispatch " + command.Type);
        }
        Day1CommandType expectedCommand;
        void PressCommand(Button button, Day1CommandType expected)
        {
            int before = commands; expectedCommand = expected; Day1CommandType? actual = null;
            Action<Day1Command> observe = c => actual = c.Type; view.CommandRequested += observe;
            try { Press(button); } finally { view.CommandRequested -= observe; }
            Assert.AreEqual(before + 1, commands, "Exactly one isolated flow dispatch");
            // Gate uses its existing GateAdvanceRequested event instead of CommandRequested.
            if (expected != Day1CommandType.CommitDayAndAdvance) Assert.AreEqual(expectedCommand, actual);
        }
        static void Press(Button b) { Assert.IsNotNull(b); Assert.IsTrue(b.gameObject.activeInHierarchy && b.interactable, b.name); b.onClick.Invoke(); }
        static Button ButtonIn(GameObject panel, string name) => panel.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
        IEnumerator Brew(bool poor)
        {
            PressCommand(view.BrewButton, Day1CommandType.OpenBrewing); yield return WaitScreenReady(); yield return SettleVisible(); Visible(content.customer.id); Capture("formal-brewing-before-feedback");
            var ideal = content.teaProfile.ideal; int n = state.day;
            Press(ButtonIn(view.TeaPanel, "Base:" + (poor ? "black" : ideal.@base)));
            Press(ButtonIn(view.TeaPanel, "Addon:" + (poor ? "mint" : ideal.addon)));
            Press(ButtonIn(view.TeaPanel, "Temperature:" + (poor || n == 3 ? 90 : 80)));
            Press(ButtonIn(view.TeaPanel, "Steep:" + (poor || n == 3 ? 90 : n == 1 ? 30 : 60)));
            feedbackExpressionVersions.Clear();
            foreach (var id in stage.VisibleCharacterIds)
                feedbackExpressionVersions.Add(id, Presenter(id).ExpressionRequestVersion);
            Press(ButtonIn(view.TeaPanel, "BrewConfirm"));
            yield return WaitScreenReady();
            PressCommand(ButtonIn(view.gameObject, "ConfirmButton"), Day1CommandType.Brew);
            yield return WaitScreenReady();
        }
        IEnumerator Feedback()
        {
            yield return SettleVisible(); Visible(content.customer.id);
            Check(view.CurrentDialogueLine == null, "Feedback has no current real dialogue speaker; idle-only contract applies.");
            var p = Presenter(content.customer.id); Assert.IsNotNull(p);
            Assert.IsTrue(feedbackExpressionVersions.TryGetValue(p.Profile.characterId, out var before), "Brewing must record the visible customer's expression version before feedback.");
            for (int frame = 0; frame < 8; frame++)
            {
                Check(p.ExpressionRequestVersion == before, "Speakerless feedback dispatches no expression for " + p.Profile.characterId);
                Check(NeutralSelected(p), "Speakerless feedback retains neutral selection for " + p.Profile.characterId);
                yield return null;
            }
            Check(p.ExpressionRequestVersion == before, "Speakerless feedback expression version remains unchanged after natural confirmation frames.");
            Check(NeutralSelected(p), "Speakerless feedback remains neutral.");
            Check(p.CurrentMotionTag == p.Profile.idleTag && MotionRecordSeen(p, p.Profile.idleTag, true), "Speakerless feedback retains its own live looping idle SDK record.");
            Record("FORMAL feedback: no current speaker; no grade expression or pressure request expected; identity remains the visible customer, not a fabricated speaker.");
            Capture("formal-feedback-" + state.grade + "-no-speaker-idle-neutral");
        }
        IEnumerator MenuRoundTrip()
        {
            var before = JsonUtility.ToJson(flow.Snapshot); var ids = stage.VisibleCharacterIds.ToArray();
            Press(view.TopMenuButton);
            for (var d = Time.realtimeSinceStartup + 2f; view.ScreenTransitionBlocked && Time.realtimeSinceStartup < d;) yield return null;
            yield return null; Assert.IsTrue(view.MenuVisible); Visible(); Capture("formal-menu-suspended");
            Assert.AreEqual(before, JsonUtility.ToJson(flow.Snapshot));
            foreach (var p in Presenters()) Check(!p.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled && r.gameObject.activeInHierarchy), "Menu hides " + p.Profile.characterId);
            Press(view.ContinueButton);
            for (var d = Time.realtimeSinceStartup + 2f; view.ScreenTransitionBlocked && Time.realtimeSinceStartup < d;) yield return null;
            yield return SettleVisible(); CollectionAssert.AreEquivalent(ids, stage.VisibleCharacterIds);
            Assert.AreEqual(before, JsonUtility.ToJson(flow.Snapshot)); Capture("formal-menu-return");
        }

        IEnumerator AuthoredCue()
        {
            var key = view.CurrentDialogueLineKey;
            if (!tables[state.day - 1].TryGet(key, out var cue)) yield break;
            var profile = registry.FindSpeaker(view.CurrentDialogueLine?.speaker); Assert.IsNotNull(profile);
            var p = Presenter(profile.characterId); Assert.IsNotNull(p);
            var before = beforeRenderVersions.TryGetValue(p, out var versions) ? versions : (motion: 0, expression: 0);
            var expectedMotion = cue.gestureTag;
            if (string.IsNullOrEmpty(expectedMotion))
            {
                switch (state.phase)
                {
                    case Day1Phase.Conversation: expectedMotion = profile.listenTag; break;
                    case Day1Phase.Brewing:
                    case Day1Phase.Feedback: expectedMotion = profile.pressureTag; break;
                    case Day1Phase.Departure:
                    case Day1Phase.Backroom: expectedMotion = profile.resolveTag; break;
                    default: expectedMotion = profile.idleTag; break;
                }
            }
            Assert.IsTrue(profile.TryGetMotion(expectedMotion, out var motion));
            CharacterExpressionBinding expression = null;
            var expectedExpression = cue.expressionTag;
            var expectsExpression = !profile.motionControlsExpression || !string.IsNullOrEmpty(expectedExpression);
            if (expectsExpression && string.IsNullOrEmpty(expectedExpression))
            {
                var fallback = Day1ExpressionCue.ForPhase(state.phase, state.grade);
                expectedExpression = fallback == CharacterExpression.Concerned ? profile.concernedTag :
                    fallback == CharacterExpression.Relieved ? profile.relievedTag : null;
            }
            if (!string.IsNullOrEmpty(expectedExpression)) Assert.IsTrue(profile.TryGetExpression(expectedExpression, out expression));
            var targets = expression == null ? motion.fade.ParameterIds : expression.expression.Parameters.Select(x => x.Id).ToArray();
            var probe = Observe(p);
            var baseline = beforeRenderParameters.Count > 0 ? new Dictionary<string, float>(beforeRenderParameters) : new Dictionary<string, float>(probe.Values);
            Assert.IsNotEmpty(baseline, "A natural parameter sample is required before measuring the row.");
            Record("FORMAL parameter baseline: " + (beforeRenderParameters.Count > 0 ? "sample at the normal Render boundary" : "first available natural observation after model initialization"));
            var image = Capture("formal-cue-" + key + "-observing");
            int baselineFrame = Time.frameCount;
            var others = stage.VisibleCharacterIds.Where(id => id != profile.characterId).Select(Presenter).ToArray();
            bool recordSeen = false, expressionSeen = !expectsExpression, changed = false;
            int pixels = 0;
            float end = Time.time + motion.fade.MotionLength + 1f;
            float wallEnd = Time.realtimeSinceStartup + 45f, nextCapture = Time.time + .2f;
            while (Time.time < end && Time.realtimeSinceStartup < wallEnd)
            {
                yield return null;
                Assert.AreEqual(key, view.CurrentDialogueLineKey);
                var mc = p.GetComponentInChildren<CubismMotionController>(true);
                recordSeen |= MotionRecordSeen(p, expectedMotion, expectedMotion == profile.idleTag) &&
                    mc.GetFadeStates().Where(s => s != null).SelectMany(s => s.GetPlayingMotions()).Any(r => r.Motion == motion.fade && r.StartTime >= renderRequestTime - .0001f);
                if (expectsExpression)
                {
                    var acceptedExpression = probe.Playback.FirstOrDefault(s => s.ExpressionVersion > before.expression);
                    expressionSeen = acceptedExpression != null && acceptedExpression.ExpressionVersion == before.expression + 1 &&
                        (expression == null ? acceptedExpression.Expression != null && acceptedExpression.Expression.Parameters.Length == 0 :
                            acceptedExpression.Expression == expression.expression);
                }
                if (probe.Frame > baselineFrame + 1)
                    changed |= targets.Any(id => baseline.TryGetValue(id, out var a) && probe.Values.TryGetValue(id, out var b) && Mathf.Abs(a - b) > .0001f);
                if (recordSeen && (!expectsExpression || (expressionSeen && p.ExpressionRequestVersion > before.expression)) &&
                    p.MotionRequestVersion > before.motion && changed && Time.time >= nextCapture)
                {
                    pixels = Math.Max(pixels, PixelDifference(image, Capture("formal-cue-" + key + "-natural-frame"), profile));
                    nextCapture = Time.time + .2f;
                    if (pixels > 20) break;
                }
            }
            Check(recordSeen && p.MotionRequestVersion > before.motion, "FORMAL " + key + " normal UI render accepted its exact configured SDK motion");
            if (expectsExpression)
            {
                Check(expressionSeen && p.ExpressionRequestVersion > before.expression, "FORMAL " + key + " normal UI render accepted its configured expression or neutral");
            }
            else
            {
                Check(p.ExpressionRequestVersion == before.expression && probe.Playback.All(s => s.ExpressionVersion == before.expression),
                    "FORMAL " + key + " motionControlsExpression leaves motion in charge when no expression override is requested");
            }
            Check(changed && pixels > 20, "FORMAL " + key + " natural target parameters and speaking-side pixels changed");
            for (int frame = 0; frame < 6; frame++) yield return null;
            if (expectsExpression)
                Check(probe.Playback.All(s => s.ExpressionVersion <= before.expression + 1) && p.ExpressionRequestVersion == before.expression + 1,
                    "FORMAL " + key + " accepts exactly one expression request throughout observation");
            else
                Check(p.ExpressionRequestVersion == before.expression,
                    "FORMAL " + key + " sends zero expression overrides when motionControlsExpression owns the expression");
            var acceptedMotion = probe.Playback.FirstOrDefault(s => s.MotionTag == expectedMotion && s.MotionVersion > before.motion);
            Check(acceptedMotion != null && acceptedMotion.MotionVersion == before.motion + 1,
                "FORMAL " + key + " accepts its intended motion exactly once");
            if (acceptedMotion != null)
            {
                Check(probe.Playback.All(s => s.MotionVersion <= acceptedMotion.MotionVersion ||
                    (expectedMotion != profile.idleTag && s.MotionVersion == acceptedMotion.MotionVersion + 1 &&
                        s.MotionTag == profile.idleTag && s.Time > acceptedMotion.MotionEnd)),
                    "FORMAL " + key + " motion versions advance only after the accepted SDK record naturally ends");
                Check(p.MotionRequestVersion == acceptedMotion.MotionVersion ||
                    (expectedMotion != profile.idleTag && Time.time > acceptedMotion.MotionEnd &&
                        p.MotionRequestVersion == acceptedMotion.MotionVersion + 1 && p.CurrentMotionTag == profile.idleTag &&
                        MotionRecordSeen(p, profile.idleTag, true)),
                    "FORMAL " + key + " unchanged row retains its motion or naturally recovers a live idle once");
                Record("FORMAL acceptance versions: motion=" + acceptedMotion.MotionVersion + "; expression=" + p.ExpressionRequestVersion +
                    "; accepted SDK motion end=" + acceptedMotion.MotionEnd + "; natural playback samples=" + probe.Playback.Count);
            }
            foreach (var other in others)
            {
                var previous = beforeRenderVersions.TryGetValue(other, out var prior) ? prior : (motion: 0, expression: 0);
                var observations = Observe(other).Playback;
                Check(other.ExpressionRequestVersion == previous.expression && observations.All(s => s.ExpressionVersion == previous.expression),
                    "FORMAL " + key + " normal render sends no expression to the non-speaking identity");
                Check(other.MotionRequestVersion >= previous.motion && other.MotionRequestVersion <= previous.motion + 1 &&
                    observations.All(s => s.MotionVersion <= previous.motion + 1 && s.MotionTag == other.Profile.idleTag),
                    "FORMAL " + key + " non-speaking identity receives at most its idle initialization");
                Check(NeutralSelected(other) && other.CurrentMotionTag == other.Profile.idleTag && MotionRecordSeen(other, other.Profile.idleTag, true),
                    "FORMAL " + key + " non-speaking identity stays neutral on its own live idle");
            }
            Record("FORMAL passive cue observation: " + key + "; motion=" + expectedMotion + "; expression=" + expectedExpression +
                "; SDK motion seen=" + recordSeen + "; imported expression selected=" + expressionSeen + "; target parameter delta=" + changed +
                "; combined pixel delta=" + pixels + "; no baseline override or cue replay; parameter/pixel changes include normal blending and do not isolate expression causality; semantic emotion UNCONFIRMED.");
            observedFormalCues.Add(key);
        }
        IEnumerator Exercise(CubismCharacterPresenter p, string motion, string expression, string label)
        {
            var profile = p.Profile; var key = view.CurrentDialogueLineKey; Assert.IsNotNull(key);
            Assert.AreSame(profile, registry.FindSpeaker(view.CurrentDialogueLine?.speaker), "Configuration playback requires this actual current speaker.");
            string savedProvenance = provenance;
            provenance += " | CONFIGURATION playback fixture on unchanged authored key: " + motion + "/" + expression + "; normal refresh, identical idle may be deduplicated; baseline waits for natural neutral recovery.";
            var baselineCue = new DayCueEntry { lineKey = key, gestureTag = profile.idleTag, note = "CONFIGURATION baseline override, not authored plot" };
            stage.Refresh(state, content, view, baselineCue);
            // A null baseline expression still selects the production phase default. Let its
            // request finish, recover to neutral, and fade out before measuring the baseline.
            for (int frame = 0; frame < 8; frame++) yield return null;
            yield return WaitFor(() => NeutralSelected(p), "configuration baseline natural neutral recovery " + profile.characterId);
            float fadeOut = (profile.expressions ?? Array.Empty<CharacterExpressionBinding>())
                .Where(x => x != null && x.expression != null).Select(x => x.expression.FadeOutTime < 0 ? 1f : x.expression.FadeOutTime).DefaultIfEmpty(0).Max();
            // The SDK retains prior expressions until the incoming neutral fade completes;
            // CubismPlayingExpression.Create maps negative fade durations to one second.
            float neutralFadeIn = profile.neutralExpression == null ? 0 : profile.neutralExpression.FadeInTime < 0 ? 1f : profile.neutralExpression.FadeInTime;
            Assert.IsFalse(float.IsNaN(fadeOut) || float.IsInfinity(fadeOut) || float.IsNaN(neutralFadeIn) || float.IsInfinity(neutralFadeIn), "Baseline needs finite imported expression fade durations.");
            yield return WaitSeconds((Mathf.Max(fadeOut, neutralFadeIn) + .35f) / Time.timeScale);
            Assert.IsTrue(NeutralSelected(p), "Baseline must not capture an unfinished authored or phase expression.");
            Assert.AreEqual(profile.idleTag, p.CurrentMotionTag);
            Assert.IsTrue(MotionRecordSeen(p, profile.idleTag, true), "Baseline needs its own live looping idle.");
            var probe = Observe(p); yield return null;
            var baseline = new Dictionary<string, float>(probe.Values); var image = Capture(label + "-baseline-neutral-idle");
            int mv = p.MotionRequestVersion, ev = p.ExpressionRequestVersion;
            bool sameIdle = motion == profile.idleTag && p.CurrentMotionTag == motion && mv > 0;
            var others = stage.VisibleCharacterIds.Where(id => id != profile.characterId).Select(Presenter).ToArray();
            var otherVersions = others.Select(x => (x.MotionRequestVersion, x.ExpressionRequestVersion)).ToArray();
            var requestCue = new DayCueEntry { lineKey = key, gestureTag = motion, expressionTag = expression, note = "CONFIGURATION explicit imported defaults" };
            stage.Refresh(state, content, view, requestCue);
            Assert.IsTrue(profile.TryGetMotion(motion, out var binding));
            var affected = binding.fade.ParameterIds;
            CharacterExpressionBinding eb = null;
            if (expression != null) { Assert.IsTrue(profile.TryGetExpression(expression, out eb)); affected = eb.expression.Parameters.Select(x => x.Id).ToArray(); }
            bool changed = false, recordSeen = false, expressionSeen = expression == null; int visiblePixels = 0;
            float animationEnd = Time.time + binding.fade.MotionLength + 1f;
            float wallEnd = Time.realtimeSinceStartup + 45f;
            float nextCapture = Time.time + .2f;
            int baselineFrame = Time.frameCount;
            while (Time.time < animationEnd && Time.realtimeSinceStartup < wallEnd)
            {
                yield return null; Assert.That(probe.Frame, Is.GreaterThanOrEqualTo(Time.frameCount - 1));
                recordSeen |= MotionRecordSeen(p, motion, motion == profile.idleTag);
                var ec = p.GetComponentInChildren<CubismExpressionController>(true); int index = ec.CurrentExpressionIndex;
                bool matches = expression == null || (index >= 0 && index < ec.ExpressionsList.CubismExpressionObjects.Length && ec.ExpressionsList.CubismExpressionObjects[index] == eb.expression);
                expressionSeen |= matches;
                bool motionAccepted = p.MotionRequestVersion > mv || (sameIdle && p.MotionRequestVersion == mv && p.CurrentMotionTag == motion && MotionRecordSeen(p, motion, true));
                bool accepted = motionAccepted && (expression == null || p.ExpressionRequestVersion > ev);
                if (accepted && matches && probe.Frame > baselineFrame + 1 && Time.time >= nextCapture &&
                    affected.Any(id => baseline.TryGetValue(id, out var a) && probe.Values.TryGetValue(id, out var b) && Mathf.Abs(a - b) > .0001f))
                {
                    changed = true; var after = Capture(label + "-during"); visiblePixels = Math.Max(visiblePixels, PixelDifference(image, after, profile));
                    nextCapture = Time.time + .2f;
                    Record("COMBINED VISUAL CHANGE: natural Stage target-parameter delta with concurrent idle/blending; pixel delta=" + visiblePixels + "; neither delta isolates expression causality; semantic emotion UNCONFIRMED.");
                    if (visiblePixels > 20) break;
                }
            }
            if (!changed) Capture(label + "-after-UNCERTAIN-no-parameter-delta");
            Check(recordSeen, label + " exact public SDK motion record on " + profile.characterId);
            if (expression != null) Check(expressionSeen, label + " SDK expression selected (selection evidence only)");
            bool deduplicatedIdle = sameIdle && p.MotionRequestVersion == mv && p.CurrentMotionTag == motion && recordSeen;
            Check(p.MotionRequestVersion > mv || deduplicatedIdle, label + " accepted motion version advanced or unchanged identical looping idle verified");
            if (deduplicatedIdle) Record(label + " identical idle retained without a new request version; no restart claimed");
            Check(expression == null || p.ExpressionRequestVersion > ev, label + " accepted expression version advanced");
            bool effects = expression == null || eb.expression.Parameters.Any(x => (x.Blend == Live2D.Cubism.Framework.CubismParameterBlendMode.Additive && Mathf.Abs(x.Value) > .0001f) || (x.Blend == Live2D.Cubism.Framework.CubismParameterBlendMode.Multiply && Mathf.Abs(x.Value - 1) > .0001f) || x.Blend == Live2D.Cubism.Framework.CubismParameterBlendMode.Override);
            if (effects) { Check(changed, label + " natural affected parameters change"); Check(visiblePixels > 20, label + " visible model-region pixels change"); }
            else Record(label + " UNCERTAIN: imported expression has no effective parameter operation; no visible expression success claimed");
            for (int frame = 0; frame < 6; frame++) yield return null;
            int acceptedMotionVersion = p.MotionRequestVersion, acceptedExpressionVersion = p.ExpressionRequestVersion;
            string acceptedMotionTag = p.CurrentMotionTag;
            var controller = p.GetComponentInChildren<CubismMotionController>(true);
            float naturalEnd = controller.GetFadeStates().Where(s => s != null)
                .SelectMany(s => s.GetPlayingMotions()).Where(r => r.Motion == binding.fade)
                .Select(r => r.EndTime).DefaultIfEmpty(float.PositiveInfinity).Max();
            for (int frame = 0; frame < 3; frame++)
            {
                stage.Refresh(state, content, view, requestCue);
                yield return null;
                Assert.AreEqual(acceptedExpressionVersion, p.ExpressionRequestVersion, "An identical row must not replay its accepted expression.");
                bool naturalIdle = acceptedMotionTag != profile.idleTag && Time.time > naturalEnd && p.CurrentMotionTag == profile.idleTag;
                Assert.AreEqual(acceptedMotionVersion + (naturalIdle ? 1 : 0), p.MotionRequestVersion,
                    "An identical row must not restart a motion; only its natural idle recovery may advance the version.");
            }
            for (int i = 0; i < others.Length; i++)
            {
                Check(others[i].MotionRequestVersion == otherVersions[i].Item1 && others[i].ExpressionRequestVersion == otherVersions[i].Item2, label + " requests must only reach exact speaking identity");
                Check(others[i].CurrentMotionTag == others[i].Profile.idleTag, label + " other identity stays on its own idle");
            }
            if (expression != null) Record(label + " evidence boundaries: SDK expression selected=" + expressionSeen +
                "; isolated parameter effect not measured by Stage playback (Identity runs a separate fixture); combined visual change=" +
                (changed && visiblePixels > 20) + "; semantic emotion UNCONFIRMED, including after a separate isolation assertion passes.");
            provenance = savedProvenance;
        }

        void Render()
        {
            if (flow != null) state = flow.Snapshot;
            view.Render(state, content);
            // Track expected retention from real rendered rows, independently of stage output.
            var nextPage = ExpectedPage();
            if (expectedGuestNight != state.day || nextPage != expectedStagePage)
                expectedDialogueGuest = registry.FindCustomer(content.customer.id)?.characterId;
            expectedGuestNight = state.day; expectedStagePage = nextPage;
            var speaker = registry.FindSpeaker(view.CurrentDialogueLine?.speaker);
            if (nextPage == "Dialogue" && speaker != null && speaker.characterId != "taki")
                expectedDialogueGuest = speaker.characterId;
            tables[state.day - 1].TryGet(view.CurrentDialogueLineKey, out var cue);
            beforeRenderVersions.Clear(); beforeRenderParameters.Clear();
            foreach (var presenter in Presenters())
                beforeRenderVersions.Add(presenter, (presenter.MotionRequestVersion, presenter.ExpressionRequestVersion));
            var previousSpeaker = speaker == null ? null : Presenter(speaker.characterId);
            var previousModel = previousSpeaker == null ? null : previousSpeaker.GetComponentInChildren<CubismModel>(true);
            if (previousModel != null && previousModel.IsRevived)
                foreach (var parameter in previousModel.Parameters) beforeRenderParameters.Add(parameter.Id, parameter.Value);
            renderRequestTime = Time.time;
            stage.Refresh(state, content, view, cue); WireArt(); SetLayers(root.transform);
            foreach (var presenter in Presenters()) Observe(presenter).Playback.Clear();
            if (beforeRenderParameters.Count == 0 && speaker != null)
            {
                var current = Presenter(speaker.characterId);
                var model = current == null ? null : current.GetComponentInChildren<CubismModel>(true);
                if (model != null && model.IsRevived)
                    foreach (var parameter in model.Parameters) beforeRenderParameters.Add(parameter.Id, parameter.Value);
            }
        }
        void WireArt()
        {
            Assert.IsTrue(DayArtPaths.TryMapWebPath(state.day, content.art.background, out backgroundPath));
            background.sprite = Load<Sprite>(backgroundPath); backgroundMaterial.SetTexture("_BaseMap", Load<Texture2D>(backgroundPath));
            float scale = 10.8f / background.sprite.bounds.size.y; background.transform.localScale = Vector3.one * scale;
            background.transform.localPosition = new Vector3(0, -5.4f - background.sprite.bounds.min.y * scale, 0);
            var so = new SerializedObject(view);
            Action<string, string> sprite = (field, path) => so.FindProperty(field).objectReferenceValue = Load<Sprite>(path);
            string ui = AssetsRoot + "Art/Day1/ui/", icons = AssetsRoot + "Art/Day1/icons/actions/";
            sprite("actionButtonSprite", ui + "action-button-normal.png"); sprite("actionButtonHoverSprite", ui + "action-button-hover.png");
            sprite("actionButtonPressedSprite", ui + "action-button-pressed.png"); sprite("actionButtonDisabledSprite", ui + "action-button-disabled.png");
            sprite("primaryButtonSprite", ui + "primary-confirm-button.png"); sprite("choiceButtonSprite", ui + "dialogue-option-button.png");
            foreach (var name in new[] { "observe", "talk", "brew" }) sprite(name + "Icon", icons + name + ".png");
            foreach (var item in new[] { ("evidenceSprite", content.art.evidence), ("journalArtSprite", content.art.journal) })
            { Assert.IsTrue(DayArtPaths.TryMapWebPath(state.day, item.Item2, out var path)); sprite(item.Item1, path); }
            foreach (var group in new[] { ("baseSprites", "base-", new[] { "white", "longjing", "oolong", "black" }), ("addonSprites", "addon-", new[] { "osmanthus", "honey", "mint", "aged_peel" }) })
            { var array = so.FindProperty(group.Item1); array.arraySize = group.Item3.Length; for (int i = 0; i < group.Item3.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = Load<Sprite>(DayArtPaths.SharedTeaRoot + group.Item2 + group.Item3[i].Replace('_', '-') + ".png"); }
            so.FindProperty("uiFont").objectReferenceValue = Load<Font>(AssetsRoot + "Fonts/fusion-pixel-12px-mono-zh_hans.ttf");
            so.ApplyModifiedPropertiesWithoutUndo(); view.ApplyArt(); view.ApplyUIFont();
        }
        string ExpectedPage()
        {
            if (view.MenuVisible || view.StoryVisible || (view.CabinetVisible && !view.BackroomPanel.activeInHierarchy)) return "Hidden";
            if (!new[] { view.DialoguePanel, view.ActionPanel, view.TeaPanel, view.FeedbackPanel, view.BackroomPanel }.Any(p => p.activeInHierarchy)) return "Hidden";
            switch (state.phase)
            {
                case Day1Phase.Intro:
                case Day1Phase.Conversation:
                case Day1Phase.PostTeaChoice:
                case Day1Phase.IdentityReveal:
                case Day1Phase.Departure: return "Dialogue";
                case Day1Phase.Backroom: return "Backroom";
                case Day1Phase.Ready:
                case Day1Phase.Observation:
                case Day1Phase.Brewing:
                case Day1Phase.Feedback: return "Business";
                default: return "Hidden";
            }
        }
        string[] ExpectedVisibleIds()
        {
            switch (ExpectedPage())
            {
                case "Dialogue": return new[] { "taki", expectedDialogueGuest }.Where(id => !string.IsNullOrEmpty(id)).Distinct().ToArray();
                case "Backroom": return new[] { "taki" };
                case "Business":
                    if (string.IsNullOrWhiteSpace(content.customer.id)) return new[] { "taki" };
                    var customer = registry.FindCustomer(content.customer.id); Assert.IsNotNull(customer);
                    return new[] { customer.characterId };
                default: return Array.Empty<string>();
            }
        }
        IEnumerator WaitScreenReady()
        {
            for (var d = Time.realtimeSinceStartup + 2f; view != null && (view.ScreenTransitionBlocked || view.StageTransitionAwaitingBlack) && Time.realtimeSinceStartup < d;)
                yield return null;
            yield return null;
        }
        IEnumerator SettleVisible()
        {
            yield return WaitScreenReady();
            var expected = ExpectedVisibleIds();
            yield return WaitFor(() => {
                var visible = stage.VisibleCharacterIds.ToArray();
                if (visible.Length != expected.Length || !new HashSet<string>(visible).SetEquals(expected)) return false;
                foreach (var id in expected)
                {
                    var p = Presenter(id);
                    if (p == null || !p.CanServe(p.Profile.idleTag)) return false;
                    var model = p.GetComponentInChildren<CubismModel>(true);
                    if (model == null || !model.gameObject.activeInHierarchy || !model.IsRevived ||
                        !model.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled && r.gameObject.activeInHierarchy)) return false;
                }
                return true; // An empty set is valid only for an explicitly hidden page.
            }, "expected visible slots for " + ExpectedPage() + ": " + string.Join(",", expected));
            yield return WaitSeconds(.12f); SetLayers(root.transform);
            Visible(expected);
            foreach (var id in expected) Observe(Presenter(id));
            yield return null; Visible(expected);
            if (provenance.StartsWith("FORMAL")) foreach (var id in expected) if (!firstVisible.ContainsKey(id)) firstVisible.Add(id, state.day);
        }
        static bool NeutralSelected(CubismCharacterPresenter p)
        {
            var ec = p.GetComponentInChildren<CubismExpressionController>(true);
            var values = ec == null || ec.ExpressionsList == null ? null : ec.ExpressionsList.CubismExpressionObjects;
            int index = ec == null ? -1 : ec.CurrentExpressionIndex;
            return values != null && index >= 0 && index < values.Length && values[index] != null &&
                values[index].Parameters != null && values[index].Parameters.Length == 0;
        }
        static bool MotionRecordSeen(CubismCharacterPresenter p, string tag, bool loop)
        {
            if (!p.Profile.TryGetMotion(tag, out var binding) || binding.clip == null || binding.fade == null) return false;
            var ids = binding.clip.events.Where(e => e.functionName == "InstanceId").ToArray();
            if (ids.Length == 0) return false;
            int expectedId = ids.Last().intParameter;
            var mc = p.GetComponentInChildren<CubismMotionController>(true); var states = mc == null ? null : mc.GetFadeStates();
            if (states == null || states.Length == 0) return false;
            foreach (var state in states)
            {
                if (!(state is CubismMotionLayer layer) || !layer.PlayableOutput.IsValid()) continue;
                var records = layer.GetPlayingMotions();
                if (records != null && records.Any(r => r.InstanceId == expectedId && r.Motion == binding.fade &&
                    r.IsLooping == loop && !r.IsAnimationEndEventInvoked)) return true;
            }
            return false;
        }
        IEnumerator WaitFor(Func<bool> condition, string reason)
        { float end = Time.realtimeSinceStartup + 8; while (!condition() && Time.realtimeSinceStartup < end) yield return null; Record("Wait " + reason); Assert.IsTrue(condition(), "Timed out: " + reason); }
        static IEnumerator WaitSeconds(float seconds)
        { float end = Time.realtimeSinceStartup + seconds; while (Time.realtimeSinceStartup < end) yield return null; }
        CubismCharacterPresenter[] Presenters() => stage.GetComponentsInChildren<CubismCharacterPresenter>(true);
        CubismCharacterPresenter Presenter(string id) => Presenters().FirstOrDefault(p => p.Profile.characterId == id && p.gameObject.activeInHierarchy);
        static CharacterStageVisualObservation Observe(CubismCharacterPresenter p)
        { var model = p.GetComponentInChildren<CubismModel>(true); var probe = model.GetComponent<CharacterStageVisualObservation>() ?? model.gameObject.AddComponent<CharacterStageVisualObservation>(); probe.Model = model; return probe; }
        void Visible(params string[] ids) => CollectionAssert.AreEquivalent(ids, stage.VisibleCharacterIds);
        void Check(bool ok, string message) { Record((ok ? "observed: " : "FAILED: ") + message); if (!ok) failures.Add(message); }
        void Finish() { outcome = failures.Count == 0 ? "automatic assertions satisfied; external vision review pending" : "failed"; Assert.IsEmpty(failures, string.Join("\n", failures)); }
        GameObject Child(string name) { var go = new GameObject(name); go.transform.SetParent(root.transform, false); return go; }
        static void SetLayers(Transform t) { t.gameObject.layer = Layer; foreach (Transform child in t) SetLayers(child); }
        static T Load<T>(string path) where T : Object { var value = AssetDatabase.LoadAssetAtPath<T>(path); Assert.IsNotNull(value, path); return value; }
        static string Data(string name) => Load<TextAsset>(AssetsRoot + "Data/" + name).text;

        Color32[] Capture(string label)
        {
            SetLayers(root.transform); var mode = canvas.renderMode; var cam = canvas.worldCamera; var distance = canvas.planeDistance;
            var target = camera.targetTexture; var active = RenderTexture.active; float scale = Time.timeScale;
            var rt = new RenderTexture(Width, Height, 24); var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Time.timeScale = 0; camera.targetTexture = rt; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5;
                using (Day1CaptureFidelity.Pin(canvas))
                { Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = rt; texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); texture.Apply(); }
                var pixels = texture.GetPixels32(); string file = (++shots).ToString("D4") + "-" + string.Concat(label.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '_')) + ".png";
                string path = Path.Combine(directory, file);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Assert.IsTrue(decoded.LoadImage(File.ReadAllBytes(path)), "Capture PNG must decode from disk: " + path);
                Assert.AreEqual(Width, decoded.width, "Disk PNG width"); Assert.AreEqual(Height, decoded.height, "Disk PNG height");
                var diskPixels = decoded.GetPixels32();
                Assert.IsTrue(pixels.SequenceEqual(diskPixels), "Disk PNG pixels must match the captured framebuffer.");
                Record("capture " + label + "; disk PNG decoded and pixels verified: " + decoded.width + "x" + decoded.height, file);
                Check(diskPixels.Where((p, i) => i % 97 == 0).Any(p => p.r > 30 || p.g > 30 || p.b > 30), "Capture is not black");
                Check(diskPixels.Where((p, i) => i % 97 == 0).All(p => p.a > 250), "Capture is opaque"); return diskPixels;
            }
            finally
            { Time.timeScale = scale; canvas.renderMode = mode; canvas.worldCamera = cam; canvas.planeDistance = distance; camera.targetTexture = target; RenderTexture.active = active; rt.Release(); Object.Destroy(rt); Object.Destroy(texture); Object.Destroy(decoded); }
        }
        int PixelDifference(Color32[] a, Color32[] b, CharacterModelProfile profile)
        {
            // Restrict to the speaking side above the dialogue panel. UI text is unchanged
            // within each pair; this metric detects change, not identity or expression semantics.
            int start = profile.dialoguePosition.x < 0 ? 0 : Width / 2, count = 0;
            for (int y = 350; y < 950; y++) for (int x = start; x < start + Width / 2; x++)
            { int i = y * Width + x; if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) > 24) count++; }
            return count;
        }
        void Record(string note, string image = null, ExpressionComparisonEvidence comparison = null)
        {
            ledger.Add(new Evidence { utc = DateTime.UtcNow.ToString("O"), unity = Application.unityVersion,
                device = SystemInfo.graphicsDeviceName, graphics = SystemInfo.graphicsDeviceType.ToString(), platform = Application.platform.ToString(),
                frame = Time.frameCount, realtime = Time.realtimeSinceStartup, width = Width, height = Height, night = state?.day ?? 0,
                page = view != null && view.MenuVisible ? "Menu" : state?.phase.ToString(), speaker = view?.CurrentDialogueLine?.speaker,
                lineKey = view?.CurrentDialogueLineKey, provenance = provenance, background = backgroundPath, note = note, image = image,
                expressionComparison = comparison,
                snapshot = state == null ? null : JsonUtility.ToJson(state), identities = stage == null ? Array.Empty<IdentityEvidence>() : Presenters().Select(p => {
                    var model = p.GetComponentInChildren<CubismModel>(true); var mc = p.GetComponentInChildren<CubismMotionController>(true);
                    var ec = p.GetComponentInChildren<CubismExpressionController>(true); var probe = model == null ? null : model.GetComponent<CharacterStageVisualObservation>();
                    return new IdentityEvidence { id = p.Profile.characterId, profile = AssetDatabase.GetAssetPath(p.Profile), prefab = AssetDatabase.GetAssetPath(p.Profile.modelPrefab),
                        revived = model != null && model.IsRevived, visible = stage.VisibleCharacterIds.Contains(p.Profile.characterId), motionVersion = p.MotionRequestVersion, expressionVersion = p.ExpressionRequestVersion,
                        motionTag = p.CurrentMotionTag, expressionIndex = ec == null ? -1 : ec.CurrentExpressionIndex,
                        playing = mc == null ? Array.Empty<string>() : mc.GetFadeStates().Where(s => s != null && s.GetPlayingMotions() != null).SelectMany(s => s.GetPlayingMotions()).Select(r => r.InstanceId + ":" + AssetDatabase.GetAssetPath(r.Motion) + ":start=" + r.StartTime + ":end=" + r.EndTime).ToArray(),
                        observedFrame = probe?.Frame ?? -1, parameters = probe == null ? Array.Empty<ParameterEvidence>() : probe.Values.Select(v => new ParameterEvidence { id = v.Key, value = v.Value }).ToArray() };
                }).ToArray() });
        }
        [Serializable] sealed class Run { public string test, status, runnerStatus; public float elapsedSeconds; public string[] errors; public Evidence[] entries; }
        [Serializable] sealed class Evidence { public string utc, unity, device, graphics, platform, page, speaker, lineKey, provenance, background, note, image, snapshot; public int frame, width, height, night; public float realtime; public IdentityEvidence[] identities; public ExpressionComparisonEvidence expressionComparison; }
        [Serializable] sealed class ExpressionComparisonEvidence {
            public string id, tag, profile, prefab, expression, neutral;
            public bool legacyBlend;
            public int requestedFrame, neutralObservedFrame, expressionObservedFrame, consecutiveEffectSamples;
            public float tolerance;
            public string[] disabledComponents;
            public ParameterEvidence[] initialParameters;
            public ExpressionTargetEvidence[] targets;
        }
        [Serializable] sealed class ExpressionTargetEvidence { public string id, blend; public float operationValue, initial, neutral, expression, delta; }
        [Serializable] sealed class IdentityEvidence { public string id, profile, prefab, motionTag; public bool revived, visible; public int motionVersion, expressionVersion, expressionIndex, observedFrame; public string[] playing; public ParameterEvidence[] parameters; }
        [Serializable] sealed class ParameterEvidence { public string id; public float value; }
    }
}
#endif

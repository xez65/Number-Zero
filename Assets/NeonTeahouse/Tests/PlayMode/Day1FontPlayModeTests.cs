// 字体接入的运行时取证（A1）。
//
// 与 EditMode 的 Day1FontAssetTests 分工：那边量的是资产，这边量的是「跑起来的这一屏」。
// 项目里字体只有一个入口（Day1View.LoadFont），而它历史上返回的是
// Font.CreateDynamicFontFromOSFont 造出来的系统字体——系统字体永远不缺字，所以「屏幕上看
// 得清」这件事在旧实现下从未被验证过。这个套件把它变成断言：屏上每个 Text 用的都是工程内
// 字体资产，且这一份字体能解析玩家会看到的全部中文。
//
// 逐块请求（32 字一块）的原因记在 Day1FontAssetTests：整串一次灌进去会触发 atlas 换页，
// 把已有的字形误报成缺字。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NeonTeahouse.Tests
{
    public sealed class Day1FontPlayModeTests
    {
        private const string ScenePath =
            "Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity";

        // defaultPath 只作批次归属的文档，真正落点由 DAY1_EVIDENCE_DIR 决定
        // （Day1EvidencePaths 的头注释解释了为什么回退不再指向任何批次目录）。
        private static readonly string ProbeDir = Day1EvidencePaths.Dir(
            "font-probe",
            "C:/Users/Administrator/My project (2)/tmp/font-unity-integration-20260921");

        // 分字号渲染取证（PNG + 墨迹统计）落这里；同样由 DAY1_EVIDENCE_DIR 决定实际目录。
        private static readonly string RenderDir = Day1EvidencePaths.Dir(
            "font-render",
            "C:/Users/Administrator/My project (2)/tmp/font-unity-integration-20260921");

        // 样例行逐字取自运行时真正显示给玩家的文案（Day1Flow.cs / Day1View.cs 的字面量），
        // 每个字都在这批的 563 字语料内 —— 画面上每一笔都是被测字体的真实字形，不混缺字框。
        private const string RenderSample =
            "今天的观察已经完成。请先完成对话选择。回到茶舍后室。";

        // B1 的最小字号：fusion-pixel 12px 设计网格 ×2。A1 取证的结论是界面上只有这一档
        // 画出纯二值硬边（edge=0），15–22px 全部带 55%–79% 的半透明边缘；用户 2026-09-21
        // 拍板把小字档全部抬到它，所以这里是一个数而不是一个区间。
        private const int MinUiFontSize = 24;

        // B2 的网格。"≥24" 只挡住了比设计网格还小的档，26/28/30/32/34/52 这些同样不在网格
        // 上的字号照样从断言里过了 —— A1 的分档取证明白无误：只有 12 的整数倍能拿到整块
        // 位图，24 档 partialShare=0.0000，而 26–34 档全在 0.37–0.62 之间糊边。所以这里守的
        // 是网格本身，不只是下限。
        //
        // 为什么是 "≥24 且 %12==0" 两个条件而不是一个：12 在网格上却已被 B1 抬走（太小），
        // 60 够大却白占屏（网格上没有第二个合适的档），互不蕴含。
        private const int UiFontGridPx = 12;

        /// <summary>
        /// 每个由剧情驱动的元素，配一条它在真实内容里会出现的最长文案（元素名, 文案）。
        /// 文案逐字取自 Data/day1.json 与 Data/tea.json 里量出来的最长串，并把 Day1View
        /// 自己拼上去的前缀一起算进来（"✦ " / " 判断：" / "· " / "虚构边界：" / "旁白\n" /
        /// "{温度}水温、{浸泡}浸泡。"），gradeFeedback 里的 {{base}}、{{addon}} 用 tea.json
        /// 里的 2 字茶名代入。静态场景文案只证明开局那一屏，这一张表才证明玩家读到最长那句
        /// 时不会被 Truncate 裁掉。
        /// </summary>
        private static readonly List<Tuple<string, string>> ContentWorstCases =
            new List<Tuple<string, string>>
            {
                Tuple.Create("SceneSubtitle", "同一座塔，可以被诚实地记成不同的样子。"),
                Tuple.Create(
                    "SceneMeta",
                    "终南山茶馆 / 大慈恩寺—大雁塔离线保全区 · OPEN 19:40"),
                Tuple.Create(
                    "SceneDescription",
                    "长崎素世从大慈恩寺的离线维护路而来，带着同一次登塔留下的数份异稿，" +
                    "以及一片熟悉的手账纸纤维。"),
                Tuple.Create(
                    "MoodText",
                    "她把数份异稿压在掌下，手指却在无意识地模仿不同人的书写姿势。"),
                Tuple.Create(
                    "ClueText",
                    "✦ 异稿对同一次登塔写下不同云色、风向与次序；差异本身不是伪造证据。" +
                    " 判断：修复裂口不等于抹平笔迹。诚实见证者也可能留下不同记忆。"),
                Tuple.Create("AnchorTitle", "大慈恩寺、大雁塔与天宝年间登塔唱和"),
                Tuple.Create(
                    "AnchorFact0",
                    "· 天宝年间，杜甫、高适、岑参等文人曾同登慈恩寺塔并留下唱和作品。"),
                Tuple.Create(
                    "AnchorBoundary",
                    "虚构边界：真实历史只提供公共坐标，不属于常辉阴谋；精确日期、完整同行" +
                    "名单与本作中的修复册页不作史实断言"),
                Tuple.Create(
                    "DialogueText",
                    "旁白\n长崎素世每读一份异稿，手势和语气都会短暂变成另一个人。夹在册页间" +
                    "的旧纸纤维，其针脚走向与空茶馆案头的压痕吻合。"),
                Tuple.Create(
                    "FeedbackBody",
                    "龙井托住桂花的轻香。长崎素世用自己的语气说：“我现在想留下差异。”她确认" +
                    "旧纸纤维来自自己为千早爱音装订的手账。记忆里，千早爱音把手账推来：“坏了" +
                    "可以修，别替我们改成更好看的故事。”她同时指出空茶柜并非普通失窃，手账如" +
                    "今在何处仍不可确认。"),
                Tuple.Create(
                    "TeaPreview",
                    "温柔水温、深浸泡。她需要温暖与安静，但太强的旧香会让别人的人生盖过她。"),
                Tuple.Create("TeaPreviewName", "白茶 · 陈皮"),
                Tuple.Create(
                    "Placeholder",
                    "同一座塔，可以被几个人记成不同的样子。今天的我想留下什么？"),
            };

        [UnityTest]
        public IEnumerator UiFont_LivesOnEveryScreenText_AndCoversTheCorpus()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;

            // FindObjectsByType 默认跳过未激活对象，而界面大部分面板开局是关着的 —— 不加
            // Include 只数到 21 个 Text（GREEN 轮实测），字体断言就漏掉了没上屏的那些。
            var texts = UnityEngine.Object.FindObjectsByType<Text>(
                UnityEngine.FindObjectsInactive.Include);
            Assert.That(
                texts.Length,
                Is.GreaterThan(40),
                "屏上 Text 少到这个数说明场景没建起来，后面的字体断言就成了空转。");

            var systemFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei" },
                30);
            Assert.That(systemFont, Is.Not.Null, "本机连系统中文字体都建不出来，反证不成立。");

            var fontNames = new List<string>();
            foreach (var text in texts)
            {
                Assert.That(text.font, Is.Not.Null, text.name + " 没有任何字体。");
                Assert.That(
                    text.font.name,
                    Is.Not.EqualTo(systemFont.name),
                    text.name + " 仍在用系统字体 '" + systemFont.name +
                    "'，字体资产没接进运行中的这一屏。");
                if (!fontNames.Contains(text.font.name))
                {
                    fontNames.Add(text.font.name);
                }
            }

            Assert.That(
                fontNames.Count,
                Is.EqualTo(1),
                "整个界面应当在同一份字体上渲染，实测混用：" + string.Join(" / ", fontNames));

            var font = texts[0].font;
            var corpus = Day1RequiredGlyphCorpus.Characters;
            var unresolved = new StringBuilder();
            for (var start = 0; start < corpus.Length; start += 32)
            {
                var chunk = corpus.Substring(start, Mathf.Min(32, corpus.Length - start));
                font.RequestCharactersInTexture(chunk, 24, FontStyle.Normal);
                foreach (var code in chunk)
                {
                    CharacterInfo info;
                    if (!font.HasCharacter(code) ||
                        !font.GetCharacterInfo(code, out info, 24, FontStyle.Normal))
                    {
                        unresolved.Append(code);
                        continue;
                    }

                    if (info.glyphWidth <= 0f)
                    {
                        unresolved.Append(code);
                    }
                }
            }

            var sizes = texts.Select(text => text.fontSize).Distinct().OrderBy(size => size);
            var report = BuildReport(font, texts.Length, unresolved.ToString(), sizes);
            Directory.CreateDirectory(ProbeDir);
            File.WriteAllText(
                Path.Combine(ProbeDir, "runtime-ui-font.json"),
                report,
                new UTF8Encoding(false));
            Debug.Log("Day1FontPlayModeTests: " + report);

            Assert.That(
                unresolved.Length,
                Is.EqualTo(0),
                "运行中的 UI 字体解析不出这 " + unresolved.Length + " 个字：" + unresolved);
        }

        /// <summary>
        /// 分字号渲染取证：接入效果好不好，最终是「玩家在那个字号上看不看得清」，不是
        /// CharacterInfo 的元数据 —— 而且 GREEN 轮已经证明元数据分不开真字与缺字框
        /// （见 Day1FontAssetTests）。所以这里把运行场景里真正在用的那份字体，按界面实际
        /// 用到的每个字号各画一帧，存成 PNG 供肉眼判读，同时把墨迹统计写成 JSON：
        /// partialShare 是「既不是底也不是纯色」的像素占比，即抗锯齿边缘的份额。点阵被原样
        /// 使用时这一项接近 0，走轮廓栅格化时明显大于 0，两个字号档（12px 的整数倍 / 非整数倍）
        /// 一比就能看清 Unity 到底吃了哪种字形来源。
        ///
        /// 为什么自建相机和世界空间画布：Screen Space - Overlay 不进 targetTexture，而场景
        /// 自带的那套 UI 和立绘会一起画进来，把墨迹统计变成背景噪点。正交相机 size=540 配
        /// 1920x1080 的 RT，1 世界单位正好 1 像素；画布用 ConstantPixelSize，字号才等于像素。
        /// </summary>
        [UnityTest]
        public IEnumerator UiFont_RendersEveryUiSizeBucketAsRealInk()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;

            // FindObjectsByType 默认跳过未激活对象，而界面大部分面板开局是关着的 —— 不加
            // Include 只数到 21 个 Text（GREEN 轮实测），字体断言就漏掉了没上屏的那些。
            var texts = UnityEngine.Object.FindObjectsByType<Text>(
                UnityEngine.FindObjectsInactive.Include);
            Assert.That(
                texts.Length,
                Is.GreaterThan(40),
                "场景没建起来，取不到界面真正在用的字体和字号。");
            var font = texts[0].font;
            var sizes = texts
                .Select(text => text.fontSize)
                .Distinct()
                .OrderBy(size => size)
                .ToList();
            // B1 之前这里是 GreaterThan(3)：那时界面有 24/26/28/30/32/34/52 七档，档数多恰恰
            // 是问题本身。B2 把界面收敛到 24/36/48 三档，再守 ">3" 就会在正确状态上失败，
            // 所以改成"至少三档"——它的用途只是挡"取档逻辑坏了只摸到一个字号"这种空转。
            Assert.That(
                sizes.Count,
                Is.GreaterThanOrEqualTo(3),
                "只数出 " + sizes.Count + " 个字号，取档本身就不对了。");

            var cameraGo = new GameObject("FontProofCamera");
            var cam = cameraGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 540f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 100f;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            var canvasGo = new GameObject("FontProofCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);
            canvasRect.pivot = new Vector2(0.5f, 0.5f);
            canvasGo.transform.position = Vector3.zero;
            canvasGo.transform.localScale = Vector3.one;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;

            var textGo = new GameObject("FontProofText", typeof(RectTransform));
            textGo.transform.SetParent(canvasGo.transform, false);
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.anchoredPosition = Vector2.zero;
            textRect.sizeDelta = new Vector2(1800f, 600f);
            var proof = textGo.AddComponent<Text>();
            proof.font = font;
            proof.color = Color.white;
            proof.alignment = TextAnchor.MiddleCenter;
            proof.horizontalOverflow = HorizontalWrapMode.Overflow;
            proof.verticalOverflow = VerticalWrapMode.Overflow;
            proof.raycastTarget = false;
            proof.text = RenderSample;

            // 立绘与场景 UI 走同一台相机，会把墨迹统计污染掉；取样完字号后整体关掉。
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root == cameraGo || root == canvasGo)
                {
                    continue;
                }

                root.SetActive(false);
            }

            Directory.CreateDirectory(RenderDir);
            var rows = new StringBuilder();
            var empty = new StringBuilder();
            foreach (var size in sizes)
            {
                proof.fontSize = size;
                Canvas.ForceUpdateCanvases();
                yield return null;

                var rt = new RenderTexture(1920, 1080, 24);
                var prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var shot = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0f, 0f, 1920f, 1080f), 0, 0);
                shot.Apply();
                cam.targetTexture = null;
                RenderTexture.active = prevActive;
                UnityEngine.Object.Destroy(rt);

                var ink = 0;
                var partial = 0;
                var pixels = shot.GetPixels32();
                for (var i = 0; i < pixels.Length; i++)
                {
                    // 0..255000 的亮度整数，免得为 200 万像素开浮点。
                    var lum = pixels[i].r * 299 + pixels[i].g * 587 + pixels[i].b * 114;
                    if (lum < 8000)
                    {
                        continue;
                    }

                    ink++;
                    if (lum < 240000)
                    {
                        partial++;
                    }
                }

                File.WriteAllBytes(
                    Path.Combine(RenderDir, "render-" + font.name + "-" + size + "px.png"),
                    shot.EncodeToPNG());
                UnityEngine.Object.Destroy(shot);

                if (ink == 0)
                {
                    empty.Append(size).Append(' ');
                }

                rows.Append("    {\"fontSize\": ").Append(size)
                    .Append(", \"inkPixels\": ").Append(ink)
                    .Append(", \"edgePixels\": ").Append(partial)
                    .Append(", \"partialShare\": ")
                    .Append((ink == 0
                            ? 0f
                            : (float) partial / ink).ToString("0.0000", CultureInfo.InvariantCulture))
                    .AppendLine("},");
            }

            var report =
                "{\n" +
                "  \"measuredAtLocal\": \"" +
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) +
                "（本机 UTC+8）\",\n" +
                "  \"scene\": \"" + ScenePath + "\",\n" +
                "  \"font\": \"" + font.name + "\",\n" +
                "  \"fontIsDynamic\": " + (font.dynamic ? "true" : "false") + ",\n" +
                "  \"sample\": \"" + RenderSample + "\",\n" +
                "  \"viewport\": \"1920x1080，ConstantPixelSize 画布，1 字号 = 1 像素\",\n" +
                "  \"sizesWithoutInk\": \"" + empty + "\",\n" +
                "  \"rows\": [\n" + CloseRows(rows) + "  ]\n}\n";
            var reportPath = Path.Combine(RenderDir, "font-render-proof.json");
            File.WriteAllText(reportPath, report, new UTF8Encoding(false));
            Debug.Log("Day1FontPlayModeTests: " + report);

            UnityEngine.Object.Destroy(cameraGo);
            UnityEngine.Object.Destroy(canvasGo);

            Assert.That(
                empty.Length,
                Is.EqualTo(0),
                "这些字号一个字都没画出来（界面会是一片空白）：" + empty + "，见 " + reportPath);
        }

        /// <summary>
        /// 小字档对齐（B1 立的下限，B2 补的网格）。A1 的分档渲染取证实测：这份字体的位图只按
        /// 12px 设计网格给出，落在网格上的字号才可能画出纯二值硬边（24px 档 edge=0），
        /// 15–22px 那几档半透明边缘占 55%–79%，笔画粘连；用户 2026-09-21 先拍板把小字档全部
        /// 抬到 24px（B1），再拍板把剩下的零散档收敛到 12px 网格上（B2）：界面只允许
        /// 24 / 36 / 48 三档，映射为 ≤28→24、29–40→36、>40→48。于是「界面里每个 Text 的字号
        /// 既 ≥24 又是 12 的整数倍」成了一条可断言的约定，而不是一句计划。
        ///
        /// 为什么同一次还要守版式：本工程的 Text 全部装在固定像素的矩形里（SetTopLeft /
        /// SetTopRight 那一套助手），字号从 15–22 抬到 24 后，同样宽度能放下的字数少了
        /// 约三分之一，折行会变多、内容会变高。装不下的两种下场都必须挡住——verticalOverflow
        /// 为 Truncate 时字被裁掉，为 Overflow 时压到下一行的字上面。所以这里把每个 Text 的
        /// preferredWidth/Height 与自身矩形逐个比，破口清单和字号清单一起落 JSON，改哪一处
        /// 容器就有依据，不靠肉眼在截图里猜。
        /// </summary>
        [UnityTest]
        public IEnumerator UiText_Sizes_AllSitOnTheGrid_WithNoLayoutBreak()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();

            var texts = UnityEngine.Object.FindObjectsByType<Text>(
                UnityEngine.FindObjectsInactive.Include);
            Assert.That(
                texts.Length,
                Is.GreaterThan(40),
                "场景没建起来，字号与版式断言都是空转。");

            var pixelCanvas = UnityEngine.Object.FindAnyObjectByType<NeonTeahouse.UI.Production.IntegerPixelCanvas>();
            var isPixelFormal = pixelCanvas != null && pixelCanvas.enabled;
            var small = new StringBuilder();
            var offGrid = new StringBuilder();
            var broken = new StringBuilder();
            var rows = new StringBuilder();
            // 只要求遍历顺序稳定（同一轮两次 dump 可比）。GetInstanceID() 在 Unity 6 已
            // 被标 obsolete 且本项目按错误处理（CS0619），所以按元素名排。
            foreach (var text in texts.OrderBy(item => item.name, StringComparer.Ordinal))
            {
                var isFormal = IsFormalUiText(text);
                if (isPixelFormal && (!text.enabled || (!text.gameObject.activeInHierarchy && !isFormal)))
                    continue;

                var rect = text.rectTransform.rect;
                var preferredWidth = text.preferredWidth;
                var preferredHeight = text.preferredHeight;
                var inScroll = text.GetComponentInParent<ScrollRect>(true) != null;
                var inactiveHidden = !text.gameObject.activeInHierarchy;
                var heightOverflow = !inScroll && (!isPixelFormal || !inactiveHidden) && preferredHeight > rect.height + 1f;
                var widthOverflow = (!isPixelFormal || !inactiveHidden) && text.horizontalOverflow == HorizontalWrapMode.Overflow
                    && preferredWidth > rect.width + 1f;

                if (isPixelFormal && isFormal)
                {
                    if (text.fontSize != 12 && text.fontSize != 16 &&
                        (text.fontSize < MinUiFontSize || text.fontSize % UiFontGridPx != 0))
                    {
                        if (text.fontSize < 12)
                            small.Append(text.name).Append('(').Append(text.fontSize).Append(") ");
                        else
                            offGrid.Append(text.name).Append('(').Append(text.fontSize).Append(") ");
                    }
                }
                else
                {
                    if (text.fontSize < MinUiFontSize)
                    {
                        small.Append(text.name).Append('(').Append(text.fontSize).Append(") ");
                    }

                    if (text.fontSize % UiFontGridPx != 0)
                    {
                        offGrid.Append(text.name).Append('(').Append(text.fontSize).Append(") ");
                    }
                }

                if (heightOverflow || widthOverflow)
                {
                    broken.Append(text.name)
                        .Append(heightOverflow ? "↑" : "")
                        .Append(widthOverflow ? "→" : "")
                        .Append(' ');
                }

                rows.Append("    {\"name\": \"").Append(text.name)
                    .Append("\", \"fontSize\": ").Append(text.fontSize)
                    .Append(", \"rect\": [")
                    .Append(rect.width.ToString("0.#", CultureInfo.InvariantCulture)).Append(", ")
                    .Append(rect.height.ToString("0.#", CultureInfo.InvariantCulture))
                    .Append("], \"preferred\": [")
                    .Append(preferredWidth.ToString("0.#", CultureInfo.InvariantCulture)).Append(", ")
                    .Append(preferredHeight.ToString("0.#", CultureInfo.InvariantCulture))
                    .Append("], \"wrap\": ")
                    .Append(
                        text.horizontalOverflow == HorizontalWrapMode.Wrap
                            ? "\"wrap\""
                            : "\"overflow\"")
                    .Append(", \"vertical\": ")
                    .Append(
                        text.verticalOverflow == VerticalWrapMode.Truncate
                            ? "\"truncate\""
                            : "\"overflow\"")
                    .AppendLine("},");
            }

            Directory.CreateDirectory(ProbeDir);
            var layoutPath = Path.Combine(ProbeDir, "ui-size-layout.json");
            File.WriteAllText(
                layoutPath,
                "{\n" +
                "  \"measuredAtLocal\": \"" +
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) +
                "（本机 UTC+8）\",\n" +
                "  \"minUiFontSize\": " + MinUiFontSize + ",\n" +
                "  \"gridPx\": " + UiFontGridPx + ",\n" +
                "  \"scene\": \"" + ScenePath + "\",\n" +
                "  \"textCount\": " + texts.Length + ",\n" +
                "  \"smallSizes\": \"" + small + "\",\n" +
                "  \"offGridSizes\": \"" + offGrid + "\",\n" +
                "  \"layoutBreaks\": \"" + broken + "\",\n" +
                "  \"rows\": [\n" + CloseRows(rows) + "  ]\n}\n",
                new UTF8Encoding(false));
            Debug.Log("Day1FontPlayModeTests: 小字档=[" + small + "] 网格外=[" + offGrid +
                      "] 版式破口=[" + broken + "] 明细见 " + layoutPath);

            Assert.That(
                offGrid.Length,
                Is.EqualTo(0),
                "这些 Text 的字号不在 " + UiFontGridPx + "px 设计网格上（A1 实测非网格档" +
                "半透明边缘占 37%–62%，笔画糊）：" + offGrid);
            Assert.That(
                small.Length,
                Is.EqualTo(0),
                "这些 Text 的字号低于 B1 定下的 " + MinUiFontSize + "px 小字档下限：" + small);
            Assert.That(
                broken.Length,
                Is.EqualTo(0),
                "字号抬到 " + MinUiFontSize + " 后这些元素装不下自己的矩形（↑ 纵向溢出 /" +
                " → 横向冲出）：" + broken + "，逐元素度量见 " + layoutPath);

            // 第二轮：静态文案只能证明「开局那一屏」装得下，而界面文字大半是剧情跑出来的。
            // 所以把 day1.json 里实测最长的文案（含 Day1View 自己拼的前缀）逐条塞回对应
            // 元素，再量一次 —— 这一轮才真正管住「玩家读到最长那句时会不会被裁」。
            var byName = new Dictionary<string, Text>();
            foreach (var text in texts)
            {
                if (!byName.TryGetValue(text.name, out var existing) ||
                    (!IsFormalUiText(existing) && IsFormalUiText(text)) ||
                    (!existing.gameObject.activeInHierarchy && text.gameObject.activeInHierarchy))
                {
                    byName[text.name] = text;
                }
            }

            var missing = new StringBuilder();
            var contentBroken = new StringBuilder();
            var contentRows = new StringBuilder();
            foreach (var pair in ContentWorstCases)
            {
                Text target;
                if (!byName.TryGetValue(pair.Item1, out target))
                {
                    missing.Append(pair.Item1).Append(' ');
                    continue;
                }

                var sample = isPixelFormal && pair.Item1 == "SceneMeta" ? "第 4 日" : pair.Item2;
                var original = target.text;
                target.text = sample;
                Canvas.ForceUpdateCanvases();
                var rect = target.rectTransform.rect;
                var neededWidth = target.preferredWidth;
                var neededHeight = target.preferredHeight;
                target.text = original;

                var inScroll = target.GetComponentInParent<ScrollRect>(true) != null;
                var inactiveLegacy = isPixelFormal && !target.gameObject.activeInHierarchy;
                var overHeight = !inScroll && !inactiveLegacy && neededHeight > rect.height + 1f;
                var overWidth = !inactiveLegacy && target.horizontalOverflow == HorizontalWrapMode.Overflow
                    && neededWidth > rect.width + 1f;
                if (overHeight || overWidth)
                {
                    contentBroken.Append(pair.Item1)
                        .Append(overHeight ? "↑" : "")
                        .Append(overWidth ? "→" : "")
                        .Append(' ');
                }

                contentRows.Append("    {\"name\": \"").Append(pair.Item1)
                    .Append("\", \"chars\": ").Append(sample.Length)
                    .Append(", \"rect\": [")
                    .Append(rect.width.ToString("0.#", CultureInfo.InvariantCulture)).Append(", ")
                    .Append(rect.height.ToString("0.#", CultureInfo.InvariantCulture))
                    .Append("], \"need\": [")
                    .Append(neededWidth.ToString("0.#", CultureInfo.InvariantCulture)).Append(", ")
                    .Append(neededHeight.ToString("0.#", CultureInfo.InvariantCulture))
                    .Append("], \"fits\": ")
                    .Append(overHeight || overWidth ? "false" : "true")
                    .AppendLine("},");
            }

            File.WriteAllText(
                layoutPath,
                "{\n" +
                "  \"measuredAtLocal\": \"" +
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) +
                "（本机 UTC+8）\",\n" +
                "  \"minUiFontSize\": " + MinUiFontSize + ",\n" +
                "  \"gridPx\": " + UiFontGridPx + ",\n" +
                "  \"scene\": \"" + ScenePath + "\",\n" +
                "  \"textCount\": " + texts.Length + ",\n" +
                "  \"smallSizes\": \"" + small + "\",\n" +
                "  \"offGridSizes\": \"" + offGrid + "\",\n" +
                "  \"layoutBreaks\": \"" + broken + "\",\n" +
                "  \"staticRows\": [\n" + CloseRows(rows) + "  ],\n" +
                "  \"contentWorstCaseBreaks\": \"" + contentBroken + "\",\n" +
                "  \"contentWorstCases\": [\n" + CloseRows(contentRows) + "  ]\n}\n",
                new UTF8Encoding(false));

            Assert.That(
                missing.Length,
                Is.EqualTo(0),
                "最长文案表里这些元素名在场景里已经找不到了（改名后表会静默失效）：" + missing);
            Assert.That(
                contentBroken.Length,
                Is.EqualTo(0),
                "剧情跑出的最长文案装不下自己的矩形（↑ 纵向被裁 / → 横向冲出）：" +
                contentBroken + "，逐条量法见 " + layoutPath);
        }

        /// <summary>
        /// 数组正文由逐元素 Append("},") 拼成，最后一个元素后面会留一个悬空逗号，
        /// 标准解析器在闭合括号处报 "Expecting value"——本批落盘的
        /// ui-size-layout.json 与 font-render-proof.json 都栽过这个跟头，
        /// 证据文件必须机器可读，所以收口前统一剥掉尾逗号。
        /// </summary>
        private static bool IsFormalUiText(Text text)
        {
            if (text == null) return false;
            var t = text.transform;
            return t.GetComponentInParent<NeonTeahouse.UI.Production.FormalUtilityPage>(true) != null ||
                t.GetComponentInParent<NeonTeahouse.UI.Production.FormalServicePage>(true) != null ||
                t.GetComponentInParent<NeonTeahouse.UI.Production.FormalNarrativePage>(true) != null ||
                t.GetComponentInParent<NeonTeahouse.UI.Production.FormalBackroomPage>(true) != null ||
                t.GetComponentInParent<NeonTeahouse.UI.Production.FormalArchivePage>(true) != null ||
                t.GetComponentInParent<NeonTeahouse.UI.Production.FormalFinalUiPage>(true) != null ||
                t.GetComponentInParent<NeonTeahouse.UI.Production.FormalCinematicControls>(true) != null ||
                t.GetComponentInParent<NeonTeahouse.UI.Production.TeaGuidancePanel>(true) != null;
        }

        private static string CloseRows(StringBuilder rows)
        {
            return rows.ToString().TrimEnd(',', ' ', '\r', '\n') + "\n";
        }

        private static string BuildReport(
            Font font, int textCount, string unresolved, IEnumerable<int> sizes)
        {
            var builder = new StringBuilder();
            builder.Append("{\n");
            builder.Append("  \"measuredAtLocal\": \"")
                .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
                .Append("（本机 UTC+8）\",\n");
            builder.Append("  \"scene\": \"").Append(ScenePath).Append("\",\n");
            builder.Append("  \"fontInstanceName\": \"").Append(font.name).Append("\",\n");
            builder.Append("  \"fontIsDynamic\": ").Append(font.dynamic ? "true" : "false")
                .Append(",\n");
            builder.Append("  \"textCount\": ").Append(textCount).Append(",\n");
            builder.Append("  \"corpusSize\": ")
                .Append(Day1RequiredGlyphCorpus.ExpectedCount).Append(",\n");
            builder.Append("  \"unresolvedCount\": ").Append(unresolved.Length).Append(",\n");
            builder.Append("  \"unresolved\": \"").Append(unresolved).Append("\",\n");
            builder.Append("  \"fontSizeBuckets\": [")
                .Append(string.Join(
                    ", ", sizes.Select(size => size.ToString(CultureInfo.InvariantCulture))))
                .Append("],\n");
            builder.Append("  \"ascent\": ")
                .Append(font.ascent.ToString(CultureInfo.InvariantCulture))
                .Append(",\n");
            builder.Append("  \"lineHeight\": ")
                .Append(font.lineHeight.ToString(CultureInfo.InvariantCulture))
                .Append("\n");
            builder.Append("}\n");
            return builder.ToString();
        }
    }
}

// 字体资产层取证（A1 字体维度接入）。
//
// 为什么要这一层：F7 登记轮只做过 zip 内的静态 cmap 探测，留下的口径边界是
// 「覆盖率 100% 只代表 cmap 声称有这些码位，不代表字形不是空框」。这一类用 Unity 自己的
// 字体引擎重跑同一串字，把那句话变成可执行的检查。
//
// 判据分三层，前两层是 GREEN 轮实测过的：HasCharacter／GetCharacterInfo 成功、字形宽高为正。
// 但 GREEN 轮同时证明这两层**不能**当覆盖率判据 —— LanaPixel 对静态 cmap 判定缺失的「奘岑涧」
// 三个字照样返回成功，画出来的是缺字方框；而且同一个方框会被逐字复制进各自的 atlas 槽位，
// 所以 UV 位置也不能当字形身份（glyph-info-probe.txt：奘与岑度量全同、槽位不同，涧只差 1px）。
// 覆盖率于是靠三样东西一起站住：本类第一个测试的分块「不同槽位数」计数、登记轮的静态 cmap
// 探测（cjk-coverage-validity.txt），以及 PlayMode 的 1920x1080 实机截图。第二个测试负责把
// 「前两者不足以分辨有字与空框」这条限制钉住，免得后来有人把覆盖率检查简化成 HasCharacter。
//
// 为什么整串语料要分块（每块 32 字）：动态字库的 atlas 有容量，一次灌 563 字再逐字回读，
// 读到的是已被逐出的字形，会把有的字误报成没有。反过来说，跨请求比 UV 矩形没有意义（重排会
// 移动它们），所以第二个测试把要比的字放进同一次请求。两个约束方向相反，两种请求方式并存。
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class Day1FontAssetTests
    {
        private const string UiFontPath =
            "Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf";
        private const string BitmapFontPath = "Assets/NeonTeahouse/Fonts/LanaPixel.ttf";

        // 静态 cmap 探测（cjk-coverage-validity.txt）预测 LanaPixel 在 U 集合里缺这三个字。
        private const string PredictedMissing = "奘岑涧";

        // 与上面对照的字：都在 U 集合里、且静态探测说 LanaPixel 有。
        private const string PredictedPresentInLanaPixel = "茶舍霓虹观察";

        private const int ProbeSize = 24;

        [Test]
        public void UiFont_ResolvesEveryRequiredCharacterWithItsOwnGlyphRect()
        {
            var font = LoadFont(UiFontPath);
            var corpus = Day1RequiredGlyphCorpus.Characters;

            var unresolved = new System.Text.StringBuilder();
            var blank = new System.Text.StringBuilder();
            var rects = new System.Collections.Generic.HashSet<string>();
            var batchRectTotal = 0;
            Assert.That(corpus.Length, Is.EqualTo(Day1RequiredGlyphCorpus.ExpectedCount));
            for (var start = 0; start < corpus.Length; start += 32)
            {
                var chunk = corpus.Substring(start, Mathf.Min(32, corpus.Length - start));
                rects.Clear();
                font.RequestCharactersInTexture(chunk, ProbeSize, FontStyle.Normal);
                foreach (var code in chunk)
                {
                    CharacterInfo info;
                    if (!font.HasCharacter(code) ||
                        !font.GetCharacterInfo(code, out info, ProbeSize, FontStyle.Normal))
                    {
                        unresolved.Append(code);
                        continue;
                    }

                    if (info.glyphWidth <= 0f || info.glyphHeight <= 0f)
                    {
                        blank.Append(code);
                        continue;
                    }

                    rects.Add(RectKey(info));
                }
                batchRectTotal += rects.Count;
            }

            Assert.That(
                unresolved.Length,
                Is.EqualTo(0),
                unresolved.Length + " 个字在 " + font.name + " 里解析不出字形：" + unresolved);
            Assert.That(
                blank.Length,
                Is.EqualTo(0),
                "宽高为 0 的字形就是空白壳，cmap 里有码位也不显示：" + blank);
            Assert.That(
                batchRectTotal,
                Is.GreaterThanOrEqualTo(corpus.Length - 20),
                corpus.Length + " 个字的分块独立字形槽位合计应接近语料长度；实测 " + batchRectTotal +
                "。UV 只在同一次请求内比较；覆盖率仍需结合静态 cmap 和实机截图。");

            Debug.Log("Day1FontAssetTests: " + font.name + " @" + ProbeSize + "px → 解析失败 " +
                unresolved.Length + "，零宽 " + blank.Length + "，分块独立字形槽位合计 " + batchRectTotal +
                "（语料 " + corpus.Length + " 字），ascent=" +
                font.ascent + " lineHeight=" + font.lineHeight);
        }

        /// <summary>
        /// 控制组，同时钉住一条限制。LanaPixel 是合集里唯一带 EBDT/EBLC 内嵌点阵、又基本覆盖中文
        /// 的一件，登记轮的静态 cmap 说它在 U 里缺「奘岑涧」。GREEN 轮把这 3 个字和确定有的 6 个字
        /// 放进同一次请求量了一遍（原始数据 glyph-info-probe.txt），三件结论都要写进断言：
        /// 1) 3 个缺字照样 HasCharacter=true、GetCharacterInfo=true、宽高为正 —— 这两个 API 不能当
        ///    覆盖率判据，否则「一排缺字方框」会被读成「字都齐了」；
        /// 2) 「奘」「岑」度量全同却各占一个 UV 槽位 —— 同一个缺字方框被逐字复制，UV 位置不是字形身份；
        /// 3) 3 个缺字与预测存在的「霓」宽高彼此都只差 1px —— 度量也分不开缺字框与真字。
        /// 正因如此，第一个测试只数槽位，覆盖率还要靠 cmap 探测和实机截图一起站住。
        /// </summary>
        [Test]
        public void CharacterInfoMetrics_CannotSeparateTheSubstituteBoxFromRealGlyphs()
        {
            var font = LoadFont(BitmapFontPath);
            var all = PredictedMissing + PredictedPresentInLanaPixel;
            font.RequestCharactersInTexture(all, ProbeSize, FontStyle.Normal);

            var infos = new Dictionary<char, CharacterInfo>();
            foreach (var code in all)
            {
                CharacterInfo info;
                Assert.That(
                    font.HasCharacter(code),
                    Is.True,
                    "'" + code + "' 在 " + font.name + " 里连 HasCharacter 都过不了，" +
                    "下面关于「API 不肯拒绝缺字」的结论就不成立了，先重测。");
                Assert.That(
                    font.GetCharacterInfo(code, out info, ProbeSize, FontStyle.Normal),
                    Is.True,
                    "'" + code + "' 解析不出 CharacterInfo，同上。");
                Assert.That(info.glyphWidth, Is.GreaterThan(0f), "'" + code + "' 零宽。");
                Assert.That(info.glyphHeight, Is.GreaterThan(0f), "'" + code + "' 零高。");
                infos[code] = info;
            }

            Assert.That(
                ShapeKey(infos[PredictedMissing[1]]),
                Is.EqualTo(ShapeKey(infos[PredictedMissing[0]])),
                "静态 cmap 说这 3 个字都不在字库里，运行时它们连度量都对不上了 —— " +
                "缺字框的形状变了，先重测再改这条判据。");
            Assert.That(
                RectKey(infos[PredictedMissing[1]]),
                Is.Not.EqualTo(RectKey(infos[PredictedMissing[0]])),
                "两个缺字现在共用同一个 UV 槽位了：字库开始复用位图，第一个测试的「数不同槽位」" +
                "那套计数法会失焦，得换判据。");

            var box = infos[PredictedMissing[0]];
            var insideTheBoxBand = new StringBuilder(PredictedMissing).Append('霓').ToString();
            foreach (var code in insideTheBoxBand)
            {
                Assert.That(
                    Mathf.Abs(infos[code].glyphWidth - box.glyphWidth),
                    Is.LessThanOrEqualTo(1f),
                    "预测存在的 '霓' 与预测缺失的字形宽度差超出 1px，度量分不开两者的结论要重写。" +
                    "实测 '" + code + "' 宽 " + infos[code].glyphWidth + "，方框宽 " + box.glyphWidth + "。");
                Assert.That(
                    Mathf.Abs(infos[code].glyphHeight - box.glyphHeight),
                    Is.LessThanOrEqualTo(1f),
                    "预测存在的 '霓' 与预测缺失的字形高度差超出 1px，同上。" +
                    "实测 '" + code + "' 高 " + infos[code].glyphHeight + "，方框高 " + box.glyphHeight + "。");
            }

            var table = new StringBuilder();
            foreach (var code in all)
            {
                table.Append("  '").Append(code).Append("' ").Append(ShapeKey(infos[code]))
                    .Append(" @").Append(RectKey(infos[code])).AppendLine();
            }

            Debug.Log(
                "Day1FontAssetTests: " + font.name + " @" + ProbeSize +
                "px → 缺字框与真字在 CharacterInfo 层面分不开（见 glyph-info-probe.txt）：\n" + table);
        }

        private static Font LoadFont(string path)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(path);
            Assert.That(
                font,
                Is.Not.Null,
                "没有导入成 Font 资产：" + path + "（文件在不在、.meta 类型对不对都要先看这里）。");
            return font;
        }

        // 槽位键：只看 UV 两角，用来判断「这个字有没有自己那份位图」。
        private static string RectKey(CharacterInfo info)
        {
            return info.uvTopLeft.x.ToString("0.####") + "," +
                info.uvTopLeft.y.ToString("0.####") + ";" +
                info.uvBottomRight.x.ToString("0.####") + "," +
                info.uvBottomRight.y.ToString("0.####");
        }

        // 度量键：字形尺寸 + advance/bearing + 轮廓包围盒，不含 UV，用来比较「形状是否同一个」。
        private static string ShapeKey(CharacterInfo info)
        {
            return info.glyphWidth + "x" + info.glyphHeight + " adv=" + info.advance +
                " bearing=" + info.bearing + " box=" + info.minX + "," + info.maxX +
                "," + info.minY + "," + info.maxY;
        }
    }
}

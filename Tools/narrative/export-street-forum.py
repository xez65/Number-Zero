"""Export the authored, shipped forum JSON into a readable editorial manuscript."""
import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Assets/NeonTeahouse/Data/street-forum.json"
OUTPUT = ROOT / "docs/narrative/霓虹茶舍_街巷论坛帖子与支线.md"


def manuscript(data):
    threads = data["threads"]
    lines = ["# 《霓虹茶舍》街巷论坛", "", "此稿与游戏内正式论坛数据一致。所有当代新闻、账号和居民经历均为本作虚构内容；历史讨论参考项目世界观。", "",
             "论坛呈现公开消息和普通居民的生活，不确认爱音的生死、裂隙状态、出逃原因或原始手账位置。回溯经历、居民叙述和新闻转载不自动成为主线证据。", "",
             "玩家每夜可在后室手机打开街巷论坛。帖子与居民回复按游戏日期开放，不会展示未来楼层或未来回复数量。玩家可以立希的身份输入自己的回复，留言保存在当前游戏存档中，按游戏日期与居民楼层共同展示；未发送的草稿在本次游戏会话内保留。阅读与自由回复不改变主线数值、选择、手账与结局，游戏不实际向外部网络发帖。", "",
             f"共 {len(threads)} 个主帖、{sum(len(x['replies']) for x in threads)} 条回复。每日至少新增四个主帖。", "",
             "## 居民支线", "",
             "| 支线 | 第1日 | 第2日 | 第3日 | 第4日 |", "| --- | --- | --- | --- | --- |",
             "| 夜班工人的通行 | 被坊门拦下，母亲留饭等她 | 雇主补报，问询又误半天工 | 获临时许可，同行因失籍仍被拦下 | 许可更正，工钱未补，同行遗失原件造成隔阂 |",
             "| 旧收音机 | 瞒着垫付房钱的姐姐求修，想找母亲听过的歌 | 机械轴修好，旧板保留 | 邻居记得节拍，姐姐记得母亲手疼 | 旧歌未寻回，姐妹同吃一顿面，房钱仍欠着 |",
             "| 无固定住处的收信人 | 尚未出现 | 信送至前女友住处，楼主请驿站暂存并写回条 | 一位母亲谈起等女儿来信 | 回条寄出、原信续存，前女友仍留着旧杯子，住处未定 |",
             "| 母亲的治疗同意 | 尚未出现 | 尚未出现 | 疗程有效，女儿代签新增项目，母亲收回证件 | 母亲暂缓不明项目并继续原疗程，费用未退，母女信任未恢复 |", "",
             "其他帖子保留局部进展、闲谈或未解问题，不把每个居民都变成反抗者。玩家可以留下自己的话，既定居民支线的后续仍由居民自身行动推动；当前没有按玩家自由文本自动生成居民回复的功能。", "",
             "## 内容依据与边界", "",
             "依据 Locus/knowledge/design/neon-teahouse-worldbuilding.md 与已审核四日篇剧本；旧资料中的绘里在本作正式角色名为乐奈。论坛不公开茶舍及隐秘驿路位置，也不以公开帖子替主客讲述秘密。", "",
             "- 第一日对应坊籍、环境维护、离线实物与修复。第二日对应驿传、寄存和有意愿的受助者。第三日对应医疗同意、体验消费和职业损耗。第四日对应权限记录、复核和责任。", 
             "- 天云都是龙首原大明宫旧址及上空的中枢；西市主站经现行交通连接城南，未把古代子午道起点挪至西市。曲江池与芙蓉园为相邻区域。",
             "- 756年与757年的历史讨论和未来体验展分层；修复回溯不当成全知证言。新闻明确说明来源和核实限制。",
             "- 第四日水循环检修是新写的公开生活背景，不证明高松灯行动已经发生或有任何结果。论坛没有四日篇尾声的内部信息。", "",
             "## 帖子正文", ""]
    for day in range(1, 5):
        lines += [f"### 第{day}日新增主帖", ""]
        for t in (x for x in threads if x["day"] == day):
            lines += [f"#### {t['title']}", "", f"编号 `{t['id']}` · {t['category']} · {t['source']}", "",
                      f"楼主 {t['author']} · 第{t['day']}日 {t['time']}", "", t["body"], ""]
            for n, r in enumerate(t["replies"], 1):
                lines += [f"**{n}楼 · {r['author']} · 第{r['day']}日 {r['time']}起可见**", "", r["body"], ""]
    return "\n".join(lines)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    data = json.loads(SOURCE.read_text(encoding="utf-8"))
    text = manuscript(data)
    if args.check:
        if not OUTPUT.is_file() or OUTPUT.read_text(encoding="utf-8") != text:
            raise SystemExit("Forum manuscript does not match shipped data. Run exporter without --check.")
    else:
        OUTPUT.parent.mkdir(parents=True, exist_ok=True)
        OUTPUT.write_text(text, encoding="utf-8")
    print(json.dumps({"threads": len(data["threads"]), "replies": sum(len(x["replies"]) for x in data["threads"]),
                      "perNight": [{"day": day, "threads": sum(x["day"] <= day for x in data["threads"]),
                                    "replies": sum(r["day"] <= day for x in data["threads"] if x["day"] <= day for r in x["replies"])} for day in range(1, 5)],
                      "manuscript": str(OUTPUT), "check": args.check}, ensure_ascii=False))


if __name__ == "__main__":
    main()

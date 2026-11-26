"""Export the shipped narrative and model behavior mappings without rewriting either."""
import argparse
import json
import re
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Assets/NeonTeahouse/Data/four-day-narrative.json"
OUTPUT = ROOT / "docs/narrative/霓虹茶舍_四日篇完整互动剧本_含Live2D动作与表情标签.md"
NAMES = {
    "taki": "椎名立希", "anon": "千早爱音", "suyo": "长崎素世",
    "eri": "乐奈", "tomori": "高松灯", "sakiko": "丰川祥子",
}
PROFILES = {"taki": "taki-casual", "anon": "anon-casual", "suyo": "soyo-casual",
            "eri": "rana-casual", "tomori": "tomori-casual", "sakiko": "sakiko-casual"}
TAGS = {
    "idle": "待机", "listen": "倾听", "think": "思考", "hesitate": "迟疑",
    "tense": "紧张", "resolve": "坚定", "warm": "温和", "sad": "难过",
    "surprised": "惊讶", "farewell": "告别",
}
STAGES = {
    "opening": "开场（第一日含序章）", "observation": "观察旧物",
    "conversation": "桌边交谈", "pre-brew": "调茶前", "post-tea": "茶后与回忆",
    "departure": "来客离店", "before-journal": "写手账前", "after-journal": "写手账后",
}


def mappings():
    result = {}
    for character in NAMES:
        profile = ROOT / f"Assets/NeonTeahouse/ProductionCharacters/{PROFILES[character]}/CharacterModelProfile.asset"
        source = profile.read_text(encoding="utf-8-sig")
        section = source.split("  behaviors:\n", 1)[1].split("  idleTag:", 1)[0]
        result[character] = {
            tag: (motion.strip(), expression.strip())
            for tag, motion, expression in re.findall(
                r"  - tag: ([^\n]+)\n    motionTag: ([^\n]*)\n    expressionTag:([^\n]*)", section
            )
        }
        assert set(TAGS) <= set(result[character]), profile
        result[character] = {tag: result[character][tag] for tag in TAGS}
    return result


def main(check=False):
    data = json.loads(SOURCE.read_text(encoding="utf-8-sig"))
    models = mappings()
    sequences = {sequence["id"]: sequence for sequence in data["sequences"]}
    ending_names = {ending["id"]: ending["label"] for ending in data["endings"]}
    order = [f"day{day}.{stage}" for day in range(1, 5) for stage in STAGES]
    order += ["epilogue.fire", "epilogue.partner", "epilogue.sheltered", "epilogue.fox", "epilogue.ashes"]
    order += [f"decision.{ending}" for ending in ending_names]
    order += [f"ending.{ending}" for ending in ending_names]
    order += ["epilogue.common", "epilogue.rescued", "epilogue.missing"]
    assert set(order) == set(sequences) and len(order) == len(sequences)
    lines = [
        "# 《霓虹茶舍》四日篇完整互动剧本 · Live2D 动作与表情标签版", "",
        f"剧情版本：`{data['revision']}`。本文件从正式运行剧情与六名角色的模型配置直接导出，保留当前正文、选择、分支条件及节点编号。", "",
        "## 阅读说明", "",
        "每条【Live2D】指令列出正文节点的基础行为及正式便装模型中的动作、表情映射。运行时还会叠加 character-presentation.json 的换装与逐节点演出，本阅读稿不展开该层覆盖，也不把基础行为当作最终播放结果。空表情标签表示没有独立表情映射，表情仍可能由动作曲线控制。", "",
        "未列【Live2D】的节点没有显式行为指令，其表现由运行时默认规则决定。本文件不为这些节点补造表情。目标不在画面时，标签不会让该角色强行登场；节点资料中的在场来客仅为当前舞台配置，不表示未确认身份已经揭晓。", "",
        "本文件列出所有路线，实际游玩只显示条件成立的节点。同一节点的多项条件须同时满足；A、B、C 是当日调茶评级，BC 表示 B 或 C。选择之后按对应选项阅读，已作出的选择不会再次弹出。", "",
        "本稿包含 2026-11-13 人物关系与城市氛围修订。四日按开场、观察、交谈、调茶前、茶后、离店、手账前后阅读。当前新存档的结局顺序是 epilogue.fire → partner、sheltered、fox、ashes 其中一种 → decision → ending；回忆度与共情度决定尾声，执念值决定去留，不弹出最终选择菜单。旧版 common、rescued、missing 和旧结局段落保留给兼容存档，不能与新版本连续阅读。", "",
        "保留正文中的 {{base}}、{{addon}} 等模板占位符，由游戏在运行时按实际调茶材料替换。乐奈使用内部编号 eri。回忆以节点的时间、地点为准；单次回忆并不自动成为客观证据。", "",
        "## 正文", "",
    ]
    count = options = cues = 0

    def cue(behavior):
        nonlocal cues
        target, tag = behavior["targetId"], behavior["tag"]
        motion, expression = models[target][tag]
        cues += 1
        return (f"【Live2D｜目标：{NAMES[target]} `{target}`｜行为：{TAGS[tag]} `{tag}`"
                f"｜动作：`{motion}`｜表情：" + (f"`{expression}`" if expression else "无独立表情标签") + "】")

    for sequence_id in order:
        prefix, suffix = sequence_id.split(".", 1)
        if prefix.startswith("day"):
            day = int(prefix[3:])
            title = f"{data['days'][day - 1]['title']} · {STAGES[suffix]}"
        elif prefix == "decision":
            title = f"去留决定 · {ending_names[suffix]}（现行流程由执念值确定）"
        elif prefix == "ending":
            title = f"结局正文 · {ending_names[suffix]}（仅选定此结局后阅读）"
        else:
            title = {"common": "旧存档兼容尾声 · 共同段", "rescued": "旧存档兼容尾声 · 获救路线", "missing": "旧存档兼容尾声 · 失联路线",
                     "fire": "当前尾声 · 火警", "partner": "当前尾声 · 并肩归来", "sheltered": "当前尾声 · 后室养伤",
                     "fox": "当前尾声 · 只救回小狐狸，灯下落未明", "ashes": "当前尾声 · 灯死亡"}[suffix]
        lines += [f"### {title}", "", f"序列：`{sequence_id}`", ""]
        previous = None
        for node in sequences[sequence_id]["nodes"]:
            scene = (node.get("title", ""), node.get("context", ""), node.get("guestId", ""))
            if scene != previous:
                guest = NAMES.get(scene[2], scene[2]) or "无（舞台只保留立希）"
                lines += [f"#### {scene[0] or '场景'}", "", f"时空：{scene[1] or '沿用当前时空'}；在场来客：{guest}。", ""]
                previous = scene
            lines += [f"<!-- node:{node['id']} -->", f"节点：`{node['id']}`", ""]
            conditions = []
            if node.get("grades"):
                conditions.append("当日调茶评级为 " + " 或 ".join(node["grades"]))
            if node.get("whenFlag"):
                conditions.append(f"状态 `{node['whenFlag']}` = `{node['whenEquals']}`")
            if node.get("whenChoice"):
                conditions.append(f"在 `{node['whenChoice']}` 选择 `{node['whenOption']}`")
            if node.get("outcome"):
                conditions.append("高松灯尾声状态为 " + {"rescued": "旧版获救", "missing": "旧版失联", "partner": "并肩归来", "sheltered": "后室养伤", "fox": "只救回小狐狸，灯下落未明", "ashes": "灯死亡"}[node["outcome"]])
            if node.get("minFinaleFlowVersion"):
                conditions.append(f"尾声流程版本至少为 {node['minFinaleFlowVersion']}")
            if node.get("maxFinaleFlowVersion"):
                conditions.append(f"尾声流程版本至多为 {node['maxFinaleFlowVersion']}")
            if node.get("missingAny"):
                reasons = {"memory": "记忆进度不足", "understanding": "对高松灯的独立理解度不足", "agreement": "未取得高松灯的明确约定"}
                conditions.append("以下至少一项未满足：" + "、".join(f"{reasons[x]} `{x}`" for x in node["missingAny"]))
            if conditions:
                lines += ["**出现条件：" + "；且 ".join(conditions) + "。**", ""]
            if node.get("behavior"):
                lines += [cue(node["behavior"]), ""]
            if node["kind"] == "line":
                lines += [f"**{node.get('speaker') or '旁白'}**：{node['text']}", ""]
            else:
                lines += [f"**玩家选择：{node['text']}**", ""]
                for option in node["options"]:
                    lines += [f"- `{option['id']}` {option['label']}（作用范围：`{option['scope']}`）"]
                    if option.get("behavior"):
                        lines += ["  " + cue(option["behavior"])]
                    options += 1
                lines += [""]
            count += 1

    lines += ["## 附录一：六名角色的动作与表情映射", ""]
    for character, name in NAMES.items():
        lines += [f"### {name} `{character}`", "", "| 行为 | 行为标签 | 动作标签 | 表情标签 |", "| --- | --- | --- | --- |"]
        for tag, (motion, expression) in models[character].items():
            lines += [f"| {TAGS[tag]} | `{tag}` | `{motion}` | " + (f"`{expression}`" if expression else "无独立表情标签") + " |"]
        lines += [""]
    lines += [
        "## 附录二：玩家操作后的行为反馈", "",
        "下列是运行时操作反馈，与正文节点指令分开列出；只在操作被接受后发生。", "",
        "| 玩家操作 | 反馈目标 | 行为标签 |", "| --- | --- | --- |",
        "| 观察旧物 | 椎名立希 | `think` |",
        "| 选择剧情选项 | 以该选项的显式标签为准 | 见正文选项 |",
        "| 调茶 A 级 | 当日在场来客 | `warm` |",
        "| 调茶 B 级 | 当日在场来客 | `think` |",
        "| 调茶 C 级 | 当日在场来客 | `hesitate` |",
        "| 保存手账 | 椎名立希 | `resolve` |",
        "| 兼容旧版交谈或茶后选择 | 当日在场来客 | `listen` |", "",
        "操作反馈优先于该角色当前节点的表现，最多持续 2.5 秒游戏时间；结束后恢复当前对白或默认表现。表情按角色配置可能先恢复中性。继续阅读、修改设置不额外触发反馈，读档也不会重放之前的操作反馈。", "",
        "## 导出来源与完整性", "",
        "- 正式剧情：`Assets/NeonTeahouse/Data/four-day-narrative.json`。",
        "- 行为编辑源：`Tools/narrative/four-day-behaviors.json`。",
        "- 本轮正文修订源：`Tools/narrative/revisions/relationship-*.json`，按稳定编号覆盖正文；旧剧本和尾声增补继续提供节点身份与演出条件。",
        "- 基础行为映射：`Assets/NeonTeahouse/ProductionCharacters/<角色>-casual/CharacterModelProfile.asset`；运行时额外覆盖见 `Assets/NeonTeahouse/Data/character-presentation.json`。",
        "- 导出命令：`python -X utf8 Tools/narrative/export-tagged-script.py`。",
        f"- 共 {len(order)} 个序列、{count} 个节点、{options} 个选项；正文与选项共展开 {cues} 条显式行为指令。", "",
    ]
    text = "\n".join(lines)
    assert text.count("<!-- node:") == count
    assert text.count("【Live2D｜") == cues
    for sequence in data["sequences"]:
        for node in sequence["nodes"]:
            assert node["text"] in text, node["id"]
            for option in node.get("options", []):
                assert option["label"] in text, option["id"]
    if check:
        assert OUTPUT.read_text(encoding="utf-8") == text, 'Generated reading script is stale'
    else:
        OUTPUT.write_text(text, encoding="utf-8")
    print(json.dumps({"output": str(OUTPUT), "sequences": len(order), "nodes": count, "options": options, "explicitBehaviors": cues, "verification": "passed"}, ensure_ascii=False))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument('--check', action='store_true')
    main(parser.parse_args().check)

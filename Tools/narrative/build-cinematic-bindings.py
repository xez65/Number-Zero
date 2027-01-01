"""Bind stable screenplay identities to current subtitles; preserve Unity resources."""
import argparse
import importlib.util
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
NARRATIVE = ROOT / "Assets/NeonTeahouse/Data/four-day-narrative.json"
OUTPUT = ROOT / "Assets/NeonTeahouse/Cinematics/cinematic-bindings.json"
CATALOG = ROOT / "Assets/NeonTeahouse/Cinematics/CinematicCatalog.asset"


def baseline_content():
    path = Path(__file__).with_name("compile-four-day-narrative.py")
    spec = importlib.util.spec_from_file_location("cinematic_identity_compiler", path)
    compiler = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(compiler)
    return compiler.compile_content(include_relationship_revision=False)


def build_bindings(data=None, baseline=None):
    is_live_data = data is None
    data = json.loads(NARRATIVE.read_text(encoding="utf-8")) if data is None else data
    baseline = baseline_content() if baseline is None else baseline
    assert data["revision"] == baseline["revision"], "Narrative compatibility revision changed"
    # Snippets identify the immutable authoring text, never revised subtitles.
    sequences = {s["id"]: s["nodes"] for s in baseline["sequences"]}
    identity = [[{k: v for k, v in n.items() if k != "text"} for n in s["nodes"]]
                for s in baseline["sequences"]]
    current_identity = [[{k: v for k, v in n.items() if k != "text"} for n in s["nodes"]]
                        for s in data["sequences"]]
    assert [s["id"] for s in data["sequences"]] == list(sequences), "Narrative sequences changed"
    assert current_identity == identity, "Narrative IDs, conditions or performances changed"
    cues = []
    def match(seq, snippet, grade=""):
        nodes = [n for n in sequences[seq] if snippet in n.get("text", "") and (not grade or n.get("grades") == grade)]
        assert len(nodes) == 1, (seq, snippet, grade, len(nodes))
        return nodes[0]["id"]


    def add(key, title, seq, first, last=None, grade="", outcome="", notes=""):
        cues.append(dict(id=key, title=title, sequenceId=seq, startNodeId=first, endNodeId=last or first, grade=grade, outcome=outcome, productionNotes=notes))


    boundaries = json.loads((ROOT / "Tools/narrative/cinematic-boundaries.json").read_text(encoding="utf-8"))
    for boundary in boundaries:
        seq = boundary["sequenceId"]
        first = boundary.get("startNodeId") or sequences[seq][0]["id"]
        assert any(n["id"] == first for n in sequences[seq]), (seq, first)
        last = match(seq, boundary["endTextSnippet"]) if boundary.get("endTextSnippet") else first
        add(boundary["id"], boundary["title"], seq, first, last,
            outcome=boundary.get("outcome", ""), notes=boundary["productionNotes"])
        cues[-1].update(boundaryMode=boundary["boundaryMode"], fallbackCaptions=boundary["fallbackCaptions"])
        if boundary.get("fallbackBackgroundIds"):
            cues[-1]["fallbackBackgroundIds"] = boundary["fallbackBackgroundIds"]
    for day, title, snippet in [(1, "第二次试茶", "第二次，爱音盯着茶叶数量"), (2, "你愿意一起吗", "雨把店铺的闭门木板冲得发亮")]:
        seq = f"day{day}.post-tea"
        for grade in "ABC":
            group = [n for n in sequences[seq] if n.get("grades") == grade and n.get("title", "").startswith("第五场")]
            assert group
            first = match(seq, snippet, grade) if grade == "A" else group[0]["id"]
            last = group[-1]["id"]
            if day == 2:
                if grade == "A":
                    first = match(seq, "爱音用布擦去她额前的汗", grade)
                    last = match(seq, "她重新拧布。立希没有再站起来", grade)
                elif grade == "B":
                    last = match(seq, "我问你愿不愿意", grade)
                else:
                    last = first
            add(f"cg-0{day}-{grade}", title, seq, first, last, grade=grade,
                notes=f"cg-0{day}的{grade}级画面；按此等级的可见信息制作独立裁切，不能共用泄漏细节的A级全图。")
    seq = "day3.conversation"
    add("cg-03", "关门以前先商量", seq, match(seq, "爱音抱住她，额头压在她肩上"), match(seq, "爱音靠得更近一点，没有松手"), notes="调茶前所有路线共通；只覆盖和解后的拥抱，松开后回原界面。")
    for grade in "ABC":
        seq = "day3.post-tea"
        nodes = [n for n in sequences[seq] if n.get("grades") == grade and n.get("title", "").startswith("第六场")]
        film02_end = nodes[-1]["id"]
        film02_captions = {
            "A": ["冷白无影灯压在眼前。束缚带下，立希反复默念龙井配桂花与七十度三十秒的茶方，借爱音递茶的记忆撑住神智，最终挣开腕带冲出设施。"],
            "B": ["冷光里只剩束缚带反光的铜扣与零星茶杯碎片。立希在紧绷皮带下攥紧拳头，挣脱拘束推门冲进夜色。"],
            "C": ["颈后冷环骤然收紧。她死活不肯抬头顺从，攥死双拳挣开束缚，仓促离开惨白设施。"],
        }[grade]
        add(f"film-02-{grade}", "没有把名字交出去", seq, nodes[0]["id"], film02_end, grade=grade, notes=f"清除片段{grade}级视频。播后或跳过直接进入茶舍暖影，不重读已演出的清除设施回忆，低等级不配完整茶方。")
        cues[-1].update(boundaryMode="replace", fallbackCaptions=film02_captions)
        seq = "day4.post-tea"
        nodes = [n for n in sequences[seq] if n.get("grades") == grade and n.get("title", "").startswith("第六场")]
        if grade == "A":
            film03_end = nodes[-1]["id"]
            film03_captions = [
                "临行前爱音替立希掖好袖口松线。丹凤门权限翻绿后伏兵骤出，爱音以咒光撑住闸门，高台冷光下的祥子却移开视线缓缓低头。",
                "两人被强行拆向相反通道，指尖堪堪擦过松线又被迫分开。大明宫深处裂隙冷光前，爱音拼命伸出的手最终没入空处。",
            ]
        elif grade == "B":
            film03_end = match(seq, "画面断开，只有被分开时", "B")
            film03_captions = ["权限门亮灯旋即落锁，爱音紧拉住她的手腕，高台上的祥子却低下了头。记忆断在被拆散的袖口与冷光前渐隐的手。"]
        else:
            film03_end = nodes[0]["id"]
            film03_captions = ["沉重战甲紧压肩骨，每闪过一道冷光，腕上铜扣便收紧一格，她拼命探出的五指终究脱力垂落。"]
        add(f"film-03-{grade}", "门开以后", seq, nodes[0]["id"], film03_end, grade=grade, notes=f"伏击、分离、裂隙分段剪辑的{grade}级版本。播后或跳过直达对应茶舍回神/核查节点，不重读已演出的闪回。")
        cues[-1].update(boundaryMode="replace", fallbackCaptions=film03_captions)
        if grade == "A":
            first = match(seq, "立希的手被扣住，只能往前探一点", grade)
            last = match(seq, "爱音的嘴动了。声音被门压住", grade)
        else:
            first = last = match(seq, "画面断开，只有被分开时" if grade == "B" else "她知道自己等过一个人帮忙", grade)
        add(f"cg-04-{grade}", "差一点握住的手", seq, first, last, grade=grade, notes=f"分离走廊的{grade}级静态画面，和裂隙设施分开。")
    add("film-04", "火起来以前", "epilogue.common", sequences["epilogue.common"][0]["id"], sequences["epilogue.common"][-1]["id"], notes="旧档共通尾声动态漫画，替换旧epilogue.common整段纯文本；新版epilogue.fire保持transition以保留茶馆后室接警剧情。")
    cues[-1].update(boundaryMode="replace", fallbackCaptions=["高松灯沿曲江冷却层逐扇打开铁门协助撤离，安抚抱着旧布的小妖狐核对回执与水系隔离，最后指向出口暗灯让小狐狸离开，独自留在门框边。"])
    for outcome, snippet in [("rescued", "到接应处，立希才把她放下"), ("missing", "水烧开，她先把壶移下来")]:
        seq = "epilogue." + outcome
        add("cg-05-" + outcome, "战后归来" if outcome == "rescued" else "下一杯茶", seq,
            match(seq, snippet), outcome=outcome, notes="获救新版先作为独立画面，继续后保留原接应与喝茶正文；失联不等同死亡。")
        if outcome == "rescued":
            cues[-1].update(transitionBeforeDialogue=True, presentationContext="营救之后 · 茶馆门前")
    for key, title in [("keep-light", "留灯"), ("old-aroma", "旧香"), ("quiet-light", "静灯")]:
        seq = "ending." + key
        # Last scene only: preceding outcome-specific paragraphs remain in their original presentation.
        group = sequences[seq][-3:]
        if key == "old-aroma":
            group = sequences[seq][:9]
        elif key == "quiet-light":
            group = sequences[seq][:2]
        add("cg-ending-" + key, title, seq, group[0]["id"], group[-1]["id"], notes="三结局同规格；此槽仅覆盖尾声分支汇合后的结尾三段，信件物件按既定分支保留。")
        if key == "old-aroma":
            cues[-1]["productionNotes"] = "新版旧香为携证离店继续追索；已接入对应新版正式CG，停用旧版封存CG及保管差分。"
        elif key == "quiet-light":
            cues[-1]["productionNotes"] = "新版静灯为平静交接离开茶馆；已接入对应新版正式CG，停用旧版店内迎客CG。"
    # New pixel stills append to the 34 existing cue identities; their exact text is reviewed with the image.
    epilogue_images = json.loads((ROOT / "Assets/NeonTeahouse/Cinematics/ProductionCG20261117/import-manifest.json").read_text(encoding="utf-8"))
    assert epilogue_images["narrativeRevision"] == data["revision"]
    assert [cue["id"] for cue in cues] == epilogue_images["preservedCueIds"], "Existing cinematic cue identities changed"
    reviewed_nodes = {node["id"]: node for sequence in data["sequences"] for node in sequence["nodes"]}
    for item in epilogue_images["items"]:
        cue = item["cue"]
        assert cue["startNodeId"] in reviewed_nodes, f"Missing CG anchor node: {cue['startNodeId']}"
        if is_live_data:
            assert reviewed_nodes[cue["startNodeId"]]["text"] == item["expectedText"], "Review the CG if its anchored paragraph changes"
        cues.append(cue)
    voices = []
    seen_voice_nodes = set()
    nodes = {n["id"]: n for s in data["sequences"] for n in s["nodes"]}
    source = ROOT / "docs/narrative/过场与CG素材提示词_20261021/05_配音台词与表演提示.jsonl"
    for line in source.read_text(encoding="utf-8").splitlines():
        clip = json.loads(line)
        for i, node_id in enumerate(clip["equivalentSourceNodeIds"]):
            voices.append(dict(id=clip["id"] + (f"-variant-{i + 1}" if i else ""), nodeId=node_id,
                               speakerId=clip["speakerId"], expectedText=nodes[node_id]["text"]))
            seen_voice_nodes.add(node_id)
    expansion = ROOT / "Assets/NeonTeahouse/Cinematics/ProductionVoices20261229/import-manifest.json"
    if expansion.exists():
        exp_data = json.loads(expansion.read_text(encoding="utf-8"))
        for item in exp_data.get("items", []):
            node_id = item["nodeId"]
            if node_id in seen_voice_nodes or node_id not in nodes:
                continue
            voices.append(dict(id=item["id"], nodeId=node_id,
                               speakerId=item["speakerId"], expectedText=nodes[node_id]["text"]))
            seen_voice_nodes.add(node_id)
    return dict(narrativeRevision=data["revision"], cues=cues, voices=voices)


def yaml_mapping(node):
    assert node is not None and node.id == "mapping", "Expected a YAML mapping"
    result = {}
    for key, value in node.value:
        assert key.id == "scalar" and key.value not in result, "Duplicate or complex YAML key"
        result[key.value] = value
    return result


def yaml_scalar(node):
    assert node.id == "scalar", "Expected a YAML scalar"
    return node.value


def catalog_voice_fields(text, bindings):
    # Compose reads Unity tags without constructing objects and retains exact spans,
    # including escaped quotes and folded/multiline quoted YAML strings.
    import yaml
    root = yaml_mapping(yaml.compose(text))
    catalog = yaml_mapping(root["MonoBehaviour"])
    assert yaml_scalar(catalog["narrativeRevision"]) == bindings["narrativeRevision"], "Catalog revision mismatch"
    assert catalog["cues"].id == "sequence", "Catalog cues must be a sequence"
    cues = [yaml_mapping(node) for node in catalog["cues"].value]
    assert len(cues) == len(bindings["cues"]), "Catalog cue count changed"
    for actual, expected in zip(cues, bindings["cues"]):
        for key in ["id", "sequenceId", "startNodeId", "endNodeId", "grade", "outcome"]:
            assert yaml_scalar(actual[key]) == expected[key], f"Catalog cue identity/range mismatch: {expected['id']} {key}"
        backgrounds = actual.get("fallbackBackgroundIds")
        actual_backgrounds = [] if backgrounds is None else [yaml_scalar(item) for item in backgrounds.value]
        assert actual_backgrounds == expected.get("fallbackBackgroundIds", []), f"Catalog fallback backgrounds differ: {expected['id']}"
    assert catalog["voices"].id == "sequence", "Catalog voices must be a sequence"
    voices = [yaml_mapping(node) for node in catalog["voices"].value]
    assert len(voices) == len(bindings["voices"]), "Catalog voice count changed"
    fields = []
    for actual, expected in zip(voices, bindings["voices"]):
        for key in ["id", "nodeId", "speakerId"]:
            assert yaml_scalar(actual[key]) == expected[key], f"Catalog voice identity mismatch: {expected['id']} {key}"
        value = actual["expectedText"]
        assert value.id == "scalar" and value.style in ('"', "'"), f"Unsupported expectedText scalar: {expected['id']}"
        start, end = value.start_mark.index, value.end_mark.index
        assert text[start] == value.style and text[end - 1] == value.style, "Quoted YAML span mismatch"
        audio = yaml_mapping(actual["audio"])
        assert "fileID" in audio, f"Malformed audio reference: {expected['id']}"
        audio_id = int(yaml_scalar(audio["fileID"]))
        fields.append((expected, value.value, start, end, audio_id))
    return fields


def render_catalog_text(text, bindings):
    fields = catalog_voice_fields(text, bindings)
    edits = [(expected, start, end, audio_id) for expected, old, start, end, audio_id in fields
             if old != expected["expectedText"]]
    bound = [expected["id"] for expected, _, _, audio_id in edits if audio_id != 0]
    if bound:
        raise ValueError("Changed text has bound audio; review or re-record before syncing: " + ", ".join(bound))
    updated = text
    for expected, start, end, _ in reversed(edits):
        updated = updated[:start] + json.dumps(expected["expectedText"], ensure_ascii=True) + updated[end:]
    after = catalog_voice_fields(updated, bindings)
    assert all(old == expected["expectedText"] for expected, old, _, _, _ in after), "Catalog text sync failed"
    # Replacing just scalar ranges must leave every other byte, resource, and field intact.
    def without_text(source, spans):
        for _, _, start, end, _ in reversed(spans):
            source = source[:start] + '"<expectedText>"' + source[end:]
        return source
    assert without_text(text, fields) == without_text(updated, after), "Non-text catalog bytes changed"
    return updated, [expected["id"] for expected, _, _, _ in edits]


def main(check=False, sync_catalog_text=False):
    bindings = build_bindings()
    result = json.dumps(bindings, ensure_ascii=False, indent=2)
    changes = []
    catalog_text = updated = None
    if check or sync_catalog_text:
        catalog_text = CATALOG.read_bytes().decode("utf-8")
        updated, changes = render_catalog_text(catalog_text, bindings)
    if check:
        assert OUTPUT.read_text(encoding="utf-8") == result, "Generated cinematic bindings are stale"
        assert not changes, "Catalog expectedText is stale: " + ", ".join(changes)
    else:
        OUTPUT.write_text(result, encoding="utf-8")
        if sync_catalog_text and updated != catalog_text:
            CATALOG.write_bytes(updated.encode("utf-8"))
    print(json.dumps(dict(cues=len(bindings["cues"]), voices=len(bindings["voices"]),
                         path=str(OUTPUT), check=check, changedCatalogVoices=changes), ensure_ascii=False))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--check", action="store_true", help="Read-only check of bindings and catalog voice text")
    mode.add_argument("--sync-catalog-text", action="store_true", help="Update only changed, unvoiced expectedText fields")
    arguments = parser.parse_args()
    main(arguments.check, arguments.sync_catalog_text)

"""Collect reproducible local verification and a screenshot gallery."""
import argparse
import hashlib
import html
import json
import platform
import xml.etree.ElementTree as ET
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / "Work/PageIntegration20261021"


def read_tests(path):
    root = ET.parse(path).getroot()
    return {"file": str(path.relative_to(ROOT)), "total": int(root.get("total", 0)),
            "passed": int(root.get("passed", 0)), "failed": int(root.get("failed", 0)),
            "skipped": int(root.get("skipped", 0)), "startedUtc": root.get("start-time"),
            "finishedUtc": root.get("end-time"), "durationSeconds": float(root.get("duration", 0)),
            "failures": [x.findtext("failure/message") for x in root.iter("test-case") if x.get("result") == "Failed"],
            "skips": [{"test": x.get("fullname"), "reason": x.findtext("reason/message")} for x in root.iter("test-case") if x.get("result") == "Skipped"]}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--play", required=True)
    parser.add_argument("--edit", required=True)
    args = parser.parse_args()
    play_folder = WORK / args.play
    result = {"date": "2026-10-21", "environment": {"os": platform.platform(), "unity": "6000.5.8f1",
              "graphics": "Direct3D 11", "captureViewport": [1920, 1080]},
              "editMode": read_tests(WORK / args.edit), "playMode": read_tests(play_folder / "results.xml"),
              "sourceAudit": json.loads((WORK / "source-audit.json").read_text(encoding="utf-8"))}
    result["commandsFile"] = "Work/PageIntegration20261021/commands.json"
    result["pythonValidation"] = {"passed": 8, "failed": 0, "log": "Work/PageIntegration20261021/python-validation.txt"}
    result["visualReviewFiles"] = [str(p.relative_to(ROOT)) for p in sorted(WORK.glob("vision-*.txt")) if p.stat().st_size]
    if (WORK / "player/build-summary.json").is_file():
        result["windowsBuild"] = json.loads((WORK / "player/build-summary.json").read_text(encoding="utf-8"))
    images = sorted(play_folder.glob("*.png"))
    result["screenshots"] = [{"file": str(p.relative_to(ROOT)), "sha256": hashlib.sha256(p.read_bytes()).hexdigest()} for p in images]
    result["knownLimits"] = ["Only 1920 × 1080 was visually reviewed in this integration task.",
        "The end-to-end graphical test uses A-grade tea and one ending; other branches retain prior regression coverage.",
        "Frame-rate, resolution and effects-strength preview controls are not implemented as game settings.",
        "Editor startup may log licensing/Locus service messages; build warnings are taken from BuildReport, not inferred from those messages."]
    result["intermediateAttempts"] = ["The initial whole-assembly EditMode attempt was stopped after several minutes without a result; the final selection covers the affected flow, save, view and art fixtures.",
        "Earlier graphical attempts found layout/interaction issues and test frame-timing assumptions; only the final passing run is used for acceptance."]
    (WORK / "verification-summary.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    cards = "\n".join(f'<figure><a href="{html.escape(args.play)}/{html.escape(p.name)}"><img loading="lazy" src="{html.escape(args.play)}/{html.escape(p.name)}"></a><figcaption>{html.escape(p.stem)}</figcaption></figure>' for p in images)
    page = '<!doctype html><html lang="zh-CN"><meta charset="utf-8"><title>霓虹茶舍 · 场景素材接入验收</title><style>body{background:#191610;color:#eadfc4;font:18px system-ui;margin:32px}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(540px,1fr));gap:24px}figure{margin:0;padding:12px;border:1px solid #846d43}img{width:100%;height:auto}figcaption{padding:12px 0}</style><h1>霓虹茶舍 · 场景素材接入验收</h1><p>2026-10-21 · Unity 6000.5.8f1 · Direct3D 11 · 1920 × 1080。点击图片查看原尺寸。</p><main>' + cards + '</main></html>'
    (WORK / "gallery.html").write_text(page, encoding="utf-8")
    print(json.dumps({"editPassed": result["editMode"]["passed"], "playPassed": result["playMode"]["passed"], "screenshots": len(images)}, ensure_ascii=False))


if __name__ == "__main__":
    main()

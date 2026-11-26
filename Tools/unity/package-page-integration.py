"""Package the page integration for this existing Unity project, without third-party SDKs."""
import hashlib
import json
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / "Work/BackroomIntegration20261021"
OUTPUT = ROOT / "deliverables/霓虹茶舍_九类页面含后室_素材与交互脚本_20261021.zip"


def main():
    files = set(json.loads((WORK / "task-files.json").read_text(encoding="utf-8")))
    files.add("Tools/unity/package-page-integration.py")
    for name in list(files):
        path = ROOT / name
        if path.suffix != ".meta" and Path(str(path) + ".meta").is_file():
            files.add(name + ".meta")
    for folder in (ROOT / "Assets/NeonTeahouse/PageArt").rglob("*"):
        if folder.is_file(): files.add(folder.relative_to(ROOT).as_posix())
    files.add("Assets/NeonTeahouse/PageArt.meta")
    for name in ["verification-summary.json", "source-audit.json", "commands.json"]:
        files.add("Work/BackroomIntegration20261021/" + name)
    hashes = {}
    OUTPUT.parent.mkdir(exist_ok=True)
    with zipfile.ZipFile(OUTPUT, "w", zipfile.ZIP_DEFLATED) as archive:
        archive.writestr("使用说明.md", "# 霓虹茶舍 · 九类页面素材与交互脚本（含独立后室）\n\n"
            "本包用于当前 neon-teahouse-unity-day1 Unity 6000.5.8f1 项目，不是独立的新游戏项目。\n\n"
            "包含九类页面的图像、素材目录、交互脚本、已绑定目录的正式场景、测试与接入说明。后室与手账为两个不同的页面。"
            "原项目的剧情、存档、茶数据、字体和 Live2D 依赖仍需保留。"
            "工作区内已经接入，无需重复覆盖。应用到同版本项目副本前请保留副本中的原有修改。\n\n"
            "正式场景：Assets/NeonTeahouse/Scenes/Day1VerticalSlice.unity。"
            "主要交互脚本：Assets/NeonTeahouse/Runtime/UI/Day1View.PageArt.cs、Day1View.Backroom.cs。\n\n"
            "详见 docs/review/霓虹茶舍_独立后室接入修复_2026-10-21.md。\n")
        for name in sorted(files):
            path = ROOT / name
            if not path.is_file(): raise FileNotFoundError(path)
            payload = path.read_bytes()
            archive.writestr(name, payload)
            hashes[name] = hashlib.sha256(payload).hexdigest()
        archive.writestr("files.sha256.json", json.dumps(hashes, ensure_ascii=False, indent=2))
    with zipfile.ZipFile(OUTPUT) as archive:
        assert archive.testzip() is None
        for name, digest in hashes.items():
            assert hashlib.sha256(archive.read(name)).hexdigest() == digest
    print(json.dumps({"file": str(OUTPUT), "files": len(hashes), "bytes": OUTPUT.stat().st_size, "verified": True}, ensure_ascii=False))


if __name__ == "__main__":
    main()

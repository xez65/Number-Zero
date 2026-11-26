"""Import only approved page images; never install bundled SDK/editor copies."""
import hashlib
import json
import tarfile
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PACKAGES = ROOT.parents[1] / "GUI素材"
DEST = ROOT / "Assets/NeonTeahouse/PageArt"
SOURCES = [
    ("operating", "茶馆经营页.zip", "Source/Assets/NeonTeahouse/PixelGuiReview/Sprites/"),
    ("brewing", "调茶_Unity交互预览_20261018.zip", "Assets/NeonTeahouse/PixelGuiSupplement20261018/Common/Sprites/"),
    ("journal", "手账_Unity交互预览_20261018.zip", "Assets/NeonTeahouse/PixelGuiSupplement20261018/Common/Sprites/"),
    ("backlog", "章节回顾_Unity交互预览_20261018.zip", "Assets/NeonTeahouse/PixelGuiSupplement20261018/Common/Sprites/"),
    ("feedback", "NeonTeahouse_Feedback_UnityResources_AssemblyReferences.zip", "Assets/NeonTeahouse/PixelGuiFeedbackReview/Sprites/"),
    ("menu", "NeonTeahouse_Menu_UnityResources.zip", "UnityAssets/Assets/NeonTeahouse/PixelGuiNextReview/Sprites/"),
    ("settings", "NeonTeahouse_Settings_UnityResources.zip", "UnityAssets/Assets/NeonTeahouse/PixelGuiSettingsReview/Sprites/"),
    ("cabinet", "茶柜_Unity交互预览_20261018.zip", "Assets/NeonTeahouse/PixelGuiSupplement20261018/Common/Sprites/"),
    ("cabinet", "茶柜_Unity素材包.zip", "Assets/NeonTeahouseCabinetAssets/"),
]


def include_backroom(manifest):
    layout = ROOT / "Design/PixelGuiNext/pages/backroom.json"
    target = DEST / "BackroomLayout.json"
    if layout.is_file():
        target.write_bytes(layout.read_bytes())
    if not target.is_file():
        raise FileNotFoundError("Missing approved backroom layout")
    keys = {(x["page"], x["name"]) for x in manifest["sprites"]}
    for entry in list(manifest["sprites"]):
        if entry["page"] == "operating" and ("backroom", entry["name"]) not in keys:
            alias = dict(entry, page="backroom", sourcePage="operating")
            manifest["sprites"].append(alias)
    manifest["backroomLayoutSource"] = "Design/PixelGuiNext/pages/backroom.json"
    manifest["backroomSceneSource"] = "Design/PixelGuiNext/source/backroom-unity-scene.cs"


def main():
    DEST.mkdir(exist_ok=True)
    manifest_path = DEST / "import-manifest.json"
    missing_sources = sorted({archive for _, archive, _ in SOURCES if not (PACKAGES / archive).is_file()})
    if missing_sources and manifest_path.is_file():
        cached = json.loads(manifest_path.read_text(encoding="utf-8"))
        for record in cached["sprites"]:
            image = ROOT / record["path"]
            if not image.is_file() or hashlib.sha256(image.read_bytes()).hexdigest() != record["sha256"]:
                raise RuntimeError(f"Source packages unavailable and cached image invalid: {image}")
        include_backroom(cached)
        manifest_path.write_text(json.dumps(cached, ensure_ascii=False, indent=2), encoding="utf-8")
        print(json.dumps({"mode": "verified-existing-import", "entries": len(cached["sprites"]),
                          "missingSourcePackages": missing_sources}, ensure_ascii=False))
        return
    records, archives, hashes, entries = [], [], {}, set()
    for page, archive, prefix in SOURCES:
        package = PACKAGES / archive
        archives.append({"file": archive, "sha256": hashlib.sha256(package.read_bytes()).hexdigest()})
        with zipfile.ZipFile(package) as z:
            for member in z.namelist():
                if not member.startswith(prefix) or not member.endswith(".png"):
                    continue
                name = Path(member).stem
                # The dedicated cabinet art pack supplements the page, never replaces it.
                if (page, name) in entries:
                    continue
                payload = z.read(member)
                digest = hashlib.sha256(payload).hexdigest()
                if digest not in hashes:
                    relative = f"Assets/NeonTeahouse/PageArt/Sprites/{page}/{name}.png"
                    target = ROOT / relative
                    target.parent.mkdir(parents=True, exist_ok=True)
                    if target.exists() and target.read_bytes() != payload:
                        raise RuntimeError(f"Refusing to overwrite unrelated image: {target}")
                    target.write_bytes(payload)
                    hashes[digest] = relative
                records.append({"page": page, "name": name, "path": hashes[digest],
                                "archive": archive, "member": member, "sha256": digest})
                entries.add((page, name))
            for member in z.namelist():
                if member.endswith(("layout.json", "approved-layout.json", "settings-source.json")) and "/Data/" in member:
                    folder = DEST / "ReferenceLayouts"
                    folder.mkdir(exist_ok=True)
                    (folder / f"{page}-{Path(member).name}").write_bytes(z.read(member))
    # Audit redundant deliveries without importing their old dependencies or GUIDs.
    for filename in ["NeonTeahouse_Feedback_UnityResources.zip", "茶馆经营页.unitypackage"]:
        package = PACKAGES / filename
        archives.append({"file": filename, "sha256": hashlib.sha256(package.read_bytes()).hexdigest(),
                         "role": "duplicate delivery audited; images imported from corresponding ZIP"})
        if filename.endswith("unitypackage"):
            with tarfile.open(package) as t:
                assert any(m.name.endswith("pathname") for m in t.getmembers())
    manifest = {"date": "2026-10-21", "policy": "images and reference layout only; no bundled code, SDK, scenes, GUIDs or sample saves installed",
                "archives": archives, "sprites": records, "uniqueImages": len(hashes)}
    include_backroom(manifest)
    (DEST / "import-manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"pages": sorted({x['page'] for x in records}), "entries": len(records),
                      "uniqueImages": len(hashes), "archives": len(archives)}, ensure_ascii=False))


if __name__ == "__main__":
    main()

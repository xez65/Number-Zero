"""Copy only the selected, checksum-verified CG images from the user's v2 archive.

No archived scripts are executed. Unity performs Sprite importing and binding separately.
"""
import hashlib
import json
from pathlib import Path
import struct
import zipfile

ROOT = Path(__file__).resolve().parents[2]
ARCHIVE = ROOT / "deliverables/霓虹茶舍_正式CG_20261024_完整图集_v2.zip"
FOLDER = "霓虹茶舍_正式CG_20261024/"
TARGET = ROOT / "Assets/NeonTeahouse/Cinematics/ProductionCG20261024"


def main():
    verified = []
    with zipfile.ZipFile(ARCHIVE) as archive:
        manifest = json.loads(archive.read(FOLDER + "CG素材清单.json"))
        assert len(manifest["items"]) == 16
        for item in manifest["items"]:
            name = item["id"]
            assert name.startswith("cg-") and all(x.isascii() and (x.isalnum() or x == "-") for x in name)
            assert ".." not in item["file"].split("/")
            data = archive.read(FOLDER + item["file"])
            assert hashlib.sha256(data).hexdigest() == item["sha256"], name
            assert data[:8] == b"\x89PNG\r\n\x1a\n" and struct.unpack(">II", data[16:24]) == (1920, 1080), name
            target = TARGET / (name + ".png")
            if target.exists() and target.read_bytes() != data:
                raise ValueError(f"Existing CG differs; preserve and review before replacing: {target}")
            verified.append((item, target, data))
    assert len({item["id"] for item, _, _ in verified}) == 16
    TARGET.mkdir(parents=True, exist_ok=True)
    items = []
    for item, target, data in verified:
        target.write_bytes(data)
        items.append(dict(id=item["id"], sourceFile=item["file"], sha256=item["sha256"],
                          assetPath=target.relative_to(ROOT).as_posix()))
    record = dict(sourceArchive=ARCHIVE.relative_to(ROOT).as_posix(),
                  archiveSha256=hashlib.sha256(ARCHIVE.read_bytes()).hexdigest(), items=items)
    (TARGET / "import-manifest.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(dict(images=len(items), source=record["sourceArchive"]), ensure_ascii=False))


if __name__ == "__main__":
    main()

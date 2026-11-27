# Third-Party Notices

This repository (`xez65/Number-Zero`) includes third-party SDKs, packages, fonts, and audio assets under their respective license terms. Original license texts remain intact in the repository directories listed below.

| Component | Location | License / Terms | Notes |
| --- | --- | --- | --- |
| Live2D Cubism SDK for Unity | `Assets/Live2D/Cubism/LICENSE.md`, `Assets/Live2D/Cubism/Plugins/LICENSE.md`, `Assets/Live2D/Cubism/NOTICE.md` | Live2D Proprietary Software License | SDK samples excluded (`Assets/Live2D/Cubism/Samples/`). |
| Production Audio Pack | `Assets/NeonTeahouse/Audio/Production/LICENSE.MacacaGames.txt` | MIT License — Copyright (c) 2024 Macaca Games | Runtime audio assets. |
| Macaca Utility & ViewSystem | `Packages/com.macacagames.utility/LICENSE`, `Packages/com.macacagames.viewsystem/LICENSE` | See bundled `LICENSE` files | Embedded UPM packages. |
| TMPEffects & SerializedDictionary | `Packages/com.luca3317.tmpeffects/LICENSE.md`, `Packages/com.luca3317.tmpeffects/Third Party Notices.md`, `Packages/com.luca3317.tmpeffects/Runtime/SerializedDictionary/LICENSE.md` | See bundled license & third-party notice files | Embedded UPM package + supporting assets in `Assets/TMPEffects/`. |
| Auto9Slicer | `Packages/dev.kyubuns.auto9slicer/LICENSE.md` | MIT License (see bundled `LICENSE.md`) | Embedded UPM package. |
| LoopScrollRect | `Packages/me.qiankanglai.loopscrollrect/LICENSE.md` | MIT License (see bundled `LICENSE.md`) | Embedded UPM package. |
| PrimeTween (`1.4.0`) | `Packages/manifest.json` (`scopedRegistries`: `https://registry.npmjs.org`) | MIT License (`com.kyrylokuzyk.primetween`) | Resolved cleanly via UPM from OpenUPM/npm registry on Unity import. |
| Ink Unity Integration | `Assets/com.inkle.ink-unity-integration/` | MIT License (Inkle Studios) | Retained for editor/runtime compatibility. |
| Fusion Pixel Font | `Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf`, `Assets/NeonTeahouse/PixelGuiJournalReview/Fonts/fusion-pixel-12px-mono-zh_hans.ttf`, `Assets/NeonTeahouse/Fonts/LICENSES/fusion-pixel-OFL.txt` | SIL Open Font License 1.1 — Copyright (c) 2022, TakWolf | Bundled CJK pixel bitmap typography. |
| LanaPixel Font | `Assets/NeonTeahouse/Fonts/LanaPixel.ttf`, `Assets/NeonTeahouse/Fonts/LICENSES/LanaPixel-CC-BY-4.0.txt`, `Assets/NeonTeahouse/Fonts/LICENSES/LanaPixel-OFL.txt`, `Assets/NeonTeahouse/Fonts/LICENSES/LanaPixel-README.md` | CC BY 4.0 / SIL Open Font License 1.1 | Bundled localization pixel font resource. |
| LiberationSans Font | `Assets/NeonTeahouse/PixelGuiReview/TmpEssentials/Fonts/LiberationSans.ttf` | SIL Open Font License 1.1 | TextMeshPro bundled fallback font asset. |
| AI_UGUI_Creator | `Assets/AI_UGUI_Creator/` (`AIToUGUI_LITE` and `ai-create-ugui`) | Project-integrated authoring/preview scripts & specs | Internal/project-bundled UGUI generation and preview directory (distinct from external UPM dependencies). |

## Excluded & Historical Notes

- **Haru Live2D Technical Placeholder**: `Assets/NeonTeahouse/Live2D/Placeholder/Haru/` and `Tools/unity/import-haru-placeholder.ps1` were removed from this public repository prior to distribution in accordance with Live2D Sample Model Terms (`NOTICE.md`).
- **Retained Font-Evaluation Licenses**: `Assets/NeonTeahouse/Fonts/LICENSES/ark-pixel-OFL.txt` and `Assets/NeonTeahouse/Fonts/LICENSES/cubic-11-OFL.txt` remain on disk as historical font-evaluation license records; the corresponding `.ttf`/`.otf` font binaries are not distributed in this repository.

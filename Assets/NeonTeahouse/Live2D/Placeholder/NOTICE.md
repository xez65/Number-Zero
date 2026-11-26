# Haru Live2D Placeholder Notice

Status: INTERNAL TECHNICAL PLACEHOLDER ONLY. This model is not a formal
character model for the game and MUST NOT appear in any release build.

## Provenance

- Source archive: `l2d-models-main.zip`
- Archive SHA-256: `E372E52445019DA8AAFF4C6C27F73959F7FCE80D6C62766D7E5FF043EC3F7C76`
- Model directory in archive: `l2d-models-main/models/Haru/`
- Per-file SHA-256 values are recorded in `import-manifest.json` in this directory.
- Imported by `tools/unity/import-haru-placeholder.ps1` (allowlisted extraction,
  no `.wav` files, all `Sound` properties removed from `Haru.model3.json`).

## Upstream Restriction

The upstream repository (`hacxy/l2d-models`) states that all model files come
from the internet, are provided for reference and learning only, and are
STRICTLY PROHIBITED for commercial profit use. Model ownership belongs to the
original author or creation team. This project therefore uses Haru only as an
internal development placeholder.

## Licenses That Apply to the Original Haru Assets

- Live2D Free Material License Agreement:
  https://www.live2d.com/eula/live2d-free-material-license-agreement_en.html
- Live2D Sample Model Terms:
  https://www.live2d.com/eula/live2d-sample-model-terms_en.html

## Required Copyright Notice

When the original Live2D sample assets are used, the following notice must be
displayed: (C)Live2D Inc. All Rights Reserved.

## Audio Exclusion

All `.wav` files from the archive were intentionally excluded, and every
`Sound` property in `Haru.model3.json` was removed. The staged model contains
zero audio assets.

## Release Boundary

- This placeholder must be replaced by licensed, project-owned character
  models before any commercial or public release.
- No game documentation may claim Haru is a formal character of the project.
- Remove this directory and the importer before release, or replace them with
  properly licensed assets and update this notice accordingly.
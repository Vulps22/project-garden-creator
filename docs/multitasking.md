---
tags:
  - process
---
# Multitasking

The creator runs the same pipeline as project-garden: read `../project-garden/docs/multitasking.md` for the rules,
the loop, worktrees, playtest and the build number. Its tools are ported to `tools/` here and behave the same. Agreed
with Vulps 2026-12-12 (#8). This page holds only what differs.

## What differs from project-garden

| | project-garden | creator |
|---|---|---|
| Playtest worktree | `../project-garden-playtest` | `../project-garden-creator-playtest` |
| Assembly and namespace | `Vulps.GrowAGarden` → `Vulps22.Test.GrowAGarden` | `Vulps.GardenCreator` → `Vulps22.Test.GardenCreator` |
| Scene | `GrowAGarden/GrowAGardenScene.unity` | `GardenCreator/GardenCreator.unity` |
| World name on playtest | "Fractured Isles (Test)" | "Gorw A Garden  Island Creator (Test)" (live name kept verbatim, typo and double space included) |
| Live world | 9107 | 14162 |
| Test world (`TEST_WORLD_ID`) | 14030 | **unset**, Vulps chooses it |
| Database | live `project-garden-0il6w`, test `project-garden-test` | the same two: both worlds share one database so the islands sync up |
| Build number | `Scripts/GrowAGarden/BuildNumber.cs` | `Scripts/GardenCreator/BuildNumber.cs` |

- **Until `TEST_WORLD_ID` is set** in `tools/playtest.env`, `test_identity.py` warns and leaves `WorldIdForUpload`
  at the live world: an upload from `playtest` would replace live. Set it first: create the test world in the SDK
  window once (so it is in the scene's `UploadedWorlds`), put its id in `playtest.env`, rerun
  `tools/update-playtest.sh --push`.
- **The database module lives in project-garden** (`stdb/`). The creator never publishes it; a module change for
  `playtest` is published from project-garden.
- **The test asmdef** keeps its file name `Vulps.GardenCreator.asmdef`; only its `name` and `rootNamespace` change.
  `.gitignore` already tracks every `Scripts/*.asmdef`. The editor assembly `GardenCreator.Editor` keeps its name
  and references the renamed one.
- **Untracked Community Modules scripts** (ARS, General, Interactions, Networking, SPS, ThadMirror plugins) were put
  in the world's namespace by CM's NamespaceHelper; test identity renames them in the worktree too, unversioned.

## Clone setup

Same as project-garden (`.gitattributes`: `BuildNumber.cs merge=ours`, `*.unity`, `*.prefab`, `*.asset` through
UnityYAMLMerge); this machine's clone already has the drivers. Check with `git config --get-regexp ^merge`.

## GitHub

`Vulps22/project-garden-creator`: merge commits only (no squash, no rebase), head branches kept on merge, label
`ready-for-playtest`, `main` protected (PR required, 0 approvals, no force push, no deletion; admins may bypass).

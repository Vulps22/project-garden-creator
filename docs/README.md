# Garden Creator

A Somnium Space world where islands for **Grow a Garden** are built and uploaded. A player assembles an island
from a shared set of pieces (rocks today), places its buy point sockets, and uploads it; every Grow a Garden instance
started after the upload can place it in its sky. This world never runs the game: it writes island definitions to
Grow a Garden's database, and Grow a Garden reads them.

**Status (2026-11-21):** the round platform has its 16 workstations (table, shelf, Clear Table) and launch edges,
shared over the network; built, untested in-world. The plan is in [plan.md](plan.md).

## Read in this order

1. [behaviour.md](behaviour.md): how to work here. **Read it all before your first change.** It is the user's rules,
   learned the hard way on Grow a Garden.
2. [conventions.md](conventions.md): code, logging, git, and how these docs are kept.
3. [plan.md](plan.md): what this world is for, the contract with Grow a Garden, the build order, the open questions.
4. [pieces.md](pieces.md): the island pieces, shared with Grow a Garden, and the rules that keep them shared.
5. [todolist.md](todolist.md): what is left, one line each.
6. [multitasking.md](multitasking.md): feature worktrees, `playtest`, the build number; what differs from
   project-garden's pipeline.
7. `AGENTS.md` (the project root): the Somnium platform guide (SDK, Bridge, networking, upload). Its section 12 is
   this world in short.

## The people and the projects

- **Vulps** (vulps22): the creator, the only admin. His Somnium id is `effa171e-b6a2-43c2-8b71-ee1a312e706d`.
- **Grow a Garden**: `~/Documents/project-garden`, its own git repo and docs (`docs/`, an Obsidian vault). The island
  table, the database and the island format are defined there: `docs/persistence.md` → *Islands* and *Moderation*.
  **Read those two sections before designing anything that touches islands.** Change them there, with Vulps's
  approval, never by working around them here.
- **The database**: SpacetimeDB on Maincloud, `project-garden-0il6w`. Its module lives in Grow a Garden's repo
  (`stdb/spacetimedb/Lib.cs`); this world has no module of its own.

## Repo

This repo is a Pro SDK V4.0 project with an allowlist `.gitignore`: everything is ignored (`/*`) and only ours is
tracked. A new top-level folder or root file is silently ignored until `.gitignore` gets a matching `!` rule;
`git check-ignore -v <path>` says why a file is missing from `git status`.

```
Assets/#User/GardenCreator/                            the scene and this world's own assets
Assets/#User/Community Modules/Scripts/GardenCreator/  all our code (none yet)
Assets/#User/Community Modules/Scripts/Vulps.GardenCreator.asmdef
Assets/#User/IslandPieces/                             the shared pieces (pieces.md)
Assets/Blinktool/Low poly rocks/{Meshes,Materials}/    the mesh and materials the rock pieces use
docs/  AGENTS.md  CLAUDE.md  Packages/  ProjectSettings/
```

Unity **6000.3.5f2**, the same as Grow a Garden. Never open it with another version.

**Somnilux** (`Packages/com.somnilux.sdk/`, Editor-only, untracked here as in Grow a Garden) holds the Linux workarounds
the upload needs; copied from Grow a Garden, whose `docs/tooling.md` → *Somnilux* explains it. Its assemblies keep their
`GrowAGarden.*` names: they are Editor-only and never reach the upload.

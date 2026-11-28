# Conventions

How code, logs, commits and these docs are written. They match Grow a Garden's (`docs/conventions.md` there), so code
and docs read the same in both projects.

## Code

- **Where it lives:** `Assets/#User/Community Modules/Scripts/GardenCreator/`, in the world's single asmdef
  (`Vulps.GardenCreator`). Never put a script outside it: a script outside the world's asmdef never uploads.
- **Namespaces follow folders:** a script at the folder's root is `Vulps.GardenCreator`; in a sub-folder,
  `Vulps.GardenCreator.<Folder>`. Folders are PascalCase. **Never name a folder after a type in it or after a Unity
  type** (`Vulps.GardenCreator.Physics` would hide `UnityEngine.Physics`).
- **Community Modules is a vendor.** Use `SceneNetworking` and `NetworkSpawn` as they are; never edit or copy a
  Community Modules script into our folder. If one must change, say so first.
- **Fields** are `_camelCase`, private, `[SerializeField]`; references are wired in the Inspector, and `OnValidate()`
  fills same-GameObject components.
- **Comments: a one-line `/// <summary>` per type and member that needs one,** saying what it does. Never history, what
  it used to do, or why a refactor happened: that belongs in the commit message.
- **Events** are named for the fact (`Uploaded`, `PiecePlaced`); a handler is `On` + that name.
- **Wire ids** (network message ids, enum values sent anywhere) are appended, never inserted or reused.
- **Event driven, no timers** ([behaviour.md](behaviour.md) → *Engineering rules*).

## Logging

- **Always the world's `Logger`**, never `Debug.Log` directly: `Logger.Log/Info/Warn/Error`. Every line starts with
  the name given to `Logger.BeginSession(name)` (`[GardenCreator]`, from `BenchRing.Awake` on every scene load), which
  also prints the session banner with `Logger.BUILD` once per run and the room on every join.
- **`Logger.BUILD`** is raised by one after every finished upload by `BuildNumberBump` (Editor-only,
  `Assets/#User/GardenCreator/Editor/`), so the banner says which upload is running. Never edit it by hand.
- **No stack traces but on errors** (`LogOption.NoStacktrace`), as in Grow a Garden's `Scripts/GrowAGarden/Logger.cs`.
- **A line reads `Method() 'objectName' — what happened`.** The prefix is what log searches key on.
- **One line per thing that happened once.** Nothing per frame or per object in a loop.

## Ids

- **Item and piece ids are `kind.name`, lowercase, words joined by `_`:** `rock.granite_01`, `seed.carrot`. An id is
  never renamed once anything stores it. Pieces: [pieces.md](pieces.md).

## Git

- **Commit title:** one line, a sentence about intent, present tense (`Add the piece palette`). **Body:** short bullets,
  one change each. Commit only when Vulps asks.
- **Branches:** `feature/<slug>` for a step; the step's docs change in the same branch.

## These docs

- **`docs/` is the source of truth for this world.** Read the doc for a topic before touching it, and update it in the
  same change.
- **One topic, one doc.** Text is moved, never copied; anywhere else that needs it links there in a sentence. Platform
  facts belong in `AGENTS.md`; Grow a Garden's facts belong in Grow a Garden's docs, linked by path, never copied here.
- **A doc holds today's state and the refined plan,** not history. Each section carries its own status line:
  `**Status (YYYY-MM-DD):** proposed / decided / built, untested in-world / tested`. Status is never doc-wide.
- **Unsettled points are callouts:** `> [!question] Open`, `> [!info] Proposed`, `> [!warning] Untested`.
- **To-do items are `- [ ]` lines in [todolist.md](todolist.md),** one line each, pointing at their doc, removed when
  done.
- **New docs are added to [README.md](README.md)'s reading list.**
- **Keep `AGENTS.md` section 12 current:** world name, asmdef, versions, message ids, systems (one line each),
  verified platform findings with dates.

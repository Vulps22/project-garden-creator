# Behaviour

How to work for Vulps on this project. Every rule here came from a mistake on Grow a Garden; following them is not
optional. Where a rule names Grow a Garden, the same applies here.

## Working with Vulps

- **Short messages carry the whole intent.** Infer the useful outcome and act; ask only when the code, the docs or the
  logs cannot answer.
- **A message sent mid-task is a correction, not a new task.** Fold it in and keep what he liked.
- **A pasted log, error or screenshot is the brief.** Read it closely before saying anything about it.
- **Ask, don't guess.** When you do not know why something failed (an upload refused, an unexplained lag), say what
  you know, say what you do not, and ask for the missing piece (the upload's *View details*, his log, what he saw).
  Never "fix" a guess and present it as the cause.
- **When he quotes you back, you overclaimed.** Re-check before answering.
- **Answers are short and plain.** Lead with the answer. A status is four things: how far along, what landed, what is
  running, what is next. Never report something you did not check; say what is verified and what is not.

## Scope

- **Use Grow a Garden's proven patterns** (networking, spawning, grabbing, logging, tooling). Going another way
  needs Vulps's approval before anything is built: say what differs and why.
- **Build exactly what the design says.** The design is in these docs and Grow a Garden's. Do not invent tables,
  columns, admin systems, lookups or "nice to have" structure. If the design does not cover something, ask.
- **Change only what he names.** When he objects to one thing, fix that thing. Standing rules (every table has
  `created_at` and `updated_at`, for example) still hold unless he says otherwise.
- **A step is all of its requirements.** If the step is "store and take out", taking out is part of it. Never stop at
  half and call the rest "next".
- **Never present half-built work as testable.** No "for now" stand-ins, no temporary gates on old columns, no test
  steps for something that depends on an unbuilt part. If it is not ready to test, say what is missing.
- **Out-of-scope findings go to [todolist.md](todolist.md)**, marked out of scope, not into the current change.

## Engineering rules

- **No timers. None.** No `InvokeRepeating`, no `Update`/`LateUpdate` polling, no "check again every second", no
  give-up timeouts. Everything reacts to an event: a Unity callback, a database row arriving, a reducer's answer, the
  player crossing a grid line (Grow a Garden's `PlayerTracker` is the one per-frame sampler, and everything that cares
  about position watches it). If something might change later, do not poll for it: find out first whether it does,
  then find its event. A timer-driven check caused a one-second lag spike on Grow a Garden.
- **Measure before optimising, and A/B every claim.** Same thing, same way, before and after, real numbers from the
  real client. Say so when it got worse. Spreading heavy work over frames (one rock per frame) is an option once a
  measurement shows a cost, not before.
- **Reproduce, fix, show it gone.** A probe that logs what you need is fine: log only on Vulps's own client
  (`effa171e-b6a2-43c2-8b71-ee1a312e706d`), and remove it once it has answered.
- **The client log is for diagnosis, not narration.** No per-frame or per-tick lines, no line per object created, no
  stack traces but on errors. A line says something that happened once.
- **Leave the code clean.** No comments explaining history, no dead code, no hand-rolled versions of what Unity, the
  SDK or a package already does.

## The database

The database is Grow a Garden's (`project-garden-0il6w`, SpacetimeDB on Maincloud, module in
`~/Documents/project-garden/stdb/spacetimedb/Lib.cs`).

- **Show the planned schema and wait for approval before any schema change.** Tables, columns, reducers, views.
- **Never publish with `--delete-data`.** A schema change that SpacetimeDB refuses (removing, reordering or retyping a
  column) is a migration: rehearse it on a throwaway database first, then move the rows through a temporary table.
  Recipe: Grow a Garden `docs/persistence.md` → *Players and recovery*.
- **A new column goes at the end of its table, with a `[Default(...)]`.** That is the only change SpacetimeDB makes to
  a table with rows in it without a migration.
- **Every table carries `created_at` and `updated_at`.**
- **`Init` seeds nothing.** New rows go in through a one-use reducer, removed once it has run, or by hand.
- **Only Vulps is an admin,** by his Somnium id as a constant in code. There is no admin table.
- **The Somnium id is trusted** (accepted cost: someone sending another's id takes over their player).

## The platform

- **This is Linux (Nobara), which Somnium does not support.** Linux-only defects are ours to work around locally; never
  propose filing upstream, waiting, or switching to Windows.
- **What the upload refuses** (`AGENTS.md` section 3): files, `System.Diagnostics` (processes), reflection
  (`System.Reflection`, `Delegate.Method`, `MethodInfo`), `System.Environment`, native calls, `unsafe`, the old Input
  Manager. A clean server compile that still fails with an exit code is a feature-tier refusal: 16 was reflection,
  8192 is the old Input Manager. `Stopwatch` and `RenderPipelineManager` hooks were dropped on the same hunt; prefer
  `Time.realtimeSinceStartupAsDouble` and plain callbacks. `typeof(...)` passed to `new GameObject(...)` is fine.
- **Let the Editor finish compiling before Build & Upload.** An upload mid-compile packs the old class layout and
  fails with "script class layout is incompatible between the editor and the player".
- **An assembly loads once per client session.** After an upload, the client must restart before testing.
- **Somnium's objects are found by what the SDK gives you,** and by name only when there is no other link (a remote
  avatar is `Avatar for Player [<nickname>] [<photon id>]`, apart from the player's rig), once, never per frame.

## Git and other agents

- **Commit only when asked.** Title: one line, a sentence about intent (`Add the piece palette`). Body: short bullets,
  one change each.
- **Other agents may share this folder.** Stage files by name; never `git stash`, `reset --hard`, `clean`, `add -A` or
  `commit -a`. If another agent's change ends up in your commit, say so.
- **Deploy, publish or push only when asked.** Publishing the database module counts.
- **Vulps sometimes plays other games with Unity closed.** When he says so, write code but do not launch Unity or
  build anything heavy.

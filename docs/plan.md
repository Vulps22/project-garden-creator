# The plan

What Garden Creator is for, what it must produce for Grow a Garden, and the order to build it in.

## What it is

**Status (2026-11-20):** decided in Grow a Garden (`docs/procgen-islands.md` → *The design*, `docs/persistence.md` →
*Islands*); this world is not built.

Grow a Garden's sky is full of islands placed by a daily seed. The islands themselves are no longer prefabs: each is a
row in the database (`island`), and every Grow a Garden client builds it from its pieces when its cell comes into
view. **Garden Creator is the world where those rows are made:** a player builds an island from the pieces, marks
where buy points may stand, and uploads it. It appears in every Grow a Garden instance started after the upload, with no approval step; players can report a
bad one from Grow a Garden.

## The world

**Status (2026-11-21):** built (prefab and scene saved, compiles clean), untested in-world. Vulps's design.

- **A round platform with 16 workstations** evenly spaced around its edge, each facing outwards: a wooden picnic table
  with the build zone in the middle, a two-row shelf off its right end and a small control panel. Anyone can build at any bench, and every
  player sees every bench's table and full-size island. About 6 m of edge per bench, the platform 15 m in radius.
- **Building is by hand, never by panel.** A piece is moved and turned while held; grabbed with two hands, pulling them
  apart makes it bigger and pushing them together smaller (XRI's `XRGeneralGrabTransformer`, two-handed scaling).
  Every change shows on the full-size island as it happens. Let go outside the build zone, the piece leaves the island.
- **The shelf** (`Bench NN/Shelf`, `PieceShelf`) sits just off the table's right end at tabletop height, carried by two
  beams and knee braces built into the table (`PicnicTable.fbx`), front facing the build zone: the full 1.7 m of that
  edge, 0.4 m deep, two rows 0.3 m apart, 8 slots a row. It shows **one category at a time**:
  pieces. Grabbing one leaves it on the shelf and puts a new one in the hand (`ShelfItem`); pieces come at the model's
  scale and only once the table has a core.
- **The category panel** (`Bench NN/Category Panel`, `CategoryPanel`) stands at the shelf's seat-side end, turned
  diagonally towards the seat: the Clear Table panel's post and board, no title, one wooden button per category in two
  columns, the shown one lit green (`CategoryButton`). The categories are `PieceCatalog._categoryNames`, each piece's in `_pieceCategories`: **Islands** (the
  buy point socket, `prop.buy_point_barrel`; the island cores now stand on the table),
  **Stony** and **Grassy**. A new category is one more group there; its button appears by itself. Every bench starts on
  Islands, and what a bench's shelf shows is the same for every player.
- **Page arrows** (`<` and `>` under the category buttons) appear only when a category has more than 16 items; the page
  is bench state like the category.
- **Sockets** are the barrel from Islands, placed by hand like a rock but never scaled. Each shows its number above it
  (its place in the order, which is the buy point's id) and an arrow out of its front (+Z), on the table model and on the
  full-size island (`SocketMarker`, `Prefabs/SocketMarker.prefab`). The order is the order sockets were placed;
  removing one closes the gap and the rest renumber.
- **Walk-through bench** (2026-11-26): the table, seats, braces, shelf frame and panel posts and boards have no
  colliders; only the buttons keep theirs. Players walk through pieces, shelf items, click boxes and
  handles: every such collider excludes Ignore Raycast, the body capsule's layer (`BodyPassThrough`, Spacescape's
  proven `IgnoresPlayerBody`), and stays solid for hands and clicks (triggers cannot be clicked). Pieces and shelf items
  use the grab setup proven in play (`PhysicalObject`, Grabbable). The full-size rocks stay solid, so the launch edge
  lands on them.
- **New rocks come at shelf size:** their longest side is 16 cm on the table (`Bench._spawnSize`); sockets come at true
  scale. Two-hand scaling has no limits (XRI's clamp off: it had captured the piece's scale once, at link, and snapped
  a scale-down to that).
- **Selecting:** grabbing a piece (VR), clicking it (desktop) or taking one from the shelf selects it for this player
  only: Unity-style handles on it and **the toolbox**, a floating panel on a circle 1.05 m round the table's centre, at the point nearest the player, slid
  along the circle to their left (not at all from 2 m outside the circle, up to arm's reach, 0.5 m, standing on it),
  facing them and leaning back 35° (`PieceGizmo.FollowPlayer`; their head is read every frame only while something is
  selected). Every player at a table has their own; nobody sees anyone else's. Walking
  about 2 m beyond the table (`Reach`, `TableReach`, a player trigger) deselects.
- **The toolbox,** two columns: Move | Freeform, Rotate | Clone, Scale (Magnetise for a socket) | Done. Freeform is
  VR only and VR's default (no handles, hands do everything); Move is the desktop's default. Clone makes a copy just
  to the right, same rotation and scale, selected.
- **Nothing at the bench blocks walking but is still clickable:** buttons, shelf items and pieces keep solid click
  colliders (triggers cannot be clicked). The handles are solid on Default and bodies pass through them (`BodyPassThrough`); a selected piece's own click box is off while it is selected or held.
  - **A socket in Freeform** shows a glowing grab line out of its top (local +Y), since a socket cannot be scaled up to
    be easier to grab.
  - **Magnetise:** while the socket is held or moved by keys or handles, a laser runs from its underside along its own
    down to the nearest piece; let go, it sits on that surface, tilted to match it.
- **Desktop keys** (`PieceKeys`): Left/Right X, Up/Down Y, Shift+Up/Down Z in the mode (Magnetise moves); a tap is one
  step (0.1 m at full size, 1°, 1%), held past 0.3 s it doubles in speed every second, up to 40 m/s, 180°/s or ×3 per
  second. In Scale, Ctrl with any arrow scales evenly. Walking stops only while an arrow is held, a piece is selected
  and the table is in view (`TableView`). **Backspace** deletes the selected piece; it is the only delete besides
  Clear Table, and VR has none. A desktop player sees the keys for the mode at the screen's left (`ControlsHud`).
- **Outside the box:** a piece moved out stays on the table, editable, but has no full-size copy and is left out of
  Publish; a socket outside loses its number and the rest renumber. Moved back in, both return.
- **Across the box's edge:** a piece with any vertex of its mesh or collider outside the box and any part inside
  shows red, on the table and full size (`BenchPiece.CrossesBox`, `OutsideTint`), and Publish refuses the island
  until none does; Save still works. Rock meshes are imported readable so every vertex is checked; a mesh that is not
  readable is checked by its bounds' corners.
- **Enough rock to publish** (Vulps, 2026-11-26; built, compiles clean, Editor-checked, untested in-world; `RockVolume`): Publish needs rock filling at least 15% of
  the category's box (`IslandBoxes.Size`): outcrop 11,025 m³ of 73,500, island 121,500 of 810,000, landmark 1,687,500 of
  11,250,000; sockets do not count. Measured as the union of the pieces, so stacking counts once: each piece as its
  convex hull (a convex `MeshCollider`) on a 1 m voxel grid in the island's space, a voxel centre counting as rock when
  `Physics.ClosestPoint` returns the point itself; caves need no special case (filling them added 7% on the biggest
  island). On Publish only, never live, spread over frames (20,000 checks a frame) with "Checking the rock…" meanwhile; refused with "Not published: 29,000 of
  121,500 m³ rock (15% of the box)"; Save always works. The live islands (union m³, share of the box): #1 island 29,045
  (3.6%), #2 landmark 187,508 (1.7%), #8 island 2,128 (0.3%), #10 landmark 425,719 (3.8%), #11 as island 683,745 (84%);
  #8 and #10 are drafts again for Vulps to refine with Load; #1, #2 and #11 stay published.
- **From the shelf without a hand** (desktop click): a rock or
  socket appears in the middle of the box, selected (`ShelfItem.Place`, `Bench.PlacePiece`).
- **Clear Table asks first:** Publish and View My Islands turn into "Yes, clear the table" and Cancel, with "Clear the
  table?" It waits for an answer.
- **The island cores stand on the empty table** (`Build Zone/Cores`, `CoreChoice`): three granite blocks shaped like
  their category's box, each labelled with its name and size ("Outcrop" over "35 x 60 x 35 m"). Grabbing or clicking one
  starts the island in its category: the box appears as a frame, the model scaled so its longest side is 1.5 m, and the
  blocks go until the table is cleared. The shelf's Islands category holds only the buy point socket.
- **The control panel never drives building.** Its buttons are Publish, Save draft, Load draft, Clear Table and View My
  Islands (to be refined). Only **Clear Table** is built: drafts wait for their design, Publish and View My Islands for
  the upload reducer (*Build order*).
- **16 sky spots, one per bench,** straight out from it, where the same build stands at full size and updates as it is
  built: the scale check, and somewhere to fly around it before uploading. **The category sets the distance:** each
  category has its own ring, far enough out that two neighbouring boxes of that category, facing the platform, keep
  20 m apart (centre distance = 3.01 × width + 2.56 × gap, for 16 spots).

  | Category | Box centre from the platform's centre | Near edge |
  |---|---|---|
  | `outcrop` | 157 m | 140 m |
  | `island` | 322 m | 277 m |
  | `landmark` | 805 m | 680 m |

  Neighbours of different categories never meet: each ring's near edge is beyond the next smaller ring's far edge.
  Every box takes up about the same width of view from its bench (its width is about a third of its distance).
### How a bench is shared

**Status (2026-11-26):** built, compiles clean, untested in-world (two players untested). Grow a Garden's runtime spawn
(its `docs/runtime-spawn.md`), as Vulps decided after a message-based version.

- **Every piece is a network object.** `Prefabs/BenchPiece.prefab` (`NetworkObject`, `NetworkTransform` syncing scale,
  `NetworkGrabbable`, `XRGrabInteractable`, `NetworkBridgeData4`, `BenchPiece`) is registered on Scene Networking and
  spawned at the scene root with `Runner.Spawn` (`Bench.CreatePiece`). Its synced ints say which bench (its place under
  `Benches`), which piece (`PieceCatalog` index, −1 for a socket) and its spawn tick; every client builds the piece's
  look from them (`BenchPiece.EnsureBuilt`). The catalog's pieces stay plain prefabs, shared with Grow a Garden.
- **Who owns a piece:** whoever spawns it (`SharedModeStateAuthLocalPlayer`, the flag Grow a Garden's `WorldBridge.Spawn`
  uses). One difference from Grow a Garden, where only the master spawns: here the player at the bench spawns, because a
  piece taken from the shelf must be in their hand at once. Grabbing a piece hands authority over (`NetworkGrabbable`);
  selecting it for the handles or keys takes authority too (`BenchPiece.TakeControl`).
- **The full-size island** is local to each client: one copy per piece, following the networked piece on the table
  whenever it moves.
- **Leaving the island:** let go or edited outside the box, a piece is despawned by its owner (taking authority first
  when needed). Clear Table: each owner despawns its own pieces, and the master the unowned ones.
- **Socket numbers** are the order of the spawn ticks, the same on every client.
- **Bench state stays in bench messages:** the core, Clear Table and the shown category and page. A late joiner asks the
  bench's state authority for them (`StateRequested`); pieces reach it through Fusion like any network object.
- **Count:** each placed piece is one network object, against Somnium's advice of about 500 per world. Vulps's call: no
  cap; revisit if it becomes a problem.

> [!warning] Untested
> - Handing the grab from a shelf item to the new piece inside the select event (`ShelfItem.OnSelected`).
> - Two-handed scaling with Somnium's own interactors, and grabbing at all in PC mode.

> [!warning] First in-world runs, 2026-11-21
> Every bench threw a `NullReferenceException` at load (`CategoryPanel.Awake`, `PieceShelf.PageCount`): the catalog's
> categories were a `PieceGroup[]`, and arrays of custom serializable types arrive empty in Somnium (the probe said
> "present, its lists empty"). The catalog (now on the scene's `Benches` object) holds plain arrays and builds its
> categories at first use. `BenchRing.Probe` logs what arrived (Vulps's client only); remove it once it shows all four.

> [!warning] Untested
> - 2026-11-21: in desktop mode the handles never received a press, drag or click, though pieces and panel
>   buttons did; the desktop now uses the arrow keys. `BenchRing.ProbeLog` lines (Vulps's client only) say whether the
>   keys reach the piece; remove them once answered.
> - Whether Somnium's desktop pointer delivers presses to 3D handles, and whether a VR ray's select
>   reaches the handles and the click boxes.
> - Socket order when two players place sockets at the same moment: each client numbers them in the order the
>   messages arrive.

### Saving and publishing

**Status (2026-11-26):** world side built (compiles clean, Editor-checked). Database: `island.published_at_ms` (0 = draft)
is live; `save_island` and `publish_draft` are written in Grow a Garden's module and **not published yet** (Vulps's
call), so Save and Publish are refused until they are. Untested in-world. Vulps's design.

- **The control panel** (`ControlPanel`): Publish (green), Save (blue), View My Islands, Clear Table (red), and a status
  line. It never drives building. Clearing, and loading over a table with something on it, ask first ("Clear the
  table?", "Replace what's on the table?") and wait for the answer.
- **The table holds a saved island** (`Bench.HeldIslandId`, bench message 6, sent to late joiners): set by Load and by
  every save, cleared by Clear Table.
- **Save:** nothing on the table: "Nothing to save". Otherwise `save_island(held, category, definition)`: nothing held,
  a new draft; a held draft, overwritten; a held published island, a new draft (published islands are never edited).
  The table then holds the resulting row (`IslandDatabase.FindSaved`, the newest of the player's rows with that
  definition).
- **Publish:** nothing held: "Load an island first". Otherwise `publish_draft(held, category, definition)`: saved as Save
  does, then published (`published_at_ms` = now); "Published #id: in the next new Grow a Garden instance".
- **The definition** (`IslandDefinition`): pieces inside the box by id with position, Euler rotation and scale, and the
  numbered sockets, from the island's centre, 3 decimals. Pieces outside the box are left out.
- **View My Islands** (`MyIslandsBoard`): above the control panel, only for the player who opened it: their five
  newest islands, each marked Draft or Published, with Load (blue) and Delete. **Load** clears the table and rebuilds
  the island, spawned by and owned by the loader (`Bench.LoadIsland`); pieces this world does not ship are left out
  and logged. Sockets keep their order: each spawn carries its tick and a sequence number.
- **Who may create:** everyone, until Vulps sets `player.can_create` false (`set_can_create`); a banned player's
  benches lose their controls, the portals still work, and a note stays at the bottom of their view (`BanNotice`).
- **The connection** is Grow a Garden's own client, copied (`Persistence/SpaceTimeDbClient`, `StorageBridge`), on the
  scene's `Database` object; `IslandDatabase` is the only door to it. It joins with Grow a Garden's `join`.
- **No names, no piece limit** for now.

### The launch edge

**Status (2026-11-20):** built (scene saved, compiles clean), untested in-world.

- **The platform** (`Platform`, 15 m radius, its top at y 0, the spawn point at its centre) carries the 16 benches
  under `Benches` (`BenchRing`), 12 m out, each facing outwards. Every bench is an instance of one prefab,
  `Assets/#User/GardenCreator/Prefabs/Bench.prefab`: change a bench there, never in the scene. An instance's only
  override is its place and its `_ring`. Each island's box is centred at platform height.
- **Beyond each bench, a trigger on the edge** (`Bench NN/Launch`, layer `Triggers`, 5.9 × 3 × 2 m, so the 16
  cover the rim): the local player passing into it is teleported (`DoTeleportToPoint`) 1 m above the highest piece in
  that bench's box, facing outwards, and falls onto it (`LaunchTrigger`, `Bench.TryGetLaunchPoint`). The highest piece
  is found by sweeping the box's whole footprint down from its top (`Physics.BoxCast` on `Bench._pieceLayers`,
  Default, where the pieces are), so a piece anywhere in the box is found, not only one under its middle.
- **No island or no piece, no launch:** a bench without a core, or whose box holds no piece, does nothing; the player
  walks off the edge and falls to the world's respawn height (y −100), back at the spawn.
- **Fly mode is not switched on:** the Bridge can only allow or forbid it. It is allowed (nothing forbids it).

## The contract with Grow a Garden

**Status (2026-11-20):** built on Grow a Garden's side (branch `persistence/islands`), untested in-world. The source is
Grow a Garden's `docs/persistence.md` → *Islands* and *Moderation*; if this summary and that doc disagree, that doc wins.

- **The row** (`island`, public): `island_id` (auto), `name`, `category`, `definition` (JSON), `deleted_at_ms` (0 while
  live), `created_at`, `updated_at`, `reported`.
- **The definition**, all relative to the island's centre, Unity axes, rotations as Euler degrees:
  ```json
  {"pieces":[{"id":"rock.granite_06","p":[-0.5,-5.3,-1.24],"r":[0,0,0],"s":[3.45,3.45,3.45]}],
   "sockets":[{"p":[-2.6,23.89,-1],"r":[0,0,0]}]}
  ```
  - `pieces`: every piece by id ([pieces.md](pieces.md)), with position, rotation and scale (non-uniform allowed).
  - `sockets`: where a buy point may stand, in order. **A buy point's id is its socket's place in this list.** The seed
    opens anywhere from none to all of them. A socket's front, the side its buy point's sign faces, is its +Z; the barrel
    extends to its −Z, where the seed sits (2026-11-29: was written as −Z, which turned every buy point round). A buy
    point is about 0.9 × 0.72 × 0.8 m.
- **The category** is `outcrop`, `island` or `landmark`, and the island must fit its category's box: the seed reserves
  that box whatever the island holds, so a bigger island overlaps its neighbours.

  | Category | Width × height × depth (m) |
  |---|---|
  | `outcrop` | 35 × 60 × 35 |
  | `island` | 90 × 100 × 90 |
  | `landmark` | 250 × 180 × 250 |

- **Upload time decides when it appears:** a Grow a Garden instance places only islands uploaded before it started
  (its instance row's `created_at`, made on its first join) and not deleted before then, so a fresh instance shows an
  island right after its upload (Grow a Garden's `Join` and `IslandField`; written 2026-11-26, not published yet).
- **Islands are never edited, only deleted.** A delete stamps `deleted_at_ms`; instances started after the delete leave
  it out, and the row goes 48 hours later. To change an island, upload a new one and delete the old.
- **A reported island** (`report_island`, from Grow a Garden's Settings) is hidden in every instance at once, its
  place left empty. Reviewing reports is out of scope.
- **What players stand on is climbable,** and Grow a Garden adds that itself: pieces carry no scripts.
- **Map pictures:** none yet; Grow a Garden draws a triangle scaled to the category. Generating a picture on upload
  (on Vulps's server) is the later plan.

## Build order

**Status (2026-11-20):** proposed, not approved. Each step needs Vulps's go, and the database step needs its schema
approved first ([behaviour.md](behaviour.md) → *The database*).

1. **The workstation** (built 2026-11-21, *The world*): the shelf, the cores and the box, pieces and sockets placed,
   moved, turned and scaled by hand, the full-size island following, shared with every player.
2. **Sockets in order** (built 2026-11-21): numbered in placement order, front shown.
3. **Drafts:** to be designed.
4. **The definition:** writing the build out as the JSON above, and reading it back to rebuild it.
5. **Uploading:** to Grow a Garden's database. **No reducer exists for it yet:** one has to be designed in Grow a
   Garden's module and approved.
6. **Pieces for every Blinktool rock** ([pieces.md](pieces.md)), before opening the world.

## Open questions

> [!question] Open
> - **Testing an island:** a way to fly around it at Grow a Garden's scale before uploading?

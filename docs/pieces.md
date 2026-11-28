# Island pieces

The pieces islands are built from. **Shared with Grow a Garden**, which builds every uploaded island from the same
pieces by the same ids, so the two projects must hold identical copies.

**Status (2026-11-20):** 30 rock pieces, copied from Grow a Garden with their `.meta` files.

## The rules

- **A piece is a plain prefab in `Assets/#User/IslandPieces/`:** a mesh, its materials and a `MeshCollider`. No scripts,
  ever: a script outside a world's asmdef never uploads, and the two worlds have different asmdefs.
- **Its file name is its id** (`rock.granite_01.prefab` → `rock.granite_01`). The database and both worlds name pieces
  by id only. **Never rename a piece once an island uses it.**
- **Changing a piece's look means changing its prefab,** not the islands: swap its mesh or material and every island
  using it changes with it.
- **Both projects hold the same files with the same GUIDs.** A piece is added, changed or removed in both, copied with
  its `.meta`. Grow a Garden is where pieces are made today; a shared package (as Somnilux is shared) is the intent.
  Grow a Garden maps ids to prefabs with `IslandPieceCatalog` on its `IslandField`; this world maps them with
  the `PieceCatalog` on the scene's `Benches` object.
- **A new piece here is added to `PieceCatalog`** at the end of `_pieces`, with its shelf category's number at the
  same place in `_pieceCategories`; a new category is one more name in `_categoryNames`, and its button appears on
  every bench's panel. Plain arrays only: arrays of custom serializable types arrive empty in Somnium.
- **The meshes and materials come from Blinktool's *Low poly rocks*** (`Assets/Blinktool/Low poly rocks/Meshes/rocks.fbx`,
  `Materials/Granite.mat`, `Moss.mat`). Blinktool's "Mossy" rocks are called **grassy** here.

## The pieces

| Ids | Made from (Blinktool) |
|---|---|
| `rock.granite_01`–`06` | `Rocks_Granite_18, 34, 38, 44, 51, 58` |
| `rock.granite_07`–`14` | `Rocks_Granite_1, 11, 19, 24, 29, 41, 50, 52` |
| `rock.grassy_01`–`09` | `Rocks_Mossy_6, 8, 16, 21, 23, 27, 39, 40, 52` |
| `rock.grassy_10`–`16` | `Rocks_Mossy_1, 42, 43, 45, 46, 53, 54` |

Numbers continue in order: the next granite is `rock.granite_15`.

## Display props

**Status (2026-11-20):** one prop, copied from Grow a Garden with its `.meta` files.

Same rules as a piece (plain prefab, id = file name, same GUIDs in both projects), but not something islands are built
from: a model other prefabs show.

| Id | What | Made from |
|---|---|---|
| `prop.buy_point_barrel` | the buy point's barrel, display only: mesh and material, no collider, no scripts | `MedievalMarketDemo/Mesh/Fish_Market.fbx` → `Fish_Market_Barrel5`, material `Materials/Vertex_Color.shadergraph` |

> [!info] Decided
> **Every Blinktool rock gets a piece before this world opens**, for variety: the world's biggest weakness today is
> islands that look alike. Only the rocks the existing islands and the Garden use have one so far.

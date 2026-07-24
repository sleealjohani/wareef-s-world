# Art handoff — what a 3D artist must deliver

The game runs today on **grey-box placeholders generated at runtime**. Everything an artist needs to
replace is a mesh under an existing transform; the layout, scale, approach points and interactions are
final and must not move. Coordinates are in metres, origin at the floor centre, room 4 m (X) × 5 m (Z)
× 2.7 m tall.

## What is placeholder (and where)

| Placeholder | Generated in | Replace with |
|---|---|---|
| Floor, 4 walls, rug | `RoomBuilder.BuildFloor/BuildWalls/BuildRug` | Modelled room shell + textured floor/rug. Keep the floor collider walkable (`FloorMarker`). |
| Furniture boxes | `RoomBuilder.DefaultLayout()` | Desk, bed, wardrobe, window, bookshelf, plant meshes at the listed positions/sizes. |
| Wareef (the character) | `GameBootstrap.SpawnCharacter` (a capsule) | Rigged character + `Animator`. Keep the `CharacterController` (h 1.6, r 0.28) and spawn point. |
| Station panels' backing | world-space canvas migration (see ARCHITECTURE) | Physical panel surfaces on the furniture. |

## Character requirements (Wareef)

- Rigged humanoid, iOS-budget (≤ ~30k tris, one material, 1–2 texture sets).
- Animations needed for the movement work package: **idle, walk, turn-in-place (L/R), sit, a few idle
  variations** (weight shift, look-around). A locomotion blend tree drives idle↔walk by normalized
  speed; the acceleration must match the controller's ramp so feet don't slide.
- Foot IK-friendly rig (proper foot bones) so the character stands correctly on the rug and floor.
- Outfits for the wardrobe station (swappable meshes or material sets).

## Furniture layout (metres) — do not move these

See `RoomBuilder.DefaultLayout()` for the authoritative list. Summary:

| Piece | Position (x,y,z) | Size (x,y,z) | Station | Approach offset |
|---|---|---|---|---|
| Study desk | (−1.1, 0.375, 2.0) | (1.2, 0.75, 0.6) | `study_desk` (Sit) | (0, 0, −0.7) |
| Bed | (−1.15, 0.3, −1.4) | (1.4, 0.5, 2.0) | `bed` (Rest) | (0.95, 0, 0) |
| Wardrobe | (−1.7, 1.0, 0.4) | (0.5, 2.0, 1.0) | `wardrobe` (Open) | (0.75, 0, 0) |
| Window | (0.9, 1.4, 2.44) | (1.2, 1.2, 0.06) | `window` (Look) | (0, 0, −0.8) |
| Bookshelf | (1.7, 0.9, −0.6) | (0.4, 1.8, 1.4) | `diary` (Open) | (−0.7, 0, 0) |
| Plant | (1.5, 0.4, 1.9) | (0.4, 0.8, 0.4) | — | — |

An artist replacing a piece should parent the mesh under the same transform, keep a collider roughly
matching the footprint (stations classify taps by the `RoomStation` component in the parent), and leave
the `_Approach` child where it is — that is where the character stands and which way it faces.

## Audio (also pending, also code can't produce it)

- Ambient room tone per time of day, a gentle UI/selection tick, an arrival footstep, a soft chime for
  the focus timer and level-up. Route through a service so a settings toggle and Reduced-Motion-adjacent
  "reduce sound" can gate it.

## Lighting

The rendering work package bakes GI + probes and builds the volume stack, but the **light sources**
(a warm lamp, the window's sun/sky) want an artist's placement once real geometry exists. Until then the
scene uses a single directional light created at runtime.

## What code has already made real (so you don't redo it)

Navigation, tap-to-move, station focus + interruptible approach, the task and diary systems, the save +
Keychain + Face ID stack, the design-token UI, the 30 fps render path, and the CLI/CI. The art slots
into a working game, not an empty scene.

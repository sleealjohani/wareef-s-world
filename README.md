# Wareef's World

A cozy 3D bedroom productivity game for iOS, built in Unity 6 (URP). The room *is* the interface:
every feature lives on a piece of furniture — tasks at the desk, a private diary at the bookshelf,
weather at the window — and there are no menus that duplicate them.

> **Status: playable grey-box foundation.** The whole app is built from scratch here as code and
> configuration. Because there is no 3D artist yet, the bedroom, the character, and the furniture are
> generated **procedurally from primitives at runtime** — real layout, real interactions, placeholder
> meshes. An artist replaces the meshes without moving anything. See
> [`docs/ART_TODO.md`](docs/ART_TODO.md) for exactly what art is needed to make it real.

## What runs today

- Boots to a walkable 4×5 m bedroom (grey-box) with tap-to-move navigation.
- Interactable stations with a stable, hysteresis-based focus highlight and interruptible approach.
- **Study desk** → a working task list (add, complete, recurrence, anti-farming rewards).
- **Bookshelf** → a **Face ID-gated, encrypted, privacy-shielded diary**.
- Window / wardrobe / bed → honest placeholder panels naming their pending content.
- Encrypted, offline-first save with a corrupt-file-safe load path; key held only in the Keychain.
- A leveled 30 fps-targeted render path, a design-token UI system, and Reduced-Motion / Large-Text hooks.

## Get started (three commands)

```bash
cd Tools
make setup        # verify Unity version, Git LFS, packages
make validate     # scene validator — fails loudly on broken references
make build-ios    # headless iOS build → build-output/iOS (Xcode project)
```

`make help` lists every target. To produce the **unsigned IPA** you sign for your own device, push to
GitHub and let the [`build-ios`](.github/workflows/build-ios.yml) workflow run — it needs one secret,
`UNITY_LICENSE`. Full walkthrough in [`docs/CI_SETUP.md`](docs/CI_SETUP.md).

## Read before changing anything

- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) — assemblies, the event bus, why the room is
  procedural, the UI decision (uGUI vs UI Toolkit), and the non-negotiable constraints.
- [`docs/V1_SCOPE.md`](docs/V1_SCOPE.md) — what ships in v1 and what is cut (and why).
- [`docs/PERFORMANCE.md`](docs/PERFORMANCE.md) — the 30 fps budget and how it's measured (device
  measurements are marked as pending, never estimated).
- [`docs/ART_TODO.md`](docs/ART_TODO.md) — the art an artist must deliver.

## Requirements

- Unity **6000.0.29f1** (or match the version in `ProjectSettings/ProjectVersion.txt`).
- Git LFS (for art, once it exists).
- macOS + Xcode to turn the build into an IPA (CI does this for you).

## License

All rights reserved (placeholder — set a real license before any distribution).

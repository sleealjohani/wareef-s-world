# Performance

Target: **locked 30 fps on iPhone 11** (A13, the floor device). Every rendering change is measured on
device, never assumed. This file records the budget and real before/after numbers.

## The honest status of measurements

> **No on-device frame times have been captured yet.** This project was built in an environment with no
> iPhone and no Unity Editor, so any number claiming to be a device measurement would be fabricated. The
> table below is a **plan and a budget**, with a `measured` column that stays empty until someone runs
> the Profiler on an iPhone 11. Do not fill it with estimates.

## Budget (33.3 ms/frame at 30 fps)

| System | Budget (ms) | Notes |
|---|---:|---|
| Rendering (opaque + transparent) | 12 | 5 m room, few draw calls; SRP batcher should keep this low |
| Post-processing stack | 4 | Neutral tonemap, low bloom, vignette, split toning, SSAO |
| Shadows | 3 | Tight shadow distance (12 m), small cascade count, soft |
| Scripts / gameplay | 4 | Interaction eval, director, player — all cheap, no per-frame allocs |
| UI | 3 | Pooled rows, canvas not rebuilt per frame |
| Physics | 1 | One character controller, static colliders |
| Headroom | 6 | Deliberate slack so a warm device stays locked |

## Rendering decisions already made (rationale, to be verified)

- **URP Forward+**, HDR on, MSAA 2×, shadow distance **12 m** (not 50 m — the room is 5 m; a long
  shadow distance wastes the entire cascade budget). Configured in `ProjectAssets.EnsureUrp`.
- **30 fps target set in code** (`Application.targetFrameRate = 30`, `vSyncCount = 0`) so vSync can't
  silently pin us to the display's 60 and then miss it.
- Camera **far plane 30 m**, near 0.1 m — no reason to render a kilometre of nothing.
- Grey-box materials use the **active pipeline's** shaders (`ShaderCatalog`) so nothing renders magenta
  before the URP asset is assigned.

## Planned rendering work (WP5) and how each will be measured

Baked GI + light probes, a reflection probe, a per-time-of-day volume stack (Neutral tonemap, low
bloom, subtle vignette, warm/cool split toning, night white-balance shift), SSAO, soft shadows, a
screen-space rain shader on the window, and a low-count dust-mote system. Each lands with a Profiler
capture on an iPhone 11 recorded here as:

```
Change:            <what>
Scene state:       <time of day / weather>
Before (ms/frame): CPU __  GPU __
After  (ms/frame): CPU __  GPU __
Verdict:           within budget? yes/no
```

## How to measure (for whoever has the device)

1. Build via `make build-ios`, open the Xcode project, run a **Release** build on a physical iPhone 11.
2. In Unity, use **Window ▸ Analysis ▸ Profiler**, connect over USB, and capture 3–5 s in each
   time-of-day/weather state, standing still and walking a lap.
3. Record CPU and GPU frame time (not fps) before and after each change. Watch the **GPU** column for
   post/shadows and the **Scripts** column for gameplay regressions.
4. Paste the block above into this file per change. Empty `measured` cells are the correct state until
   then — a blank is honest; a guess is not.

# CI setup — producing an unsigned IPA you can sign

The [`build-ios`](../.github/workflows/build-ios.yml) workflow builds the app on every push and, on the
`package` job, produces **`WareefsWorld-unsigned.ipa`** as a downloadable artifact. It is unsigned by
design — you sign it for your own device. This needs exactly one secret.

## 1. Get a Unity license (free Personal works)

`game-ci` activates Unity in CI using a license file stored as the `UNITY_LICENSE` secret.

1. Create/sign in to a Unity account and make sure you have a **Personal** (free) license entitlement.
2. Generate the CI license file by following game-ci's activation flow:
   <https://game.ci/docs/github/activation>. In short:
   - Run the `game-ci/unity-request-activation-file` action once (or use the documented manual steps)
     to get an `.alf` file.
   - Upload the `.alf` at <https://license.unity3d.com/manual> to receive a `.ulf` file.
3. Copy the **entire contents** of the `.ulf` file.

## 2. Add the secret

In the GitHub repo: **Settings ▸ Secrets and variables ▸ Actions ▸ New repository secret**

| Name | Value |
|---|---|
| `UNITY_LICENSE` | the full contents of your `.ulf` file |

That's the only secret the build needs. `GITHUB_TOKEN` is provided automatically.

> Make sure the Unity version in `ProjectSettings/ProjectVersion.txt` matches a version game-ci
> publishes an editor image for. If you change the version, the license and the CI image must agree.

## 3. Run it

Push to `main` or any `claude/**` branch, or trigger **Actions ▸ build-ios ▸ Run workflow**. The jobs:

1. **Tests** — EditMode tests (recurrence, streak, progression, save round-trip/corrupt, contrast).
2. **Build** — Unity iOS build → Xcode project. Runs the scene validator first; a broken reference
   fails the build here rather than shipping a black screen.
3. **Package** — `xcodebuild` with signing disabled, then wraps the `.app` in `Payload/` and zips it to
   `WareefsWorld-unsigned.ipa`.

Download the IPA from the workflow run's **Artifacts** section.

## 4. Sign it for your iPhone

The artifact is unsigned; iOS will not install it as-is. Options:

- **Xcode (simplest):** open `build-output/iOS/Unity-iPhone.xcodeproj` (or the artifact's Xcode
  project), set your **Team** under *Signing & Capabilities* (a free Apple ID works for on-device
  development), plug in your iPhone, and press Run. Xcode signs and installs it.
- **Sideloadly / AltStore:** point the tool at `WareefsWorld-unsigned.ipa` and your Apple ID; it
  re-signs with a development certificate and installs. Free-account apps expire after 7 days and must
  be re-installed — that's an Apple limitation, not the app.
- **Paid Apple Developer account:** sign with a distribution or ad-hoc profile for longer-lived installs
  and TestFlight.

## Local alternative (macOS + Xcode + Unity)

```bash
cd Tools
make build-ios          # Unity → build-output/iOS
open ../build-output/iOS/Unity-iPhone.xcodeproj
# set your Team, select your device, Run.
```

## Troubleshooting

- **License activation fails:** the `.ulf` contents must be pasted whole; regenerate if the Unity
  version changed.
- **Editor image not found:** the `ProjectVersion.txt` version has no game-ci image — pin to a version
  that does (see <https://game.ci/docs/docker/versions>).
- **`xcodebuild` scheme not found:** Unity names the scheme `Unity-iPhone`; if a Unity version changes
  it, update the `-scheme` in the workflow.
- **App crashes on the diary's Face ID prompt:** `NSFaceIDUsageDescription` must be present — it is
  injected by `IOSPostProcess`; run `make doctor` to confirm.

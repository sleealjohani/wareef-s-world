# V1 Scope

What ships in the first version, and what is deliberately cut. Scope discipline is a feature: a small,
calm, finished room beats a large anxious one.

## In scope for v1

- **One bedroom.** A single 4×5 m room, the entire game surface.
- **Study desk → tasks.** Add/edit/complete, categories, recurrence (including the local Fri/Sat
  weekend), overdue surfacing, anti-farming rewards. *(Core logic done; richer UI is in progress.)*
- **Bookshelf → diary.** Encrypted, Face ID-gated, privacy-shielded, mood + history + search.
  *(Gate, storage, mood/trend model done; expressive UI in progress.)*
- **Focus timer** on the desk — a physical object, not an overlay. *(Planned; see below.)*
- **Window → weather / time-of-day.** Ambient, read through the glass. *(Placeholder now.)*
- **Wardrobe → outfits.** *(Art-dependent; placeholder now.)*
- **Bed → gentle end-of-day.** *(Placeholder now.)*
- Offline-first encrypted save; local notifications with the 64-pending ceiling respected.
- 30 fps on iPhone 11; Reduced Motion + Large Text + VoiceOver labels + colour-blind-safe state.
- Arabic / RTL support built in from day one (localization tables, layout mirroring, shaped font).

## Explicitly cut from v1 (do not build without arguing in writing first)

| Cut | Why |
|---|---|
| The nine future rooms | v1 is one room done well. The others are a sequel's worth of art and systems. |
| Any mini-game | Off-mission; the game is a calm productivity space, not an arcade. |
| **The mirror's camera / emotion recognition** | **Cut permanently.** Pointing a camera at a young audience for "emotion recognition" is a privacy and safety liability with no proportionate benefit. Do not revive it. |
| The AI companion | Scope, cost, and another privacy surface. Not v1. |
| Cloud sync | Offline is the default state, not a degraded mode. Sync adds a server, accounts, and a diary-exfiltration risk. |
| Monetization | No IAP, ads, or paywalls in v1. |
| Google Calendar sync, location reminders, AR accessories, pets | Each adds a permission, a dependency, or an anxiety vector for a marginal feature. |

## The permanent cut, spelled out

The **mirror camera / emotion-recognition** feature is not "later", it is **gone**. If a future brief
reintroduces it, treat that as a red flag to escalate, not a task to implement. The diary already gives
the player a private, encrypted place to record how they feel — on their terms, with Face ID in front
of it. That is the emotional-check-in feature. A camera is not.

## Honest status of the seams

This is a code-and-configuration build against grey-box placeholders. It is a great deal of a game, but
it is not a finished game: the bedroom, Wareef herself, her outfits, and every furniture piece need a
3D artist, and some panels (window/wardrobe/bed) are placeholders until that art and their systems land.
`docs/ART_TODO.md` is the precise handoff.

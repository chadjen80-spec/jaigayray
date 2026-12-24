# Technical architecture

Unity 6000.7.1f1, URP 17.7.0, uGUI with TextMesh Pro 2.7.0, Input System 6.7.0, AI Navigation 2.0.17. No paid or third-party code packages.

## How it fits together

`Resources/GameServices.prefab` is created before the first scene and carries the shared services, reachable through `GameManager.Instance`: state, save, audio, localisation, input, UI, platform, pooling, progression and reputation. Any scene can therefore be played directly in the editor.

In a mission scene, `IncidentManager` runs the phases (Report, Investigate, Confront, Chase, Submit, Finished) and creates what it needs: `CrowdManager`, `EvidenceManager`, `ChaseManager`, `AbilityManager` and the suspect. The HUD listens to events and never drives rules.

| Folder in `Assets/_Mercurialz/Scripts` | Contents |
|---|---|
| Core | Services, scene flow, pooling, map, mesh builder |
| Player | Input, movement, interaction, camera |
| NPC | Runtime characters, crowd, portraits |
| AI | Suspect state machine, legal transitions, boss abilities |
| Incidents, Investigation, Chase, Abilities | Mission rules |
| Progression, Save | Score, rewards, shop, daily challenge, versioned save |
| Audio, Localization, Platform, UI | Presentation and platform differences |

## Generated content

`Editor/` creates everything that is not code: settings, sounds, textures, font atlases, data, prefabs and the seven scenes. This keeps the project free of licensed art.

| To change | Edit |
|---|---|
| Balance, incidents, shop | `Editor/GameData.cs` |
| Text | `Tools/localization/src.psv`, then `node Tools/localization/build.mjs` |
| Map and props | `Editor/SceneGenerator.cs` |
| Sounds | `Editor/AudioSynth.cs` |

Afterwards run **Mercurialz > Generate MVP Content**.

To add an incident: add a row in `GameData.Incidents` with evidence for hair, top and accessory, add its texts, generate, validate. No other code changes are needed.

## Input

Gameplay reads `InputManager` only. It merges devices with two `IVirtualInput` sources: `TouchControls` (on-screen stick and buttons) and the automated player. `SchemeChanged` fires when the player moves between touch and keyboard or gamepad, and the HUD rebuilds itself in the matching layout.

Keep `PlayerSettings.WebGL.wasm2023` off. In Unity 6000.7.1f1 it enables JSPI, and Unity's touch handler then crashes the page with a `SuspendError`.

## Save

`SaveData` is versioned JSON. Windows writes `save.json` in `Application.persistentDataPath` through a temporary file with a backup. WebGL uses PlayerPrefs, which Unity stores in the browser's IndexedDB. `SaveManager.Migrate` upgrades old versions.

## Rendering and performance choices

- One vertex-colour toon material for characters and props, so the SRP batcher does most of the work. A texture atlas is not needed because models have no textures.
- Characters are animated by code. Off-screen characters skip animation, and crowd decisions are spread over frames.
- Effects, bubbles and popups are pooled.
- Quality presets change URP asset, crowd size and crowd shadows. WebGL starts on Medium, Windows on High.
- **No LOD groups:** the orthographic camera shows everything at the same scale, so distance-based detail has nothing to gain.
- **No baked lightmaps:** shading is a simple gradient plus one real-time shadow light, which avoids lightmap download size.

## Differences from the brief

- Screens are built in code instead of UI prefabs.
- Windows uses the Mono backend, because the IL2CPP module is not installed. This is a build setting, not a code limit.

## Automated player

`QaAutoPilot` is inactive unless started with `-autopilot` (Windows) or `?autopilot=1` (WebGL). It plays with player input and on-screen buttons, and logs results as `[QA]` lines. On Windows it uses a separate save file. On WebGL it uses the browser's normal save.

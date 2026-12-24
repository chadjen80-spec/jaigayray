# QA report

Version 0.1.0, 24 December 2026. Tested on one laptop: Windows 11, Intel Core Ultra 9 275HX, RTX 5080 Laptop GPU plus Intel integrated graphics, 64 GB RAM. The results describe this machine and an automated player; no person has play-tested the game yet.

## Acceptance

| Requirement | Result | Evidence |
|---|---|---|
| Starts from the main menu | Pass | Tutorial test begins at the menu |
| Tutorial can be completed | Pass | 13–14 s of mission time for the automated player |
| At least five incidents playable | Pass | All seven solved, in the editor and in the Windows build |
| Three different bosses work | Pass | Each used its trick in every recorded boss case |
| Investigation leads to the chase | Pass | Every playthrough |
| Wrong accusation handled | Pass | One wrong name: rank A instead of S. Two: case fails |
| Rewards and progression | Pass | Rule tests and saved results |
| Save persists | Pass | Windows restart, browser refresh, browser restart |
| Thai renders correctly | Pass | Font test covers every character; screenshots reviewed |
| No critical console errors | Pass | None in Windows, editor or browser runs |
| Windows build launches | Pass | Run from the extracted zip |
| WebGL runs over HTTP | Pass | Run from the extracted zip in headless Chrome |
| Performance and size measured | Pass | Below |

## Automated tests

| Suite | Passed | Failed |
|---|---|---|
| Rules and content (EditMode) | 37 | 0 |
| Whole-game flow (PlayMode) | 6 | 0 |
| Incidents played to the end (PlayMode) | 8 | 0 |

Flow tests also check that every evidence spot, reporter and candidate can be reached in all incidents with three layouts each.

## Size

| Build | Folder | Zip |
|---|---|---|
| Windows x64 | 88.5 MB | 33.1 MB |
| WebGL | 15.6 MB | 15.3 MB |

The WebGL folder is the full download: 9.0 MB code, 6.5 MB data. Target was under 50 MB.

## Performance

One mission each with nothing else running. Vertical sync follows the 240 Hz display on Windows, so its average is close to the cap.

| Build | GPU | Resolution, preset | Average FPS | Slowest 1% | Longest frame |
|---|---|---|---|---|---|
| Windows | RTX 5080 Laptop | 1920 × 1080, High | 239 | 234 | 31 ms |
| WebGL, Chrome | RTX 5080 Laptop | 1280 × 720, Medium | 232 | 125 | 168 ms |
| WebGL, Chrome (tutorial map) | Intel integrated | 1280 × 720, Medium | 140 | 32 | 242 ms |

The integrated-graphics result varies: a run on the previous build, which differed only in the results screen, gave 207 average and 91 for the slowest 1%. The lower run is shown. The larger convention map was not measured on integrated graphics.

WebGL loaded in 2.5–3.9 s from a local server. Real load time depends on the player's connection. WebGL has occasional single long frames of 0.15–0.25 s.

## Not tested

- Real players: fun, difficulty, tutorial time and session length
- Sound: nobody has listened to the generated music, effects and voices
- Gamepad, the share button, and buying costumes in the running game
- The daily challenge played end to end, and each difficulty modifier
- Abilities other than sprint burst in a playthrough
- Low-end computers, phones, Firefox and Safari
- Real uploads to Vercel or itch.io, and the Brotli variant

## Known limits

- One full case takes the automated player 32–74 s, so a 5–8 minute session means several cases.
- The Windows EXE is unsigned, so SmartScreen may warn.
- Windows uses the Mono backend; the IL2CPP module is not installed.
- Thai lines, especially the Southern Thai ones, should be read by a native speaker before release.

## Repeat the checks

See the commands in [BUILD_GUIDE.md](BUILD_GUIDE.md).

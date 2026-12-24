# หน่วยกู้ภัยใจเกเร / COSPLAY RESCUE: THE CREEPER HUNT

"ใจเกเรได้ แต่อย่าเกเรกับน้องคอส" · Mercurialz Media & Game · version 0.2.0

A 2.5D comedy action game set at a Thai cosplay convention. Take a report, collect evidence, name the right person, chase them down and hand the case to the officer. Thai and English, Windows and WebGL.

All characters, accounts, incidents and evidence are fictional.

## Play

- **Windows:** extract `Builds/CosplayRescue-Windows-x64.zip` and run `CosplayRescue.exe`. Keep every file together; the EXE does not work alone.
- **WebGL:** `node Tools/serve-webgl.mjs`, then open <http://localhost:8080>. Opening `index.html` directly from disk does not work.

| Action | Keyboard | Gamepad | Touch |
|---|---|---|---|
| Move | WASD / arrows | Left stick | Drag on the left side |
| Sprint | Shift | RT | Push the stick all the way |
| Dash | Space | B | พุ่ง / DASH |
| Interact, intercept | E | A | ลุย / GO |
| Ability (choose with 1–6) | Q | X (RB to switch) | Tap its button |
| Phone | R | Y | มือถือ / PHONE |
| Map | Tab | Select / View | Tap the mini-map |
| Pause | Esc | Start | หยุด / PAUSE |

## Open the project

1. Install Unity **6000.7.1f1** with the WebGL module.
2. Open this folder, then open `Assets/_Mercurialz/Scenes/00_Bootstrap.unity` and press Play.

The `Mercurialz` menu holds Setup Project, Generate MVP Content, Validate Project, Build Windows, Build WebGL and Build All Platforms.

**Generate MVP Content rebuilds scenes, prefabs and data from code.** Hand edits to generated files are lost, so change the generators instead (see [TECHNICAL_ARCHITECTURE.md](TECHNICAL_ARCHITECTURE.md)).

## Documents

- [GAME_DESIGN.md](GAME_DESIGN.md): rules, incidents, bosses, scoring
- [TECHNICAL_ARCHITECTURE.md](TECHNICAL_ARCHITECTURE.md): code layout and how to add content
- [BUILD_GUIDE.md](BUILD_GUIDE.md): build, test, package, deploy to Vercel, itch.io or a static host
- [QA_REPORT.md](QA_REPORT.md): what was tested, measured results, known limits
- [TASKS.md](TASKS.md): status of every requirement
- [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md), [CHANGELOG.md](CHANGELOG.md)

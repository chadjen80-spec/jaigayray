# Changelog

## 0.2.0 (2026-12-24)

- On-screen controls for phones and tablets: a floating stick (push it all the way to sprint), large Go and Dash buttons, tappable abilities, mini-map, phone and pause
- A larger touch layout, touch wording in the tutorial and settings, and a "turn your phone sideways" notice on the web
- Phones start on Low quality

Fixed:

- **The web version crashed at the first finger tap** (also in 0.1.0). The WebAssembly 2023 build target caused it and is now off
- A witness pushed aside by the crowd left the arrow and map pointing at an empty spot

## 0.1.0 (2026-12-24)

First playable release.

- Tutorial and seven incidents in seven categories, with three boss types
- Investigation by hair, top and accessory; wrong-accusation penalties; evidence submission
- Six abilities, upgrades, costumes, excuse collection, achievements, daily challenge, shareable results
- Thai and English text, optional Southern Thai dialogue
- Windows x64 and WebGL builds, with automated tests and an automated player

Fixed during testing:

- The officer could appear inside a sealed stall, which blocked the tutorial
- Suspect portraits on the phone were blank
- Chases could end in under four seconds, before a boss used its trick
- A case that ended while the phone was open could not reach the results screen
- Achievement notices covered the score on the results screen
- Banners and notices covered open windows; stall signs flickered against awnings

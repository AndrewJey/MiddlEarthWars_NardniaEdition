# Unity version: the full game, with sound and Android

Objective: the Unity version offers everything the MAUI game has, plus sound effects and an Android build.
Branch: `feature/unity-battlefield`. Delivery: `ask-on-risk` (push and PR are the user's decision).
Tests: Unity 6000.7.1f1 in batch mode, `-runTests -testPlatform EditMode` and `PlayMode`.

## Specs

- **S1** "Instalar el módulo Android en Unity Hub, para poder ir a una versión con Android." The user accepted Google's SDK/NDK licence ("ACEPTO").
- **S2** "Traducir los textos a los demás idiomas y que cambien según el idioma."
- **S3** "Usar las fuentes del juego (WoW/WarCraft, Ubunto, StarCraft("
- **S4** "Si falla, debe perder el turno, no puede seguir atacando después de haber fallado. Es un juego por turno, y fallar es esperado."
- **S5** "¿y el menú del juego con registro de jugadores y todo lo que el juego originalmente tenía?" In the MAUI game that is:
  - S5a Menu: title, subtitle, language, dark mode, new match, continue saved battle (only when there is one), stats, credits, rules.
  - S5b Setup: a name for each player (required), race and weapon/element, start, load a saved battle.
  - S5c Battle: player names, last action in words, save with a name (up to 60 letters, default "{0} vs {1} - Turno {2}").
  - S5d Summary: winner by name, remaining health of both, back to the menu, stats.
  - S5e Stats: wins, losses, draws, last race and weapon of each player, and match history.
  - S5f Saved battles: list, confirm and load.
  - S5g Credits and rules.
- **S6** "¿y la música original del juego?"
- **S7** "¿se le puede poner efectos de sonido a los ataques, sanación/alimentación, uso de magia, avanzar/retroceder, y fallar?"

- **S8** "preservar ambas versiones en main y que el juego simple se pueda trabajar/generar por separado del 3d [...] poder mejorar ambas por separado y crear sus propios releases nuevos de cada una"
  - S8a Neither game reads files of the other.
  - S8b The main README explains both, and how to build and publish each one with its own version and tag prefix (`clasico-`, `bosque-`).
  - S8c The original keeps the sword and the rule of the missed attack (the user's "Si, por favor" to that question).
  - S8d The branch is merged into `main` and pushed to GitHub. Releases are published only when the user asks.

Assumptions: records are kept in JSON files, not SQLite (Unity does not include it). Dark mode turns the forest into night.
Credits and rules name the technology of this version.

## Tasks

- [x] T1 (S4) A miss costs the turn, in both games. Inline. Commit `8274b23`.
- [x] T2 (S2, S3) Four languages and the fonts of the game. Inline. Commit `e1aea5b`.
- [x] T3 (S7) Sound effects. Inline. Commits `5ec1df8`, `e1aea5b`.
- [x] T4 (S5b-S5f) Domain: names, saved battles, records. Inline. Commit `59e4bda`.
- [x] T5 (S5) Screens: menu, setup, battle, summary, stats, saved battles, credits, rules. Inline. Commit `e1aea5b`.
- [x] T6 (S1) Android module installed through Unity Hub. Inline.
- [x] T7 (S1) APK built (`d49e61f`), tried in Android 14 and its three faults fixed. Inline. Commit `c5b9d03`.
- [x] T8 (S8) Two independent games in `main`. Inline. Commits `056419d`, `94a7348` and the one that adds L15.

## Log

- **L1** (2026-12-22) Original request: "Instalar el  el módulo Android en Unity Hub, para poder ir a una versión con Android. / Traducir los textos a los demás idiomas y que cambien según el idioma. / Usar las fuentes del juego (WoW/WarCraft, Ubunto, StarCraft("
- **L2** (2026-12-22) "También quiero agregar una regla. Si falla, debe perder el turno, no puede seguir atacando después de haber fallado. Es un juego por turno,  y fallar es esperado."
- **L3** (2026-12-23) "¿y el menú del juego con registro de jugadores y todo lo que el juego originalmente tenía?, ¿y las fuentes oficiales de las letras?, ¿y la música original del juego?....que hablando de música, ¿se le puede poner efectos de sonido a los ataques, sanación/alimentación, uso de magia, avanzar/retroceder, y fallar?"
- **L4** (2026-12-23) "ACEPTO" (licence of the Android SDK and NDK, 3.2 GB to download, 11.4 GB on disk).
- **L5** T1 and T2 checked: EditMode 44/44, PlayMode 25 passed and 1 skipped (it only runs in a built game). S6: `theme.mp3` is byte for byte the same file in both games.
- **L6** (2026-12-23) T3, T4 and T5 written. Saves and records keep class names, not numbers; files are written as a draft and then swapped; a damaged file is kept as `.damaged`. EditMode 52/52.
- **L7** (2026-12-23) "ACEPTO" again for the Android licence. Unity Hub 4 has no headless install, and its window cannot be driven while it is minimized: T6 waits for the user to restore it.
- **L8** (2026-12-23) T3, T4 and T5 checked. EditMode 52/52. PlayMode in the editor: 36 passed, 2 skipped (they only run in a built game). The same 38 in a built Windows game: 38/38, with real mouse, keyboard and typed names. Screens looked at in the four languages. T1 also tried with the combat code of the MAUI game: miss from near and far, hit, and out of range. Nobody has listened to the sounds yet: they were measured, not heard.
- **L9** (2026-12-23) T6: module installed through Unity Hub (Android Build Support, OpenJDK, SDK and NDK; 2.96 GB to download, 10.64 GB on disk). T7, half done: the APK builds (48 MB, Android 8 or later, ARM64, signed with the debug key, no permissions asked) and carries the icon of the MAUI game. It has NOT been run yet: Unity 6.7 dropped x86_64 and the emulator images of this PC do not translate ARM64.
- **L10** (2026-12-23) "si" (download Google's Android 14 image, 1.56 GB, to try the APK in an emulator; deleted afterwards). T7 checked. Three faults that only a phone shows, each with a test seen failing first:
  1. The on-screen keyboard covered the name of the battle being saved. A question answered by writing now goes to the top.
  2. The first gesture to go back after opening the game was lost: `wasPressedThisFrame` does not see a key pressed and released at once the first time it is read. An `InputAction` listens instead.
  3. Going back to put the keyboard away while writing a name led to the menu. Now it only ends the writing, and keeps the name.
- **L11** (2026-12-23) Also looked at in Android: menu and fonts, Japanese, typing with the on-screen keyboard, a notice, turns and attacks, saving, closing the game and continuing, leaving to another app and returning, a camera cutout, and going back from the menu to quit. Suite inside Android: 39 passed, 1 skipped (Windows only), run before fault 3 was fixed; fault 3 was then tried by hand. With the three fixes: EditMode 52/52, PlayMode 40 passed and 2 skipped in the editor, 42/42 in the built Windows game. Limits: the emulator needed a copy of the APK with the wait hints `SEVL` and `WFE` of `libunity.so` replaced by `NOP`, because its ARM translation rejects them and closes the game, and ran with OpenGL ES because Vulkan closed the emulator itself. The real APK has not run on a real phone, nor with Vulkan.
- **L12** (2026-12-23) The user tried the APK: "Todo perfecto. Amé el juego."
- **L13** (2026-12-23) "¿Hay alguna forma de preservar ambas versiones en main y que el juego simple se pueda trabajar/generar por separado del 3d? No quiero escoger una sobre la otra, si no preservar ambas. Por que el original era para un proyecto universitario, y el 3d es nuestra mejor obra de arte. Quiero preservar ambas en main y poder mejorar ambas por separado y crear sus propios releases nuevos de cada una". Then "Si, por favor" to: own copies of the art, new main README, merge into `main` and push, keeping the sword and the new rule in the original.
- **L14** (2026-12-23) The only link between the games was the art pipeline. With its own copies, all the art was generated again in a folder without the original game: 15 of 15 files identical to the committed ones.
- **L15** (2026-12-23) Each game built from an export of the commit without the other one. Original: `dotnet publish` of the README, 0 errors, five signed APKs (development key). Unity: EditMode 52/52 and the Windows build, 0 errors. Found on the way: `AndroidManifest.xml` of the original sets `versionName` to "Fully", which wins over `ApplicationDisplayVersion`; the release steps were corrected and tried on a copy (1.1.0, code 2). The APK published as `v1.0.5` is `com.andrewjey.middearthwars`, and the project now builds `com.andrewjey.middlearthwars`: a new release will not update the installed one. Nothing was changed about it: the user decides.
- **L16** (2026-12-23) "Si, por favor" to giving the original game back its published Android identifier, `com.andrewjey.middearthwars`. Changed for Android only; iOS and Windows were never published. An update also needs the certificate of `v1.0.5`, whose fingerprint is now in the README of the game.

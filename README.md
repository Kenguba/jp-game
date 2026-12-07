# jp-game

3D 打怪学日语游戏（手机 / Android 优先）。在自由探索的 3D 小岛上，听发音、认假名、打对怪通关。

A 3D monster-fighting Japanese-learning game for mobile (Android first):
roam a small open island, listen to a pronunciation, and hunt the monster
carrying the correct kana.

## Locked design （已定版，不要改）

- **Engine**: Unity 2022.3 LTS, URP (Universal Render Pipeline), C#
- **Platform**: Android first; Unity Personal (free) license
- **Genre**: 3D open-world exploration + monster fighting + Japanese learning
- **World**: ONE small explorable island (V1 scope, not a huge open world):
  procedural ground, paths, placeholder houses / trees / rocks, three zones
  and a boss area
- **Zones unlock by gojuon row**: あ zone open at start → clear it to open the
  か zone gate → then the さ zone gate
- **Core loop**:
  1. The game plays a kana pronunciation and shows its romaji as the quest target
  2. Monsters roam each zone carrying a kana on them
  3. The player hunts and taps/shoots the monster with the correct kana to kill it
  4. Hitting a wrong monster costs HP and records the target kana as a mistake
  5. Clearing every kana of a row opens the next zone gate and awards stars
- **Boss**: at the far end of the island. The Boss fight uses ONLY kana the
  player previously got wrong (spaced repetition / mistake review queue,
  persisted across sessions). A mistake kana leaves the queue after two
  correct Boss hits
- **Controls**: virtual joystick to move (free roam), follow camera,
  tap a monster to attack it; WASD works in the editor

## V1 scope （只做这些）

- Main menu, HUD (target romaji + replay-sound button, HP, score)
- あ / か / さ rows — 15 kana, 3 zone levels + 1 boss area structure
- Pronunciation hook (`IPronunciationPlayer`; placeholder implementation —
  recorded clips or Japanese TTS plug in behind the same interface)
- HP, score, stars, row-clear and game-over screens
- NOT in V1: accounts, shop, multiplayer, more kana rows, iOS build

## Project layout

```
Assets/
  Scenes/          Boot scene notes (world is built in code at runtime)
  Scripts/
    Core/          KanaData (あ/か/さ + romaji), GameManager (quest target,
                   HP/score, progression), BossReview (mistake queue),
                   Pronunciation (audio hook), Bootstrap (builds the game
                   from an empty scene)
    Player/        PlayerController (joystick free roam), CameraFollow,
                   PlayerAttack (tap targeting)
    World/         WorldBuilder (procedural island), WorldZone, ZoneGate,
                   BossAreaTrigger
    Monsters/      Monster (kana label, wander/approach AI), MonsterSpawner
    UI/            VirtualJoystick, UIManager (HUD + panels)
Packages/          manifest.json (URP, TextMeshPro, uGUI)
ProjectSettings/ Project version 2022.3.50f1, Android player settings
.github/workflows/ GameCI Android build
```

## Build plan (GitHub Actions / GameCI)

Builds run only on GitHub Actions — never on the control machine.

1. Open this repo in Unity 2022.3.50f1 once, create `Assets/Scenes/Boot.unity`
   with a single `Bootstrap` GameObject (see `Assets/Scenes/README.md`), commit it
2. Add repository secrets: `UNITY_LICENSE` (from ken's own Unity Personal
   activation — **the first CI build needs this; without it GameCI cannot
   activate Unity**), plus the Android keystore secrets listed in
   `.github/workflows/build-android.yml`
3. Run the "Build Android APK" workflow; download the `jp-game-android`
   artifact and install the APK on the phone for the real-device check

## Status

Scaffold: core gameplay code is in place and wired through `Bootstrap`.
Not yet done: Boot scene file creation (needs one editor open), HUD Canvas
layout, monster/player art, real pronunciation audio.

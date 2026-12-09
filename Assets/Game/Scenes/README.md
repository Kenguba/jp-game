# Scenes

Two scenes, both hand-authored as Unity YAML in this repo and listed in
`ProjectSettings/EditorBuildSettings.asset`:

1. **Boot.unity** (build index 0) — one GameObject `Bootstrap` with
   `FDSGAME.Core.Bootstrap`. Runs the loading flow: loading screen →
   weapon catalog preload → projectile pool warm-up → async-load World.
2. **World.unity** (build index 1) — one GameObject `WorldBootstrap` with
   `FDSGAME.Core.WorldBootstrap`. Builds the island, village environment,
   player (with weapon system), camera, spawner and HUD in code.

No other scene content is hand-authored: everything in the world is
procedural (WorldBuilder + EnvironmentBuilder), so scenes stay minimal.

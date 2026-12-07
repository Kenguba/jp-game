# Scenes

V1 uses a single **Boot** scene. It is intentionally almost empty:

1. In Unity Editor: create a scene at `Assets/Scenes/Boot.unity`
2. Add one empty GameObject named `Bootstrap`
3. Attach `JpGame.Core.Bootstrap` to it
4. Make sure the scene is listed in Build Settings (it already is in
   `ProjectSettings/EditorBuildSettings.asset`)

At runtime, Bootstrap procedurally builds the island, player, camera,
monsters, and HUD wiring in code (see `Assets/Scripts/Core/Bootstrap.cs` and
`Assets/Scripts/World/WorldBuilder.cs`), so no scene content needs to be
hand-authored for the scaffold. The Boot scene file itself is created on the
first editor open and should be committed once it exists.

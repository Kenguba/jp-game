# Art

- `Materials/` — the island palette as .mat assets (URP Lit), mirroring
  `EnvironmentPalette.cs` colours 1:1. Runtime code builds shared
  materials from the palette class (code-built scenes cannot reference
  unassigned assets); these assets are for Editor-side/prefab work.
- Fonts: signboards and monster labels currently use legacy TextMesh.
  TextMeshPro needs a bundled Japanese SDF font asset (e.g. Noto Sans JP)
  to render kana — when it lands, put it in `Art/Fonts/` and swap the
  label renderer in `SignBuilder` / `Monster` (single places).
- No textures/models yet: the world is low-poly primitives by design (V1).

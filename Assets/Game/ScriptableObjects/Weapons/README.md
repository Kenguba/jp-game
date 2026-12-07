# ScriptableObjects/Weapons

Weapon stats live in code as the single source of truth:
`Assets/Game/Scripts/Data/WeaponDefinition.cs` (row shape) and
`WeaponCatalog.cs` (all 20 rows: 十八般武器 + 弓 + 火枪）。

When the project gets its first Editor pass, one `WeaponDefinition`
ScriptableObject asset per weapon can be generated here from the catalog
and the catalog can load from them instead — no call site changes, because
everything already reads stats through `WeaponDefinition`.

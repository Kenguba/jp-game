# Prefabs/Weapons

Empty in the code-built scaffold: weapon instances are created at runtime
by `WeaponController` from catalog rows (archetype component + hand
anchor). Designed weapon view prefabs belong here once art exists;
`WeaponController` will instantiate them by weapon id.

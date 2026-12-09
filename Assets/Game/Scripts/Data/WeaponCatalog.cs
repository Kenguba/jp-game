using System.Collections.Generic;

namespace FDSGAME.Data
{
    /// <summary>
    /// The full weapon table: the traditional 十八般武器 (18) plus two modern
    /// additions （弓 was already a battlefield staple but is listed in the
    /// brief separately, and 火枪 the firearm). The spear 枪 (id
    /// "qiang_spear", 长枪） and the firearm (id "huoqiang", 火枪） are
    /// distinct rows on purpose — in the classical list 枪 means spear.
    ///
    /// Adding a weapon = adding one row here. No new classes.
    /// </summary>
    public static class WeaponCatalog
    {
        private static List<WeaponDefinition> _all;
        private static readonly Dictionary<string, WeaponDefinition> ById =
            new Dictionary<string, WeaponDefinition>();

        /// <summary>Weapons the player owns from the start (covers all 3 archetypes).</summary>
        public static readonly string[] StarterWeaponIds =
            { "dao", "qiang_spear", "fu", "gong", "huoqiang" };

        public static IReadOnlyList<WeaponDefinition> All
        {
            get
            {
                if (_all == null) Build();
                return _all;
            }
        }

        public static WeaponDefinition Find(string id)
        {
            if (_all == null) Build();
            return ById.TryGetValue(id, out var def) ? def : null;
        }

        private static WeaponDefinition Melee(
            string id, string name, float damage, float range, float interval, float arc)
        {
            return new WeaponDefinition
            {
                id = id, displayName = name,
                category = WeaponCategory.Melee, archetype = WeaponArchetype.Melee,
                damage = damage, range = range, attackInterval = interval, arcAngle = arc,
                projectileSpeed = 0f, magazineSize = 0, reloadTime = 0f, maxChargeTime = 0f,
            };
        }

        private static void Build()
        {
            _all = new List<WeaponDefinition>
            {
                // ---- 十八般武器 (traditional 18) ----
                Melee("dao",         "刀",     20f, 2.2f, 0.45f, 100f),
                Melee("qiang_spear", "长枪",   18f, 3.4f, 0.60f,  60f), // 枪 = spear
                Melee("jian",        "剑",     16f, 2.1f, 0.35f,  90f),
                Melee("ji",          "戟",     24f, 3.0f, 0.70f,  80f),
                Melee("fu",          "斧头",   30f, 2.0f, 0.80f,  90f),
                Melee("yue",         "钺",     34f, 2.1f, 0.90f, 100f),
                Melee("gou",         "钩",     15f, 2.4f, 0.40f,  70f),
                Melee("cha",         "叉",     17f, 3.0f, 0.55f,  60f),
                Melee("bian",        "鞭",     12f, 3.6f, 0.30f,  50f),
                Melee("jian_mace",   "锏",     22f, 1.9f, 0.50f,  80f),
                Melee("chui",        "锤",     32f, 1.9f, 0.85f,  90f),
                Melee("zhua",        "抓",     10f, 1.7f, 0.25f,  70f),
                Melee("tang",        "镋",     19f, 3.1f, 0.60f,  60f),
                Melee("gun_staff",   "棍",     14f, 2.8f, 0.40f, 110f),
                Melee("shuo",        "槊",     26f, 3.5f, 0.75f,  60f),
                Melee("bang",        "棒",     13f, 2.4f, 0.38f, 100f),
                Melee("guai",        "拐",     15f, 2.2f, 0.42f,  90f),
                Melee("liuxingchui", "流星锤", 28f, 4.2f, 1.00f, 120f),

                // ---- modern / brief additions ----
                new WeaponDefinition // 弓: draw & charge, then loose an arrow
                {
                    id = "gong", displayName = "弓",
                    category = WeaponCategory.Ranged, archetype = WeaponArchetype.Bow,
                    damage = 45f, range = 40f, attackInterval = 0.50f, arcAngle = 0f,
                    projectileSpeed = 32f, magazineSize = 0, reloadTime = 0f,
                    maxChargeTime = 1.0f,
                },
                new WeaponDefinition // 火枪: firearm, magazine + reload
                {
                    id = "huoqiang", displayName = "火枪",
                    category = WeaponCategory.Ranged, archetype = WeaponArchetype.Gun,
                    damage = 26f, range = 45f, attackInterval = 0.22f, arcAngle = 0f,
                    projectileSpeed = 60f, magazineSize = 12, reloadTime = 1.4f,
                    maxChargeTime = 0f,
                },
            };

            ById.Clear();
            foreach (var def in _all) ById[def.id] = def;
        }
    }
}

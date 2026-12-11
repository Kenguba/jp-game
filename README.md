# FDSGAME

3D 打怪学日语游戏（手机 / Android 优先）。在自由探索的 3D 小岛上，听发音、认假名、打对怪通关。

A 3D monster-fighting Japanese-learning game for mobile (Android first):
roam a small open island, listen to a pronunciation, and hunt the monster
carrying the correct kana.

## Locked design （已定版，不要改）

- **Engine**: Unity 2022.3 LTS (2022.3.50f1), URP (Universal Render Pipeline), C#
- **Platform**: Android first; Unity Personal (free) license
- **Genre**: 3D open-world exploration + monster fighting + Japanese learning
- **World**: ONE small explorable island (V1 scope, not a huge open world):
  a procedurally built Japanese village — houses, trees (incl. sakura),
  rocks, fences, stone lamps, dirt paths, signboards and a torii gate
- **Zones unlock by gojuon row**: あ zone open at start → clear it to open the
  か zone gate → then the さ zone gate
- **Core loop**:
  1. The game plays a kana pronunciation and shows its romaji as the quest target
  2. Monsters roam each zone carrying a kana on them
  3. The player hunts and attacks the monster with the correct kana
  4. Hitting a wrong monster costs HP and records the target kana as a mistake
  5. Clearing every kana of a row opens the next zone gate and awards stars
- **Boss**: at the far end of the island, behind the torii. The Boss fight
  uses ONLY kana the player previously got wrong (spaced repetition /
  mistake review queue, persisted across sessions). A mistake kana leaves
  the queue after two correct Boss hits
- **Controls**: virtual joystick to move (free roam), follow camera,
  tap/hold a monster to attack with the equipped weapon; WASD + number
  keys + mouse wheel work in the editor

## 框架架构 (Framework)

分层（数据 → 行为 → 控制 → 表现），全部数据驱动，能配表的不写死在代码里。

### 数据层 Data
- `KanaData`：あ/か/さ 三行 15 个假名（字形 + 罗马音 + 行号）
- `WeaponDefinition`：一把武器 = 一行数据（id、中文名、类别、原型、
  伤害、射程、攻击间隔、弧度、弹速、弹匣、装弹时间、蓄力时间）
- `WeaponCatalog`：全部 20 把武器的总表（见武器系统），加武器 = 加一行
- `BossReview`：错题队列（PlayerPrefs 持久化，Boss 答对 2 次才出队）

### 武器系统 Weapons（十八般武器 + 弓 + 火枪）
- 总表 20 把：刀、长枪（枪，古典义为矛）、剑、戟、斧头、钺、钩、叉、
  鞭、锏、锤、抓、镋、棍、槊、棒、拐、流星锤 ＋ 弓、火枪
  （长枪与火枪是两把不同的武器，id 分别为 `qiang_spear`、`huoqiang`）
- 行为只有 3 个原型类，20 把武器全是参数差异：
  - `MeleeWeapon`：弧形挥砍；长枪/戟/槊等长兵器 = 射程长、弧度窄的行
  - `BowWeapon`：按住蓄力、松手放箭，蓄力决定伤害（弓）
  - `GunWeapon`：弹匣 + 装弹（火枪，12 发 / 装弹 1.4 秒）
- 伤害统一走 `IDamageable` 接口，武器不碰具体怪物类；怪的
  `TakeDamage` 内部调用 `GameManager.ResolveHit` 做假名判定
  （打对才死，打错不掉血、怪跳一下，玩家扣 HP）
- 投射物（箭/子弹）走 `ProjectilePool` 对象池，游戏内不反复 Instantiate
- `WeaponInventory`（拥有列表）+ `WeaponController`（装备/切换/攻击路由，
  攻击输入只进当前武器）；初始武器 5 把：刀、长枪、斧头、弓、火枪
- 切换武器：手机用 HUD 的「下一个武器」按钮（武器轮盘可在此接口后替换）；
  编辑器里数字键 1-9/0 选槽、滚轮循环、R 装弹

### 环境 Environment（程序化日式小岛村庄）
- `EnvironmentBuilder` 总调度，`HouseBuilder / TreeBuilder / PropBuilder /
  SignBuilder` 分工，`EnvironmentPalette` 统一共享材质（不许每物一份材质）
- 内容：民居（墙、双坡屋顶、门、亮窗，多种变体）、树（含樱花变体）、
  岩石、栅栏、石灯笼、土路、路牌、Boss 区入口的鸟居
- 分区风味：あ区 = 村落中心（房子最密）；か区 = 林地（树密、樱花多）；
  さ区 = 岩场 + 灯笼路，通向 Boss 区
- 层级固定：`Environment/{Houses,Trees,Rocks,Fences,Lamps,Paths,Signs,Gates}`；
  房屋/树/岩石带碰撞体，玩家不能穿过
- 路牌文字即学习内容（村名/林名/岩场名 + 罗马音）；路牌与怪物标签暂用
  TextMesh（TextMeshPro 需要内置日语 SDF 字体资源，项目里还没有；
  字体落地后只改 `SignBuilder` / `Monster` 两处渲染，内容不动）

### 加载 Loading
- Boot 场景 → `Bootstrap`：显示加载屏 → 预加载武器图鉴 → 预热投射物池
  → `SceneLoader` 异步加载 World 场景（进度回调驱动加载条）
- 用 Unity 内置 `SceneManager` 异步加载；**Addressables 是计划中的下一层**
  （本轮不加包依赖：没有编辑器无法验证包解析，贸然加会让工程打不开）

### 目录结构（_Project 式，全部收在 Assets/Game 下）
```
Assets/Game/
  Scenes/            Boot.unity（加载） / World.unity（世界组装）
  Scripts/
    Core/            Bootstrap（加载流）, WorldBootstrap（世界组装）,
                     SceneLoader, GameManager, BossReview, KanaData,
                     Pronunciation
    Data/            WeaponDefinition, WeaponCatalog
    Gameplay/
      IDamageable.cs
      Player/        PlayerController, PlayerAttack（输入路由）, CameraFollow
      Weapons/       WeaponBase, MeleeWeapon, BowWeapon, GunWeapon,
                     Projectile, ProjectilePool, WeaponInventory,
                     WeaponController
      Monsters/      Monster（实现 IDamageable）, MonsterSpawner
      World/         WorldBuilder, WorldZone, ZoneGate, BossAreaTrigger,
        Environment/ EnvironmentBuilder, EnvironmentPalette, HouseBuilder,
                     TreeBuilder, PropBuilder, SignBuilder
    UI/              UIManager（HUD + 武器栏）, VirtualJoystick, LoadingScreen
    Utils/           ObjectPool
  ScriptableObjects/Weapons/  武器 SO 资产预留（当前数据源是代码目录表）
  Prefabs/           Weapons / Projectiles / Monsters（预留，当前运行时生成）
  Art/               Materials（调色板 .mat，与 EnvironmentPalette 同色）
  Audio/             预留（假名发音片段将放 Audio/Kana/）
Packages/            manifest.json (URP, TextMeshPro, uGUI)
ProjectSettings/     2022.3.50f1, Android 设置，包名 asia.jpedu.jpgame
.github/workflows/   GameCI 安卓打包 + 许可证激活文件申请
```

## Build plan (GitHub Actions / GameCI)

Builds run only on GitHub Actions — never on the control machine.

1. **Unity 许可证（当前唯一卡点）**：仓库目前没有任何 Actions secrets，
   GameCI 没有许可证就无法激活 Unity，打不了包。ken 需要先有自己的
   Unity 账号（unity.com 免费注册），之后流程是：
   运行 `Request Unity Activation File` 工作流得到 .alf → 在
   https://license.unity3d.com/manual 上传换 .ulf → 把 .ulf 全文存为
   仓库 secret `UNITY_LICENSE`。这一步之后 Muse 可全程接手。
2. 签名：默认调试签名（Unity 内置 debug keystore），**不需要任何签名
   secrets**，足够手机内测；正式发布时在手动触发里勾
   `use_release_signing` 并配 4 个 `ANDROID_KEYSTORE_*` / `ANDROID_KEYALIAS_*`
   secrets（通用钥匙 jpcard-release.jks）。
3. 手动运行 `Build Android APK`（workflow_dispatch，故意不设 push 触发，
   免得许可证就位前每次推送都白跑失败的构建）→ 下载 `jp-game-android`
   artifact → 装到手机实测。

## Status

框架第一版已齐：Boot/World 双场景（仓库内手工 YAML，含全部 .meta）、
武器系统（20 把 / 3 原型 / 对象池 / 接口伤害）、加载流、程序化村庄环境、
核心玩法循环。未做：真实发音音频、美术资源（模型/贴图/日文字体）、
HUD Canvas 排版、iOS。第一个 APK 只差上面的 Unity 许可证一步。

## 通用规范 (General conventions)

设计正本之外的通用条文，改代码时必守。

- 网盘同步冲突口径见 [文档/网盘同步.md](文档/网盘同步.md)，做网盘同步时按需加载

**共同变量与复用**
- 同一参数在两处以上使用，先立单点定义（常量类或 ScriptableObject 配置资产）再引用，禁止各处写死同一数值
- 同一数值或同一含义的值在代码中出现两次以上，一律用同一个变量名（常量类字段或 ScriptableObject 配置项）引用，禁止重复写字面量
- 创建变量须合理：命名表意、作用域默认最小，仅多处引用或确需全局共享时才用全局作用域；生命周期与持有关系清楚，禁止无谓的长生命周期持有与引用外泄，严防内存泄露；常量按常量写法定义，不写成普通变量
- 相同逻辑在两处以上出现，抽为工具类或共用组件复用，禁止复制实现
- 规格常量（尺寸、速度、时长、色值、透明度等用户不可调规格）集中一处管理（常量类／调色板类）；用户可调参数走数据层配置（数据目录表、ScriptableObject、存档配置），两层分开，常量不散进玩法代码
- 改一处规格值须全仓同值同步变更，禁止新旧值并存

**间距规范（通用）**
- 界面布局间距分元素间距（布局组件的 padding、spacing 数值）与视觉间距（眼睛看到的空隙，按可见边缘量：文字以字形底沿为准）；规范管视觉间距，元素自带留白时元素间距相应扣减使视觉间距对齐档位
- 间距只许用固定档位 4、8、12、16、24、32，按档位命名 space-4、space-8、space-12、space-16、space-24、space-32，收进常量类或 ScriptableObject 引用，不散写裸数字；触控目标最小 48、常用条高 56 属尺寸档不算间距
- 确需档位外数值属特殊间距，单独命名加 x- 前缀（如 x-space-20）并在定义处注明理由，未加 x- 的档位外数值一律违规；出处：jpcard 仓 eg/pages/ui-design-rules 的固定设计变量档位

**设计模式（通用）**
- 架构先行：动手前以顶级架构师的标准把结构想清再落代码；能用设计模式的地方优先用，不把逻辑和参数一股脑写死
- 核心代码只依赖接口、不依赖具体实现（依赖倒置）；同类行为做成可替换的策略，换实现不改调用方（策略模式）；参数走配置层与单点定义，不散写死值
- 可独立增删的功能一律插件化：本体单独成组、核心只留接口与注册一处、自带开关——关开关即回到无此功能时的行为（软脱），删本体与注册一处即彻底移除、核心零改动（硬脱）
- 确无替换、增删或多实现可能的一次性简单逻辑不强套，避免过度设计
**设计六大原则**（总原则开闭）：
- 开闭原则：对扩展开放、对修改关闭；新需求靠扩展接口/抽象热插拔，不改原有代码
- 单一职责：一个类只担一个职责、只有一个变更原因，多于一个即拆分
- 里氏替换：子类可替换父类且功能不受影响；不重写/重载破坏父类已定结构与接口
- 依赖倒转：面向接口编程，依赖抽象不依赖具体；只与具体类的上层接口交互
- 接口隔离：接口不含子类用不到却必须实现的方法；用多个隔离接口，不用一个大接口
- 迪米特法则：最少知道，只与直接朋友通信；依赖类逻辑封装内部、经公开方法提供
- 合成复用：优先合成/聚合复用，不优先继承

**分层返回规范（弹窗与浮层）**
1. 层级与冻结：界面按层叠加，底层页面为第一层，自其打开的弹窗／浮层为上层；上层打开期间，底层状态（滚动位置、抽屉开合、页面参数与内容）冻结不变，不许先关底层、先换参数
2. 返回优先级（哪里来，哪里回）：系统返回（返回手势／返回键）只作用于最顶层——先关闭最上层弹窗、落回它的来源位置，逐层回退；最上层未关完，返回不许穿透到底层，更不许整页退出
3. H5／浏览器环境：弹窗打开时同步压入一层浏览器历史，返回事件只关最顶层弹窗；用界面控件关弹窗时，同步收回对应那层历史，两种关法状态必须一致
4. 全域一致：所有弹窗、抽屉、浮层走同一机制，经通用入口打开的自动具备一致返回行为，不逐页另写一套

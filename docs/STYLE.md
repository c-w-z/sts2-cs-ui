# 风格说明

所有页面都要像同一张密教桌子上的东西。设计每个页面前，先打开参考截图，看完再动手：

- 《Cultist Simulator》：`../sts2-cs-ui-work/ref/s1.jpg`–`s12.jpg`，放大细节 `aspects.png`、`tips.png`、`verbs.png`、`cardzoom_cs.png`
- 《BOOK OF HOURS》：`boh1.jpg`–`boh12.jpg`，总览 `boh_all.png`
- 《Travelling at Night》：`tan1.jpg`–`tan10.jpg`，只参考氛围，不得使用它的美术、角色或文字

## 世界观

| 东西 | 样子 | 组件 |
| --- | --- | --- |
| 桌子 | 灰蓝绿的旧绒面：斜向的笔触、磨亮的云斑和几道划痕，没有图案，四周是同色系的深色木边，最外面一道受光的圆棱就是桌沿，外面几乎全黑；桌上的东西不压到木边 | `Backdrop.LayTable`、`table.gdshader`；一局之内的宽桌子用 `Backdrop.Widen` |
| 结局的桌面 | 从正上方看的绒面，没有边和透视，上面的东西平放，投影是硬边的，方向和别处一样，可以稍微歪一点 | `ending_ground.gdshader` |
| 墨渍 | 从角落漫进来的大团墨水，边缘像地衣；从桌面连续地渗到纸和按钮上，桌面上深，纸上只是一层淡影；结局的牌上没有墨渍 | `ending_ink.gdshader` |
| 结局的牌 | 方角的黑色塔罗牌，黑边很宽，里面一圈象牙白细线；画面干净，一直铺到细线，只有很轻的笔触，墨线粗细不匀 | `ending_print.gdshader` |
| 旧纸 | 更黄，边上一片片撕掉，折角分明，左右比上下破得多，边缘露出一圈发褐的底层；只用于结局 | `old_paper.gdshader` |
| 纸 | 象牙白，边缘有磨损，黑色粗体标题，深青色正文 | `Paper`、`tip_paper.gdshader` |
| 按钮 | 象牙白药丸形纸片，一圈古铜细线，悬停变青，外面有淡青色光晕 | `PaperButton`、`paper_button.gdshader` |
| 性相 | 黑色圆角粗边的小方块，饱和纯色底，黑色线稿图标，数字写在旁边 | `Aspects`、`aspect.gdshader` |
| 小卡 | 上半纯色套印，下半纸面写名字，长单词会缩小，缩到看不清才拆成两行（`SmallCard` 自己量，不用原版的自动缩字：它会藏掉最后一行）；黑边，拿起时有亮青色边框 | `SmallCard`、`SmallCard.MakeUpright` |
| 卡牌 | 纸面卡牌，由 `CardPatches` 统一处理，所有页面自动生效 | `CardPatches` |
| Verb 方块（平放） | 石质方块加深色圆盘，外圈是比例环；底部有一圈矮的垂直边，上面是平缓的斜面，然后是黑框和图案；图案、圆环、发光、用过的样子和下面的标签都由它管 | `LyingVerb`，角色底座直接用 `StoneBlock` |
| 石头 | 手绘的斑驳石面：受光面偏青，背光面偏深蓝，四角是圆的，斜面之间柔和过渡，没有转折线和黑色轮廓；每边最多两处又短又淡的缺口 | `rock`、`bevel`、`dents`（`table_view.gdshaderinc`） |
| 桌面上的空位 | 绒面上的浅凹坑，左上在阴影里，只有近处的边缘受光；坑底压出放在这里的东西的形状 | `SmallCard.PrintEmpty` |
| 打开东西 | 点 verb 方块，外圈闭合，里面的东西是小卡，飞出来平放在桌上等玩家选；还没用过的方块会缓慢发光 | `TreasureVerb`、`TreasureRelics` |
| Verb 方块（立着） | 正对玩家的石质方块，用于表情轮盘 | `VerbFront` |
| 性相方块上的图标 | 新图标用 `Aspects.Make`，原版图标用 `Aspects.PutOnTile`。其他 mod 的图标大小和形状都不固定，所以不要自己把图标放上方块 | `Aspects` |
| 金币 | 正面朝前的浅色硬币，上面是原版金币的记号，阴影在正下方，放在木板底上，参考密教的 Funds；所有页面都一样，买不起时是灰色 | `Coin`、`coin.gdshader` |
| 锁 | 全部是同一把：图片用 `Padlock.Print` 换掉，整张卡用 shader 里的 `padlock`；解锁时锁扣打开。不用原版的锁和锁链 | `Padlock`、`padlock.gdshader` |
| 时间线的故事 | 密教的秘史图案：没解锁时褪色，角上挂一把锁；可以翻开时是亮的；翻开后换成插画，说明框上仍是秘史图案 | `TimelineAtlas`、`Glyph.MakeTile` |
| 地点图标 | 蓝墨印在纯色圆片上。问号地点变成了战斗、商店或宝箱时，印那个东西的轮廓，问号留白 | `MapEmblems` |
| 纸上的空位 | 只有一圈细线，比东西小一点，不涂黑 | `RunJournal.PrintPotion` |
| 楼层 | 青绿色方块上的楼梯，所有页面都一样 | `FloorSign` |
| 图案 | 用距离场保存，任何大小都清晰。底座和性相上是粗墨线；小卡上是浅色的画（`Glyph.IsPale`）。黑框、底色和底纹由方块自己画 | `Glyph`（`LicensedArt`）、`VerbGlyph` |
| 选一个玩家或目标 | 用鼠标时拿着那张卡，不用箭头；愈合是一张健康小卡，可以接受的底座发出微光，选中后卡落进去，取消就回到 verb 里。用手柄时，一串光点从卡引到目标上的圆环 | `TableDrag`、`MendingCard`、`AimLine` |
| 很多小卡 | 大小不变；同一列沿着桌子的透视线对齐，所以间距按排用 `CardRows.PitchAt` 算；先盖住后一排的名字，再左右叠，每张至少露出图案；叠放的卡片用 `SmallCard.KeepsItsPlace`，拿起来时不挡住别的卡 | `CardRows` |
| 摊开的牌组 | 平放的小卡，悬停时拿起来；旁边留出档案纸的位置 | `CardSpread.Lay` |
| 从几样里选一样，从很多牌里选 | 用原版的立牌布局，桌子和左侧小卡变暗 | `FarSide.Darken` |
| 商品小卡 | 立着的小卡 | `WareCard` |
| 窗口 | 近黑色面板，细青色边，标题淡青色，文字灰青色；角上挂一个性相方块，背景有淡淡的星盘 | `VerbWindow`、`verb_window.gdshader`；简单的面板用 `Backdrop.MakePanel` |
| 控件 | 勾选框、滑块、滚动条、翻页器、下拉框，自动生效；黑色数值槽是 `PaperWidgets.Slot` | `PaperWidgets` |
| 列表后面的窗口 | 深色窗口，标题栏放标签页 | `SettingsWindow.MakeWindow` |
| 书架和陈列柜的墙 | 正对玩家的花纹墙，跟内容一起滚动；用于百科全书一类的长页面 | `CatalogueWall` |
| 文字按钮 | 把原版的文字按钮印成药丸，长文字自动缩小 | `HangingPill`（`MenuPills.cs`） |
| 图标按钮 | 纸质药丸上的墨色箭头、眼睛等 | `paper_glyph.gdshader`（`PaperGlyph`） |
| 夹子 | 把图标别在纸上的钢制回形针 | `Paper.MakeClip` |
| 黑色小牌 | 写数字的圆角黑牌 | `Skin.Plate` |

## 颜色

- 桌布 `#1f4346` 左右，夜色 `#09161d`，墨色 `Skin.Ink`，象牙白 `#f6f0de`，古铜 `#a88c5c`
- 发光只有一种：淡青色 `GLOW`（shader）和 `NCardHighlight.playableColor`（拿起的卡牌）
- 套印色饱和而平，不用渐变。卡牌插画用画面的主色：`CardPatches.PrintColor`，游戏自带卡图的颜色预先算好存在 `art/card_colors.txt`，其他图片在运行时测量
- 卡牌上一条信息对应一个位置：牌脚色带是牌池（`VisualCardPool`），纸面是稀有度，黑纸是诅咒，灰纸是状态，插画只用画面自己的颜色，类型写在色带上
- 卡牌纸面的颜色表示稀有度，中间有一道从左上到右下的斜亮带，边缘颜色更深；普通牌是象牙白
- 图标的底色取图标本身的主色：`MainColor.Of`。能量也一样，用能量图标的颜色，不用角色的颜色；角色的颜色用在底座、牌脚这些代表角色的地方。图集里的图标要读回整张图集，每个约需 10 到 50 毫秒，只在画面切换时量
- 警告和删除：`Paper.Warning`
- 底纹见下面的“底纹”，不要给所有东西都加短线
- 不用原版的金色标题、青灰色石板、红色缎带

## 底纹

密教的小卡和底座是两种画法，不要混用。所有底纹都在 `Ground` 里，由 `ground_print`（`table_view.gdshaderinc`）画，方块、小卡、底座和奖励行共用。

底座（verb）和性相是**粗墨线画在纯色上**：

| 底纹 | 样子 | 用在 |
| --- | --- | --- |
| `Plain` | 只有纯色 | 角色、楼层、勾选框等本身已经很清楚的东西 |
| `Circle` | 一个墨线圆圈 | 准则（钥、心）、增益、规则、徽章 |
| `Rays` | 角落里的几道短线 | verb，以及 verb 窗口角上的方块 |
| `ManyRays` | 密集的短线 | 攻击和减益 |

小卡是**浅色的画印在同色系的浅纹上**，没有黑色短线：

| 底纹 | 样子 | 左右明暗 | 用在 |
| --- | --- | --- | --- |
| `Pulse` | 只有同心圆 | 右半边略深 | 健康 |
| `Reason` | 同心圆的变体，和密教的理智一样：最里面一圈穿过两个小圆圈，右下有四条向外伸的刻线，中间两条长 | 右半边略深 | 每个角色都有的能量 |
| `Passion` | `Reason` 整个转 180°，和密教的激情一样，刻线在左上 | 右半边略深 | 其他能量：辉星、mod 的第二能量 |
| `ReasonSpent`、`PassionSpent` | 上面两种的虚线版，没有刻线，和密教里用掉的理智、激情一样 | 右半边略深 | 数量是 0 的能量 |
| `Planks` | 斜的宽木板，有缝和很淡的木纹；密教的实物都放在木板上 | 没有 | 遗物、金币 |
| `Bands` | 斜的反光带，像玻璃 | 没有 | 药水 |
| `Sunburst` | 从中心放射的宽色块 | 没有 | 其他奖励 |

能量的图标保留原色（`energy_icon.gdshader`），不像其他图标那样印成单色，大小不超过最里面的圆环；数量是 0 时只剩细虚线的外形，卡片颜色不变。

`Sealed` 是还没解锁的东西：深色的牌背，中间一圈刻度和一把锁，不管原来是什么颜色。

一个东西既有小卡又有方块时，方块用小卡的底纹，例如历史记录里的遗物和药水。

## 文字

- 纸上：标题 `Paper.PrintTitle`，正文 `Paper.PrintText`；原版的彩色关键字会自动变成深色
- 深色底上：标题 `#9fdfe2`，正文 `#8fbcc4`，数字 `Aspects.NumberColor`，描边 `Skin.Ink`
- 粗体统一用 `ApplyLocaleFontSubstitution(FontType.Bold, …)`，中文会变成思源宋体
- 文字不得溢出、重叠或小到看不清。长标题、长描述、大数字都要试

## 说明框

- 说明框的位置由原版和其他 mod 决定，`BaseLib` 和 `RitsuLib` 也沿用原版的做法。`TipStack` 在同一帧的最后统一整理，不要在各个页面里另外处理
- 一列放得下就留在原处；放不下时用小一号的字，分成高度均匀、上端对齐的几列，放到不遮住说明对象的一侧
- 旁边带卡牌时，卡牌也不能出屏幕、盖住文字或说明对象
- 贴着屏幕下沿的东西，说明放在上面：`TipPlace.Above`

## 立体感

- 桌上的东西共用一个视角：`TableView` 和 `table_view.gdshaderinc`。平放的控件用 `TableView.Lying` 压扁，再用 `TableView.Lay` 放平：里面的一切，包括其他 mod 画的卡面，会作为一整张图按透视变形，不用改它们的 shader。误差不到一个像素的小东西由 `Lay` 自己跳过。自己计算每个点位置的 shader 用 `on_plane`、`to_screen`
- 只有一盏灯，在左上方，所有影子都落向右下。影子的方向、深浅和虚实只在 `table_view.gdshaderinc` 里定：shader 用 `from_lamp` 移动自己的轮廓，再用 `cast_shadow` 画出来，只需要给出东西有多高：`FIXED`（按钮、手柄）、`LAID`（平放的牌和纸）、`RAISED`（窗口和拿起来的东西），石块用自己的高度。卡片的大小不影响影子，用 `card_lift`。`StyleBoxFlat` 用 `Backdrop.CastShadow`。不要在别处写影子的数字
- 桌子可以左右移动（`TablePan`）。放在桌上的东西按所在的行加上 `TableView.PanAt(row)`；角落里的控件不动
- 抬头看原画时桌子整体下移 `TableView.Drop`（`LookingUp`）；桌上的东西照原来的行计算位置，最后再加上它
- 印在纸上或地图上的东西是平的：没有投影、立体边和高光，墨色用深蓝 `#18264a`，线条粗细略有不匀（`map_emblem.gdshader`）
- 地图在远端桌沿是弯折下去的（`SHEET_BEND`）：内容跟着压缩，纸面和上面印的东西一起转暗（`bend_shade`），超出 `SHEET_TOP` 的部分直接裁掉，不要淡出；印在地图上的小图案用 `bend_shift` 跟着弯
- 一局之内的前后顺序只由 `Layers` 决定，从后到前：`Table`（桌子、角色、房间，以及躺在桌上的一切）、`Windows`（格子窗口和里面的牌、能量）、`Effects`（特效、数字、效果名称）、`Screens`（手牌、地图和所有页面）、`Falling`（正在落回桌上或进牌堆）、`Held`（拿起来的东西）、`Tips`（词条纸、刚得到的东西）
  - 桌上的东西分散在很多原版容器里，所以用 `Layers.Put` 直接放到某一层，不看父节点；还给原版时用 `Layers.Return`。不要自己写 `ZIndex` 数字
  - 地图打开时它就是桌面上的纸，躺着的小卡跟着移到它前面（`Layers.Lying`）
  - Godot 按节点顺序找鼠标下面的东西，不看 `ZIndex`；页面盖住桌子时要用 `FarSide.Cover` 让后面的小卡不接收鼠标
- 同一页里的遮挡用节点顺序或 `ShowBehindParent`，不用 `ZIndex`
- 没有战斗的房间用 `RoomTable.Lay` 铺桌子，桌沿和战斗、地图一样高，这样滑动和换场景时对得上。不要把原版的房间背景和立绘放到桌边，画风对不上
- 正对玩家的页面不垫桌子，背景要和内容在同一个平面、一起移动。时间线用星图（`star_chart.gdshader`），参考 `boh3.jpg`、`boh9.jpg`
- 立着的东西（正在阅读的纸、窗口里的列表、拿起的卡牌）正对玩家，不倾斜
- 一个东西要么平放要么立着，不做中间形状的过渡，那样看起来像变形
- 需要阅读的长文字一律立着；卡牌列表平放，悬停时拿起来
- 一局之内始终是同一张桌子，布局见 [PLAN.md](PLAN.md) 的“一张桌子”

## 动画

- 沿用原版的 Tween 和节奏，只换外观
- 拿起是立刻的，放下是慢慢落回去
- 牌和小卡从 verb 方块里出来，或者被吸进去
- 小卡像挂在弹簧上（`SmallCard`）：移动时稍微过头再停下，拿起和落到别的东西上时弹一下。不要给小卡另写 `Lerp`
- 桌上的东西不会凭空出现，也不从鼠标出来：从一件东西里平躺着升起来，被拿起，沿弧线飞过去，落在或落进另一件东西（`FlyingCard`）

## 代码

- 只改外观，不改玩法。原版节点、点击、手柄焦点、快捷键、说明框都要保留
- 用 Harmony patch。需要在原版 `_Ready` 之前换好的东西用 Prefix，其余用 Postfix。私有字段用 `____name` 注入
- `src/` 按用途分文件夹，命名空间都是 `CsUi`：
  - `Common/`：纸、按钮、性相方块、小卡、窗口、配色等共用组件
  - `Table/`：视角、桌子的滑动、摊开的牌、桌上的金币、药水、遗物和状态
  - `Cards/`：卡面、手牌、出牌、选牌和查看牌的页面
  - `Combat/`：镜头、角色底座、牌堆、能量、血条
  - `Map/`：长地图
  - `Rooms/`：商店、休息处、宝箱、事件、奖励
  - `Menus/`：主菜单、设置、弹窗、角色选择
  - `Records/`：时间线、解锁、结局、每日挑战等记录页面
- 每个页面一个文件，它的 shader 用 `Skin.LoadShader("name")` 在自己的类里加载。文件名就是里面主要的类名；一个文件管几件不相关的事时就拆开
- 图形由 `shaders/` 里的 shader 绘制，`Skin.BlankSquare` 之类的空白贴图只是载体
- Weather Factory 的 Sixth History Community Licence 列出的图片可以使用，也可以改编成适合的样子：放进 `art/`，由 `LicensedArt` 加载。小图标不直接使用，先描成距离场，不带原图的黑框和短线。清单以授权网页底部的图库为准（`licensed/gallery.txt`），打包下载的 `licensed/set` 不全。清单以外的图片一律不用。使用时必须保留主菜单上的 logo 和声明
- 一个方法上叠多个 `[HarmonyPatch]` 时只有最后一个生效，要 patch 多个方法就用 `TargetMethods`
- 原版很短的方法可能被内联，patch 不会执行；要在调用它的方法里处理
- 改变 `NCardGrid` 的大小会让它重新创建牌，手柄焦点会丢失
- 卡面的贴图和材质会被原版和其他 mod 反复设回去（`RitsuLib` 在每次 `UpdatePortrait`、`ReloadOverlay` 之后），要在 `CardPatches.PrintPaper` 里设置，并且排在它们后面（`AfterOthers`）
- 接其他 mod 的功能时用反射，没装就什么都不做，接口对不上就保留它自己的样子（`ModResources`）
- 平放物品下面的标签对准物品最靠近玩家的那条边的正中，不是物品中心的正下方，否则越靠屏幕两侧看起来越歪。verb 用 `LyingVerb.Hang`，角色底座用 `StoneBlock.Front`，其他物品用 `TableView.Towards` 或 `ShearAt` 算
- `TableView.Shear` 只能得到平行的两边，只用于文字和小牌子；看得出边缘的东西都用 `TableView.Lay`
- `TableView.Lay` 把控件变成 canvas group，Godot 不能在 group 里再画 group。原版卡牌的插画本来就是一个 group，所以平放时由 `CardPatches.CutPicture` 拆开，Ancient 版式的圆角改用 `ancient_cut.gdshader` 裁
- shader 的 uniform 不能和 `table_view.gdshaderinc` 里函数的参数同名，否则编译失败
- 拉丁和西里尔字母用 `Lettering` 换上的 Philosopher，也就是密教的字体；波兰文、中文等用游戏自带的字体。游戏的文字是距离场，字体里几乎重合的点会画坏，换字体前先用 `kit/clean_font.py` 清理
- 上下几排东西对齐到同一列：同一列的倾斜度相同，错开会显得杂乱
- 位置从画面大小算，不要写死 1920×1080：画面在 1680×1260（4:3）到 2580×1080（21:9）之间，更宽的屏幕两边是黑边
- 其他 mod 的东西不能假设齐全：图片可能载入失败（`MainColor.Of` 接受 null），两种状态可能共用一张图，自己生成的场景里子节点不能用 `%名字` 互相查找，要从场景的根节点找
- 卡牌样式是玩家的选项（`CardStyles`）：三种都要好看。画卡牌的代码不要假设是纸面，用 `CardPatches` 的 `LayoutOf`；换样式时 `CardStyles.Set` 会重画所有已经在场上的牌
- mod 自己的设置存在游戏提供的 `ModStorage` 里，设置行参考 `CardStyleRow`。不要新增 Godot 节点类，原版的 `NPaginator` 可以直接用
- 设置里的行可能是其他 mod 后来加的，也不一定用原版的设置按钮；`SettingsWindow.PrintRows` 会等它们加完再处理
- 能被选中的宠物都站在底座上（`CreatureBases`），所以各种召唤物不需要单独适配；会飞的 Wuppy 除外
- 每帧不分配内存、不重复设置没有变化的 shader 参数
- `_Ready` 里 `IsNodeReady()` 已经是 true；`Label` 不会小于文字，换大小前先清空文字；`Control` 改 scale 会让 `TableView.Shear` 和 `Lay` 失效，要在之后重新施加
- 注释只写代码看不出来的原因，不写改动历史

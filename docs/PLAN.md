# 开发计划

风格见 [STYLE.md](STYLE.md)。状态：`完成`、`进行中`、`待做`。

## 共用部分

| 内容 | 状态 | 文件 |
| --- | --- | --- |
| 战斗画面 | 完成 | `CameraPatches`、`TablePatch`、`CreatureBases`、`CardSlots`、`HandOnTable`、`PileBlocks`、`CardTravel`、`FarSide` 等 |
| 说明框 | 完成 | `PaperTips`、`TipStack` |
| 药水菜单 | 完成 | `PotionMenu` |
| 前进、返回、确认、跳过按钮 | 完成 | `PaperButton` |
| 背景、面板、立着的小卡 | 完成 | `Backdrop`、`SmallCard.MakeUpright` |

## 一张桌子

从进入一局到结束，画面始终是同一张桌子，只换中间的东西。桌子比画面宽：左半边是正在发生的事，右半边是这一局的档案。

| 位置 | 东西 |
| --- | --- |
| 左侧 | 遗物、药水、金币，战斗时沿远端桌沿铺开；角色底座，圆环是血量 |
| 中间，会更换 | 地图、敌人、商品、宝箱、牌组 |
| 右侧 | 图例和说明纸、一叠牌组、卷起的地图；房间、楼层和首领的图标放在卷起的地图上，指着或点它们等于指着或点地图；modifier 排在地图左边 |
| 画面以外的右边 | 这一局的档案：摊开的牌组，旁边的纸上是血量、金币、药水、全部遗物和每一层的日志 |
| 远端桌沿后面 | 看不清的房间。房间里的人不露面，商人只伸手过来 |
| 屏幕右上角 | 设置，下面是计时器和“游戏已保存” |
| 角色的血量牌旁边 | Ascension、Dread 或 Blitz 的图标，以及“成就已锁定”的小锁 |
| 远端桌沿中间 | Blitz 模式自己的小地图 |

- 没有顶栏。原版节点只移动位置，不删除，说明框、快捷键和其他 mod 加的东西继续有效
- 桌沿离屏幕上边很近，只在一局之外的页面里，以及抬头看原画时才低一些（`Backdrop.Widen`、`LookingUp`）。Ascension 的火焰跟着角色底座的血量牌（`TableThings`）
- 滑动：桌子只停在左半边或右半边。在空白处往左一划就滑到牌组，往右一划就滑回来，不跟手。所有东西按各自的深度移动，角落里的设置和计时器不动
- 只有查看牌组时桌子才滑到右边的档案，关闭后滑回来；中间的东西留在原处
- 多人时，档案的纸上有每个玩家的头像，点谁就换成谁的牌组、遗物和日志；点左侧的队友名牌也会打开他的档案（`Dossier`）
- 换场景（战斗结束、进入房间）：把中间的东西扫走，再摆上新的
- 滚动：长地图和长桌布都放平，拉动时两端从桌沿垂下去
- 查看牌组时牌全部平放，只显示插画、牌名和费用，悬停才拿起来看全文
- 抽牌堆、弃牌堆、消耗堆，以及所有要玩家选的页面，战斗内外都一样（卡牌奖励、三选一、卡包、遗物，以及升级、移除、变化、附魔等从很多牌里选）：立着悬浮在画面中间，桌子不滑动，后面的东西只变暗
- Ancient 和水晶球保留全屏原画，像是从桌边抬头看：画面下沿只露出一条远端桌面，角色、金币、药水、遗物、地图和牌组都在上面；打开地图、牌组或遗物堆时低头，桌子升回原位（`LookingUp`）
- 帝王蟹趴在远端桌沿上，钳子占住左右两边，所以这一战整个画面比原版高一截（`TablePatch.CrabLift`），小卡在底座和手牌之间接着能量排成一排（`EnergyCards.PlaceAt`），地图和牌组在右钳前面
- 一局结束时离开那张斜的桌子，换成正俯视的平桌面（`ending_ground.gdshader`），盖住原来的一切：左边是微微歪着的黑边塔罗牌，右边是旧纸，两个按钮在纸的下面（`EndingPage`）
- modifier 在结局牌、档案和历史记录里都显示成一排性相方块，悬停看说明（`RunRules`）。原版把它们存进了历史记录，但从不显示
- 事件的插画、故事纸和选项是一页，立在桌子前面，正对玩家；角色站在页面左边，第一排小卡沿远端桌沿铺开，放不下的只排在角色上方（`EventPage`）。假商人和商店一样摆在桌上（`FakeMerchantTable`）。主菜单、设置、弹窗不放在桌上

| 步骤 | 状态 |
| --- | --- |
| 地图、战斗、查看牌堆 | 完成 |
| 商店和假商人（`ShopTable`、`FakeMerchantTable`、`RoomTable`） | 完成 |
| 休息处（`RestTable`），宝箱房的“钥”方块（`TreasureTable`、`TreasureVerb`）：金币在打开时自动飞到左上角，遗物平放在桌上等玩家选 | 完成 |
| 奖励、选牌（`CardSpread`），三选一（`FarSide.Darken`） | 完成 |
| 手牌小卡上的类型图案，地图上的角色棋子（`MapPawn`） | 完成 |
| 角色立绘站在底座上（`PlayerToken`）：看地图、在房间里时在左下，开战时滑到战斗位置（`PlayerEntrance`）；回血时健康小卡从刚才按下的东西里升起来，飞到角色头顶再落进去（`FlyingCard`）。多人联机时只有底座和头像，位置留给队友列表 | 完成 |
| 每种能量一张印着数量的小卡；拖牌时窗口按费用展开格子，写着所需数量的小卡自动滑进去，取消就滑回来（`EnergyCards`） | 完成 |
| `RitsuLib` 的自定义资源也是能量小卡，排在能量和星星后面，一样滑进窗口付费；牌上的费用排在星星下面（`ModResources`） | 完成 |
| 金币、药水、遗物的排版（`FarSide`、`CardRows`）：金币单独占第一列，三种小卡大小和间距相同，同列对齐；药水先换行，三排都放不下才叠放；遗物大小不变，放不下时叠放，再多就收成一摞（`RelicPile`） | 完成 |
| 金币小卡的动画（`GoldCard`）：获得时从刚才按下的东西（`LastClick`）里升起来，一张张落到金币上；花掉时从金币飞进那件东西 | 完成 |
| 右半边是这一局的档案（`CardSpread`、`Dossier`） | 完成 |

## 页面

所有页面都已完成。`scenes/` 是游戏里的场景，代码在 `src/`。

| 页面 | 场景（`scenes/`） | 代码 |
| --- | --- | --- |
| 地图、act 标题 | `screens/map`、`ui/*map_point`、`ui/act_banner` | `Map/` |
| 顶栏 | `ui/top_bar*` | `Table/StatusBar`、`Table/TableThings` |
| 奖励、选牌、查看牌堆和遗物 | `screens/rewards_screen`、`rewards`、`screens/card_selection`、`screens/card_pile_screen`、`screens/deck_view_screen`、`screens/simple_cards_view_screen`、`screens/inspect_*`、`screens/choose_a_relic_selection_screen` | `Rooms/RewardRows`、`Cards/CardTables`、`Cards/InspectSheets`、`Table/CardSpread` |
| 商店、休息处、宝箱 | `rooms/*merchant*`、`merchant`、`rest_site`、`rooms/treasure_room`、`rooms/chest` | `Rooms/Shop*`、`Rooms/Merchant*`、`Rooms/Rest*`、`Rooms/Treasure*` |
| 事件、Ancient、水晶球 | `events`、`rooms/event_room` | `Rooms/Event*`、`Rooms/AncientPage`、`Rooms/CrystalSphere` |
| 主菜单、存档、暂停菜单、更新说明 | `screens/main_menu*`、`screens/singleplayer_submenu`、`screens/multiplayer*`、`screens/pause_menu`、`screens/profiles`、`screens/patch_notes_screen` | `Menus/Menu*`、`Menus/ProfileCards`、`Menus/PauseWindow`、`Menus/PatchNotesSheet` |
| 设置、模组页面、弹窗、通用控件 | `screens/settings_*`、`screens/modding`、`ui/*popup*`、`ui/*dropdown*` | `Menus/SettingsWindow`、`Menus/ModdingWindow`、`Menus/PopupSheets`、`Common/PaperWidgets` |
| 角色选择、自定模式、每日挑战 | `screens/character_select_screen`、`screens/char_select`、`screens/ascension_panel`、`screens/custom_run`、`screens/daily_run` | `Menus/LegacySheet`、`Menus/CharacterCards`、`Menus/AscensionWindow`、`Menus/CustomRunTable`、`Records/DailyLedger` |
| 百科全书 | `screens/compendium_submenu`、`screens/card_library`、`screens/relic_collection`、`screens/potion_lab`、`screens/bestiary`、`screens/stats_screen`、`screens/run_history_screen` | `Records/`、`Common/SortPills` |
| 结局、时间线、解锁 | `screens/game_over_screen`、`timeline_screen` | `Records/EndingPage`、`Records/EndingBelongings`、`Records/TimelineAtlas`、`Records/EpochPage`、`Records/UnlockPages` |
| Blitz、Dread、反馈、制作人员名单、加入好友、教程 | `screens/blitz`、`screens/dread`、`screens/feedback_screen`、`screens/credits_screen`、`screens/join_friend_submenu`、`ftue` | `Records/BlitzSheet`、`Records/DreadLedger`、`Records/TutorialSheets`、`Menus/FeedbackLetter`、`Menus/CreditsLedger`、`Menus/FriendLedger` |
| 多人联机 | `screens/multiplayer_load_game_screen`、`screens/remote_*`，以及队友列表、等待和断线提示、表情轮盘 | `Table/PlayerPlates`、`Table/ReactionDial`、`Menus/ConnectionNotices`、`Menus/LobbyRoster`、`Menus/PlayerLedger` |

## 待做

- 玩家自由摆放桌上的卡牌和底座
- Workshop 上架，用户想先修完 bug 再上传，上传前要他确认：
  - 材料在 `../sts2-cs-ui-work/workshop/CultistSimulatorUI`，用 Mega Crit 的 `sts2-mod-uploader` 上传，图片都要小于 1 MB
  - 封面要有 Sixth History logo，非官方声明写在说明里；说明还要列出改编了哪些素材，`LicensedArt` 加了新图案就要补上
  - 上传前重新编译 `content/`，重拍 `previews/` 和封面：现在这些图里的金币、健康、能量和底纹是旧的
- 可以整理的重复代码：立着的小卡，以及深色底上的文字颜色

## 没有验证过

- 真实连线的多人联机。只检查过放进假队友时的画面
- 带着玩家的全部 mod 由人玩完整的一局。`Whole_Run` 用调试命令走过每种房间，战斗是直接判胜的
- 真实显示器上的其他分辨率。4:3、16:10、16:9 和 21:9 只在测试里改变窗口大小检查过所有页面；32:9 时游戏把画面限制在 2580×1080，两侧留黑

## 已知问题

- 测试直接退出引擎时，最后一步偶尔崩溃，发生在所有检查和存档之后，原因未明。`Whole_Run` 用游戏自己的退出流程，跑过的几次都没有崩溃。`kit/helpers.py` 会把当时的日志留成 `kit/runs/<名字>/crash_*.log`
- 游戏启动时偶尔会全屏但画面整体上移，关掉本 mod 也会发生；本 mod 不碰窗口。推测和启动时切到别的窗口有关，没有复现过
- `STS2_Things`（3747607944）载入第二幕音乐时偶尔让引擎崩溃，调用栈里没有这个 mod

## 协作方式

- 用户在游戏里试玩并给反馈。改动检查通过、提交之后就安装到游戏，安装前确认游戏没有在运行
- 只提交到本地，push 和上架要先问用户
- 新页面设计前先看 `ref/` 的参考截图，凭印象画的东西会被退回
- 用 subagent 时每次最多 3 个，避免用尽额度：2 个 Opus 做版面和桌面设计，1 个 `openai-codex/gpt-6.3-astra:medium` 做图片处理和零碎页面。每个都要隔离（`isolated: true`），各自只改自己的文件，说明书是 `kit/BRIEF.md`

## 测试环境

位于仓库旁边的 `../sts2-cs-ui-work`（`D:/GitHub/sts2-cs-ui-work`）。里面有反编译的游戏代码，不能放进仓库，也没有别的备份。它在独立的存档目录里运行真实的游戏代码，不碰玩家存档。

```sh
cd D:/GitHub/sts2-cs-ui-work/kit
bash new.sh <名字> <仓库路径>       # 建立自己的一份，编辑其中的 Area.cs
bash run.sh <名字> "room=Shop" 90   # 编译 mod 和测试，运行并列出结果
uv run regress.py --compat          # 编译一次，跑所有页面和卡面 mod 兼容检查，约 35 分钟
```

游戏按每帧 1/60 秒推进，但以最快速度渲染，单组检查约 30 秒；测帧率时加 `REALTIME=1`。`kit/helpers.py` 供 eval 使用：`many((名字, 参数), …)` 只编译一次并行运行，`shared()` 跑改动共用代码后需要的几组，约 3 分钟。整套回归的输出很长，会被工具截断，要按 `BAD` 过滤，确认每一组都有结果。
截图会一直留在 `kit/runs/<名字>` 里，看之前先确认修改时间，否则看到的可能是很久以前的画面。
同一份 `kit/runs/<名字>` 不能同时运行两次，日志会混在一起。
任何一组都可以加 `card=Picture` 或 `card=Vanilla` 换卡牌样式。
一个 Godot 约占 2 GB 内存。`run.sh` 和 `compat.sh` 会先等一个空位（`kit/slot.sh`），全机同时最多 2 个，所有 agent 共用；内存充足时可以用 `GODOTS=3` 放宽。

| 参数 | 打开的画面 |
| --- | --- |
| `menu=1` | 主菜单 |
| `room=Unassigned` | 地图 |
| `room=Shop`、`RestSite`、`Treasure` | 对应的房间 |
| `room=Event event=<类名>` | 事件，例如 `Neow` |
| `enc=<遭遇战类名>` | 战斗 |
| `mods=<Workshop 编号>,…` | 用游戏自己的 `ModManager` 载入真实的 mod，依赖的 mod 也要列出；用 `kit/template` 新建的都支持 |
| `char=<角色>` | `Ironclad`、`Silent`、`Defect`、`Necrobinder`、`Regent`、`Fool` |

| `kit/runs/` | 检查 |
| --- | --- |
| `main`、`mainb`（同一份代码，供并行） | 战斗；`lay=1` 小卡排版，`energy=1` 能量，`base=1` 对准底座，`gold=1` 金币，`char=Defect pick=9` 战斗中选牌，`room=Unassigned walk=1` 立绘、入场和地图的返回按钮 |
| `table`、`tableb` | 滑动和摊开的牌：`enc=…` 或 `room=Unassigned cards=70` |
| `pad`、`padb` | 只用手柄：战斗、奖励、商店、休息处、地图和查看牌组 |
| `MainMenu` | `part=many` 增加按钮，再加 `ritsu=1` 用 `RitsuLib` 真正的滚动代码；`room=Unassigned part=run` 继续游戏 |
| `CharacterSelect` | `strips=both` 用 `BaseLib` 和 `RitsuLib` 真正的滚动框；`only=select locked=2` 没解锁的角色，`only=unlock` 解锁动画 |
| `Settings` | `only=things mods=3747602295,3747607944` 其他 mod 加的设置行；`only=style` 卡牌样式的选项，加 `card=keep` 沿用上次保存的值 |
| `CompendiumRecords`、`CompendiumCards` | 统计、历史记录、怪物图鉴；卡牌、遗物、药水，`do=locked` 没解锁的卡牌 |
| `Fixes` | `part=lay` 药水栏很多时的排版和列对齐，`part=scroll` 战斗中选牌时滚动，`part=layers` 窗口、特效、遗物、地图的前后顺序，`part=bar asc=10 rules=5` 桌上的图标，`part=moves` 回血、买东西和获得金币的动画，`part=corner` 桌角的图标、保存提示和返回按钮（`mode=Dread`、`mode=Blitz`、`locked=1`），`part=faces` 卡面在大小版面之间切换（`from=Jinxi mods=3747602295,3848530421`），`part=file` 这一局的档案和战斗中的牌堆（`many=1` 加三个队友），`part=mods mods=3747602295,3857879766` 其他 mod 的卡面，`enc=KaiserCrabBoss part=crab` 帝王蟹战（`players=4`、`view=1680x1260`） |
| `Endings`、`EndingPages` | `enc=…` 或 `room=Event event=Neow`，加 `part=lost`、`part=won`；`EndingPages` 检查结算纸的第二页，`relics=60 cards=80` 改数量，`daily=1` 每日挑战，`rules=7` modifier |
| `AncientsOnTable` | `room=Event`，`part=ancients`、`sphere`、`hands`、`pad`，`only=<类名>`、`relics=25`、`slots=4`、`view=1680x1260` |
| `ModCompat` | 真实 mod 的兼容：`char=PwieCharacter part=summons mods=3747602295,3810224534,3827203819` 召唤物，`part=minions mods=3747602295,3747595039` MinionLib 的站位，`room=RestSite part=rest` 休息处，`part=tips` 很多很长的说明，`menu=1 part=select` 角色选择，`part=pets` 原版宠物，`part=names` 各语言的长名字，`part=faces` 历史记录的头像；`menu=1 part=signs` 地点图标和原版并排，`menu=1 part=health` 各种底纹、金币和能量的样张 |
| `Resources` | RitsuLib 的自定义资源：`char=HornetModCharacter part=silk card=HornetSilkBladeDash cost=4 mods=3747602295,3747589529`；`part=colors` 并排显示每个角色的角色颜色和能量颜色 |
| `Depth` | `menu=1 part=shaders` 编译全部 shader；`room=Unassigned part=deck`、`enc=NibbitsNormal part=hand` 平放的全图卡面（`mods=3737335127,3747602295,3862259160`），`room=Shop part=shop`、`menu=1 part=menu` 阴影和首页；`from=own` 换成角色自己的牌，加 `switch=1` 在一局之中切换卡牌样式，`tag=` 改截图的名字 |
| `Perf` | 帧时间、CPU、GPU 和 draw call：`enc=NibbitsNormal part=fight`、`room=Shop part=shop`、`room=Unassigned part=map`、`part=deck`，参数加 `nomod` 量原版。一次只运行一个 |
| `Covers` | 没有调试文字的宣传图：`room=Unassigned part=cover view=1728x1260 lang=eng scroll=1800 names=<遗物类名,…>` 是封面的底图 |
| `Whole_Run` | 带全部 mod 走完整一局：在它的文件夹里运行 `bash check.sh <角色>`，每个角色约 2 分钟 |
| `Res_All` | 各种分辨率的所有页面：`menu=1`、`room=Unassigned part=rooms`、`enc=NibbitsNormal part=fight`、`part=rewards`、`enc=KaiserCrabBoss part=crab`，`view=1680x1260,1728x1080,2580x1080` 改画面大小 |
| `FakeMerchant` | `room=Event event=FakeMerchant`，`part=shop`、`foul`、`pad`、`after`、`words` |
| `Events` | `only=<类名,…>` 指定事件，`pages=1` 点进下一页，`lang=deu` 换语言，`relics=25`、`view=1680x1260` 检查拥挤和窄屏，`more=1` 扣血、牌组、地图和从事件开战 |
| 其他 | 参数见 `kit/regress.py` |

| 其他工具和资料 | 用途 |
| --- | --- |
| `kit/look.py`、`kit/pck.py` | 显示精简后的游戏代码和场景；列出和取出游戏文件 |
| `kit/ColorsArea.cs` | 导出 `art/card_colors.txt`，游戏更新卡图后重新运行 |
| `glyphs/trace*.py`、`kit/runs/MapArt/chart2.py` | 把授权的小图标描成距离场，新图案照 `trace_secret.py` 写；生成长地图 |
| `src/` | 反编译的游戏代码，不能放进仓库 |
| `libs/` | `BaseLib` v3.4.10、`RitsuLib` 0.6.26 的源码 |
| `mods_src/` | 反编译的其他 mod，例如 `Eroder`（侵蚀者）、`Pwie`（噗伊）、`Jinxi`（今汐）、`ThingsImpl`（尖塔：琐事）、`MinionLib` |
| `licensed/gallery.txt`、`licensed/web/` | 授权网页图库的完整清单，以及从网页下载的图；`licensed/set/` 是打包下载的一份，缺少健康等图 |
| `ref/` | 参考截图 |

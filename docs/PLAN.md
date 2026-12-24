# 开发计划

风格见 [STYLE.md](STYLE.md)。状态：`完成`、`进行中`、`暂停`、`待做`。

## 共用部分

| 内容 | 状态 | 文件 |
| --- | --- | --- |
| 战斗画面 | 完成 | `CameraPatches`、`TablePatch`、`CreatureBases`、`CardSlots`、`HandOnTable`、`PileBlocks`、`CardTravel`、`FarSide` 等 |
| 说明框 | 完成 | `PaperTips` |
| 药水菜单 | 完成 | `PotionMenu` |
| 前进、返回、确认、跳过按钮 | 完成 | `PaperButton` |
| 背景、面板、立着的小卡 | 完成 | `Backdrop`、`SmallCard.MakeUpright` |

## 一张桌子

从进入一局到结束，画面始终是同一张桌子，只换中间的东西。桌子比画面宽，右半边用来摊开牌。版面由主会话制作。

| 位置 | 东西 |
| --- | --- |
| 左侧，始终不动 | 遗物、药水、金币；角色底座，圆环是血量 |
| 中间，会更换 | 地图、敌人、商品、宝箱、牌组 |
| 右侧 | 图例和说明纸、卷起的地图、一叠牌组 |
| 画面以外的右边 | 摊开的牌组、抽牌堆、弃牌堆 |
| 远端桌沿后面 | 看不清的房间。房间里的人不露面，商人只伸手过来 |
| 屏幕角落 | 设置、计时器 |

- 没有顶栏。原版节点只移动位置，不删除，说明框、快捷键和其他 mod 加的东西继续有效
- 滑动：桌子只停在左半边或右半边。在空白处往左一划就滑到牌组，往右一划就滑回来，不跟手。所有东西按各自的深度移动，角落里的设置和计时器不动
- 查看牌组、抽牌堆、弃牌堆，以及所有选牌的页面：桌子滑到右边的牌，关闭后滑回来；中间的东西留在原处
- 换场景（战斗结束、进入房间）：把中间的东西扫走，再摆上新的
- 滚动：长地图和长桌布都放平，拉动时两端从桌沿垂下去
- 选牌和看牌时全部平放，只显示插画、牌名和费用，悬停才拿起来看全文
- 事件的文字是拿在手里的纸，正对玩家。主菜单、设置、弹窗不放在桌上

| 步骤 | 状态 |
| --- | --- |
| 地图、战斗、查看牌堆 | 完成 |
| 商店（`ShopTable`、`RoomTable`） | 完成 |
| 休息处（`RestTable`）、宝箱（`TreasureTable`） | 完成 |
| 奖励、选牌（`CardSpread`、`CardOffer`） | 完成 |
| 手牌小卡上的类型图案，地图上的角色棋子（`MapPawn`） | 完成 |

## 页面

每个区域由一个 subagent 在隔离副本里完成，每次最多派 3 个，避免用尽额度：2 个 Opus 做版面和桌面设计，1 个 `openai-codex/gpt-6.3-astra:medium` 做图片处理和大量零碎页面。改动合并、检查并提交之后，状态才改为“完成”。“独占组件”只能由该区域修改，其他区域等它合并后自然生效。

| 区域 | 状态 | 场景（`scenes/`） | 独占组件 |
| --- | --- | --- | --- |
| MapTopBar | 完成 | `screens/map`、`ui/*map_point`、`ui/act_banner`、`ui/top_bar*` | 顶栏、地图点、`NActBanner` |
| RewardsCards | 完成 | `screens/rewards_screen`、`rewards`、`screens/card_selection`、`screens/card_pile_screen`、`screens/deck_view_screen`、`screens/simple_cards_view_screen`、`screens/inspect_*`、`screens/choose_a_relic_selection_screen` | `NCommonBanner` |
| Rooms | 完成 | `rooms/*merchant*`、`merchant`、`rest_site`、`rooms/treasure_room`、`rooms/chest` | 商店、休息处、宝箱 |
| Events | 完成 | `events`、`rooms/event_room` | 事件选项、Ancient 对话 |
| MainMenu | 完成 | `screens/main_menu*`、`screens/singleplayer_submenu`、`screens/multiplayer*`、`screens/pause_menu`、`pause_menu`、`screens/profiles`、`screens/patch_notes_screen` | 主菜单、`submenu_button_short`、暂停菜单 |
| Settings | 完成 | `screens/settings_*`、`screens/modding`、`ui/*popup*`、`ui/*dropdown*` | `NTickbox`、下拉框、滑块、滚动条、翻页器、弹窗 |
| CharacterSelect | 完成 | `screens/character_select_screen`、`screens/char_select`、`screens/ascension_panel`、`screens/custom_run`、`screens/daily_run` | 角色按钮、进阶面板 |
| CompendiumCards | 暂停 | `screens/compendium_submenu`、`screens/card_library`、`screens/relic_collection`、`screens/potion_lab` | `NCardViewSortButton`、`NSearchBar` |
| CompendiumRecords | 暂停 | `screens/bestiary`、`screens/stats_screen`、`screens/run_history_screen` | 统计条目、历史条目 |
| MapArt | 完成 | `screens/map` 的底图 | `MapChart` |
| Endings | 完成 | `screens/game_over_screen`、`timeline_screen`（含解锁画面） | 时间线格子、分数条目 |
| Extras | 完成 | `screens/blitz`、`screens/dread`、`screens/feedback_screen`、`screens/credits_screen`、`screens/join_friend_submenu`、`screens/multiplayer_load_game_screen`、`screens/remote_*`、`ftue` 教程 | 教程纸片 |
| Multiplayer | 完成 | 只在多人联机出现的界面：玩家状态列表、超时和等待的遮罩、表情轮盘；Blitz 选人页 | 玩家名牌 |

### 接续暂停的区域

未完成的文件在 `%TEMP%/sts2-cs-ui-work/paused/<区域>`，只取下面列出的文件，其余是主仓库已有文件的旧副本。
派工时让 subagent 先把这些文件复制到自己的副本，再读 `kit/BRIEF.md`；测试脚本在 `kit/runs/<区域>/Area.cs`。

| 区域 | 已有文件 | 剩余 |
| --- | --- | --- |
| CompendiumCards | `CompendiumEntries`、`CollectionShelves`、`CatalogueTile`、`CardLibraryWindow`，shader `catalogue_*`、`unseen_print` | 检查全部页面，测量打开时间 |
| CompendiumRecords | `BestiaryTable`、`RecordParts`、`StatsLedger` | 检查图鉴和统计，制作历史记录页面 |

CompendiumCards 和 CompendiumRecords 等房间都搬上桌之后再接续，届时决定要不要放在桌上。

## 之后

- 待做：帝王蟹战的专用布局；玩家自由摆放桌上的卡牌和底座
- 待做：手柄、多人联机、与其他 mod 同时运行的检查
- 待做：Workshop 上架（封面和说明要有 Sixth History logo 与非官方声明，并写明改编了哪些素材；上传前要用户确认）

## 测试环境

位于 `%TEMP%/sts2-cs-ui-work/kit`，在独立的存档目录里运行真实的游戏代码，不碰玩家存档。

```sh
bash "$TEMP/sts2-cs-ui-work/kit/new.sh" <名字> <仓库路径>       # 建立自己的一份，编辑其中的 Area.cs
bash "$TEMP/sts2-cs-ui-work/kit/run.sh" <名字> "room=Shop" 90   # 编译 mod 和测试，运行并列出结果
```

游戏按每帧 1/60 秒推进，但以最快速度渲染，单组检查约 30 秒；测帧率时加 `REALTIME=1`。`kit/helpers.py` 供 eval 使用：`many((名字, 参数), …)` 只编译一次并行运行，`shared()` 跑完改动共用代码后需要的整套回归，约 3 分半。

| 参数 | 打开的画面 |
| --- | --- |
| `menu=1` | 主菜单 |
| `room=Unassigned` | 地图 |
| `room=Shop`、`RestSite`、`Treasure` | 对应的房间 |
| `room=Event event=<类名>` | 事件，例如 `Neow` |
| `enc=<遭遇战类名>` | 战斗 |
| `char=<角色>` | `Ironclad`、`Silent`、`Defect`、`Necrobinder`、`Regent`、`Fool` |

`uv run regress.py --compat`（在 `kit/`）编译一次并跑所有页面的检查。战斗的完整检查在 `kit/runs/main`，大桌面的检查在 `kit/runs/table`（`enc=…` 或 `room=Unassigned cards=70`）。`kit/ColorsArea.cs` 导出 `art/card_colors.txt`，游戏更新卡图后重新运行。`glyphs/trace.py` 把授权的小图标描成距离场，`kit/runs/MapArt/chart.py` 生成长地图。`kit/look.py` 显示精简后的游戏代码和场景，`kit/pck.py` 列出和取出游戏文件，`src/` 是反编译的游戏代码，`licensed/` 是授权素材的完整清单。
同一份 `kit/runs/<名字>` 不能同时运行两次，日志会混在一起。
卡面 mod 兼容检查是 `kit/compat.sh`，其中“all patches applied”写死了旧数量，会显示 FAIL。

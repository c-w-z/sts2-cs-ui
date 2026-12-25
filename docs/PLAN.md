# 开发计划

风格见 [STYLE.md](STYLE.md)。状态：`完成`、`进行中`、`待做`。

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
| 左侧 | 遗物、药水、金币，战斗时沿远端桌沿铺开；角色底座，圆环是血量 |
| 中间，会更换 | 地图、敌人、商品、宝箱、牌组 |
| 右侧 | 图例和说明纸、卷起的地图、一叠牌组 |
| 画面以外的右边 | 摊开的牌组、抽牌堆、弃牌堆 |
| 远端桌沿后面 | 看不清的房间。房间里的人不露面，商人只伸手过来 |
| 屏幕角落 | 设置、计时器 |

- 没有顶栏。原版节点只移动位置，不删除，说明框、快捷键和其他 mod 加的东西继续有效
- 滑动：桌子只停在左半边或右半边。在空白处往左一划就滑到牌组，往右一划就滑回来，不跟手。所有东西按各自的深度移动，角落里的设置和计时器不动
- 查看牌组、抽牌堆、弃牌堆，以及战斗以外从很多牌里选的页面：桌子滑到右边的牌，关闭后滑回来；中间的东西留在原处
- 换场景（战斗结束、进入房间）：把中间的东西扫走，再摆上新的
- 滚动：长地图和长桌布都放平，拉动时两端从桌沿垂下去
- 战斗以外从很多牌里选、看牌组时全部平放，只显示插画、牌名和费用，悬停才拿起来看全文
- 从几样东西里挑一样（卡牌奖励、选牌、卡包、遗物），以及战斗中的所有选牌：立着悬浮在画面中间，桌子不滑动，后面的东西只变暗
- 事件的文字是拿在手里的纸，正对玩家。主菜单、设置、弹窗不放在桌上

| 步骤 | 状态 |
| --- | --- |
| 地图、战斗、查看牌堆 | 完成 |
| 商店（`ShopTable`、`RoomTable`） | 完成 |
| 休息处（`RestTable`）、宝箱（`TreasureTable`） | 完成 |
| 奖励、选牌（`CardSpread`），三选一（`FarSide.Darken`） | 完成 |
| 手牌小卡上的类型图案，地图上的角色棋子（`MapPawn`） | 完成 |
| 角色立绘站在底座上（`PlayerToken`）：看地图、在房间里时在左下，开战时滑到战斗位置（`PlayerEntrance`）；回血时健康小卡从点击的地方出来，被底座吸走（`FlyingCard`）。多人联机时只有底座和头像，位置留给队友列表 | 完成 |
| 每种能量一张印着数量的小卡；拖牌时窗口按费用展开格子，写着所需数量的小卡自动滑进去，取消就滑回来（`EnergyCards`） | 完成 |
| `RitsuLib` 的自定义资源也做成能量小卡 | 待做 |
| 金币、药水、遗物的排版（`FarSide`、`CardRows`）：大小不变，放不下时叠放，再多就收成一摞（`RelicPile`） | 完成 |
| 获得和花掉金币时的小卡动画（`GoldCard`） | 完成 |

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
| CompendiumCards | 完成 | `screens/compendium_submenu`、`screens/card_library`、`screens/relic_collection`、`screens/potion_lab` | `NCardViewSortButton`、`NSearchBar` |
| CompendiumRecords | 完成 | `screens/bestiary`、`screens/stats_screen`、`screens/run_history_screen` | 统计条目、历史条目 |
| MapArt | 完成 | `screens/map` 的底图 | `MapChart` |
| Endings | 完成 | `screens/game_over_screen`、`timeline_screen`（含解锁画面） | 时间线格子、分数条目 |
| Extras | 完成 | `screens/blitz`、`screens/dread`、`screens/feedback_screen`、`screens/credits_screen`、`screens/join_friend_submenu`、`screens/multiplayer_load_game_screen`、`screens/remote_*`、`ftue` 教程 | 教程纸片 |
| Multiplayer | 完成 | 只在多人联机出现的界面：玩家状态列表、超时和等待的遮罩、表情轮盘；Blitz 选人页 | 玩家名牌 |

## 之后

- 待做：帝王蟹战的专用布局；玩家自由摆放桌上的卡牌和底座
- 待做：真实连线的多人联机、与玩家常用的其他 mod 同时运行的检查。手柄检查在 `kit/PadArea.cs`，覆盖战斗、奖励、商店、休息处、地图和查看牌组
- 已知：测试在退出进程的最后一步偶尔崩溃（约 1/50），发生在所有检查和存档之后，原因未明；`kit/helpers.py` 会把当时的日志留成 `crash_*.log`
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

`uv run regress.py --compat`（在 `kit/`）编译一次并跑所有页面的检查。战斗的完整检查在 `kit/runs/main`（另有 `lay=1` 小卡排版、`energy=1` 能量、`gold=1` 金币、`room=Unassigned walk=1` 立绘、入场和地图的返回按钮、`char=Defect pick=9` 战斗中选牌），大桌面的检查在 `kit/runs/table`（`enc=…` 或 `room=Unassigned cards=70`）。`kit/ColorsArea.cs` 导出 `art/card_colors.txt`，游戏更新卡图后重新运行。`glyphs/trace.py` 把授权的小图标描成距离场，`kit/runs/MapArt/chart.py` 生成长地图。`kit/look.py` 显示精简后的游戏代码和场景，`kit/pck.py` 列出和取出游戏文件，`src/` 是反编译的游戏代码，`licensed/` 是授权素材的完整清单。
同一份 `kit/runs/<名字>` 不能同时运行两次，日志会混在一起。
卡面 mod 兼容检查是 `kit/compat.sh`，其中“all patches applied”写死了旧数量，会显示 FAIL。

# 开发计划

风格见 [STYLE.md](STYLE.md)。状态：`完成`、`进行中`、`待做`。

## 共用部分

| 内容 | 状态 | 文件 |
| --- | --- | --- |
| 战斗画面 | 完成 | `CombatPatches`、`CreatureBases`、`CardSlots`、`HandOnTable`、`PileBlocks`、`CardTravel`、`FarSide` 等 |
| 说明框 | 完成 | `PaperTips` |
| 药水菜单 | 完成 | `PotionMenu` |
| 前进、返回、确认、跳过按钮 | 完成 | `PaperButton` |
| 背景、面板、立着的小卡 | 完成 | `Backdrop`、`SmallCard.MakeUpright` |

## 页面

每个区域由一个 subagent 在隔离副本里完成，按表格顺序每次派 3 个，避免用尽额度。改动合并、检查并提交之后，状态才改为“完成”。“独占组件”只能由该区域修改，其他区域等它合并后自然生效。

| 区域 | 状态 | 场景（`scenes/`） | 独占组件 |
| --- | --- | --- | --- |
| MapTopBar | 完成 | `screens/map`、`ui/*map_point`、`ui/act_banner`、`ui/top_bar*` | 顶栏、地图点、`NActBanner` |
| RewardsCards | 完成 | `screens/rewards_screen`、`rewards`、`screens/card_selection`、`screens/card_pile_screen`、`screens/deck_view_screen`、`screens/simple_cards_view_screen`、`screens/inspect_*`、`screens/choose_a_relic_selection_screen` | `NCommonBanner` |
| Rooms | 完成 | `rooms/*merchant*`、`merchant`、`rest_site`、`rooms/treasure_room`、`rooms/chest` | 商店、休息处、宝箱 |
| Events | 完成 | `events`、`rooms/event_room` | 事件选项、Ancient 对话 |
| MainMenu | 完成 | `screens/main_menu*`、`screens/singleplayer_submenu`、`screens/multiplayer*`、`screens/pause_menu`、`pause_menu`、`screens/profiles`、`screens/patch_notes_screen` | 主菜单、`submenu_button_short`、暂停菜单 |
| Settings | 完成 | `screens/settings_*`、`screens/modding`、`ui/*popup*`、`ui/*dropdown*` | `NTickbox`、下拉框、滑块、滚动条、翻页器、弹窗 |
| CharacterSelect | 完成 | `screens/character_select_screen`、`screens/char_select`、`screens/ascension_panel`、`screens/custom_run`、`screens/daily_run` | 角色按钮、进阶面板 |
| CompendiumCards | 进行中 | `screens/compendium_submenu`、`screens/card_library`、`screens/relic_collection`、`screens/potion_lab` | `NCardViewSortButton`、`NSearchBar` |
| CompendiumRecords | 进行中 | `screens/bestiary`、`screens/stats_screen`、`screens/run_history_screen` | 统计条目、历史条目 |
| Endings | 进行中 | `screens/game_over_screen`、`timeline_screen`（含解锁画面） | 时间线格子、分数条目 |
| Extras | 待做 | `screens/blitz`、`screens/dread`、`screens/feedback_screen`、`screens/credits_screen`、`screens/join_friend_submenu`、`screens/multiplayer_load_game_screen`、`screens/remote_*`、多人联机专用的界面、`ftue` 教程 | 教程纸片、玩家名牌 |

## 之后

- 待做：帝王蟹战的专用布局；玩家自由摆放桌上的卡牌和底座
- 待做：手柄、多人联机、与其他 mod 同时运行的检查
- 待做：Workshop 上架（需要 Weather Factory 的 Sixth History logo 和说明；上传前要用户确认）

## 测试环境

位于 `%TEMP%/sts2-cs-ui-work/kit`，在独立的存档目录里运行真实的游戏代码，不碰玩家存档。

```sh
bash "$TEMP/sts2-cs-ui-work/kit/new.sh" <名字> <仓库路径>       # 建立自己的一份，编辑其中的 Area.cs
bash "$TEMP/sts2-cs-ui-work/kit/run.sh" <名字> "room=Shop" 90   # 编译 mod 和测试，运行并列出结果
```

| 参数 | 打开的画面 |
| --- | --- |
| `menu=1` | 主菜单 |
| `room=Unassigned` | 地图 |
| `room=Shop`、`RestSite`、`Treasure` | 对应的房间 |
| `room=Event event=<类名>` | 事件，例如 `Neow` |
| `enc=<遭遇战类名>` | 战斗 |
| `char=<角色>` | `Ironclad`、`Silent`、`Defect`、`Necrobinder`、`Regent`、`Fool` |

战斗的完整检查在 `kit/runs/main`。`kit/look.py` 显示精简后的游戏代码和场景，`kit/pck.py` 列出和取出游戏文件，`src/` 是反编译的游戏代码。
同一份 `kit/runs/<名字>` 不能同时运行两次，日志会混在一起。
卡面 mod 兼容检查是 `kit/compat.sh`，其中“all patches applied”写死了旧数量，会显示 FAIL。

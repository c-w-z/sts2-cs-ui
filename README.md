# Sixth History UI

《Slay the Spire 2》的密教模拟器风格战斗界面。纯外观 mod，不影响联机。

目前替换的部分：

- 战斗背景：地面换成青绿色桌子，桌面刻有古铜色星盘，角色和敌人站在桌上；桌子后面是压暗的原版场景
- 卡牌：上半是纯色套印插画，颜色对应卡牌类型；下半是纸面，底部的渐变色对应稀有度；费用是黑色小牌（Ancient 牌保持原版）
- 手牌：整张平放在桌上，悬停的牌会拿起来放大
- 角色与敌人：站在桌上的石质 verb 方块上，方块颜色对应角色，敌人是骨白色；被选为目标时方块边缘亮起；相邻的底座会自动缩小，避免重叠
- 血量：方块下黑色圆盘的外圈，从正前方开始顺时针显示剩余血量，黑色小牌写着数字；保留中毒、灾厄预告和掉血动画，有格挡时外面多一圈蓝色
- 出牌（鼠标）：把攻击牌拖到敌人身上，它的头顶会展开一个倾斜的窗口（敌人太高时开在侧面），松手即打出；对自己使用的牌往上拖、松手，会进入角色旁边的窗口；群体牌在桌子中央结算
- 能量：桌上的 verb 方块，圆环上每颗光珠代表 1 点能量
- End Turn：象牙白纸质按钮

Kaiser Crab 首领战保留原版背景，也没有角色底座，因为首领本身画在背景里。

## 与其他 mod 同时使用

- 只替换插画的卡面 mod：新插画同样会套上纯色套印效果
- 全图卡面 mod：被它替换的牌保持该 mod 的样子，使用原版排版
- ArkUI 等同类界面 mod：请勿同时启用

## 构建

需要 .NET SDK 9 或以上。游戏不在 `D:\SteamLibrary` 时，加上 `-p:Sts2Path="<游戏目录>"`。

```sh
dotnet build -c Release              # 只编译
dotnet build -c Release -t:Install   # 编译并复制到游戏的 mods/CsUi
```

所有图形都由 `shaders/` 里的 shader 绘制，编译时嵌入 DLL，不需要 PCK。
桌上所有东西共用一个视角，参数在 `shaders/table_view.gdshaderinc` 和 `src/TableView.cs` 里各有一份，修改时要保持一致。

## 版权

本项目是独立的同人作品，与 Weather Factory Ltd 和 Mega Crit 无关，也未获其认可。
项目不包含《Cultist Simulator》的美术素材。若要加入，只能使用
[Sixth History Community Licence](https://weatherfactory.biz/sixth-history-community-licence/)
列出的素材，并附上 Sixth History logo。

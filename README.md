# Sixth History UI

《Slay the Spire 2》的密教模拟器风格战斗界面。纯外观 mod，不影响联机。

目前替换的部分：

- 战斗背景：上半部统一色调，下半部为桌面
- 牌框：底色对应卡牌类型，边线对应稀有度，插画改为套色效果（Ancient 牌保持原版）
- 能量：verb 方块，圆环显示剩余能量
- End Turn 按钮

Kaiser Crab 首领战保留原版背景，因为首领本身画在背景里。

请勿与 ArkUI 等同类界面 mod 同时启用。

## 构建

需要 .NET SDK 9 或以上。游戏不在 `D:\SteamLibrary` 时，加上 `-p:Sts2Path="<游戏目录>"`。

```sh
dotnet build -c Release              # 只编译
dotnet build -c Release -t:Install   # 编译并复制到游戏的 mods/CsUi
```

所有图形都由 `shaders/` 里的 shader 绘制，编译时嵌入 DLL，不需要 PCK。

## 版权

本项目是独立的同人作品，与 Weather Factory Ltd 和 Mega Crit 无关，也未获其认可。
项目不包含《Cultist Simulator》的美术素材。若要加入，只能使用
[Sixth History Community Licence](https://weatherfactory.biz/sixth-history-community-licence/)
列出的素材，并附上 Sixth History logo。

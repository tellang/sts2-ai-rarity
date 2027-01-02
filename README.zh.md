# AI 稀有度

[한국어](README.ko.md) | [English](README.md) | [简体中文](README.zh.md)

这个模组让 AI 越常选的牌看起来越稀有。同一张牌到了不同的幕，评级也会变化。遗物会加上评级颜色的描边。本模组不替换卡图，可以和你正在用的卡图模组一起使用。

**[在创意工坊订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3867713608)**

![使用前、AI 选取率、使用后](workshop/previews/02-compare.jpg)

## 分幕评级

![随幕变化的卡牌评级](docs/acts-zhs.gif)

AI 在每一幕的选牌都不一样。重振精神的选取率从第一幕的 4% 升到第三幕的 52%，无情猛攻则从 77% 降到 21%。进入下一幕后，卡牌外观也会随之变化。480 张角色卡牌中，有 282 张的评级会随幕变化。

## 卡牌升级

![升级后变成 S 的卡牌](docs/upgrade.gif)

如果一张牌升级后达到 S，边框会消失，卡图铺满整张牌。在第二幕，恶魔形态从 A 升到 S，缓冲从 B 升到 S。在火堆选牌时，可以并排看到升级前后的样子。

![火堆升级画面](docs/smith.gif)

## 制作初衷

有个 AI 在进阶10的胜率是 92%，选牌却和玩家很不一样。岩石铠甲的选取率，玩家是 19%，AI 是 81%。精准正好相反，玩家 37%，AI 只有 1%。

我想知道 AI 看重哪些牌，但每次选牌都去查数据太麻烦，所以把 AI 的选取率做成了卡牌的稀有度外观。

## 评级一览

![S 到 F 的卡牌外观](docs/tiers.jpg)

| 评级 | AI 选取率 | 卡牌外观 |
| --- | --- | --- |
| S | 70% 及以上 | 无边框全图，彩虹闪光 |
| A | 50% 及以上 | 金色卡名，金色闪光 |
| B | 30% 及以上 | 紫色卡名，淡淡的闪光 |
| C | 15% 及以上 | 保持原样 |
| D | 5% 及以上 | 像旧照片一样泛黄 |
| F | 低于 5% | 黑白，边缘磨损 |

奖励、商店、牌组、手牌和图鉴里都会显示。

## 兼容卡图模组

如果其他模组换了卡图，效果会直接加在换好的卡图上。本页截图用的都是原版卡图。其他模组已经做成全图的卡牌，会保留原来的布局。

已测试可同时使用：[Skin Changer](https://steamcommunity.com/sharedfiles/filedetails/?id=3787302680)、[SilentCardAnimerRework](https://steamcommunity.com/sharedfiles/filedetails/?id=3747583717)、[IroncladFemPortraits](https://steamcommunity.com/sharedfiles/filedetails/?id=3779055290)、[RegentFemPortraits](https://steamcommunity.com/sharedfiles/filedetails/?id=3747751411)、[NecrobinderCardPortraits](https://steamcommunity.com/sharedfiles/filedetails/?id=3749627968)、[Mechaneko Defect card art](https://steamcommunity.com/sharedfiles/filedetails/?id=3857096269)

## 调整 S 级卡图位置

![调整卡图位置的画面](docs/adjust-zhs.gif)

S 级卡牌会截取卡图中间的部分来铺满卡面。如果人物被截掉，请在卡牌放大界面点击“调整卡图”。拖动可以移动卡图，滚轮或滑块最多放大到 2 倍。每张牌的位置单独保存，点击“还原”即可清除。

## 数据来源

![升级前后的评级](docs/upgrade-tiers.jpg)

- 使用的 AI：[SpireNet v2.2](https://github.com/YuuLuo/spirenet)（作者 YuuLuo）
- 对局：进阶10，每个角色 1,000 局，数据来自 [AI决策学习](https://github.com/zyf072/Spire2_AIAdvisor)（作者 zyf072）
- 选取率：卡牌奖励中出现该牌时，AI 选它的比例
- 分幕：三幕的选取率分别统计。不在对局中时，图鉴显示整局的选取率
- 升级：玩家在火堆优先升级的牌，升级后评级提高一到两级
- 无色牌：使用另一个 AI [AlphaDefect](https://github.com/hmty-CHEN/AlphaDefect-Public)（作者 hmty-CHEN）的选取率

玩家数据是 [Spire Codex](https://spire-codex.com) 的进阶10统计。

## 遗物

![遗物评级颜色](workshop/previews/05-relics.jpg)

AI 几乎会拿走所有出现的遗物，选取率分不出高低，所以大部分遗物使用 Spire Codex 的玩家数据。先古遗物是多选一，使用 AlphaDefect 的选取率。如果当前角色的遗物数据不足，则使用其他角色的评级。D 级遗物会泛黄，F 级遗物会变成黑白。初始遗物没有评级。

## 设置

![设置界面](docs/settings-zhs.jpg)

在游戏设置里打开“模组配置 (BaseLib)”。卡牌和遗物可以分别关闭，全图卡面、闪卡、褪色和动态效果也可以单独开关。设置界面支持简体中文、英文和韩文。

## 注意事项

- 评级是大量对局的平均结果，不会根据你当前的牌组推荐卡牌。
- 其他模组添加的卡牌，以及出现不到 50 次的卡牌，会保持原样。
- 只改变外观，不改动卡牌数值和游戏规则。

## 安装

在创意工坊订阅 [AI 稀有度](https://steamcommunity.com/sharedfiles/filedetails/?id=3867713608)和 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127)。

- 游戏 0.115.0 或更高版本（目前为 public-beta 测试版）
- BaseLib 3.4.10 或更高版本

### 手动安装

无法使用创意工坊时，可以下载文件安装。

1. 从 [Releases](https://github.com/tellang/sts2-ai-rarity/releases/latest) 下载 zip 文件并解压。
2. 关闭游戏，把 `AiTier` 文件夹复制到游戏的 `mods` 文件夹。Windows 上也可以运行 `install.bat` 自动完成（提示为韩文）。
3. 如果没有 BaseLib，请一并安装。

以后改用创意工坊订阅时，请先删除 `mods/AiTier`。

## 编译

需要 .NET 9 SDK、游戏本体和 BaseLib。在 `src/local.props` 里填写游戏 DLL 和 `BaseLib.dll` 所在的文件夹。

```xml
<Project>
  <PropertyGroup>
    <GameData>C:\Steam\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64</GameData>
    <BaseLib>C:\Steam\steamapps\workshop\content\2868840\3737335127</BaseLib>
  </PropertyGroup>
</Project>
```

```
dotnet build src -c Release
```

## 更新评级表

下载 [AlphaDefect-Public](https://github.com/hmty-CHEN/AlphaDefect-Public) 后运行下面的命令，会重新生成 `src/tiers.json`。

```
python3 tools/make_tiers.py <AlphaDefect-Public 文件夹>
```

## 反馈与 PR

请在 [Issues](https://github.com/tellang/sts2-ai-rarity/issues) 里写明游戏版本和其他模组，并附上截图。欢迎提交 PR。

## 许可证

代码使用 [MIT 许可证](LICENSE)。数据来源和许可证见 [THIRD_PARTY.txt](THIRD_PARTY.txt)。《杀戮尖塔 2》归 Mega Crit 所有，本模组与 Mega Crit 无关。

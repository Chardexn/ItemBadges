原版游戏里，葡萄、酵母、水、成品酒、枪械、金属锭、化学品和压块物品的外观接近，品质与纯度藏在标签、悬停说明或鉴定结果里，仓库和货架一多就很难一眼分清。

本模组在物品格子一角直接叠加品质角标（色块 / 像素数字 / 箭头），方便快速分辨与整理；物品旋转后仍会贴到离设定方向最近的实际占用格，单格物品的角标会自动缩小以减少遮挡。只改显示层，不修改游戏数值、配方或价格公式。

适配游戏：1.0.0 / 1.0.1（各覆盖该补丁全部热修复）

## 怎么用

1. 订阅后启动游戏，在「模组」里启用，然后重启一次。
2. 无需额外道具，进入存档后符合条件的物品会自动显示角标（默认在右下角，默认「标签与真实」模式：标签与实际一致时显示单角标，不同时默认双角分别显示并用浅/深边框区分；支持切换交替显示、框内 / 分隔或按住快捷键切换）。
3. 需工具检查的物品，工具放在手上、店里、工具箱格子或走私者暗格内都会被识别（也可在设置中开启「未持有物品需先扫描」，商人/顾客等未持有物品扫描或检查前仅隐藏真实品质）：

- **葡萄 / 酿酒果实**（需**放大镜**）：显示对酒分的贡献。发霉 -1、欠熟/过熟 +0、正常 +1、小颗 +2。兼容《酿酒拓展》果实、巨大果与果浆（果浆随此开关；按档位取四颗均分，按评分显示总分）
- **酵母**（不需工具）：默认酿酒值一律 +1，颜色区分普通 / 超级 / 可循环（紫）/ 非法（红）；可切换为发酵天数。兼容《酿酒拓展》反应器酵母
- **水**（仅含水容器）：默认按水品质（基础水 +0，纯水 +2，沟渠 -3）；可切换按酿酒值 W（纯水与优质 +1，沟渠 -3）。标签纯度不需工具；真实纯度需 AquaScan、未用试纸或成分光谱仪
- **酒**（不需工具）：覆盖酿造中与成品酒（含《酿酒拓展》配方酒）。默认按档位，自酿（2 分）为 +0、琼浆（6 分）为 +3，更高分同色并继续加数字；也可改按评分原值。假酒显示紫色 x
- **枪械**（不需工具）：只标枪械与电击枪，冷兵器不标。差 -2 / 一般 -1 / 良好 +0 / 极佳 +1 / 新品 +2。成色跟「纯度显示」
- **金属锭**（不需工具）：以平均（Fair）为 +0。极低 -2 / 低 -1 / 平均 +0 / 高 +1 / 极高 +2 / 完美 +3。跟「纯度显示」读标签或真实纯度
- **化学品**：以街头标准为 +0。淀粉 -3 / 垃圾 -2 / 掺假 -1 / 街头 +0 / 近制药 +1 / 制药 +2 / 实验室 +3。标签纯度不需工具；真实纯度需成分光谱仪
- **压块物品**（不需工具）：废料压块机、零件收纳盒、电线卷线器产出的六种压块物品，角标数字显示已装数量（1–20，满载 20），颜色与箭头按数量分 7 档

默认配色为「黑红灰白黄蓝绿」，7 色正中（白）为 +0。

## 设置

主菜单 → 模组 → 齿轮（选项全文见 README）：

- 外观：默认数字、黑红灰白黄蓝绿、右下；纯度显示默认「标签与真实」
- 差异展示：默认双角分别显示（可选交替显示 / 框内 / 分隔 / 按住按键切换，按键默认 Alt，默认展示真实品质）
- 未持有物品需先扫描：默认关
- 品质对照：默认关
- 各类显示：默认开
- 酵母数值：默认酿酒值；水质：按水品质；酒：按档位

## 卸载

在模组菜单里停用并重启即可。纯显示层模组，不写存档数据，不影响存档和已有物品。

## 反馈

遇到报错、显示错位或有改进建议，请附带游戏版本、模组版本（当前 v1.15）、你的操作、截图以及一段 `Player.log`：

- 创意工坊评论（本页）
- GitHub Issues：[Chardexn/ItemBadges](https://github.com/Chardexn/ItemBadges/issues)

源码：[Chardexn/ItemBadges](https://github.com/Chardexn/ItemBadges)

## 更新历史

**v1.15**
- 修复用水桶接水管时明显卡顿
- 优化移动检测工具、试纸或往含工具的储物空间放东西时反复全量扫描导致的卡顿

**v1.14**
- 差异展示默认改为双角分别显示
- 「按住按键切换」可设置平时显示真实还是标签
- 设置页感叹号提示加宽并支持换行

**v1.13**
- 新增压块物品数量角标：废料压块机、零件收纳盒、电线卷线器产出的六种压块物品显示已装数量（1–20），颜色按数量分 7 档；可在设置中单独关闭
- 修复水经水桶倒入、再放入净水器净化后双标签退化为仅显示标注标签的问题（扫描状态会跨倒水与水质更新保留；净水完成后刷新的是容器角标）
- 适配游戏 1.0.1

**v1.12**
- 修复系统语言与游戏内语言不同时（如日区系统选中文），水质分析仪与成分光谱仪的成分列表显示为系统语言的问题（改在进存档后再应用涉液补丁，避免切语言前触发 Liquid 静态初始化）
- 仅持有成分光谱仪（无 AquaScan）时也可显示水的真实品质
- 新增「未持有物品需先扫描」选项：商人/顾客等尚未持有的物品在扫描或检查前隐藏真实品质（标签纯度、酵母、酒照常显示），扫描或买下后自动显示
- 纯度显示新增「标签与真实」并设为默认：标签与实际不同时支持交替显示、双角分别显示、框内 / 分隔、按住自定义按键切换（默认 Alt），并以浅/深边框区分标签与真实

**v1.11**
- 修复中文环境下导致上层囤水者等买家不识别纯水、优质水的问题（改从水瓶精灵、净水操作与标签 UI 入口刷新角标，不再于加载早期触碰 WaterFeatureHelper 静态初始化）

**v1.10**
- 读档后葡萄等需工具的角标会自动出现，不必再挪动物品栏
- 水质鉴定并匹配标签后，角标立即刷新

**v1.9**
- 兼容《酿酒拓展》果实、巨大果、原浆、配方酒与反应器酵母
- 酒分重标定：自酿 0 / 琼浆 +3，支持切换评分原值；酵母支持切换发酵天数
- 新增枪械五档成色；设置面板按种类分块且支持折叠品质对照
- 角标自动贴近实际占用格角落（避免落入枪械等物品包围盒缺口），单格物品缩小显示

**v1.8**
- 新增成品酒、金属锭与化学品角标，支持标签纯度 / 真实纯度切换
- 新增箭头样式、三种 7 色配色、设置页实时色带预览与工具箱 / 走私者暗格工具扫描

**v1.0**
- 首次发布：在葡萄、酵母与水瓶角落显示色块或数字品质角标

---

In the vanilla game, berries, yeast, water, wine, guns, ingots, chemicals, and compacted items look nearly identical while their quality or purity sits inside labels or inspection tooltips. This mod draws a compact corner badge (swatch, pixel number, or arrow) directly on each item cell. Badges snap to the nearest occupied cell on irregular shapes like guns and shrink on 1x1 items. Display-only: it never alters game stats, recipes, or prices.

Game versions: 1.0.0 / 1.0.1

## How to use

1. Subscribe, enable the mod, then restart the game.
2. Badges appear automatically once in a save (default bottom right, Label & real mode: shows a single badge when label matches real, or split corners with light/dark borders when they differ; also supports alternate, slash label/real, or hold-key swap). Tools held in hand, in storage, in toolbox slots, or in the smuggler bay all count:

- **Berries & Brewing Expansion fruit / pulp** (requires **magnifier**): wine-score contribution (-1 mold, +0 under/overripe, +1 normal, +2 small; pulp averages 4 berries in Grade mode or shows sum in Score mode)
- **Yeast** (no tool): +1 wine score by default with colors for normal / super / reusable (purple) / illegal (red), or switch to ferment days
- **Water** (filled containers): water grade (+0 base, +2 pure, -3 gutterflow) or brewing W. Label needs no tool; real needs AquaScan, an unused test strip, or the composition spectrometer
- **Wine** (no tool): fermenting and finished (incl. Brewing Expansion recipe wines). Grade mode sets homemade (2) = +0 and vintage (6) = +3; counterfeit is purple x
- **Guns** (no tool): firearms and stun guns only (melee excluded). Poor -2 / fair -1 / good +0 / excellent +1 / new +2, following Purity display
- **Ingots** (no tool): fair = +0, very low -2 to perfect +3, following Purity display
- **Chemicals**: street standard = +0, starch -3 to lab pure +3. Label needs no tool; real needs the composition spectrometer
- **Compacted items** (no tool): the six compacted items from the scrap compactor, parts organizer, and wire spooler show their packed count (1-20, full at 20) in the badge number, with color stepping by count

## Settings

Mod menu gear (full options in README):

- Appearance: default Numbers, 7-color black-red-gray-white-yellow-blue-green, bottom right; Purity display defaults to Label & real
- Mismatch display: default Split corners (or Alternate / Slash label/real / Hold key to swap, default Alt, default view Real)
- Require scan for unowned items: default off
- Quality legend: default off
- Category badges: default on
- Yeast: wine score; Water: by grade; Wine: by grade

## Uninstall

Disable and restart. Display-only; saves and items stay untouched.

## Feedback

Please include game version, mod version (v1.15), what happened, a screenshot, and `Player.log` in workshop comments or [GitHub Issues](https://github.com/Chardexn/ItemBadges/issues).

Source: [Chardexn/ItemBadges](https://github.com/Chardexn/ItemBadges)

## Changelog

**v1.15** Fixed hitching when filling a jug from the tap; scanning tools/test strips or moving items into a space that already has testers no longer rescans the whole inventory every time.

**v1.14** Split corners is now the default mismatch display; hold-key swap can choose whether real or label shows while idle; settings info tips are wider and wrap.

**v1.13** Added compacted-item count badges (scrap compactor / parts organizer / wire spooler outputs, counts 1-20 with stepped colors, can be turned off separately); fixed water losing its dual label/real badge after being poured through a jug into a purifier; added game 1.0.1 support.

**v1.12** Fixed water/chem scanner ingredient lists staying in the OS locale (e.g. Japanese when playing in Chinese) by deferring liquid-touching Harmony patches until after entering a save; composition spectrometer now counts as a water tester; added "Require scan for unowned items" option; added "Label & real" purity mode (default) with Alternate, Split corners, Slash (label/real), and Hold-key swap display options.

**v1.11** Fixed non-English water buyers (e.g. Upper-level Water Stockpiler) failing to recognize Pure / High-Quality water by avoiding early static init of WaterFeatureHelper during mod load.

**v1.10** Berry badges reappear after loading a save without shuffling inventory; water badges refresh immediately after identify-and-match-label.

**v1.9** Brewing Expansion support (fruit, giant fruit, pulp, recipe wines, reactor yeast); wine rebased (homemade 0 / vintage +3); yeast ferment days mode; 5-grade gun condition; sectioned settings with collapsible legend; occupied-cell snapping and smaller 1x1 badges.

**v1.8** Added wine, ingots, and chemicals; label vs real purity; arrow style, 3 color schemes, live legend strips, toolbox/smuggler tool scanning.

**v1.0** Initial release with swatch/number badges for berries, yeast, and water.

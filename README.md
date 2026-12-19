# 战犬：决战工附 0.9

第一人称小队对战游戏。当前可玩版使用 Godot 4.7.2。UE 5.5 目录包含配套的场景生成工程，尚未在虚幻编辑器中运行。建筑比例依照航拍与三张实拍照片目测，周边街区做了虚构处理。室内按照片风格搭建了独立的漫游样景。

## 当前开发版

主工程为 [Client/project.godot](Client/project.godot)，用 Godot 4.7.2 打开后按 F5。沿用 0.9 的规则和联机协议 9。当前分支调整了冬日校园光照、室内和仓库色调、人物与界面，并更新了仓库的爆炸和烟尘表现。校区模型、地形和碰撞数据沿用原版。下方 0.9 的图片和短片保留作历史对照。

[Unity 原型](Unity/README.md) 暂停迁移，保留校区漫游、对战规则和回环测试供参考。它依赖 Client 中的原始资产。日常开发和组队游玩请使用 Godot 版。

## 0.9 实机演示

[观看或下载 10.75 秒的 Godot 演示](Media/Northline09_Demo.mp4) · [四种装备的第一人称视图](Media/Loadout09.jpg) · [室内实机截图](Media/Interiors09.jpg)

演示使用单独搭建的虚构艺术教学楼，前半段为外景，5.25 秒切到室内慢放。固定梁柱和楼板，墙和玻璃按分块破碎。镜头、课桌摆动、变速和立体声混音专为演示制作。游戏内的破坏玩法位于货运仓库，原校区外景保留，室内只供漫游。

## 0.9 室内漫游

![实机走廊](Media/Interior09.jpg)

自由漫游按 **8** 进入第一处，**9** 切换下一处，**E** 就近参观或离开，**0** 返回原位置。16 个入口共用走廊和房间模块，按楼栋切换教学、阅读、美术、自习、活动、报告厅和值班室陈设。内部布置为创作场景，和楼外分别加载。只支持漫游。

## 校门和林荫草坪

![自由漫游 6 号机位，校门与保安亭](Media/Gate08.jpg)

参考阿力 aipai 的校园航拍第 84 至 97 秒。大草坪相对前院抬高约 49 厘米，校门一端切出斜角，沿三联球场有两处台阶。保安亭旁的小草坪约高 21 厘米。高度、花饰和窗格按视频估计。校门保持关闭，保安亭仅建外观。门前灰地、球场和蓝顶配楼维持原有布局。

[7 号机位俯视图](Media/Garden08.jpg) · [台阶与挡墙](Media/Steps08.jpg)

## 开始一场 6 对 6

![旧城校区主菜单，Godot 实机画面](Media/Home07.png)

解压电脑包后启动 Northline，点「人机对战」直接进入旧城校区的据点征服。点一次「模式」可改为分区突破。两个模式都使用原校区的环形跑道、中央广场和三联球场。一台电脑可以同时运行房主和游戏，最多五名真人同局域网联机，其余位置由人机补齐。加入者使用与房主相同的 0.9 版本。

| 模式 | 目标 |
| --- | --- |
| 据点征服 | 争夺 A、B、C 三点，人数相同时停表。持点数落后会持续损失兵力。 |
| 分区突破 | 蓝方依次攻下三个区域，橙方守住阵地。每次突破获得增援，最后一区有加时。 |
| 运动夺旗 / 双旗争夺 | 保留 3 对 3 夺旗、掉旗、追回和带旗得分。 |

首页右侧可以选边。按 **1 至 4** 选择兵种，**X** 使用装备，**H** 请求医疗或补给，**E** 按住救援，**Q** 标记。按 **M** 打开指挥地图，再按 **1 至 3** 给小队下达集合指令。倒地时按 **Z / C** 切换部署地点，按 **Tab** 查看结算明细。完整说明见 [操作说明](Guide.txt)。

[操场第一人称](Media/Play07.png) · [三联球场第一人称](Media/Courts07.png) · [校区指挥地图](Media/Map07.png)

游戏中的据点、补给、救援、部署和人机行为由房主计算。局域网模式复用原有 Godot ENet、NovemberDev 的快照插值和 SoloByte 的多边形破碎。新增规则及界面为本项目编写。暂未制作载具、跨网匹配或独立服务端。

![自由漫游 5 号机位，Godot 实机画面](Media/WinterGable.png)

## 冬日蓝顶配楼

0.5 保留三块球场、灰地和蓝顶楼的原位置与角度。根据新照片调整旗台位置和坡屋顶轮廓，给窗洞做出深度，增加齿饰、压边、接缝和井盖细节。自由漫游按 **5** 可查看与实拍相近的镜头。按 **0** 返回步行视角。

[窗台与檐口](Media/WinterWindows.png) · [旗台和配楼侧墙](Media/WinterSteps.png) · [球场反向视角](Media/WinterCourt.png)

## 先看地图

- 解压 Northline09_PC.zip，Windows 运行 Northline.exe，Linux 运行 Northline.x86_64，保留程序和 Northline.pck 在同一文件夹。玩家无需安装引擎。
- 选自由漫游，按主键盘 **1** 看冬季操场和双向篮架，**2** 看礼堂和篮球架，**3** 看三块篮球场和蓝顶楼，**4** 看双向篮架近景，**5** 看蓝顶楼和旗台，**6** 看校门与保安亭，**7** 看草坪全貌，**0** 或移动键回到人物视角。F3 切换画质，Esc 打开菜单。
- 选人机对战，或在同一局域网里由一人创建房间，最多五名真人，其余位置由人机填充。所有玩家需使用同版。详细规则见 [操作说明](Guide.txt)。

![Godot 实机画面，篮圈、网绳与面板](Media/rim.png)

## 货运仓库与外观

征服和突破默认在旧城校区。左键射击，右键瞄准，**F** 检视 HK416 A7，**R** 换弹。切换到货运仓库后，突击和支援配步枪、医疗配冲锋枪、侦察配狙击步枪。按 **V** 或滚轮切换手枪，**G** 投掷手榴弹。每轮的玻璃、外墙、隔断、工作台和篮架独立记录破坏状态。屋顶、梁柱和地形固定。各端按主机的结果本地绘制尘烟和碎片。外观按钮可切换运动服、先锋与冬装。源码版默认包含运动服和冬装，可选先锋按 [开发说明](Development.txt) 导入。

[仓库第一人称动作演示，静音](Media/Inspect.mp4)

![货运仓库实机](Media/inspect04.png)
![运动服跑动检查](Media/kit2.png)

## 工程和版本

| 路径 | 内容 |
| --- | --- |
| [Client](Client) | Godot 4.7.2，打开 project.godot 后按 F5 |
| [UE](UE/README.md) | 面向 UE 5.5 的内容工程、44 份静态 FBX、20 张纹理、两套骨骼角色、独立装备和仓库样件 |
| [World](World) | Blender 4.3.2 可编辑场景，已打包贴图，在 1、51、101、151、201、251、301、351 帧切换八个镜头 |
| [Media](Media) | Demo 视频及 09 后缀图片为本版记录，Home07、Play07、Courts07 和 Map07 为 0.7 实机截图，WinterGable、WinterWindows、WinterCourt 和 WinterSteps 为 0.5 实机截图，Winter 为 Cycles 降噪渲染，余下为旧版记录 |
| [Tools](Tools) | 程序化场景生成、Blender 组装、FBX 导出与核验、装备及音效源码 |
| [tests](tests) | 离线规则、漫游视角、人机全局、五进程联机测试 |
| [Legacy](Legacy) | 三次历史建模快照和早期 CampusRush 原型 |
| Git 标签 v0.2 | 早期 Northline 的 Godot 工程 |
| Git 标签 v0.9 | 室内漫游、仓库分兵种装备、破坏同步和虚构样景演示，网络协议版本 9 |
| Git 标签 v0.8 | 抬高的林荫草坪、校门、保安亭和自由漫游第 6、7 机位，网络协议版本 8 |
| Git 标签 v0.7 | 原校区作为默认地图，征服、突破、运动夺旗和漫游，网络协议版本 7 |
| Git 标签 v0.6 | 征服、突破、兵种和小队部署，网络协议版本 6 |
| Git 标签 v0.5 | 蓝顶楼、冬日院落、旗台碰撞和漫游第 5 机位，网络协议版本 5 |
| Git 标签 v0.4 | 运动服、成品篮板、货运仓库和位置插值，网络协议版本 4 |
| Git 标签 v0.3 | 实拍参考修订版，网络协议版本 3 |

## 从源文件重建

现成的场景可以直接使用。以下步骤用于修改后重新生成资产，请先保存自行编辑的版本。在仓库根目录运行，使用 Blender 4.3.2 和 Godot 4.7.2。

```sh
blender -b --factory-startup --python-exit-code 1 -P Tools/board.py
blender -b --factory-startup --python-exit-code 1 -P Tools/runner.py
blender -b --factory-startup --python-exit-code 1 -P Tools/student.py
blender -b --factory-startup --python-exit-code 1 -P Tools/depot_fbx.py
blender -b --factory-startup --python-exit-code 1 -P Tools/BuildMap.py
blender -b --factory-startup --python-exit-code 1 -P Tools/studio.py
blender -b --factory-startup --python-exit-code 1 -P Tools/export_fbx.py
blender -b --factory-startup --python-exit-code 1 -P Tools/verify_fbx.py
python tests/verify.py
```

BuildMap 会重建 Client/world/District.glb、boxes.json 和 Client/Campus.tscn。studio 会生成带贴图的 Blender 场景和预览。export_fbx 更新 UE/Import 中的资产。修改材质比例时，同时维护 Client/CampusPalette.gd 和 Tools/materials.json。更多说明见 [开发记录](Development.txt)。

## 范围和素材

- 保留加大后的篮球场、三个 28 × 15 米划线区域、灰色地面和斜向蓝顶楼。实拍视角补充了黄砖、檐口、窗格、玻璃篮板与篮网、球门和冬季环境。
- 这是视觉近似和玩法原型，缺少完整室内、实测尺寸、逐件扫描和高精度动画。UE 建图仅覆盖外景，角色和仓库供手动导入。Windows 包已交叉导出，Linux 包在软件 Vulkan 上启动过。网络测试使用同机回环。
- [Godot、字体与贴图许可](Client/legal) 以及 [UE 原始纹理来源](UE/CREDITS.txt) 随工程提供。原始社交平台视频和用户实拍照片没有收入仓库。

- [成品模型署名与改动](Client/legal/Library.txt) 涵盖 Visual Vertigo 的篮架、Raj_Kumar_Jadhav 的运动员、Won Woo Lee 的运动夹克以及 r4m 和 BURNER 的第一人称资产。服装配色为创作设计。远景居民楼、内场绿化和球架支撑按场景需要单独制作。
- [SoloByte](Client/legal/PolygonFracture.txt) 和 [NovemberDev](Client/legal/Snapshot.txt) 的代码按 MIT 条款移植，提交版本与改动见链接内的说明。

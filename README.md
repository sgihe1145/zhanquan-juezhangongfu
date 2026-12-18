# 逆风夺旗 · NORTHLINE 0.5

第一人称校园外景和 3 对 3 夺旗原型。当前可玩版使用 Godot 4.7.2。UE 5.5 目录包含配套的场景生成工程，尚未在虚幻编辑器中运行。建筑比例依照航拍与三张实拍照片目测，周边街区做了虚构处理。楼内没有制作。

![自由漫游 5 号机位，Godot 实机画面](Media/WinterGable.png)

## 冬日蓝顶配楼

0.5 保留三块球场、灰地和蓝顶楼的原位置与角度。根据新照片调整旗台位置和坡屋顶轮廓，给窗洞做出深度，增加齿饰、压边、接缝和井盖细节。自由漫游按 **5** 可查看与实拍相近的镜头。按 **0** 返回步行视角。

[窗台与檐口](Media/WinterWindows.png) · [旗台和配楼侧墙](Media/WinterSteps.png) · [球场反向视角](Media/WinterCourt.png)

## 先看地图

- Windows 或 Linux 解压对应的 Northline05 压缩包，保留程序和 Northline.pck 在同一文件夹。玩家无需安装引擎。
- 选自由漫游，按主键盘 **1** 看冬季操场和双向篮架，**2** 看礼堂和篮球架，**3** 看三块篮球场和蓝顶楼，**4** 看双向篮架近景，**5** 看蓝顶楼和旗台，**0** 或移动键回到人物视角。F3 切换画质，Esc 打开菜单。
- 选人机对战，或在同一局域网里由一人创建房间，最多五名真人，其余位置由人机填充。所有玩家需使用同版。详细规则见 [操作说明](Guide.txt)。

![Godot 实机画面，篮圈、网绳与面板](Media/rim.png)

## 货运仓库与外观

默认进入虚构货运仓库。左键射击，右键瞄准，**F** 检视 HK416 A7，**R** 换弹。**G** 对编号墙面触发预设爆破测试，缺口可以通行。每栋累计三块墙板受损时屋顶分块落下。切换旧城校区后可玩无枪的近身触碰夺旗。仓库采用分段状态和客户端碎片，未模拟承重结构。外观按钮可切换运动服、先锋与冬装。源码版默认包含运动服和冬装，可选先锋按 [开发说明](Development.txt) 导入。

[仓库第一人称动作演示，静音](Media/Inspect.mp4)

![货运仓库实机](Media/inspect04.png)
![运动服跑动检查](Media/kit2.png)

## 工程和版本

| 路径 | 内容 |
| --- | --- |
| [Client](Client) | Godot 4.7.2，打开 project.godot 后按 F5 |
| [UE](UE/README.md) | 面向 UE 5.5 的内容工程、43 份静态 FBX、20 张纹理、两套骨骼角色、独立装备和仓库样件 |
| [World](World) | Blender 4.3.2 可编辑场景，已打包贴图，在 1、51、101、151、201、251 帧切换六个镜头 |
| [Media](Media) | WinterGable、WinterWindows、WinterCourt 和 WinterSteps 为 0.5 实机截图，Winter 为 Cycles 降噪渲染，余下为旧版记录 |
| [Tools](Tools) | 程序化场景生成、Blender 组装、FBX 导出与核验、装备及音效源码 |
| [tests](tests) | 离线规则、漫游视角、人机全局、五进程联机测试 |
| [Legacy](Legacy) | 三次历史建模快照和早期 CampusRush 原型 |
| Git 标签 v0.2 | 早期 Northline 的 Godot 工程 |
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

# 逆风夺旗 · NORTHLINE 0.3

第一人称校园外景和 3 对 3 夺旗原型。当前可玩版使用 Godot 4.7.2。UE 5.5 目录包含配套的场景生成工程，尚未在虚幻编辑器中运行。建筑比例依照航拍与两张实拍照片目测，周边街区做了虚构处理。楼内没有制作。

![Godot 实机画面，跑道和灰顶楼](Media/map0.png)

## 先看地图

- Windows 或 Linux 解压对应的 Northline03 压缩包，保留程序和 Northline.pck 在同一文件夹。玩家无需安装引擎。
- 选自由漫游，按主键盘 **1** 看跑道和灰顶楼，**2** 看礼堂和篮球架，**3** 看三块篮球场和蓝顶楼，**0** 或移动键回到人物视角。F3 切换画质，Esc 打开菜单。
- 选人机对战，或在同一局域网里由一人创建房间，最多五名真人，其余位置由人机填充。所有玩家需使用同版。详细规则见 [操作说明](Guide.txt)。

![Godot 实机画面，礼堂与篮架](Media/map1.png)

## 工程和版本

| 路径 | 内容 |
| --- | --- |
| [Client](Client) | Godot 4.7.2，打开 project.godot 后按 F5 |
| [UE](UE/README.md) | 面向 UE 5.5 的内容工程、32 个 FBX、18 张纹理与建图脚本 |
| [World](World) | Blender 4.3.2 可编辑场景，已打包贴图，在 1、51、101、151、201 帧切换五个镜头 |
| [Media](Media) | map0 到 map3 为本版 Godot 实机截图，Winter 为 Cycles 降噪渲染，余下为旧版记录 |
| [Tools](Tools) | 程序化场景生成、Blender 组装、FBX 导出与核验、装备及音效源码 |
| [tests](tests) | 离线规则、漫游视角、人机全局、五进程联机测试 |
| [Legacy](Legacy) | 三次历史建模快照和早期 CampusRush 原型 |
| Git 标签 v0.2 | 上一版 Northline 的 Godot 工程 |
| Git 标签 v0.3 | 实拍参考修订版，网络协议版本 3 |

## 从源文件重建

现成的场景可以直接使用。以下步骤用于修改后重新生成资产，请先保存自行编辑的版本。在仓库根目录运行，使用 Blender 4.3.2 和 Godot 4.7.2。

```sh
blender -b --factory-startup --python-exit-code 1 -P Tools/BuildMap.py
blender -b --factory-startup --python-exit-code 1 -P Tools/studio.py
blender -b --factory-startup --python-exit-code 1 -P Tools/export_fbx.py
blender -b --factory-startup --python-exit-code 1 -P Tools/verify_fbx.py
python tests/verify.py
```

BuildMap 会重建 Client/world/District.glb、boxes.json 和 Client/Campus.tscn。studio 会生成带贴图的 Blender 场景和预览。export_fbx 更新 UE/Import 中的资产。修改材质比例时，同时维护 Client/CampusPalette.gd 和 Tools/materials.json。更多说明见 [开发记录](Development.txt)。

## 范围和素材

- 保留加大后的篮球场、三个 28 × 15 米划线区域、灰色地面和斜向蓝顶楼。实拍视角补充了黄砖、檐口、窗格、玻璃篮板与篮网、球门和冬季环境。
- 这是视觉近似和玩法原型，缺少完整室内、实测尺寸、逐件扫描和高精度动画。UE 工程当前只覆盖外景。Windows 包已交叉导出，Linux 包在软件 Vulkan 上启动过。网络测试使用同机回环。
- [Godot、字体与贴图许可](Client/legal) 以及 [UE 原始纹理来源](UE/CREDITS.txt) 随工程提供。原始社交平台视频和用户实拍照片没有收入仓库。

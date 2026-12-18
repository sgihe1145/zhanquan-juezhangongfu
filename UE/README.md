# Northline · UE 5.5 校园外景工程

这是一个面向 Windows 桌面的内容工程，使用 UE 5.5 的编辑器 Python 接口在首次打开时生成关卡。随包提供源网格和材质输入。尚未在 Unreal Editor 里实际运行，压缩包中没有预编译的 .umap、.uasset 或 UE 版游戏程序。夺旗、人机、联机及自由漫游的可玩实现位于同一版本的 Godot 工程。

0.5 更新了蓝顶楼、旗台、树木和积雪网格。若打开过 0.4，请解压到新目录，以免旧 WinterCourt 关卡遮盖本次改动。Godot 的冬季路面混合与玻璃反射使用单独的着色器，UE 版采用简化材质。

## 第一次打开

1. 解压到可写目录，例如 D:\Projects\NorthlineUE。保留 Import、Content 和 Config 的相对位置。需要 UE 5.5.x 编辑器。可使用本机或远程工作站。Epic 启动器可取消示例内容、模板、调试符号和无关目标平台。默认使用 DX12、SM6、Lumen 和虚拟阴影贴图。
2. 打开 Northline.uproject。启用工程声明的 Python Editor Script Plugin 和 Editor Scripting Utilities。工程没有 C++ 模块。脚本文件可直接在 Content/Python 下审阅。
3. 编辑器启动后等待首次着色器编译和资产导入。脚本会从 Import 读取 43 份 FBX、20 张 JPG 和 manifest.json，在 /Game/Generated 下建立网格、材质与 WinterCourt 关卡。已有同名关卡时直接打开。进度与报错见 Output Log，搜索 Northline。
4. 编辑器视口内，按住鼠标右键配合 WASD、Q、E 自由移动。起点为室外。要查看不同天气，可调节 Winter 分组命名的太阳、天光、大气与高度雾。UE 天空使用实时大气模拟。Blender 与 Godot 的参照图采用全景天空，三端的曝光与着色会有差异。

## 排查和后续编辑

- 若自动导入没有运行，确认两个编辑器插件已启用，重新启动后在 Output Log 的 Python 模式执行以下命令。先保存其他关卡。
  ```python
  import northline_scene
  northline_scene.open_or_build()
  ```
- 关卡已保存但灯光设置中途出错时，先在 Outliner 检查已存在的灯光。可以手工补上 Directional Light、Sky Light、Sky Atmosphere 和 Exponential Height Fog。
- 自动导入走 UE 5.5 传统 FBX 管线。手工导入时对每个 FBX 分别启用 Combine Meshes，Vertex Color Import Option 选 Replace，禁用自动创建材质、贴图和简单碰撞。所有网格置于同一世界原点。Foundation 宽约 12708 cm，长约 23208 cm。glTF 版本采用米制。按 manifest.json 的 slots 顺序为每个网格分配材质，顶点色控制面漆颜色，UV0 是米制坐标，法线纹理为 OpenGL，需要翻转绿通道。
- 若想重新建图，建议使用新的解压目录。生成器重用已有资产。先备份自行修改过的资产，避免丢失工作。提交团队手工编辑的关卡时请从仓库的 .gitignore 移除 /UE/Content/Generated/ 规则。
- Import 是开发时输入，编辑器 Python 逻辑不会在成品里运行。碰撞采用静态网格的复杂碰撞，尚需在 UE 实测性能，场景主要面向外观检查。尺寸、城市轮廓和外观来自视觉估算，不作测绘用途。

## 资源

校园建筑、树木、球场器材和外围街区使用同一版网格。外部模型和纹理许可见 CREDITS.txt。没有附带原始视频、个人照片或 Epic 引擎文件。

## 角色和仓库模块

- Import/Characters 中的 Varsity 是成年运动员配校服风运动外套，Courier 是冬装角色。两份 FBX 各含 18 根骨骼和 Rest、Walk、Run、Air 四段动作。手动以 Skeletal Mesh 导入，第一份角色不指定现有 Skeleton。Varsity.glb 也包含原始服装及身体贴图，可用来提取纹理。队色和布纹由 Godot 着色器生成，UE 中需单独重建。FBX 的多动作导入可能需要在 Blender 按动作分别导出。
- Import/Destruction/FreightDepot.fbx 是独立的仓库结构样件，含 12 块墙和 5 段屋顶。只用于独立测试关卡。传统 FBX 导入时关闭 Combine Meshes，开启 Transform Vertex to Absolute，导入后将各块放在共同原点。检查整体宽约 1566 cm。
- UE5 自带 Chaos Destruction。在测试关卡选中这些模块，进入 Fracture 模式，创建 Geometry Collection。检查墙板分组、锚定及碰撞后再按需做局部细分和分组测试。开发联机时优先将可通行区域的结构状态交给服务器，细小碎屑只作客户端效果。
- 交付中包含结构源网格。Geometry Collection、场景里的 Chaos 交互、角色蓝图及 UE 联机逻辑仍需在虚幻编辑器里完成。现有 Python 建图脚本只处理校园静态外景，不自动导入角色和仓库。
- [Epic 官方 Chaos Destruction 说明](https://dev.epicgames.com/documentation/en-us/unreal-engine/destruction-overview)

独立的 Import/Equipment/HK416.glb 附有双手、枪身与原始整段骨骼动画，供仓库演示使用。Godot 版在运行时切分动作。UE 如需使用，请在独立测试工程中通过 Interchange 手动导入，手臂与枪身的骨架需要同步播放。

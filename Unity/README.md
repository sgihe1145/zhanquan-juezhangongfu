# 战犬：决战工附 · Unity 开发与操作说明

本仓库使用 Unity 6000.7.1f1。请保留仓库目录结构，用 Unity Hub 打开本目录。[返回项目首页](../README.md)。

## 剧情模式

在首页按 C，按 7、8、1 至 6 选篇，Enter 开始。左右方向键切换已解锁的小节。每篇都能直接开始，暂停后可以回到目录。

[八篇操作](docs/Campaign.md) · [原著节次与人物表，含剧透](docs/Chronology.md) · [制作与验证记录](docs/ChronicleChecks.md)

前传和第四至六章的剧情在 [ChronicleText](Assets/Northline/ChronicleText.cs)，运行状态在 [Chronicle](Assets/Northline/Chronicle.cs)。章节序取自 Order，数组下标是永久存档 ID。新增小节时同步检查标题、存档、过场触发、人物调度和校读表。前三章沿用原有流程，并通过 [ChronicleMemory](Assets/Northline/ChronicleMemory.cs) 加入书页、点名和回忆互动。

### 第一章《破碎的午后》

打开 Unity 版，主菜单按 C，选择小节后按 Enter。第一人称单人剧情独立于三种对战模式。

- 你是数学课上一名没有署名的学生。跟着刘浩翔穿过教室、器材室、连廊、实验室和教务处，到二号院等候接应。剧中涉及突发声响、闪光和失去同伴。
- 默认手动阅读。空格、回车或鼠标左键继续，T 切换自动翻页。每段行动开始前可以先读操作说明，倒计时从翻过说明页后开始。
- 移动用 WASD，鼠标转向，Shift 加速，C 或左 Ctrl 切换蹲姿。靠近指引后按住 E 互动，在掩护段落按住鼠标左键。H 开启辅助，可免除暴露和超时失败。
- Esc 暂停，左右方向键回看对白，R 重玩本节。自动保存到小节开头，失败回到当前场景开头。章节菜单可重玩已解锁小节。
- 本章是虚构的反战故事。过场采用原创插画和中文字幕，战斗和伤亡主要通过音效、对白及有限交互表现。内景是为剧情搭建的独立布景，撤离段沿用现有校园外景。刘浩翔、王越、黄梓轩和王鸣谦使用在 Varsity 骨架上分别改形的模型。对白头像为绘制的角色形象。校服、课桌和棕榈盆栽沿用 [原工程署名素材](../Client/legal/Library.txt)。
- 旧的本地 Unity 工作区请执行一次 Northline 菜单的 Rebuild generated campus，以导入课桌、盆栽、窗外全景和表面纹理。新工作区由场景生成器自动完成。运行 `-northline-verify` 会在不写入存档的情况下演练全章并输出十个画面。

### 第二章《血肉防线》

第二章与第一章同时发生。玩家是六人巡逻队里未署名的队员。四个小节顺序对应原稿。剧情压缩了篇幅和空间，保留原有事件、结局及四名队友的分工。场景与对战地图独立，不改变原地图、竞技角色、匹配或联机规则。全章使用实时演出、中文字幕、角色头像与环境音效，无对白配音。

| 小节 | 玩家操作 |
| --- | --- |
| 奔赴火场与后门伏击 | 跟队、伏低、搀扶伤员、撤回四号院 |
| 四号院工事与死神降临 | 分段掩护、听警报卧倒、从瓦砾旁撑起身体 |
| 钢铁碾压与刺刀肉搏 | 退到曲以达身边、按住 E 挣脱、找回失落的装备 |
| 钢铁奇兵与撤入四号楼 | 向楼门撤退、折返救援、扶起李佳铮并和队友进楼 |

- 长按左键掩护，看到提示后按 C 蹲下，提示改变时再按 C 站起并继续掩护。这段采用脚本事件，无选敌、命中计分或分支结局。H 免失败，仍需完成动作。T 自动翻页，只代读字幕。
- 每个小节开头自动保存。第二章的限时动作失败会退回当前动作的说明页。旧存档 `Northline.BrokenAfternoon.v1` 沿用，第二章使用 `Northline.Defence.v1`，两章分别记录当前节、已解锁节和完成状态。
- [时间线和导航](Assets/Northline/StoryDefence.cs) 用具名镜头连接[镜头运动](Assets/Northline/DefenceCamera.cs)、[人物动作](Assets/Northline/DefenceCast.cs)、[场景演出](Assets/Northline/DefenceStage.cs)和[混音](Assets/Northline/DefenceAudio.cs)。倒塌、烟尘、载具进场与撤离只在剧情布景生效。
- `DefenceSet.glb`、`DefenceLight.png` 和环境声已随项目提交。可按需在仓库根目录运行 `python Unity/tools/defence_set.py` 与 `python Unity/tools/defence_sound.py` 重建，使用 Python 3、NumPy、SciPy、Pillow 和 embreex 4.4。场景工具读取资源目录里的现有校服和手部模型，输出表面类别、遮蔽系数和庭院光照图。常规 Unity 导入和运行无需 Python。
- 启动 `-northline-verify` 自动演练八篇。可额外带 `-northline-story-reel`，按固定 24 帧步长输出选定段落的 PNG 序列，第二章前缀为 `nlbench_reel2_`。自检不改动个人存档。

### 第三章《折翼之盾》

[五节剧情及双端操作](docs/Chapter3.md) · Windows 按 C → 3 → Enter。第一人称护卫视角，包含瞄准交火、蹲伏、限时撤离和呼吸节奏。默认自动推进对白，可在暂停菜单改为手动。使用独立的 `Northline.Shield.v1` 存档。动作以运行时骨骼定位和现有片段驱动。

### 人物档案

在主菜单按 C，在章节选择页按 Tab 或点击「人物档案」。档案使用剧情里的实时模型和动画，不写入存档。Esc 或 Tab 回到章节选择页。

| 操作 | 效果 |
|---|---|
| 点击头像或按 ← / → | 切换人物 |
| 鼠标按住拖动或按 A / D | 旋转模型 |
| 空格 | 切换近景和全身 |
| R | 切换站立、行走和跑步 |

第一章使用王越、黄梓轩、王鸣谦和刘浩翔。第二章使用才盛杰、李佳铮、樊宗希和曲以达。七名学生共用竞技版的蓝白运动校服纹理，王越保留深色外套。对白头像由游戏模型渲染。

[角色表](Assets/Northline/StoryRoster.cs) 管理资源名、身高比例、头像顺序和共享材质。模型是 18 骨骼 GLB。除第一套 UV 的贴图坐标外，第二套 UV 的横坐标保存了发底、鬓角和鞋底遮罩。重新导入时保留这两套 UV、材质名、动画和骨骼名。刘浩翔的眼镜是头骨下的独立节点 `Spectacles`，在剧情事件中可以取下。

Blender 4.3 可从本地安装 [northline_cast.py](tools/northline_cast.py) 插件，然后从「文件 → 导入 → Northline Story Actor」选择 `Assets/Northline/Resources/Story*.glb`。插件读取旁边的共享贴图，普通 GLB 预览器只会显示占位材质。在仓库根目录执行以下命令可离线检查全部角色和动作。

```sh
blender -b --factory-startup --python-exit-code 1 -P Unity/tools/northline_cast.py -- --check
```

## PC 性能更新

- 本地已有生成场景时，先另存手工修改，再运行一次 `Northline / Rebuild generated campus`。全新工程自动生成。导入器按空间拆分大网格，保留原三角形与碰撞，合并相同顶点，顶点色改为每通道 8 位，能容纳的小网格使用 16 位索引。
- 主菜单和整屏剧情插画限 30 帧，进入游戏恢复原有同步设置。画质档、对战逻辑频率与蹲姿参数不变。远处小角色以及视野外角色降低骨骼采样频率，近距离和开镜时优先保留动作细节。
- 编辑器检查的 NLBUDGET 给出八个机位的视锥候选三角形、子网格数与顶点及索引字节。斜线前后分别为原始分组和新分组。计数不含阴影和遮挡，不能直接换算成帧率。基准日志用 NLBENCH WALL 查看实际用时和吞吐量，旧版 avgFps 使用受限的模拟时间，慢设备上偏高。

## Windows 对战版更新

- 对战中按 C 切换蹲姿，或按住左 Ctrl 临时蹲下。蹲下后视点与碰撞体均降低 56 厘米，移动放慢，无法冲刺或跳跃。上方空间不足时会保持蹲姿。部署界面仍用原按键。
- 剧情和竞技共用 GroundedPose。双腿依据脚踝目标、膝盖弯曲方向和当前步幅求解，支撑脚短暂锁定在地面，移动时另一只脚抬起。联机由房主同步蹲姿进度，客户端各自计算骨骼。

Windows 构建包的入口为 `战犬：决战工附.exe`。B 开始人机对战，M 切换模式，N 换队，L 进入联机大厅。Unity 局域网协议已升至 5，房主和客机需同时更新。客户端提交原始视角和瞄准按键，房主计算实际后坐、散布和移动，再把结果同步给各端。见 [GitHub 自动验证](CI.md)。

- 枪械各自使用独立的枪身回弹、镜头后坐、抛壳和枪声。爆炸包含近地尘浪、火焰、火星、上升的烟和距离衰减。运行 `python Tools/impact_audio.py` 可以从仓库素材重新生成五个音效。
- `-northline-bench 7.6 -northline-reel` 按固定的 30 帧每秒录制射击和手雷测试，在程序目录下写入逐帧 PNG。日志中的 NLFRAME 记录开火和爆炸事件。此模式用于比对画面，不适合测量实际帧率。
- `-northline-bench 8 -northline-feedback` 生成击中、倒地和救援等界面截图。编辑器测试 `Northline.Import.MatchChecks.Verify` 覆盖轻点开火一次、手雷引爆位置、五人本机联机和各模式人机整局。

## 持枪移动和射击

征服和突破共用 [WeaponHandling.cs](Assets/Northline/WeaponHandling.cs)。这些是游戏平衡初值。速度为平地目标速度，单位为米每秒。首发散布指静止且未连续开火时的散布半角。

| 武器 | 步行 | Shift 冲刺 | 开镜移动 | 腰射 / 开镜首发散布 |
|---|---:|---:|---:|---:|
| AK-47 | 4.8 | 7.5 | 2.6 | 0.55° / 0.09° |
| MP9 | 5.4 | 8.3 | 3.5 | 0.49° / 0.14° |
| AWP | 4.1 | 6.5 | 1.7 | 2.60° / 0.02° |
| Glock-18 | 5.6 | 8.6 | 3.8 | 0.52° / 0.12° |
| HK416 | 4.6 | 7.2 | 2.5 | 0.52° / 0.08° |

- 右键开镜优先于冲刺，换弹时速度降低 16%。按碰撞后的实际水平速度计算移动散布，跳起时额外扩散。准星随视野角度和同一散布范围缩放。
- 每发射击先确定当前方向，再累积向上和横向后坐以及连发散布。停火后自动恢复。换枪、倒地、重新部署会清除累计值。玩家可以用鼠标反向修正。运动夺旗继续使用触碰和原有速度。
- 查看 `Northline handling OK` 和 `remote handling snapshot` 相关检查。联机采用房主结算，在高延迟下仍需实测镜头反馈。

## 人机行为更新

- 房主在 `MatchSimulation` 中分配任务。征服优先执行小队命令，再根据据点归属、争夺进度、路程和队友分布选择任务。突破沿用当前阶段，运动夺旗保留触碰规则。
- 征服和突破由 `BotFocus` 在每个模拟步更新视角。首次发现、切换目标和重新获得视野都有反应时间。失去视野即停火，短暂保留最后的朝向。人机与玩家使用同一套射线及身体命中检测。无需安装独立人机包或重新烘焙导航。
- 用 `Northline.Import.MatchChecks.Verify` 运行完整编辑器检查。新增的 `BotChecks` 验证初见延迟、转向、遮挡停火、重新发现与静止目标命中。以下历史性能和编辑器测试记录对应改动前版本。更新 Windows 成品需重新执行 `Northline.Import.ValidationBuild.Build`。
- 设计参考 [Quake III Arena 的反应时间](https://github.com/id-Software/Quake-III-Arena/blob/master/code/game/ai_dmq3.c) 和 [Team Fortress 2 的据点任务切换](https://github.com/ValveSoftware/source-sdk-2013/blob/master/src/game/server/tf/bot/behavior/scenario/capture_point/tf_bot_capture_point.cpp)。代码按本项目的房主模拟与输入系统编写。

## 可以直接运行的部分

使用 Unity 6000.7.1f1 打开本目录，等待包和资源导入。通过编辑器菜单 `Northline / Open Winter Court` 打开场景，按 Play。Windows 版共用一个主菜单。Enter 进入漫游，WASD 移动，鼠标转向，Shift 跑，空格跳，1 至 7 切换机位，0 返回步行，Esc 打开菜单，F1 隐藏提示，F11 全屏。

场景生成器从同一仓库的 `Client/` 读取原始 GLB、纹理、字体、声音和碰撞数据。保留两个目录的相对位置。生成内容在 `Assets/Generated/`，重建前请把手工修改另存到目录外。资产署名见 [Client/legal](../Client/legal)。

### 后续单件模型

可选用 [Tripo 图生模型](https://developers.tripo3d.ai/en/docs/generation-image-to-model/standard) 生成道具初稿。工程已使用 glTFast 6.22，优先导出内嵌 PBR 贴图的 GLB。在独立目录预览模型，检查实际尺寸、轴向、法线、材质和三角面数量，再制作简化碰撞和必要的活动部件。保留原场景位置与比例，旧文件和授权记录留档。生成的静态网格仍需要单独配置骨骼、动画或破坏逻辑。可先在本地导入导出文件，无需在工程中保存第三方密钥。

## 测试覆盖与边界

- `CampusChecks.Verify` 检查 44 个原始实例及其分区网格、1,169,395 个三角形、215 个碰撞体和 8 个画面。Windows 漫游包可用 `-northline-verify` 自检机位及步行落地。
- `MatchChecks.Verify` 在编辑器内运行运动夺旗、据点征服、分区突破的完整人机模拟，单测救援、兵力、掉旗、归位和加时；`Weapons` 子项核对四兵种初始配装、V 切副武器 Glock-18 再切回、投雷后手雷数 2→1 并在 1.72 秒后炸倒落点处的敌人。房间测试在同一个编辑器进程内通过回环 TCP 29739 连接一个房主和四个客端，检查准备、同步、退出补位和回到大厅。
- 对战已接入漫游程序：主菜单 M 切模式（运动夺旗 / 据点征服 / 分区突破）、N 切队伍（蓝 / 橙）、B（或点「开始对战」）开打，人类玩家占所选队伍 0 号位，其余 11 人由 AI 驱动；L 进入联机大厅（H 创建房间、地址框填 IP 后 J 加入、K 切兵种、R 准备、Enter 开战），走 TCP 29739，房主 + 最多 4 名客机，客机掉线空位自动由 AI 补上。`MatchSession` 负责输入 → 60Hz 固定步进 → `MatchView` → HUD，Esc 暂停，结算/暂停界面 Enter 或 0 回主页。键位见游戏内左上角 HUD。
- 使用 1–4 键或大厅 K 选兵种。突击配 AK-47，医疗配 MP9，支援配 HK416，侦察配 AWP。V 或滚轮切换通用副武器 Glock-18。按住 G 准备手雷，松开投出。AWP 和 Glock-18 逐次点击开火，其他武器可按住连发。弹匣、伤害及射击间隔见 [MatchState.cs](Assets/Northline/MatchState.cs)。
- 第一人称模型换成 CS2 的 AK-47 / MP9 / AWP / Glock-18（`Client/equipment/cs2/*.glb`，从本机 CS2 安装用 Source2Viewer-CLI 导出，贴图缩到 1024 并嵌入；枪口位置、瞄准高度按顶点实测对齐）：每把枪采样自己的 shoot / reload 动画（枪栓、弹匣、套筒会动），带拔枪下落、换枪下沉、右键瞄准（AWP 进瞄准镜遮罩）、枪口焰、弹壳和曳光。`-northline-bench <秒> -northline-vm` 在暂停状态轮播 4 把枪的腰射/开镜/开火截图（`nlbench_vm*.png`）用于验证。第三人称角色手里的仍是 HK416 模型。
- 画质模式：F3（或首页「画质」按钮）在 流畅 / 均衡 / 高画质 三档间切换并存入 PlayerPrefs `Northline.Quality`，改 URP 资产的 renderScale(.75/1/1)、MSAA(1/2/4)、阴影距离(45/85/105)、级联(2/3/3)、阴影图(1024/2048/2048)，默认「均衡」，命令行 `-nl-quality 0|1|2` 可强制指定档位测帧率，对局里右上角有 2 秒提示。
- 角色按碰撞后的实际速度播放待机、步行和奔跑，保留跨动作的步态周期。士兵校正模型朝向，横移时分别控制髋部和上身，手臂仍由双臂 IK 对齐。运动夺旗沿用球衣角色。
- 寻路使用共享距离场、胶囊扫掠、转角前瞻、减速和队友避让。抢救目标由一名人机认领。用 Northline.Import.RouteChecks.Measure 复查三种模式开局 60 秒，每 0.5 秒统计停滞、重叠和折返样本。
- 命中由房主判定，白色标记为命中，金色标记为击倒。受击红弧指向伤害来源。队友救起后不再确认淘汰，重新部署时确认淘汰。运动夺旗单独记录触碰。
- 物理：12 个 `CharacterController`（高 1.83、半径 .34、skinWidth .025、stepOffset .26、minMoveDistance 0，互相不碰撞），固定步长 1/60s，每 tick `Step()` 实测 0.17ms（含移动、射线与视线判定）。Unity 里没有完整的仓库破坏、室内漫游、档案继承或跨设备联机测试。请勿将模拟测试等同于可供发布的客户端。
- 运行 `Northline.Import.ValidationBuild.Build` 导出 `Front/Unity-Wardog/战犬：决战工附.exe`。`-northline-bench 17 -northline-photo` 运行 12 人自动对局并拍摄第三人称动作。`-northline-bench 8 -northline-feedback` 在离线测试中触发受击、击倒、倒地、救援和淘汰事件，截图保存到程序所在文件夹。
- 2026-12-19 16:24 实机结果（1080p 窗口，Radeon 780M，Direct3D 12，vsync 关）：16 秒平均 84.4 fps，最低 1 秒 80.0 fps，`simMsPerTick` 0.175ms，`drawMsPerFrame` 1.67ms。同轮 `MatchChecks.Verify` 通过（`Northline match weapons OK rifle=0 grenades=1 victim=0`，三种模式打完，result 行见日志）；普通模式启动 12 秒窗口标题 `Northline`、无异常日志。
- 2026-12-19 17:20 换 CS2 模型后（`-northline-bench 18 -northline-vm`，1280x720 窗口，vsync 关，模拟暂停只跑视图）：平均 65.2 fps，最低 1 秒 58.3 fps，`drawMsPerFrame` 1.80ms；`MatchChecks.Verify` 再次通过（rules OK / weapons OK / 三种模式 TCP 回环 OK）；普通模式启动 8 秒无异常日志。4 把枪的腰射/开镜/开火 16 张截图逐张看过，AK 开镜为贴机匣瞄准视角。
- 2026-12-19 17:35 卡顿与跑步姿势修复（1080p 窗口，Radeon 780M，Direct3D 12，vsync 关，`-northline-bench 16 -nl-quality q`）：窗户 Acrylic 从 URP/Lit 透明 PBR 换成自写 `Northline/Pane.shader`（采样预烘焙天空图做菲涅尔假反射，不写深度、不参与光照；Surface 的玻璃反射本来就是查图上采样，不是实时反射探针）；阴影预设同步重调。三档实测：改前 高 57.7 / 均衡 72.2 / 流畅 100.9 fps → 换玻璃后 67.5 / 90.0 / 132.7 → 重调预设后 高画质 81.3（min 76.0）/ 均衡 90.4（min 85.6）/ 流畅 132.7（min 124.2）。同轮 CampusChecks.Verify 与 MatchChecks.Verify 通过；`-northline-photo` 截图确认跑步步态正常。

## 复查

在仓库根目录运行以下 PowerShell 指令。请先关闭使用此项目的 Unity 编辑器。首次导入需要解析 Unity 包。

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
$project = (Resolve-Path .\Unity).Path
& $editor -batchmode -quit -projectPath $project -executeMethod Northline.Import.CampusChecks.RegenerateAndVerify -logFile "$env:TEMP\Northline-campus.log" | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Campus verification failed' }
& $editor -batchmode -quit -projectPath $project -executeMethod Northline.Import.MatchChecks.Verify -logFile "$env:TEMP\Northline-match.log" | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Match verification failed' }
```

`Northline.Import.CampusChecks.BuildWindows` 可重新导出 Windows 漫游包到仓库的 `Front/Unity-Windows/`。

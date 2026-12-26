# 战犬 · 单机位动作试拍

**第一次只拍 01，一条 8～10 秒的 MP4 就够。** 先确认膝盖方向、脚底接触和起身过渡，再补拍其他动作。

## 01　站定 → 半蹲 → 低姿走 → 起身

把手机固定在腰到胸口的高度，从人的斜前方约 35° 拍，地面保持水平。横屏、普通 1× 镜头、1080p 30 帧。用光线均匀的空场地，画面只有自己，头顶和鞋底都留一点余量。衣裤和背景颜色分开，裤腿尽量别遮鞋。不要手持手机跟拍，不用慢动作、美颜或镜像。

| 时间 | 表演 |
| --- | --- |
| 0～1 秒 | 自然站立，手离开身体两侧一点 |
| 1～3 秒 | 慢慢降到舒服的半蹲，停稳，膝盖保持自然 |
| 3～7 秒 | 保持高度，朝斜前方走四小步。尽量让两只鞋都看得见 |
| 7～9 秒 | 停稳，正常起身，最后站住约一秒 |

先空手试拍，完全不需要刀、仿真枪或其他器械。选自己舒适的幅度，不要负重、摔倒或冲刺急停。建议在家或私密空地拍，避开学校、路人和个人信息。面部细节不用于动作处理。

## 通过试拍后再补的动作

每个文件开头和结尾各站稳一秒，空手完成，单条 5～10 秒。优先拍有重心变化的部分，第一人称的手指和道具贴合会单独处理。

| 文件名 | 内容 | 建议机位 |
| --- | --- | --- |
| 02_side | 面向前方，向左侧移三步，停一拍，向右移回 | 正面 |
| 03_low_side | 舒适的半蹲下，左右各横移两小步，再起身 | 正面略偏一侧 |
| 04_start_stop | 自然起步，小跑四至六步，逐步减速站稳。留足空间 | 侧前方 |
| 05_switch | 原地双手在胸前虚握，放下，右手自然抬到身前，左手放松，再恢复。做两次 | 斜前方，手腕不要被躯干挡住 |
| 06_light_run | 空手轻跑四至六步，摆臂放松。供游戏里切换轻装后的跑动使用 | 侧前方 |
| 07_turn | 原地左转 90°，回正，右转 90°，回正，脚跟随身体换位 | 正面 |
| 08_interact | 蹲下，在身前假想平面上轻点两下，收手，起身 | 侧前方 |

## Windows 本地转换

使用 [Video-to-3D-Mocap Studio](https://github.com/cg960/video-to-3d-mocap/tree/cb52a6991090aeeace827af99f8574b218be7b7d)。示例用普通单人视频、Lite 后端和脚本输出，不用安装 Unity 或 Blender。首次安装需联网下载 Python 依赖和模型。没有电脑也可以先只录好 01。

1. 安装 64 位 Python 3.11，下载并解压 [对应版本的项目 ZIP](https://github.com/cg960/video-to-3d-mocap/archive/cb52a6991090aeeace827af99f8574b218be7b7d.zip)。推荐短英文目录。
2. 在能看到 `cli.py` 的文件夹里打开 PowerShell，放入视频 `01_low.mp4`。下面第一行只下载本项目的[打包脚本](../tools/northline_capture.py)，可打开检查后再执行下方命令。
3. 只需首次执行以下安装步骤。上游预览编码器会导入 `imageio_ffmpeg`，这里一并安装。跟踪器使用的 `lap` 也提前安装。

```powershell
Invoke-WebRequest -Uri "https://raw.githubusercontent.com/sgihe1145/zhanquan-juezhangongfu/main/Unity/tools/northline_capture.py" -OutFile northline_capture.py
py -3.11 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt imageio-ffmpeg lap
.\.venv\Scripts\python.exe scripts\download_models.py
```

之后每次转换只需运行这一行。

```powershell
.\.venv\Scripts\python.exe northline_capture.py 01_low.mp4
```

脚本调用项目自带的 `cli.py`，指定单人、30 帧、Lite、跳过 Blender。可在命令末尾加更多视频文件名，也可传入已经有 `person_01.npz` 和 `person_01.bvh` 的输出目录跳过视频推理。视频长时内存压力较高，先剪到 10 秒以内。内存不足可用 720p 30 帧的副本再试。

## 交回什么

- 进入新建的 `Northline-日期-时间` 文件夹。本地播放动作子目录内的 `overlay.mp4`，看脚踝有没有互换、膝盖有没有反折、起身时骨架有没有突然跳走。如果腿被挡住，换一个略偏正面的机位重拍。
- **只需在对话里发 `Northline-Motion.zip`。** 里面只有带动作名的 BVH、NPZ 和帧信息。不要用个人姓名命名文件。无需把录像或动作数据传到公开仓库。
- 不想使用打包脚本也可以按上游说明开本地网页，导出后把同一次的 `person_01.bvh` 和 `person_01.npz` 一起发来。没有 NPZ 时可以先交 BVH。
- 这两个文件是骨骼数据。游戏的 Soldier 使用 Mixamo 命名，当前以 AnimationClip.SampleAnimation 驱动。接入要校准骨轴、比例、朝向和节奏，保留髋部上下运动，去掉与游戏移动重复的水平位移，再处理脚底锁定、循环接缝和手部贴合。

## 已验证的范围

用上游导出函数制作 29.97、30、60 帧的合成动作数据，验证了本脚本能检查关节、旋转矩阵、帧率、总帧数和根节点，并且不会把视频放进 ZIP。游戏 Soldier 的 49 个蒙皮关节去掉前缀后均能对上源骨架名称。尚未用真人视频在 Windows 上跑完模型推理，也没有用实拍数据替换游戏动作。

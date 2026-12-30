# GitHub 上的 Unity 验证

打开仓库的 **Actions → Unity checks → Run workflow**，分支选 `main`。只允许手动触发，普通推送不会运行。先用 `check` 试跑，在确认有可用的 Unity 许可和 GitHub 额度后再选择其他模式。

| 模式 | 执行内容 | 验收依据 |
|---|---|---|
| `check` | Linux 上校验部分资源路径和依赖包的 SHA-256，编译 MatchState、MatchSimulation、WeaponHandling、CampusRoutes、BotFocus 和 BotChecks | 生成测试用程序集。此步骤无需 Unity 账户，不运行游戏 |
| `unity` | 先运行 check，再在 Linux 容器内启动 Unity 6000.7.1f1 的编辑器，执行 `Northline.Import.MatchChecks.Verify` | 生成场景，验证人机视野、枪械、部署、三种模式整局和同一进程的一主四客回环。打开 editor 日志搜索 `Northline handling OK`、`Northline bot check OK`、`Northline match TCP loopback OK`、`Northline result` |
| `windows` | 通过以上检查后，在同次编辑器运行中生成并上传 64 位 Windows 包，再由 Windows 虚拟机通过 Direct3D 11 WARP 软件渲染启动两次 | 检查启动、对局、截图、退出码和异常。运行记录的 Artifacts 提供 Windows 包和日志，保留 1 天 |
| `retest` | 在 `prior_run` 填入本仓库 main 分支上一次手动 windows 运行的数字 ID，例如链接中 `/runs/` 后的数字。运行 check，跳过编辑器，复测尚未过期的 Windows 包 | 运行摘要会列出被测包的提交。复测只验证该版本。修改游戏源码后应重新运行 windows |

### 八篇剧情检查

[工作记录与回放检查方法](docs/ChronicleChecks.md) · [试玩操作](docs/Campaign.md)

### 剧情角色检查

`windows` 模式会在进入第一章前打开人物档案，轮流加载八个角色，切换站立、行走、跑步和镜头距离，检查共享材质、校服例外、刘浩翔眼镜的父节点及返回章节后的相机状态。日志中查找 `Northline gallery OK` 和 `Northline story player OK`。可在 Player-logs 压缩包中查看 `player/nlbench_cast_Story*.png` 与 `player/nlbench_stride_Story*.png`。

### 第二章检查

`StoryChecks.Verify` 从四个小节分别检查三种时间步长，覆盖说明页、手动和自动翻页、限时重试、辅助、撤退路径、掩护姿态及楼门通行。日志中的 `Northline story OK` 包含前两章共 11 节的检查。

`ShieldChecks.Verify` 另测第三章的五节入口、手动阅读、15/60 帧时间步、命中与打空、自动换弹、掩体、失败恢复和辅助。Windows 的 `-northline-verify` 还从菜单进入第三章，以模拟输入驱动实际镜头、队友和换枪。检查 `startup.log` 的 `Northline shield player OK` 和 `nlbench_shield_*.png`。演练静音，不写玩家进度。Android 验证在模拟器重启后用触控进入第三章，保留 `shield.log` 与 `shield.png`。

Windows 启动自检在第一章结束后运行 `DefencePlayerCheck`，检查独立选章、暂停回顾、脚本资源、分段掩护、折返救援、五人进楼和退回章节页。搜索 `Northline defence player OK`。在 Player-logs 的 player 目录按文件名排列 `nlbench_defence_*.png` 即可按剧情顺序查看各节画面。Windows 使用软件渲染，不能用来判断玩家显卡的实际帧率。

## 许可证与额度

在仓库 **Settings → Secrets and variables → Actions → New repository secret** 中配置。不要通过聊天或源码传递凭据。此工作流固定使用 GameCI Unity Builder 6.0.1 和 CLI v0.1.83，采用其 [账户激活流程](https://github.com/game-ci/cli/blob/v0.1.83/dist/platforms/ubuntu/steps/activate.sh)。使用符合 Unity 条款且有可用席位的账户。

- Personal 使用 `UNITY_EMAIL` 和 `UNITY_PASSWORD`。Pro 序列号方式再添加 `UNITY_SERIAL`。不要同时保存无关的序列号。账户登录策略或双重验证可能限制无人值守登录，请保留账户安全设置。
- 检查模式不读取 Unity 账号。编辑器阶段只从 main 分支运行。仓库写入者可能修改工作流，使用前应审阅最新提交并限制写权限。
- 私有仓库会消耗 GitHub Actions 额度。Windows 执行时间、构建产物和日志占用另计。不要仅依据任务超时时间估算实际费用。工作流不改变付费设置。构建完成后可提前删除不需要的产物。
- 构建镜像压缩后约 5.9 GB，还需要解压、工程导入和打包空间。若磁盘不足，检查工作流的 df 输出和 Docker 报错。更换 Unity 时同步调整镜像、引用程序集和校验和。

## 看懂失败

1. check 失败先看下载、校验和、编辑器版本或 C# 编译错误。单独复现可在 Linux 仓库根目录运行 `bash Unity/tools/check-ci.sh`，需安装 Git、curl、unzip 和 .NET SDK 或 Mono。
2. editor 失败先区分账号激活、包导入和对局断言。缺凭据时工作流会在下载镜像前停止。镜像下载后出现 Invalid Credential 表示 Unity 未接受非交互登录。请到 Unity ID 网站核实邮箱登录方式，检查 GitHub 中的两项密钥是否对应 Unity 账户。遇到额外设备验证或双重验证时应保留安全设置，不要反复重试。原场景生成依赖仓库根的 Client 与 Tools，不能只克隆 Unity 子目录。
3. Windows 包在启动测试之前上传。查看 `Player-logs` 里的 `startup.log` 和 `render.log`。第一次用 `-northline-verify` 检查视角、落地、字体及菜单，同时自动演练第一章并输出十张剧情截图，覆盖开场、王越、刘浩翔、器材室蹲姿、连廊蹲行、实验室、教务处、二号院、接应和车厢。默认另存角色近景。使用 `-northline-verify -northline-story-reel` 才额外采集每秒 24 帧的无声片段。hand、stride 为检查模型的独立机位，hide、follow、lab、carry 保留第一人称界面。按前缀分组再按序号合成视频。第二次使用 `-nl-quality 1 -northline-bench 18 -northline-photo` 运行人机对局。只要包已下载且任务未取消，启动检查失败也会继续尝试对局。两次均需正常退出。软件渲染帧率不能用来评价玩家电脑。
   - 解压后检查 `player/nlbench1.png` 的第一人称模型、`nlbench2.png` 的准星和界面、`nlbench_p*.png` 的人物身体及动作。PNG 数量正确仍可能有模型缺失。
   - 若只有人物投影，查看 editor 日志的 `Northline render`。首次导入前，GraphicsSettings 和 QualitySettings 应引用跟踪在 Git 中的 `CampusURP.asset`。glTFast 6.22 会缓存首次识别的渲染管线。关闭后重开编辑器，在备份手工改动后执行 Northline → Rebuild generated campus 可以复查旧缓存。
4. 自己电脑测试时解压整个包，直接运行 `战犬：决战工附.exe`。要采集渲染截图，可在有显卡的 Windows 终端运行 `& '.\战犬：决战工附.exe' -northline-bench 18 -northline-photo`。跨设备联机和操作手感需要另测。

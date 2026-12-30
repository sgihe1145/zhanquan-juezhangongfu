# 0055 防线 · 制作与验证记录

以 Unity 原工程为基础。保留原有角色档案、控件、暂停、字体、音效、场景资源与前三章编号。没有把上传的 Word 文档放到公开仓库。

| 源码节点 | 改动与复查重点 |
| --- | --- |
| [239ae1e](https://github.com/sgihe1145/zhanquan-juezhangongfu/commit/239ae1e) | 解耦章节编号与阅读顺序。加入前传和第四至六章的对白、操作与状态转换。 |
| [d5b3609](https://github.com/sgihe1145/zhanquan-juezhangongfu/commit/d5b3609) | 把脚本接入实时场景、镜头、角色、音频、键鼠和触屏。新增原创器乐段 Whistle，按情节进入和淡出。 |
| [9b151be](https://github.com/sgihe1145/zhanquan-juezhangongfu/commit/9b151be) | 三段记忆交互，人物视角与[校读表](Chronology.md)。按 Word 的 2,921 个非空段落定位，85 节映射到 55 个存档点。 |
| [522f2ff](https://github.com/sgihe1145/zhanquan-juezhangongfu/commit/522f2ff) | 从回放发现布景丢失。先合并环境网格，再装配角色，检查每次场景切换后的物件。 |
| [fcfbf6c](https://github.com/sgihe1145/zhanquan-juezhangongfu/commit/fcfbf6c) | 检查上一动作松手再点按、逆序搜寻、直接从各节继续及连续通关。 |
| [b9f0c6a](https://github.com/sgihe1145/zhanquan-juezhangongfu/commit/b9f0c6a) | 调低搜寻镜头，修复横梁遮挡。按骨骼位置对齐背负者、乘员、手和拖绳。 |
| [f8e6a67](https://github.com/sgihe1145/zhanquan-juezhangongfu/commit/f8e6a67) | 安卓选章后静止不动，发现搜索初始视角落在后墙外。扩大镜头空间，补测第一步之前的画面。保留 IL2CPP 运行时创建几何体用到的碰撞组件。 |

## 复查方法

1. 在 Unity 运行 StoryChecks 与 ShieldChecks。ChronicleProbe 从五篇共 39 个检查点各重放六次，改变时间步长、辅助模式、选择和查看顺序。另测没有输入时不能通关、重新尝试与连续转场。需同时核对旧三章原有检查。
2. Windows 的 `-northline-verify` 在前三章回放结束后继续回放两篇前传与第四至六章。查找五行 `Northline timeline player OK` 和最后的 `Northline full timeline complete`，以及前三章分别对应的 story、defence 和 shield 成功记录。静音回放跳过阅读等待，输入仍受推进条件限制，不用它估计正常通关时间。
3. Windows 图形回放保存 `nlbench_memory_*`、`nlbench_timeline_*`、静止入场 `nlbench_entry_*` 和走到物品旁的 `nlbench_inspect_*`。人工查看线索遮挡、道具和手部相对位置。
4. 运行 `android.yml` 时传入对应的 Windows 运行编号。在模拟器中用点击进入第二、三章和空战前传。随后用 `--es northlineTest chronicle` 启动程序内回放，检查 Handset-evidence 的 `chronicle.log` 和 `search.png`。另测 Windows 主机和 Android 客户端在转发环境中的对战。
5. 新玩家盲测时，在每次切线后请玩家先说出此时的身份、与上一段的先后关系、眼前的目标和必须回去的人。尤其留意 99-07 和后文车辆的区分、门内外各自知道什么，以及第五章亲历与第六章收到的消息有何区别。记录第一次需要提示的具体小节。

## 验收范围

本次为压缩改编。部分冲突和伤亡转为画外音效、字幕与静默，多个场景复用同类布景，部分人物是通用替身。交互回应改变当下的对白或节奏，主线固定。自动检查验证可推进性，无法判断读者是否理解了所有动机、玩家情绪或艺术水准。新玩家盲测、实体手机性能、运营商之间的连接以及全流程人工听感仍待验证。

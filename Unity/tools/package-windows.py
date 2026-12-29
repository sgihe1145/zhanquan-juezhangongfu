from pathlib import Path
import hashlib,zipfile,sys,subprocess
# Run from the repository root with the downloaded artifact, output name and tested commit.
art=Path(sys.argv[1])
package=Path(sys.argv[2])
commit=sys.argv[3]
def gitblob(path):
 return subprocess.check_output(['git','show',commit+':'+path])
notes='''战犬：决战工附
八篇剧情与跨端联机  |  Windows x64

使用资源管理器的「全部解压缩」，再运行「战犬：决战工附.exe」。
保留同目录的 Data 文件夹、UnityPlayer.dll 和其他配套文件。无需安装 Unity。

在主菜单按 C 打开剧情，按 7 选择空战前传，按 Enter 开始。
按 7、8、1 到 6 依次选择两篇前传与六章正文。左右方向键可以选择已解锁的小节。
每章分别记录进度，进入新小节时自动存档。第二、三章限时动作失败会回到当前动作开头。

操作
WASD 移动，鼠标转向，Shift 跑步。
对话时按空格、Enter 或单击继续。T 切换自动翻页，行动仍需自己完成。
C 切换蹲姿。靠近目标后按住 E 帮助队友或拾取物品。
出现掩护提示时按住鼠标左键。第三章用鼠标瞄准，打空自动换弹。
最后两百米按住 W 往前跑，呼气时按住 E，吸气时松开。跟上节奏可以提速。
H 开关辅助。开启后限时动作不会导致失败。
Esc 暂停，按左右键回看对白，在暂停菜单按 R 可重玩本节。
F3 切换画质。卡顿时可选流畅。
主菜单按 B 进入对战。按 L 进入联机大厅，建议使用「联机启动.cmd」保持切到其他窗口时游戏继续运行。
异地建房后复制邀请码私发给朋友，朋友复制后在游戏中点「粘贴邀请码加入」。
若长时间等待，可由朋友发回连码，房主点「粘贴回连码」。两个码都含地址与房间凭据，请勿公开。
不需要安装外部组网工具。受限网络可能无法直连，当前无托管中继。
同一局域网也可以用房主内网 IP 加入。客机准备后，房主点开始，最多五名真人。

本作为虚构反战故事，包含突发声响、闪光及同伴离世情节。
过场以实时三维演出、中文字幕和环境音效呈现，未制作对白配音。
素材许可与署名请见 Credits 文件夹。

https://github.com/sgihe1145/zhanquan-juezhangongfu
'''.replace('\n','\r\n')
if subprocess.run(['git','cat-file','-e',commit+':Unity/Assets/Northline/DefusalRound.cs'],stderr=subprocess.DEVNULL).returncode==0:
 guide="""八篇剧情与跨端联机  |  Windows x64
3 对 3 爆破行动  |  Windows x64

主菜单默认选中「爆破行动」。B 开始人机局，N 换队，M 切模式。L 联机，请让朋友使用同版 Windows 包。
每人每回合一条命，第 7 局换边，先胜 7 局获胜，6 比 6 平局。
购买阶段有 12 秒。B 开关商店，鼠标或 1 至 7 购买，起始资金 800，第一局可买护甲或手雷。
A 区在二号院露天操场，B 区在地下安全屋前厅，找雷达上标「下」的蓝色坡道。进攻方靠近掉落装置自动拾取。
停稳按住 E 安装 3 秒或拆除 6 秒。工具可缩短至 4 秒。倒计时 40 秒，启动后仍须拆除。
左键开火，右键瞄准，V 或滚轮切枪，R 换弹，G 按住准备松开投掷，F 检视，Tab 查看战绩。
存活保留装备，换边重置。出局后自动观战队友。
"""
 if subprocess.run(['git','cat-file','-e',commit+':Unity/Assets/Northline/Bindings.cs'],stderr=subprocess.DEVNULL).returncode==0:
  guide=guide.replace('同版 Windows 包','同一版本的 Windows 或安卓安装包').replace('购买阶段有 12 秒','购买阶段有 8 秒')
  guide+="""准备期选择另一把主武器，原枪自动按原价抵扣。更贵的补差价，便宜的退差价，余额最高 12000。
行动中按 T 或 3 切刀，持刀跑得更快，按左键挥刀。再按 T 返回枪械。
按 J 丢下当前枪械。靠近地面枪械后，J 优先拾取或换枪，余弹与备弹随枪保留。
主菜单右上角「自定义键位」可更改对战键盘和鼠标操作。以下说明使用默认键位，剧情按键独立。
"""
 notes=notes.replace('八篇剧情与跨端联机  |  Windows x64',guide.replace('\n','\r\n').rstrip())
extras={'START-HERE.txt':notes.encode('utf-8-sig')}
for name in ['DejaVu','Library','Noto','PolyHaven','Runner']:
 extras['Credits/'+name+'.txt']=gitblob('Client/legal/'+name+'.txt')
extras['Credits/Rocketbox.txt']=gitblob('Unity/Assets/StreamingAssets/Rocketbox.txt')
extras['联机启动.cmd']=('@echo off\r\nchcp 65001 >nul\r\nstart "" /D "%~dp0" "%~dp0战犬：决战工附.exe" -runInBackground\r\n').encode('utf-8')
import shutil
shutil.copyfile(art,package)
with zipfile.ZipFile(package,'a',zipfile.ZIP_DEFLATED) as target:
 for k,v in extras.items():target.writestr(zipfile.ZipInfo(k,(2026,12,22,0,0,0)),v)
with zipfile.ZipFile(package) as packed,zipfile.ZipFile(art) as src:
 names=packed.namelist()
 assert len(names)==len(set(names)) and set(names)==set(extras)|set(src.namelist())
 assert '战犬：决战工附.exe' in names and 'UnityPlayer.dll' in names
 assert not any(Path(n).is_absolute() or '..' in Path(n).parts for n in names)
 for n in src.namelist():
  assert packed.getinfo(n).CRC==src.getinfo(n).CRC and packed.getinfo(n).file_size==src.getinfo(n).file_size
 assert packed.testzip() is None
 for n in extras:assert packed.read(n)==extras[n]
 print('Verified',len(src.namelist()),'unchanged Unity player entries and',len(extras),'extras')
with package.open('rb') as inp:hash=hashlib.file_digest(inp,'sha256').hexdigest()
Path('sha256.txt').write_text(hash+'  '+package.name+'\n')
print(package.stat().st_size,hash)

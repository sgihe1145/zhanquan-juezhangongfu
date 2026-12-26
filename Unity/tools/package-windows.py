from pathlib import Path
import hashlib,zipfile,sys,subprocess
# Run from the repository root with the downloaded artifact, output name and tested commit.
art=Path(sys.argv[1])
package=Path(sys.argv[2])
commit=sys.argv[3]
def gitblob(path):
 return subprocess.check_output(['git','show',commit+':'+path])
notes='''战犬：决战工附
双章剧情与跨端联机  |  Windows x64

使用资源管理器的「全部解压缩」，再运行「战犬：决战工附.exe」。
保留同目录的 Data 文件夹、UnityPlayer.dll 和其他配套文件。无需安装 Unity。

在主菜单按 C 打开剧情，按 2 选择《血肉防线》，按 Enter 开始。
按 1 可回到第一章。左右方向键可以选择已解锁的小节。
每章分别记录进度，进入新小节时自动存档。第二章限时动作失败会回到当前动作开头。

操作
WASD 移动，鼠标转向，Shift 跑步。
对话时按空格、Enter 或单击继续。T 切换自动翻页，行动仍需自己完成。
C 切换蹲姿。靠近目标后按住 E 帮助队友或拾取物品。
出现掩护提示时按住鼠标左键。按提示切换蹲下和起身，再继续掩护。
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

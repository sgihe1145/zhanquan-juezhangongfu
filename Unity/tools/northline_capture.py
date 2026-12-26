"""Local companion to cg960/video-to-3d-mocap (cb52a69). Send only the output ZIP.

Put this file next to cli.py. Supply either video paths or already exported folders.
Uses the current Python environment, so run it with the project's venv interpreter.
"""
import argparse
import json
from pathlib import Path
import subprocess
import sys
from time import strftime
from zipfile import BadZipFile, ZipFile, ZIP_DEFLATED

import numpy as np

CORE = ("Hips", "Spine", "Spine1", "Spine2", "Neck", "Head") + tuple(
    side + part for side in ("Left", "Right")
    for part in ("Shoulder", "Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot", "ToeBase")
)
OUTPUTS = ("person_01.npz", "person_01.bvh")


def inspect(folder):
    """Check the two exports agree. This cannot detect every pose estimation error."""
    npz, bvh = (folder / name for name in OUTPUTS)
    with np.load(npz, allow_pickle=False) as data:
        names = [str(x).split(":")[-1] for x in data["joint_names"]]
        missing = set(CORE).difference(names)
        if missing or len(set(names)) != len(names):
            raise ValueError(f"骨骼缺失或重复 {sorted(missing)}")
        fps = float(data["fps"])
        start, total = int(data["frame_start"]), int(data["total_frames"])
        root, rot = data["root_pos"], data["local_rots"]
        n = len(root)
        if not (1 <= fps <= 240 and 0 <= start and 2 <= n <= total - start):
            raise ValueError("帧率或动作区间无效")
        if root.shape != (n, 3) or rot.shape != (n, len(names), 3, 3):
            raise ValueError("骨骼旋转或根节点尺寸错误")
        if not all(np.isfinite(x).all() for x in (root, rot, data["offsets"])):
            raise ValueError("检测到无效数值")
        if not np.allclose(np.linalg.det(rot), 1, atol=.01):
            raise ValueError("旋转矩阵异常")
        if not np.allclose(rot.swapaxes(-2, -1) @ rot, np.eye(3), atol=.01):
            raise ValueError("旋转矩阵非正交")
    lines = bvh.read_text(encoding="utf-8").splitlines()
    marker = lines.index("MOTION")
    cols = sum(int(row.split()[1]) for row in lines[:marker] if row.strip().startswith("CHANNELS "))
    if int(lines[marker + 1].split(":")[1]) != total or len(lines[marker + 3:]) != total:
        raise ValueError("BVH 和 NPZ 总帧数不一致")
    if abs(float(lines[marker + 2].split(":")[1]) * fps - 1) > .001:
        raise ValueError("两种格式帧率不一致")
    rows = np.array([row.split() for row in lines[marker + 3:]], dtype=float)
    if cols < 6 or rows.shape != (total, cols) or not np.isfinite(rows).all():
        raise ValueError("BVH 数据不完整")
    if not np.allclose(rows[start:start + n, :3] * .01, root, atol=.0001):
        raise ValueError("两种格式的根节点轨迹不一致")
    return dict(fps=fps, total_frames=total, first_tracked=start, tracked=n, joints=len(names),
                core=len(CORE), check_trim=start > fps*.5 or total-start-n > fps*.5)


def export(source, output):
    if source.is_dir():
        return source
    if not source.is_file() or source.suffix.lower() not in {".mp4", ".mov", ".avi"}:
        raise ValueError(f"请指定视频或导出文件夹 {source}")
    cli = Path(__file__).resolve().with_name("cli.py")
    if not cli.is_file():
        raise ValueError("请先把本脚本放到视频动捕项目的 cli.py 旁边")
    # The upstream CLI clears old person_* files. Only pass a fresh subfolder.
    output.mkdir()
    subprocess.run([sys.executable, str(cli), str(source.resolve()), "-o", str(output.resolve()),
                    "--max-persons", "1", "--backend", "lite", "--fps", "30", "--no-blender"],
                   cwd=cli.parent, check=True)
    return output


def package(inputs, target):
    target.mkdir(parents=True, exist_ok=False)
    files, records = [], []
    for i, source in enumerate(inputs, 1):
        label = f"{i:02d}_" + (source.resolve().name if source.is_dir() else source.stem)
        folder = export(source, target / label)
        meta = inspect(folder)
        records.append(dict(clip=label, **meta))
        files.extend((folder / name, f"{label}/{name}") for name in OUTPUTS)
        print(label, meta)
        if meta["check_trim"]:
            print("请检查片头、片尾是否有识别中断。")
    # Never include the source, overlay, absolute paths or other files from the output tree.
    result = target / "Northline-Motion.zip"
    with ZipFile(result, "x", compression=ZIP_DEFLATED) as bundle:
        for path, label in files:
            bundle.write(path, label)
        bundle.writestr("clips.json", json.dumps(records, indent=2, ensure_ascii=False))
    return result


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description="单人动作转换与打包，可一次传入多条视频或已导出的目录")
    ap.add_argument("inputs", type=Path, nargs="+")
    args = ap.parse_args()
    try:
        print("已生成", package(args.inputs, Path.cwd() / strftime("Northline-%Y%m%d-%H%M%S")))
    except (BadZipFile, OSError, ValueError, IndexError, KeyError, subprocess.CalledProcessError) as ex:
        sys.exit(f"转换或检查失败，请查看上方日志。{ex}")

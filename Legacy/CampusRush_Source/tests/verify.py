"""Run the UI and loopback checks with Python 3.9+ and Godot 4.7.2 on PATH."""
import os
import pathlib
import shutil
import subprocess
import tempfile
import time

HERE = pathlib.Path(__file__).resolve().parent
GAME = HERE.parent / "Rush"
ENGINE = os.environ.get("GODOT", "godot")


def verify(project, temp):
    base = [ENGINE, "--headless", "--path", str(project)]
    subprocess.run(base + ["--import"], timeout=120, check=True)
    tests = [
        ("ui_tests", [""], "TEST DONE"),
        ("lan", list("01234"), "status=true"),
        ("second", ["host", "client"], "PASS 2 rounds"),
    ]
    for test, clients, expected in tests:
        jobs = []
        try:
            for i, arg in enumerate(clients):
                path = temp / f"{test}_{i}.log"
                cmd = base + ["--script", str(HERE / (test + ".gd")), "--", arg]
                user = temp / f"user_{i}"
                user.mkdir(exist_ok=True)
                env = dict(os.environ, XDG_DATA_HOME=str(user), APPDATA=str(user))
                with path.open("wb") as log:
                    process = subprocess.Popen(cmd, env=env, stdout=log, stderr=subprocess.STDOUT)
                jobs.append((process, path))
                if len(clients) > 1:
                    time.sleep(1.5 if not i else 0.18)
            ok = True
            for process, path in jobs:
                status = process.wait(timeout=35)
                result = path.read_text(encoding="utf-8", errors="replace")
                print(result)
                ok &= status == 0 and expected in result and "ERROR:" not in result and "FAIL" not in result
            if not ok:
                raise RuntimeError(f"Check failed for {test}")
        finally:
            for process, _ in jobs:
                if process.poll() is None:
                    process.kill()
                    process.wait()
    print("All checks passed.")


if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as folder:
        root = pathlib.Path(folder)
        project = root / "Rush"
        shutil.copytree(GAME, project, ignore=shutil.ignore_patterns(".godot"))
        cfg = project / "project.godot"
        cfg.write_text(cfg.read_text(encoding="utf-8").replace(
            'config/name="Campus Rush"', 'config/name="Campus Rush Tests"'), encoding="utf-8")
        verify(project, root)

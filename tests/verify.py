"""Python 3.9+ / Godot 4.7.2 · no external packages required."""
import os
import subprocess
import tempfile
import time
from pathlib import Path

tests = Path(__file__).resolve().parent
engine = os.environ.get("GODOT", "godot")
project = tests.parent / "Client"


def run(temp, script, args, expected, *, fixed=False):
    jobs = []
    try:
        for i, arg in enumerate(args):
            user = temp / f"user_{i}"
            user.mkdir(exist_ok=True)
            output = temp / f"{script}_{i}.log"
            env = dict(os.environ, XDG_DATA_HOME=str(user), APPDATA=str(user))
            cmd = [engine, "--headless", "--path", str(project), "--script", str(tests / (script + ".gd"))]
            if fixed:
                cmd += ["--fixed-fps", "60", "--quit-after", "33300"]
            with output.open("wb") as log:
                job = subprocess.Popen(cmd + ["--", arg], env=env, stdout=log, stderr=subprocess.STDOUT)
            jobs.append((job, output))
            if len(args) > 1:
                time.sleep(2 if not i else 0.4)
        results = []
        for job, output in jobs:
            code = job.wait(timeout=100)
            result = output.read_text(encoding="utf-8", errors="replace")
            print(result)
            results.append(code == 0 and expected in result and "ERROR:" not in result and "FAIL" not in result)
        if not all(results):
            raise RuntimeError(f"Check failed for {script}")
    finally:
        for job, _ in jobs:
            if job.poll() is None:
                job.kill()
                job.wait()


if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as folder:
        temp = Path(folder)
        subprocess.run([engine, "--headless", "--path", str(project), "--import"], timeout=240, check=True)
        run(temp, "campus_modes", [""], "Campus checks passed", fixed=True)
        run(temp, "rooms", [""], "Rooms passed", fixed=True)
        run(temp, "depot", [""], "Depot checks passed")
        run(temp, "terrace", [""], "Terrace checks passed", fixed=True)
        run(temp, "garden", [""], "Garden checks passed", fixed=True)
        run(temp, "check", [""], "TEST DONE")
        run(temp, "standoff", [""], "Returners dispatched: true")
        run(temp, "sim", [""], "End [", fixed=True)
        run(temp, "lan", list("01234"), "status=true")
        run(temp, "operations", [""], "Sector tests passed", fixed=True)
        for op in ["1", "2", "3", "4"]:
            run(temp, "campaign", [op], "Full round passed", fixed=True)
        run(temp, "sector_lan", list("01234"), "status=true")
        run(temp, "sector_lan", list("56789"), "status=true")
        print("All checks passed.")

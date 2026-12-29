"""
[S-24782] The renders and checks the release pipeline draws on Windows 10's line: python scripts/windows10-renders.py <Themia.exe> <out>

Without `--check desk-files`: a runner's shell refuses some of what it does on any Windows, so it is compared between two of them
instead (.github/workflows/desk-files.yml). Each command's output is <out>/<name>.txt; exit 1 when one fails or runs past its time.
"""

import subprocess
import sys
from pathlib import Path

TIMEOUT = 420

RUNS = {
    "clock": ["--render", "widget", "Clock", "{out}/clock.png"],
    "weather": ["--render", "widget", "weatherForecast", "{out}/weather.png", "--state", "sample"],
    "notes": ["--render", "widget", "Notes", "{out}/notes.png", "--state", "sample"],
    "iconpicker": ["--render", "iconpicker", "{out}/iconpicker.png"],
    "layout-editor": ["--render", "layout-editor", "{out}/layout-editor.png"],
    "menu": ["--render", "menu", "{out}/menu"],
    "editbar": ["--render", "editbar", "{out}/editbar", "--only", "bar"],
    "general": ["--render", "editbar", "{out}/general", "--only", "general"],
    "desktop": ["--render", "desktop", "{out}/desktop-icons"],
    "desktop-menu": ["--check", "desktop-menu", "{out}/desktop-menu.out.txt"],
    "desktop-items": ["--check", "desktop-items", "{out}/desktop-items.out.txt"],
    "desk-select": ["--check", "desk-select", "{out}/desk-select/out.txt"],
    "display-changes": ["--check", "display-changes", "{out}/display-changes.out.txt"],
}

def main() -> int:
    exe, out = Path(sys.argv[1]).resolve(), Path(sys.argv[2]).resolve()
    failed = []
    for name, args in RUNS.items():
        (out / "desk-select").mkdir(parents=True, exist_ok=True)
        with open(out / f"{name}.txt", "wb") as log:
            command = [str(exe), *(a.replace("{out}", str(out)) for a in args)]
            try:
                code = subprocess.run(command, stdout=log, stderr=subprocess.STDOUT, timeout=TIMEOUT).returncode
            except subprocess.TimeoutExpired:
                code = f"no end after {TIMEOUT} s"
        print(f"{'ok  ' if code == 0 else 'FAIL'} {name}{'' if code == 0 else f' ({code})'}", flush=True)
        if code != 0:
            failed.append(name)

    print(f"windows10-renders: {'FAIL: ' + ', '.join(failed) if failed else 'PASS'}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())

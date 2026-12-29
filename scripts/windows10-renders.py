"""
[S-24782] The renders and checks the release pipeline draws on Windows 10's line: python scripts/windows10-renders.py <Themia.exe> <out>

Each command's output is <out>/<name>.txt; exit 1 when one fails or runs past its time.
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
    "desk-files": ["--check", "desk-files", "{out}/desk-files/out.txt"],
    "display-changes": ["--check", "display-changes", "{out}/display-changes.out.txt"],
}

# Checks whose windows must have the focus: the runner's own console holds it on the desktop it runs on.
OWN_DESKTOP = {"desk-files"}


def main() -> int:
    exe, out = Path(sys.argv[1]).resolve(), Path(sys.argv[2]).resolve()
    failed = []
    for name, args in RUNS.items():
        for folder in ("desk-select", "desk-files"):
            (out / folder).mkdir(parents=True, exist_ok=True)
        with open(out / f"{name}.txt", "wb") as log:
            command = [str(exe), *(a.replace("{out}", str(out)) for a in args)]
            if name in OWN_DESKTOP:
                command = [sys.executable, str(Path(__file__).with_name("own-desktop.py")), str(out / f"{name}.own.txt"), str(TIMEOUT - 20), *command]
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

"""
[S-24782] Whether this Windows has every function Themia imports: each [LibraryImport] of src/ looked up in its DLL, as the
first call of it would. Run on the oldest Windows Themia is offered for (the release pipeline does, on Windows Server 2022, the
last of Windows 10's line a runner has); a function that is missing there throws at its first call, wherever that is.

    python scripts/windows-check.py            exit 1 when one is missing that MAY_LACK does not name
"""

import ctypes
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent

# What an older Windows may lack: the code asks for it and does without (each with where).
MAY_LACK: dict[str, str] = {}

IMPORT = re.compile(r"\[LibraryImport\((?P<args>[^\]]*)\)\](?P<rest>.*?)\bpartial\s+[\w.*?<>]+\s+(?P<name>\w+)\s*\(", re.S)


def imports(text: str, constants: dict[str, str]):
    """(dll, entry point) of every [LibraryImport] in a source file."""
    for match in IMPORT.finditer(text):
        args = match["args"]
        first = args.split(",")[0].strip()
        dll = first.strip('"') if first.startswith('"') else constants.get(first.split(".")[-1], first)
        entry = re.search(r'EntryPoint\s*=\s*"([^"]+)"', args)
        yield dll, entry[1] if entry else match["name"]


def main() -> int:
    files = [ROOT / f for f in subprocess.run(["git", "ls-files", "src/*.cs"], cwd=ROOT, capture_output=True, text=True, check=True).stdout.split("\n") if f]
    texts = [f.read_text(encoding="utf-8-sig") for f in files]
    constants = dict(re.findall(r'const string (\w+) = "([\w.\-]+\.(?:dll|drv|cpl))"', "\n".join(texts)))
    wanted = sorted({pair for text in texts for pair in imports(text, constants)})
    if len(wanted) < 100:
        print(f"windows-check: FAIL (only {len(wanted)} imports found: the pattern no longer reads the sources)")
        return 1

    kernel = ctypes.WinDLL("kernel32", use_last_error=True)
    kernel.LoadLibraryExW.restype = ctypes.c_void_p
    kernel.LoadLibraryExW.argtypes = [ctypes.c_wchar_p, ctypes.c_void_p, ctypes.c_uint32]
    kernel.GetProcAddress.restype = ctypes.c_void_p
    kernel.GetProcAddress.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
    missing = 0
    for dll, entry in wanted:
        module = kernel.LoadLibraryExW(dll if "." in dll else dll + ".dll", None, 0x800)  # LOAD_LIBRARY_SEARCH_SYSTEM32
        if entry.startswith("#"):
            found = module and kernel.GetProcAddress(module, int(entry[1:]))
        else:
            found = module and any(kernel.GetProcAddress(module, ctypes.cast(ctypes.c_char_p((entry + end).encode()), ctypes.c_void_p)) for end in ("", "W"))
        if not found:
            why = MAY_LACK.get(f"{dll}!{entry}")
            print(f"{'ok  ' if why else 'FAIL'} {dll}!{entry} is not on this Windows{': ' + why if why else ''}")
            missing += why is None

    print(f"windows-check: {'FAIL (' + str(missing) + ')' if missing else 'PASS'}, {len(wanted)} functions on Windows {sys.getwindowsversion().build}")
    return 1 if missing else 0


if __name__ == "__main__":
    sys.exit(main())

"""
[S-24782] Whether this Windows has every function Themia imports: each [LibraryImport] of src/ looked up in its DLL, as the
first call of it would. Run on the oldest Windows Themia is offered for (the release pipeline does, on Windows Server 2022, the
last of Windows 10's line a runner has); a function that is missing there throws at its first call, wherever that is. And whether
its icon font has every icon the app names (Glyphs, the styles' pictures): one it lacks is drawn as an empty box ([S-24781]).

    python scripts/windows-check.py            exit 1 when one is missing
"""

import ctypes
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent

ICON = re.compile(r"(?:\bFrom\(|StyleOption\.Of\([^\n]*, )0x([0-9A-F]{4})(?:, 0x([0-9A-F]{4}))?\)")

IMPORT = re.compile(r"\[LibraryImport\((?P<args>[^\]]*)\)\](?P<rest>.*?)\bpartial\s+[\w.*?<>]+\s+(?P<name>\w+)\s*\(", re.S)


def imports(text: str, constants: dict[str, str]):
    """(dll, entry point) of every [LibraryImport] in a source file."""
    for match in IMPORT.finditer(text):
        args = match["args"]
        first = args.split(",")[0].strip()
        dll = first.strip('"') if first.startswith('"') else constants.get(first.split(".")[-1], first)
        entry = re.search(r'EntryPoint\s*=\s*"([^"]+)"', args)
        yield dll, entry[1] if entry else match["name"]


def icon_font() -> tuple[str, set[int]]:
    """The font XAML draws icons in here, and the private-use characters it has."""
    user, gdi = ctypes.WinDLL("user32"), ctypes.WinDLL("gdi32")
    user.GetDC.restype = gdi.CreateFontW.restype = gdi.SelectObject.restype = ctypes.c_void_p
    gdi.SelectObject.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
    dc = ctypes.c_void_p(user.GetDC(None))
    codes = range(0xE000, 0xF900)
    text = "".join(map(chr, codes))
    for face in ("Segoe Fluent Icons", "Segoe MDL2 Assets"):
        font = gdi.CreateFontW(-16, 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 0, 0, face)
        gdi.SelectObject(dc, font)
        got = ctypes.create_unicode_buffer(32)
        gdi.GetTextFaceW(dc, 32, got)
        if got.value == face:
            found = (ctypes.c_uint16 * len(text))()
            gdi.GetGlyphIndicesW(dc, text, len(text), found, 1)
            return face, {code for code, index in zip(codes, found) if index != 0xFFFF}
    return "no icon font", set()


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
            print(f"FAIL {dll}!{entry} is not on this Windows")
            missing += 1

    face, has = icon_font()
    eleven = sys.getwindowsversion().build >= 22000
    icons = {int(older if older and not eleven else code, 16) for text in texts for code, older in ICON.findall(text)}
    for code in sorted(icons - has):
        print(f"FAIL the icon {code:04X} is not in {face}")
        missing += 1

    print(f"windows-check: {'FAIL (' + str(missing) + ')' if missing else 'PASS'}, {len(wanted)} functions and {len(icons)} icons ({face}) on Windows {sys.getwindowsversion().build}")
    return 1 if missing else 0


if __name__ == "__main__":
    sys.exit(main())

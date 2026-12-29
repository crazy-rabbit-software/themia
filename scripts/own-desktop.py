"""Run a program on a Windows desktop of its own ([S-23200]): python scripts/own-desktop.py <log> <timeout s> <exe> [args...]

Its windows, their focus and any prompt stay off the user's screen; what it prints goes to <log>. Ends with the program's exit
code, or 99 when the time ran out (the program started here, and only that, is ended then). For checks whose windows become active,
such as `Themia.exe --check desk-files`. Not for real input: SendInput reaches the user's own desktop only.
"""
import ctypes
import ctypes.wintypes as w
import msvcrt
import os
import subprocess
import sys

user32 = ctypes.WinDLL("user32", use_last_error=True)
kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)

GENERIC_ALL = 0x10000000
STARTF_USESTDHANDLES = 0x100
WAIT_TIMEOUT = 0x102
TIMED_OUT = 99


class StartupInfo(ctypes.Structure):
    _fields_ = [
        ("cb", w.DWORD), ("reserved", w.LPWSTR), ("desktop", w.LPWSTR), ("title", w.LPWSTR),
        ("x", w.DWORD), ("y", w.DWORD), ("width", w.DWORD), ("height", w.DWORD),
        ("columns", w.DWORD), ("rows", w.DWORD), ("fill", w.DWORD), ("flags", w.DWORD),
        ("show", w.WORD), ("reserved2_size", w.WORD), ("reserved2", w.LPVOID),
        ("stdin", w.HANDLE), ("stdout", w.HANDLE), ("stderr", w.HANDLE),
    ]


class ProcessInformation(ctypes.Structure):
    _fields_ = [("process", w.HANDLE), ("thread", w.HANDLE), ("pid", w.DWORD), ("tid", w.DWORD)]


user32.CreateDesktopW.restype = w.HANDLE
user32.CreateDesktopW.argtypes = [w.LPCWSTR, w.LPCWSTR, w.LPVOID, w.DWORD, w.DWORD, w.LPVOID]
user32.CloseDesktop.argtypes = [w.HANDLE]
kernel32.CreateProcessW.argtypes = [
    w.LPCWSTR, w.LPWSTR, w.LPVOID, w.LPVOID, w.BOOL, w.DWORD, w.LPVOID, w.LPCWSTR,
    ctypes.POINTER(StartupInfo), ctypes.POINTER(ProcessInformation)]
kernel32.WaitForSingleObject.argtypes = [w.HANDLE, w.DWORD]
kernel32.TerminateProcess.argtypes = [w.HANDLE, w.UINT]
kernel32.GetExitCodeProcess.argtypes = [w.HANDLE, ctypes.POINTER(w.DWORD)]
kernel32.CloseHandle.argtypes = [w.HANDLE]


def fail(what: str) -> None:
    raise ctypes.WinError(ctypes.get_last_error(), what)


def windows_on(desktop) -> list[str]:
    """What stands open on the desktop, each window with the words in it: what a program that never ended may be waiting for."""
    seen: list[str] = []
    each = ctypes.WINFUNCTYPE(w.BOOL, w.HWND, w.LPARAM)

    def words(hwnd) -> str:
        text = ctypes.create_unicode_buffer(256)
        user32.InternalGetWindowText(w.HWND(hwnd), text, 256)
        return text.value

    def window(hwnd, _):
        if user32.IsWindowVisible(w.HWND(hwnd)):
            parts: list[str] = []
            child = each(lambda inner, _: parts.append(words(inner)) or True)
            user32.EnumChildWindows(w.HWND(hwnd), child, 0)
            kind = ctypes.create_unicode_buffer(256)
            user32.GetClassNameW(w.HWND(hwnd), kind, 256)
            if kind.value == "#32768":  # an open menu: its lines (MN_GETHMENU)
                menu = w.HMENU(user32.SendMessageW(w.HWND(hwnd), 0x01E1, 0, 0))
                for i in range(user32.GetMenuItemCount(menu)):
                    line = ctypes.create_unicode_buffer(256)
                    user32.GetMenuStringW(menu, i, line, 256, 0x400)
                    parts.append(line.value or "-")
            seen.append(f"{kind.value}: " + " | ".join(p for p in [words(hwnd), *parts] if p))
        return True

    user32.EnumDesktopWindows(w.HANDLE(desktop), each(window), 0)
    return seen


def main() -> int:
    if len(sys.argv) < 4:
        print(__doc__)
        return 64

    log, timeout, *command = sys.argv[1:]
    name = f"ThemiaCheck{os.getpid()}"
    desktop = user32.CreateDesktopW(name, None, None, 0, GENERIC_ALL, None)
    if not desktop:
        fail("CreateDesktop")

    try:
        with open(log, "wb") as out:
            handle = msvcrt.get_osfhandle(out.fileno())
            os.set_handle_inheritable(handle, True)
            start = StartupInfo()
            start.cb = ctypes.sizeof(start)
            start.desktop = f"WinSta0\\{name}"
            start.flags = STARTF_USESTDHANDLES
            start.stdout = start.stderr = handle
            process = ProcessInformation()
            line = ctypes.create_unicode_buffer(subprocess.list2cmdline(command))
            if not kernel32.CreateProcessW(None, line, None, None, True, 0, None, None, ctypes.byref(start), ctypes.byref(process)):
                fail("CreateProcess")

            try:
                if kernel32.WaitForSingleObject(process.process, int(float(timeout) * 1000)) == WAIT_TIMEOUT:
                    print("still open: " + ("\n            ".join(windows_on(desktop)) or "no window"))
                    kernel32.TerminateProcess(process.process, TIMED_OUT)
                    kernel32.WaitForSingleObject(process.process, 5000)
                code = w.DWORD()
                kernel32.GetExitCodeProcess(process.process, ctypes.byref(code))
            finally:
                kernel32.CloseHandle(process.thread)
                kernel32.CloseHandle(process.process)
    finally:
        user32.CloseDesktop(desktop)

    print(f"exit {code.value}" + (" (timed out)" if code.value == TIMED_OUT else ""))
    return code.value


if __name__ == "__main__":
    sys.exit(main())

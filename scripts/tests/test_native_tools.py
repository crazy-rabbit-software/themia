"""[S-25046] A package holds files of its own processor alone (scripts/native-tools.ps1)."""
import os
import struct
import subprocess
import tempfile
import unittest
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
X64, ARM64, X86 = 0x8664, 0xAA64, 0x14C


def pe(machine, managed=False, code=512):
    """The head of a PE file, as far as its machine type and its .NET header's place."""
    plus = machine != X86
    optional = bytearray(240)
    struct.pack_into('<H', optional, 0, 0x20B if plus else 0x10B)
    struct.pack_into('<I', optional, 4, code)
    if managed:
        struct.pack_into('<I', optional, (112 if plus else 96) + 14 * 8, 0x2008)
    head = b'MZ' + bytes(58) + struct.pack('<I', 0x80) + bytes(0x40)
    return head + b'PE\0\0' + struct.pack('<HHIIIHH', machine, 1, 0, 0, 0, len(optional), 0x22) + bytes(optional) + bytes(512)


def foreign(arch, files):
    with tempfile.TemporaryDirectory() as folder:
        package = os.path.join(folder, 'a.msix')
        with zipfile.ZipFile(package, 'w') as z:
            for name, data in files.items():
                z.writestr(name, data)
        script = os.path.join(ROOT, 'scripts', 'native-tools.ps1')
        run = subprocess.run(['powershell', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command',
                              f"$ErrorActionPreference = 'Stop'; . '{script}'; Get-ForeignBinaries '{package}' {arch}"],
                             capture_output=True, text=True, check=True)
        return run.stdout.split('\n')[:-1]


class ForeignBinaries(unittest.TestCase):
    FILES = {'Themia.exe': pe(ARM64), 'sub/left.dll': pe(X64), 'old.dll': pe(X86), 'any.winmd': pe(X86, managed=True),
             'de/left.dll.mui': pe(X86, code=0),
             'Some_ec.dll': pe(ARM64),
             'a.png': b'\x89PNG' + bytes(200), 'short.dll': b'MZ'}

    def test_S25046_an_arm64_package_names_every_file_of_another_processor(self):
        self.assertEqual(['sub/left.dll (0x8664)', 'old.dll (0x014C)'], foreign('arm64', self.FILES))

    def test_S25046_an_x64_package_likewise(self):
        self.assertEqual(['Themia.exe (0xAA64)', 'old.dll (0x014C)'], foreign('x64', self.FILES))


if __name__ == '__main__':
    unittest.main()

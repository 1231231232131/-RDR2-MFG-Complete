"""Reproduce the two native ASIs in Complete 1.0 from the exact upstream releases.
Run from the repository root with Python 3; no game installation is modified.
"""
import argparse
import hashlib
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()

def require(path, expected):
    if sha(path) != expected:
        raise ValueError(f"Unexpected SHA-256 for {path}")

if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--framegen", required=True, type=Path)
    p.add_argument("--unlocker", required=True, type=Path)
    p.add_argument("--out", default="build-native", type=Path)
    args = p.parse_args()
    require(args.framegen, "61CCBBD8DE0D9BC5378B388C32A96ACB82822387074BA6628302D7DF439C44C9")
    require(args.unlocker, "9E2173A119684B0352F3390CD762905239FFCC23AD52B1011949700C5D1E8FA7")
    scripts = Path(__file__).resolve().parent
    out = args.out.resolve()
    out.mkdir(exist_ok=True, parents=True)
    for name in ("RDR2FrameGen.asi", "RDR2Mfg03.asi"):
        if (out / name).exists():
            raise FileExistsError(out / name)
    with tempfile.TemporaryDirectory(prefix="rdr2mfg-build-") as t:
        temp = Path(t)
        src = temp / "work/rdr2framegen_release_100/RDR2FrameGen.asi"
        src.parent.mkdir(parents=True)
        shutil.copyfile(args.framegen, src)
        for version in ("RDR2MFG_Direct_v0.4", "RDR2MFG_Menu_v0.5", "RDR2MFG_Quality_v0.6"):
            (temp / "outputs" / version / "payload").mkdir(parents=True)
        for script in ("build04.py", "build05.py", "build06.py"):
            subprocess.run([sys.executable, str(scripts / script)], cwd=temp, check=True)
        fg = temp / "outputs/RDR2MFG_Quality_v0.6/payload/RDR2FrameGen.asi"
        require(fg, "25AB06567886CD85C6DD6F2181D422ED39EA90DBD7B1AC436E0C6599C0D1825C")
        # Same single-byte compatibility change as the original v0.3 installer.
        # This disables the conflicting Vulkan overlay symbol lookup in the copy.
        data = bytearray(args.unlocker.read_bytes())
        offset = 6981336
        before = b"vkEnumeratePhysicalDevices\0"
        if data[offset:offset+len(before)] != before:
            raise ValueError("Unexpected MFG Unlocker release layout")
        data[offset] = ord("X")
        if hashlib.sha256(data).hexdigest().upper() != "2E893F8B416568F78636EF1D116E2C3BEC8C14605C8D37617BA1B45AE81CD2B0":
            raise ValueError("Unexpected output SHA-256")
        shutil.copyfile(fg, out / "RDR2FrameGen.asi")
        (out / "RDR2Mfg03.asi").write_bytes(data)
        print("Native outputs match Complete 1.0:", out)

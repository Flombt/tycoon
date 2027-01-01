"""Read-only validation of an Android App Bundle produced by Snowlift."""
from pathlib import Path
import argparse
import struct
import subprocess
import xml.etree.ElementTree as ET
import zipfile

ANDROID = "{http://schemas.android.com/apk/res/android}"
OFFLINE_FORBIDDEN = {"com.android.vending.BILLING", "com.google.android.gms.permission.AD_ID",
                     "android.permission.ACCESS_ADSERVICES_AD_ID", "android.permission.ACCESS_ADSERVICES_ATTRIBUTION",
                     "android.permission.ACCESS_ADSERVICES_TOPICS"}

def require(condition, explanation):
    if not condition:
        raise ValueError(explanation)

def check_offline_permissions(permissions):
    forbidden = set(permissions) & OFFLINE_FORBIDDEN
    require(not forbidden, "Offline edition contains commercial permissions: " + ", ".join(sorted(forbidden)))

def elf_alignment(data):
    if data[:6] != b"\x7fELF\x02\x01":
        raise ValueError("Expected little-endian ELF64")
    off = struct.unpack_from("<Q", data, 32)[0]
    size, count = struct.unpack_from("<HH", data, 54)
    return [struct.unpack_from("<Q", data, off + n*size + 48)[0]
            for n in range(count) if struct.unpack_from("<I", data, off+n*size)[0] == 1]

def run(java, bundletool, *args):
    return subprocess.check_output([str(java), "-jar", str(bundletool), *args],
                                   stderr=subprocess.STDOUT, text=True, encoding="utf-8")

def check(aab, java, bundletool, expected):
    run(java, bundletool, "validate", "--bundle="+str(aab))
    manifest = ET.fromstring(run(java, bundletool, "dump", "manifest",
                                 "--bundle="+str(aab), "--module=base"))
    require(manifest.get("package")==expected, "Wrong application ID")
    uses = manifest.find("uses-sdk")
    require(uses is not None and int(uses.get(ANDROID+"targetSdkVersion", "0")) >= 36, "Target SDK below 36")
    app = manifest.find("application")
    require(app is not None and app.get(ANDROID+"debuggable", "false") != "true", "Debug build")
    require(app.get(ANDROID+"allowBackup", "false")=="true", "Android backup not enabled")
    require(app.get(ANDROID+"fullBackupContent") and app.get(ANDROID+"dataExtractionRules"), "Backup rules missing")
    perms = sorted(x.get(ANDROID+"name", "") for x in manifest.findall("uses-permission"))
    check_offline_permissions(perms)
    if "android.permission.INTERNET" in perms:
        print("REVIEW: Internet permission present; verify that no in-app network activity occurs.")
    print("PACKAGE", manifest.get("package"))
    print("SDK", uses.attrib)
    print("PERMISSIONS", "\n".join(perms), sep="\n")
    with zipfile.ZipFile(aab) as z:
        libs=[n for n in z.namelist() if n.startswith("base/lib/arm64-v8a/") and n.endswith(".so")]
        require(libs, "No ARM64 native code")
        for lib in libs:
            align=elf_alignment(z.read(lib))
            require(align and min(align)>=16384, f"Native library needs 16 KiB alignment: {lib}")
            print("ELF", lib, min(align))
    print("PASS: bundle structure, SDK, non-debuggable manifest, ARM64, 16 KiB ELF load segments")
    print("Not a device test, Play review, or certification of the upload signing key.")

if __name__ == "__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("aab", type=Path)
    p.add_argument("--java", required=True, type=Path)
    p.add_argument("--bundletool", required=True, type=Path)
    p.add_argument("--package", default="com.flombt.snowliftvalley.candidate")
    a=p.parse_args()
    check(a.aab.resolve(), a.java, a.bundletool, a.package)


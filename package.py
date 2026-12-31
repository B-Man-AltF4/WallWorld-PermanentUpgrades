#!/usr/bin/env python3
"""Makes the release downloads from a built PermanentUpgrades.dll.

    python3 package.py            (after build.sh; or use package.sh, which runs both)

Writes to dist/:
    PermanentUpgrades-<version>-with-BepInEx.zip   everything, ready to copy into the game folder
    PermanentUpgrades-<version>.zip                the mod only, for players who already have BepInEx 5
    SHA256SUMS.txt

The official BepInEx zip is downloaded once and refused unless its SHA-256 matches the one GitHub
publishes for it. Its files are included unmodified; only its changelog, version marker and XML
documentation are left out. The zips are deterministic: fixed file order, and the time of the last
git commit (or SOURCE_DATE_EPOCH) as timestamp.
"""
import hashlib, os, re, subprocess, sys, time, urllib.request, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
DIST = os.path.join(HERE, "dist")
BEPINEX = "BepInEx_win_x64_5.4.23.5.zip"
BEPINEX_URL = "https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.5/" + BEPINEX
BEPINEX_SHA256 = "82f9878551030f54657792c0740d9d51a09500eeae1fba21106b0c441e6732c4"
LEFT_OUT = {"changelog.txt", ".doorstop_version"}


def read(*path):
    with open(os.path.join(HERE, *path), "rb") as f:
        return f.read()


def sha256(data):
    return hashlib.sha256(data).hexdigest()


def bepinex():
    path = os.path.join(DIST, "cache", BEPINEX)
    if not os.path.exists(path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        print("downloading " + BEPINEX_URL)
        with urllib.request.urlopen(BEPINEX_URL, timeout=60) as r:
            data = r.read()
        if sha256(data) != BEPINEX_SHA256:
            sys.exit("ERROR: the BepInEx download doesn't match its published SHA-256. Not packaging it.")
        with open(path, "wb") as f:
            f.write(data)
    if sha256(read(path)) != BEPINEX_SHA256:
        sys.exit("ERROR: " + path + " doesn't match the published SHA-256. Delete it and try again.")
    with zipfile.ZipFile(path) as z:
        return {i.filename: z.read(i) for i in z.infolist()
                if not i.is_dir() and i.filename not in LEFT_OUT and not i.filename.lower().endswith(".xml")}


def timestamp():
    try:
        seconds = os.environ.get("SOURCE_DATE_EPOCH") or subprocess.check_output(
            ["git", "-C", HERE, "log", "-1", "--format=%ct"], stderr=subprocess.DEVNULL)
        return time.gmtime(int(seconds))[:6]
    except (subprocess.CalledProcessError, OSError):
        return (2026, 1, 1, 0, 0, 0)


def write_zip(name, files, when):
    path = os.path.join(DIST, name)
    with zipfile.ZipFile(path + ".part", "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for entry in sorted(files):
            info = zipfile.ZipInfo(entry, date_time=when)
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o644 << 16
            info.create_system = 3
            z.writestr(info, files[entry])
    os.replace(path + ".part", path)
    print("dist/" + name)
    return name


def main():
    version = re.search(r'"Permanent Upgrades", "([0-9.]+)"', read("src", "Plugin.cs").decode()).group(1)
    os.makedirs(DIST, exist_ok=True)
    folder = "BepInEx/plugins/PermanentUpgrades/"
    mod = {folder + "PermanentUpgrades.dll": read("PermanentUpgrades.dll"),
           folder + "README.txt": read("nexus", "README.txt"),
           folder + "LICENSE.txt": read("LICENSE")}
    everything = dict(bepinex())
    everything.update(mod)
    for name in os.listdir(os.path.join(HERE, "third-party")):
        everything["BepInEx/licenses/" + name] = read("third-party", name)
    everything["BepInEx/licenses/PermanentUpgrades-LICENSE.txt"] = read("LICENSE")

    when = timestamp()
    names = [write_zip("PermanentUpgrades-" + version + "-with-BepInEx.zip", everything, when),
             write_zip("PermanentUpgrades-" + version + ".zip", mod, when)]
    with open(os.path.join(DIST, "SHA256SUMS.txt"), "w", newline="\n") as f:
        for name in names:
            f.write(sha256(read("dist", name)) + "  " + name + "\n")


if __name__ == "__main__":
    main()

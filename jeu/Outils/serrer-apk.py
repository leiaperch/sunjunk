"""Recompresse un APK sans changer son contenu, puis l'aligne et le signe avec la clé de test d'Android.

Usage : python serrer-apk.py entree.apk sortie.apk
"""
import os
import struct
import subprocess
import sys
import tempfile
import zipfile

SEVEN = r"C:\Program Files\7-Zip\7z.exe"
ANDROID = r"C:\Program Files\Unity\Hub\Editor\6000.0.85f2\Editor\Data\PlaybackEngines\AndroidPlayer"
TOOLS = os.path.join(ANDROID, "SDK", "build-tools", "36.0.0")
JAVA = os.path.join(ANDROID, "OpenJDK", "bin", "java.exe")
KEYSTORE = os.path.expanduser(r"~\.android\debug.keystore")


def contents(path):
    with zipfile.ZipFile(path) as archive:
        return {i.filename: (i.CRC, i.file_size) for i in archive.infolist()}


def raw(path):
    """Données compressées de chaque entrée, telles qu'elles sont dans l'archive."""
    with zipfile.ZipFile(path) as archive, open(path, "rb") as file:
        for info in archive.infolist():
            file.seek(info.header_offset + 26)
            name, extra = struct.unpack("<HH", file.read(4))
            file.seek(name + extra, 1)
            yield info, file.read(info.compress_size)


def write(entries, target):
    """Écrit une archive à partir de données déjà compressées, les noms gardant leur casse."""
    index = b""
    with open(target, "wb") as file:
        for info, data in entries:
            name, start = info.filename.encode(), file.tell()
            head = struct.pack("<HHHHHIIIH", 20, 0x800, info.compress_type, 0, 0x21, info.CRC, len(data), info.file_size, len(name))
            file.write(b"PK\3\4" + head + b"\0\0" + name + data)
            index += b"PK\1\2" + struct.pack("<H", 20) + head + struct.pack("<HHHHII", 0, 0, 0, 0, 0, start) + name
        start = file.tell()
        file.write(index + b"PK\5\6" + struct.pack("<HHHHIIH", 0, 0, len(entries), len(entries), len(index), start, 0))


def main(source, target):
    source, target = os.path.abspath(source), os.path.abspath(target)
    with tempfile.TemporaryDirectory() as work:
        folder, squeezed, packed = (os.path.join(work, name) for name in ("contenu", "serre.zip", "assemble.zip"))
        os.mkdir(folder)
        entries = list(raw(source))
        # Android lit certains fichiers sans les décompresser : ils restent stockés tels quels.
        with zipfile.ZipFile(source) as archive:
            for i, (info, _) in enumerate(entries):
                if info.compress_type == zipfile.ZIP_STORED:
                    continue
                with open(os.path.join(folder, str(i)), "wb") as file:
                    file.write(archive.read(info))
        subprocess.run([SEVEN, "a", "-tzip", "-mm=Deflate", "-mx=9", "-mfb=258", "-mpass=10", squeezed, "."], cwd=folder, check=True, stdout=subprocess.DEVNULL)
        for info, data in raw(squeezed):
            i = int(info.filename)
            if info.compress_type == zipfile.ZIP_DEFLATED and len(data) < len(entries[i][1]):
                entries[i] = (entries[i][0], data)
        write(entries, packed)
        subprocess.run([os.path.join(TOOLS, "zipalign.exe"), "-f", "-P", "16", "4", packed, target], check=True)
    # Mot de passe public de la clé de test, le même sur toutes les installations d'Android.
    subprocess.run([JAVA, "-jar", os.path.join(TOOLS, "lib", "apksigner.jar"), "sign", "--v1-signing-enabled", "false", "--ks", KEYSTORE, "--ks-pass", "pass:android", target], check=True)
    if contents(source) != contents(target):
        sys.exit("Le contenu diffère de l'original.")
    print(os.path.getsize(source), "->", os.path.getsize(target))


main(*sys.argv[1:3])

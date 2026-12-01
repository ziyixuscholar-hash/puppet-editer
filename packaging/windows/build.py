"""Package the Maven build as a Windows x64 standalone executable."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
from zipfile import ZipFile, ZIP_DEFLATED, ZIP_STORED

PACKAGING = Path(__file__).resolve().parent
ROOT = PACKAGING.parents[1]
TARGET = ROOT / "target"


def find_compiler():
    explicit = shutil.which("csc.exe")
    vswhere = Path(os.environ.get("ProgramFiles(x86)", "C:/Program Files (x86)")) / "Microsoft Visual Studio/Installer/vswhere.exe"
    if vswhere.is_file():
        result = subprocess.check_output([str(vswhere), "-latest", "-products", "*", "-find",
                                          r"MSBuild\**\Bin\Roslyn\csc.exe"], text=True).strip().splitlines()
        if result:
            return result[0]
    if not explicit:
        raise SystemExit("Specify a Visual Studio Roslyn compiler with --csc.")
    return explicit


def add_texture_aliases(original, destination):
    with ZipFile(original) as source, ZipFile(destination, "w", ZIP_DEFLATED) as output:
        names = set(source.namelist())
        for item in source.infolist():
            data = source.read(item)
            output.writestr(item, data)
            if item.filename.startswith("Textures/") and not item.is_dir():
                alias = "textures/" + item.filename[len("Textures/"):]
                if alias not in names:
                    output.writestr(alias, data)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--csc", help="Roslyn csc.exe")
    args = parser.parse_args()
    if os.name != "nt":
        parser.error("Build the Windows launcher on Windows.")
    app = TARGET / "pixel-puppet-editor.jar"
    libs = sorted((TARGET / "lib").glob("*.jar"))
    if not app.is_file() or not libs:
        parser.error("Run mvn package first.")
    jlink = Path(os.environ.get("JAVA_HOME", "")) / "bin/jlink.exe"
    if not jlink.is_file():
        parser.error("Set JAVA_HOME to a 64-bit JDK 17 installation.")
    compiler = args.csc or find_compiler()
    with tempfile.TemporaryDirectory(dir=TARGET, prefix="pack-") as tmp:
        stage = Path(tmp)
        runtime = stage / "runtime"
        subprocess.run([str(jlink), "--add-modules",
                        "java.desktop,java.logging,java.management,java.naming,jdk.charsets,jdk.localedata,jdk.unsupported,java.sql,java.scripting,jdk.crypto.ec,jdk.zipfs",
                        "--include-locales", "en,zh", "--strip-debug", "--no-header-files",
                        "--no-man-pages", "--compress=2", "--output", str(runtime)], check=True)
        editor = stage / "pixel-editor.jar"
        add_texture_aliases(app, editor)
        payload = stage / "payload.zip"
        with ZipFile(payload, "w", ZIP_DEFLATED, compresslevel=7) as archive:
            archive.write(editor, "app/pixel-editor.jar", ZIP_STORED)
            for jar in libs:
                if "-natives-" not in jar.name or jar.name.endswith("-natives-windows.jar"):
                    archive.write(jar, "app/" + jar.name, ZIP_STORED)
            for file in sorted(runtime.rglob("*")):
                if file.is_file():
                    archive.write(file, file.relative_to(stage).as_posix())
        output = stage / "Puppet.exe"
        subprocess.run([str(compiler), "/nologo", "/codepage:65001", "/target:winexe", "/platform:x64", "/optimize+",
                        "/r:System.Windows.Forms.dll", "/r:System.IO.Compression.dll", "/r:System.IO.Compression.FileSystem.dll",
                        "/win32manifest:" + str(PACKAGING / "portable.manifest"), "/out:" + str(output),
                        "/resource:" + str(payload) + ",EditorPayload", str(PACKAGING / "PortableEditor.cs")], check=True)
        output.replace(TARGET / "Puppet.exe")
    print(TARGET / "Puppet.exe")


if __name__ == "__main__":
    main()

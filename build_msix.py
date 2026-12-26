#!/usr/bin/env python3
"""Build an MSIX package for Partner Center without the Windows SDK.

An MSIX is an OPC zip containing the app files, an AppxManifest.xml, an
AppxBlockMap.xml (SHA-256 per 64 KB block of every file) and [Content_Types].xml.
"""
import base64
import hashlib
import os
import shutil
import struct
import sys
import zipfile
from PIL import Image

SRC = "/tmp/trim"
ASSETS = "/workspace/apps/PhotoFit/assets"
OUT = "/workspace/apps/PhotoFit/publish/PassportSnap.msix"
LAYOUT = "/tmp/msix-layout"

IDENTITY_NAME = "Mwafak.PassportSnapPhotoStudio"
IDENTITY_PUBLISHER = "CN=11022334-E351-4164-8468-02BD71440DB2"
PUBLISHER_DISPLAY = "Mwafak"
DISPLAY_NAME = "PassportSnap Photo Studio"
VERSION = "1.0.0.0"
DESCRIPTION = "Passport, visa and ID photos at official size, offline."
EXE = "PassportSnap.exe"

MANIFEST = f"""<?xml version="1.0" encoding="utf-8"?>
<Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10"
         xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10"
         xmlns:rescap="http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities"
         IgnorableNamespaces="uap rescap">
  <Identity Name="{IDENTITY_NAME}" Publisher="{IDENTITY_PUBLISHER}" Version="{VERSION}" ProcessorArchitecture="x64" />
  <Properties>
    <DisplayName>{DISPLAY_NAME}</DisplayName>
    <PublisherDisplayName>{PUBLISHER_DISPLAY}</PublisherDisplayName>
    <Logo>Assets\\StoreLogo.png</Logo>
    <Description>{DESCRIPTION}</Description>
  </Properties>
  <Dependencies>
    <TargetDeviceFamily Name="Windows.Desktop" MinVersion="10.0.17763.0" MaxVersionTested="10.0.22621.0" />
  </Dependencies>
  <Resources>
    <Resource Language="en-us" />
  </Resources>
  <Applications>
    <Application Id="PassportSnap" Executable="{EXE}" EntryPoint="Windows.FullTrustApplication">
      <uap:VisualElements DisplayName="{DISPLAY_NAME}" Description="{DESCRIPTION}"
                          BackgroundColor="transparent"
                          Square150x150Logo="Assets\\Square150x150Logo.png"
                          Square44x44Logo="Assets\\Square44x44Logo.png" />
    </Application>
  </Applications>
  <Capabilities>
    <rescap:Capability Name="runFullTrust" />
  </Capabilities>
</Package>
"""

CONTENT_TYPES = """<?xml version="1.0" encoding="utf-8"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="exe" ContentType="application/octet-stream" />
  <Default Extension="dll" ContentType="application/octet-stream" />
  <Default Extension="pdb" ContentType="application/octet-stream" />
  <Default Extension="json" ContentType="application/json" />
  <Default Extension="png" ContentType="image/png" />
  <Default Extension="ico" ContentType="image/x-icon" />
  <Default Extension="xml" ContentType="application/xml" />
  <Default Extension="config" ContentType="application/xml" />
  <Default Extension="manifest" ContentType="application/xml" />
  <Override PartName="/AppxManifest.xml" ContentType="application/vnd.ms-appx.manifest+xml" />
  <Override PartName="/AppxBlockMap.xml" ContentType="application/vnd.ms-appx.blockmap+xml" />
</Types>
"""


def build_layout():
    if os.path.isdir(LAYOUT):
        shutil.rmtree(LAYOUT)
    shutil.copytree(SRC, LAYOUT)
    for junk in ("PassportSnap.pdb", "PassportSnap.Core.pdb"):
        path = os.path.join(LAYOUT, junk)
        if os.path.exists(path):
            os.remove(path)
    assets_dir = os.path.join(LAYOUT, "Assets")
    os.makedirs(assets_dir, exist_ok=True)
    icon = Image.open(os.path.join(ASSETS, "icon-1024.png")).convert("RGBA")
    for name, size in (("Square44x44Logo.png", 44), ("Square150x150Logo.png", 150), ("StoreLogo.png", 50)):
        icon.resize((size, size), Image.LANCZOS).save(os.path.join(assets_dir, name))
    with open(os.path.join(LAYOUT, "AppxManifest.xml"), "w", encoding="utf-8") as fh:
        fh.write(MANIFEST)


def block_map(files):
    lines = ['<?xml version="1.0" encoding="UTF-8"?>',
             '<BlockMap xmlns="http://schemas.microsoft.com/appx/2010/blockmap" '
             'HashMethod="http://www.w3.org/2001/04/xmlenc#sha256">']
    for name, size, lfh in files:
        lines.append(f'<File Name="{name.replace("/", chr(92))}" Size="{size}" LfhSize="{lfh}">')
        with open(os.path.join(LAYOUT, name), "rb") as fh:
            data = fh.read()
        for start in range(0, len(data), 65536):
            chunk = data[start:start + 65536]
            lines.append(f'<Block Hash="{base64.b64encode(hashlib.sha256(chunk).digest()).decode()}" />')
        if not data:
            lines.append(f'<Block Hash="{base64.b64encode(hashlib.sha256(b"").digest()).decode()}" />')
        lines.append("</File>")
    lines.append("</BlockMap>")
    return "\n".join(lines)


def local_header_size(zip_path):
    """Reads each local file header to get its exact size (30 + name + extra)."""
    sizes = {}
    with open(zip_path, "rb") as fh:
        data = fh.read()
    pos = 0
    while True:
        pos = data.find(b"PK\x03\x04", pos)
        if pos < 0:
            break
        name_len, extra_len = struct.unpack_from("<HH", data, pos + 26)
        name = data[pos + 30:pos + 30 + name_len].decode("utf-8")
        sizes[name] = 30 + name_len + extra_len
        pos += 4
    return sizes


def main():
    build_layout()
    files = []
    for root, _, names in os.walk(LAYOUT):
        for n in sorted(names):
            full = os.path.join(root, n)
            rel = os.path.relpath(full, LAYOUT).replace(os.sep, "/")
            files.append((rel, os.path.getsize(full)))
    files.sort(key=lambda f: (f[0] != "AppxManifest.xml", f[0]))

    with open(os.path.join(LAYOUT, "AppxBlockMap.xml"), "w", encoding="utf-8") as fh:
        fh.write("placeholder")
    with open(os.path.join(LAYOUT, "[Content_Types].xml"), "w", encoding="utf-8") as fh:
        fh.write(CONTENT_TYPES)

    # First pass: write the zip to learn the local header sizes, then write the real block map.
    tmp = OUT + ".tmp"
    ordered = [f[0] for f in files] + ["AppxBlockMap.xml"]
    with zipfile.ZipFile(tmp, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
        zf.writestr("[Content_Types].xml", CONTENT_TYPES)
        for name in ordered:
            zf.write(os.path.join(LAYOUT, name), name)
    lfh = local_header_size(tmp)

    entries = [(name, size, lfh[name]) for name, size in files if name in lfh]
    entries.insert(0, ("[Content_Types].xml", os.path.getsize(os.path.join(LAYOUT, "[Content_Types].xml")), lfh["[Content_Types].xml"]))
    with open(os.path.join(LAYOUT, "AppxBlockMap.xml"), "w", encoding="utf-8") as fh:
        fh.write(block_map(entries))

    with zipfile.ZipFile(OUT, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
        zf.writestr("[Content_Types].xml", CONTENT_TYPES)
        for name in ordered:
            zf.write(os.path.join(LAYOUT, name), name)
    os.remove(tmp)

    size = os.path.getsize(OUT)
    print(f"built {OUT}  {size/1048576:.1f} MiB  files={len(ordered)}")
    if size > 26_214_400:
        print("WARNING: over the 25 MiB upload limit")
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())

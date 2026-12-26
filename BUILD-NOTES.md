# PassportSnap — build and handover notes

## What it is
Windows desktop app (.NET 8 + Avalonia 11, SkiaSharp imaging) that produces passport, visa and ID photos at official sizes, with a head-height check and mm-accurate print sheets. English UI, fully offline, no ads, no telemetry.

## Layout
```
/workspace/apps/PhotoFit/
  PassportSnap.Core/        engine (no UI)
    PhotoSpec.cs            one document requirement (mm size, px size, head/eye ratios, max bytes, source URL)
    SpecCatalog.cs          19 documents + custom size
    CropMath.cs             zoom/pan -> crop rectangle for a target aspect ratio
    ImageOps.cs             load with EXIF rotation, crop-resize, tone curve, background lightening, corner-brightness check
    Encoders.cs             JPEG/PNG encode, size-targeted JPEG (binary search on quality), JFIF + PNG pHYs DPI writers
    SheetLayout.cs          sheet formats, grid plan, compose with cut marks
  PassportSnap.Desktop/     Avalonia UI
    MainWindow.cs           layout + behaviour (spec list, crop canvas, output, adjust, sheet tab, export)
    PhotoCanvas.cs          crop surface: image, dimming, eye band, draggable crown/chin guides
    Palette.cs              colours and control helpers
    DemoPortrait.cs         illustrated sample portrait used by --demo and screenshots
    Capture.cs              --capture <dir> renders the real window to PNG (store screenshots)
  PassportSnap.Tests/       28 xunit tests
  assets/                   icon-1024.png, icon-300.png, app.ico
  shots/                    the five store screenshots + shots/exported (real exported files)
  publish/win-x64/PassportSnap.exe
  STORE-LISTING.md
```

## Build
```bash
export PATH="$HOME/.dotnet:$PATH"          # dotnet 8.0.428 installed with dotnet-install.sh
cd /workspace/apps/PhotoFit
dotnet test PassportSnap.Tests/PassportSnap.Tests.csproj        # 25 tests
dotnet build PassportSnap.Desktop/PassportSnap.Desktop.csproj
xvfb-run -a dotnet run --project PassportSnap.Desktop --no-build -- --demo
xvfb-run -a dotnet run --project PassportSnap.Desktop --no-build -- --capture ./shots
dotnet publish PassportSnap.Desktop/PassportSnap.Desktop.csproj -c Release -r win-x64 \
  --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableWindowsTargeting=true -o publish/win-x64
```
Output: `publish/win-x64/PassportSnap.exe` — PE32+ x86-64 GUI, 88 MB, self-contained (no .NET install needed on the user's PC).

## Tests (28)
- crop aspect/zoom/offset clamping, wide and tall sources
- render to exact pixel size, colour preserved
- JPEG fits a byte target and stays usable; full quality when it already fits
- JFIF and PNG pHYs DPI read back as 300
- JPEG round-trips through the decoder
- sheet plan fits the sheet, no overlapping slots, 6 photos of 2x2 in on 4x6
- sheet compose draws every slot, paper stays white
- background check separates light/dark; whitening lifts light pixels and keeps dark ones
- tone changes brightness
- catalog sanity (sizes, ratios, source URLs, pixel/mm aspect agreement)
- search by country and kind
- EXIF orientation: a phone photo tagged "rotate 90" loads upright (left half ends up on top), untagged photos stay as they are
- a damaged file is rejected with a clean error instead of crashing
- end-to-end: DV lottery photo is 600x600, <= 240 KB, 300 dpi
- pipeline tests that caught two real bugs: SkiaSharp canvas flush ordering (drawing must be disposed before pixels are read or the source bitmap released) and colour-matrix offsets (SkiaSharp takes them in 0..1, not 0..255 — replaced with lookup-table curves)

## Verified / not verified
Verified: engine behaviour (tests above), the real UI renders and exports (screenshots produced by the running app; `shots/exported/` holds files it actually wrote).
Not verified: the Windows .exe has not been executed on Windows or Wine — no Windows machine and no Wine in this environment. First run on Windows 10/11 (and the Windows App Certification Kit if MSIX is used) is still owed.

## What is left before the Store
1. Packaging. Two Store paths:
   - MSIX (recommended): build an MSIX around the published files, then upload it directly in Partner Center. Needs a Windows machine or the makemsix tool; the package should be validated with the Windows App Certification Kit.
   - Unpackaged EXE/MSI: Partner Center requires an HTTPS direct download URL for the installer, so the exe has to be hosted publicly first (88 MB).
2. Partner Center draft: needs a sign-in to the existing verified individual developer account; not done in this run.
3. Listing inputs: support email and/or support page URL; a privacy policy paragraph for the desktop app (the site page https://tools-library.pages.dev/privacy/ is browser-tools only today).
4. Payout: Partner Center needs a payout profile (bank account or PayPal) and a tax profile (W-8BEN for a non-US individual). Per memory the user has no working bank or PayPal, so this is the real blocker for getting paid, independent of the app.

## Partner Center draft (created 26 Dec 2026)
- Product: PassportSnap Photo Studio — status: In draft
- Store ID: 9P570C12S3MM — https://apps.microsoft.com/detail/9P570C12S3MM
- Package/Identity/Name: Mwafak.PassportSnapPhotoStudio
- Package/Identity/Publisher: CN=11022334-E351-4164-8468-02BD71440DB2
- Package/Properties/PublisherDisplayName: Mwafak
- Package family name: Mwafak.PassportSnapPhotoStudio_zjg9rq67ya81t
- The Store rejected the plain name "PassportSnap" as unavailable, so the product is listed as "PassportSnap Photo Studio".
- Next: run .github/workflows/windows-build.yml with the three identity values to produce PassportSnap.msix, then upload it in Manage packages and fill the listing (STORE-LISTING.md), price 3.99, category Photo & video, age rating questionnaire, privacy policy https://tools-library.pages.dev/passportsnap/privacy/, support Mwafak20100@gmail.com.

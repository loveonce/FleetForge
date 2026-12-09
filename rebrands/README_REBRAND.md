# Rebrand Architecture & Studio Guide

All brand product folders live cleanly inside `rebrands/`, while the Rebrand Studio utility & build engine live in their own top-level `RebrandStudio/` folder.

## Directory Structure

```text
RebrandStudio/                  # Standalone Rebrand Studio & Brand-Builder tools
  Rebrand-Studio.bat            # 1-Click GUI utility to manage, customize & build brands
  Build-Brand.bat               # CLI brand build launcher (RebrandStudio\Build-Brand.bat <id>)
  RebrandStudio.exe             # Rebrand Studio GUI binary
  src/RebrandStudio.cs          # Rebrand Studio C# WPF source
  icons/rebrandstudio.ico       # Studio EXE icon (replace & run scripts\Build-RebrandStudio.bat)
  scripts/Build-Brand.ps1       # Multi-brand compiler script
  scripts/Build-RebrandStudio.bat

rebrands/                       # ONLY brand product folders & starter template
  active_brand.txt              # Default brand used by build\scripts\Build-All.bat (e.g. fleetforge)
  README_REBRAND.md
  _template/                    # Starter blueprint to copy for any new rebrand
  <brand-id>/                   # Isolated product folder (e.g. fleetforge/, oneclickbox/)
    brand.json                  # App name, company, EXE/mutex/registry names, theme & assets
    app_urls.json               # Brand-specific update, sync & website URLs
    assets/                     # Brand appicon.ico, brand_cube.png, hero_*.png, pack_*.png
    data/                       # version.json, recommended_apps.json, custom_apps.json, settings.json
    tools/                      # Brand-scoped Catalog & Affiliate web builder (Open-Builder.bat, html/, js/)
    build/                      # Generated EXEs (<ExeName>.exe, <SetupExeName>.exe, Uninstall.exe) + runtime data
```

## How to Change `RebrandStudio.exe` Icon
1. Replace `RebrandStudio/icons/rebrandstudio.ico` with your custom `.ico` file.
2. Run `RebrandStudio\scripts\Build-RebrandStudio.bat`.

## How to Create & Build a Rebrand
- **Using GUI:** Double-click `RebrandStudio\Rebrand-Studio.bat`, click **+ New Brand**, customize text/colors/icons/URLs, and click **Save & Generate Build**.
- **Using CLI:**
  ```cmd
  RebrandStudio\Build-Brand.bat <brand-id>
  ```
  Outputs are saved in `rebrands\<brand-id>\build\`.

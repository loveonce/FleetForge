# ⚡ FleetForge (Software Pre-Installer & Deployment Tool)

> **Zero-Touch Machine Setup & Enterprise Software Deployment Platform**  
> An enterprise-grade Windows desktop application and standalone deployment tool designed with modern Fluent UI aesthetics, live Windows theme sync, curated role packs, offline indexing, and dual-mode silent package installation.  
> **Author & Publisher:** Love Malhotra • [GitHub Repository](https://github.com/loveonce/FleetForge) • **Version 2.7.2**

---

## 💻 Platform & Technical Architecture

FleetForge is developed natively for the Windows desktop ecosystem to ensure lightning-fast performance, zero external runtime dependencies, and seamless OS integration:

* **Programming Language:** **C#** (C# 5.0 syntax, standard Microsoft .NET Framework)
* **UI Framework & Presentation:** **WPF (Windows Presentation Foundation)** with hardware-accelerated **XAML**
* **Target Operating System:** **Windows 10** and **Windows 11** (64-bit and 32-bit native support)
* **Target Framework / Runtime:** **.NET Framework 4.8** (pre-installed out of the box on Windows 10/11)
* **Executable Output:** Zero-dependency standalone single binary executable (`FleetForge.exe`) compiled directly via `csc.exe` with embedded assets (icons, flag badges, catalog manifests).
* **System Integration:**
  * Windows DWM (Desktop Window Manager) Mica/Dark theme synchronization (`WM_SETTINGCHANGE`).
  * Native System Tray integration (`NotifyIcon` with live progress tooltips and context menus).
  * Custom Fluent Windows 11 Toaster Window for background notifications.

---

## 🌟 Key Features & Capabilities

### 1. 📋 Comprehensive Installation History Table & Audit Logs
- **Split Audit View:** The **Install History** (`ViewLogs`) screen displays a persistent audit table of all past workstation setup sessions.
- **Structured Data Columns:**
  - **Date & Time:** Exact timestamp of session execution.
  - **App Pack / Custom Name:** Name of the selected pack (e.g. `Developer Suite`, `Essential Apps`) or Custom Workstation.
  - **Selected Count:** Total software items chosen for the session.
  - **Downloaded Count:** Packages successfully delivered from cloud mirrors or cached delivery engines.
  - **Installed Count:** Packages successfully installed on the machine.
  - **Status Badges:** Distinct color-coded status badges (`COMPLETED`, `PARTIAL`, `FAILED`, `STOPPED`, `IN PROGRESS`).
  - **Logs Action (`[ 📄 View Logs ]`):** One-click button on each row that instantly loads the full verbose execution logs of that specific session into the integrated terminal below.
- **Session Persistence:** Sessions are saved and maintained in `data/install_history.json`.
- **Audit Controls:** Includes a live recorded session counter pill (`X sessions recorded`), `🔄 Refresh`, and `🗑️ Clear History` controls.

### 2. 📥 Dual-Mode Live Deployment & Download Progress
- **Mode 1: Minimized / System Tray Mode (Background Deployment)**
  - When FleetForge is minimized or sent to the tray, the system tray icon tooltip (`_trayIcon.Text`), tray context menu, and custom Windows 11 Toast window automatically display real-time telemetry:
    - Selected items count
    - Download count
    - Installed count
    - Overall completion percentage (`0% - 100%`)
    - Dynamic Estimated Time Remaining (ETA, e.g. `~1m 20s left`)
- **Mode 2: Foreground Active Modal Popup (In Front of User)**
  - When the application is open and visible to the user, an interactive popup modal (`ModalProgressOverlay`) centers on screen:
    - **4 Top KPI Badges:** `SELECTED APPS`, `DOWNLOADED`, `INSTALLED`, and `TIME REMAINING`.
    - **Active App Card:** Displays current package name, percentage progress bar, and active action description.
    - **📁 Downloading Path Card:** Explicitly shows the setup file's real-time downloading destination path on disk (e.g. `...\Temp\FleetForgeDownloads\<App_Name>.exe` or Delivery Engine Cache).
    - **Control Buttons:**
      - `[ 🗕 Minimize to Tray ]`: Sends the window into the tray while deployment proceeds silently in the background.
      - `[ 📄 View Live Logs ]`: Toggles modal to inspect the raw terminal output.
      - `[ ⏹️ Stop Install ]`: Safely terminates the active process tree (`taskkill /T /F`) and halts the installation queue.
      - `[ ✔ Finish & Close ]`: Appears upon completion for clean one-click dismissal.

### 3. 🌐 Zero-Restart Live Multilanguage Engine (16 Languages)
- Fully dynamic multilingual architecture supporting 16 international languages:
  - English (US), Hindi (हिन्दी), Spanish (Español), French (Français), German (Deutsch), Russian (Русский), Chinese (简体中文), Japanese (日本語), Portuguese (Português), Arabic (العربية), Italian (Italiano), Korean (한국어), Turkish (Türkçe), Dutch (Nederlands), Polish (Polski), and Vietnamese (Tiếng Việt).
- **Instant Live Translation:** Language changes take effect immediately across all active views without needing an application restart.
- **Automatic System Default Detection:** Auto-detects the host Windows OS display language on initial launch.
- **Official Country Flag Badges:** Crisp embedded PNG country flag graphics in the header dropdown menu.

### 4. 🖥️ Dynamic Display Resolution & DPI Scaling
- Automatically detects desktop resolution and Windows WorkArea bounds.
- Scales proportionately across 1080p, 1366x768, 720p, and 4K displays to ensure zero control clipping, zero text truncation, and full button accessibility.

### 5. 🎯 Decoupled App Catalog & Quick Action Selection
- Independent selection states between the Quick Setup role packs and the All Applications catalog, preventing unintended count carryover when switching views.

### 6. 🛡️ 100% Whitelabel Enterprise Package Delivery Engine
- Complete white-label presentation with zero third-party/external tool branding across package descriptions, logs, and user interfaces.

---

## 📦 Standalone Installer Executable (`FleetForge-Setup.exe`)

A single, self-contained Windows setup wizard that deploys FleetForge onto any PC:
* **Single-File Setup:** Share `FleetForge-Setup.exe` across IT teams via USB, Google Drive, OneDrive, or network share.
* **Standard Windows Installation:** Installs to `%ProgramFiles%\FleetForge`.
* **Desktop & Start Menu Shortcuts:** Creates clean shortcuts with custom high-resolution icon (`src/assets/appicon.ico`).
* **Windows Installed Apps Integration:** Registers in `Settings > Apps > Installed apps` with an official clean uninstaller (`Uninstall.exe`).

---

## 🚀 How to Run & Build

### Running FleetForge
1. Run the standalone executable directly:
   ```cmd
   build\FleetForge.exe
   ```
   Or install via the setup wizard `FleetForge-Setup.exe`.
2. Choose an App Pack (e.g. Developer Suite, Office Suite, Minimal) or browse the **All Applications** catalog.
3. Click **⚡ Set up this machine** — background installation begins immediately with live progress tracking and audit logging.

### Building from Source
Run the compilation batch script from the project root:
```cmd
build\scripts\Build-Exe.bat
```
This compiles `src\Program.cs` and `src\AppUrls.cs` using the native .NET compiler (`csc.exe`) and generates the standalone binary `FleetForge.exe`.

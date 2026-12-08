<p align="center">
  <img src="icon_preview.png" alt="MsStoreAccountSwitcher Icon" width="96" />
</p>

<h1 align="center">Microsoft Store Account Switcher</h1>

<p align="center">
  <b>1-click silent Microsoft Store account switcher for Windows 10/11 — zero dependencies, ~140 KB single EXE.</b><br/>
  English | <a href="README_CN.md">简体中文</a>
</p>

<p align="center">
  <img src="assets/screenshot.png" alt="Microsoft Store Account Switcher Screenshot" width="680" />
</p>

---

## Why This Tool?

If you use **multiple Microsoft accounts** on one Windows PC — for example:
- Playing games on your **Main Account in the Xbox App**, while downloading/sharing owned games or Game Pass entitlements from an **Alt Account in Microsoft Store**
- Downloading/updating apps & games bought across **different regional Microsoft accounts**

Microsoft Store has no built-in "Switch Account" button: every time you want to swap accounts, you have to open Store, click **Sign out**, click **Sign in**, and wait through prompts.

**Microsoft Store Account Switcher** lets you capture each Store account once and **silently switch between them in 1 second** — without even opening Microsoft Store.

---

## Features

- **Silent 1-Click Switching**: Atomically swaps `HKCU\Software\Microsoft\Windows\CurrentVersion\Store\PrimaryWebAccountId` and Store's `Settings\settings.dat` snapshot (cleaning stale `.LOG` transaction files and preserving TokenBroker caches).
- **Xbox App Companion Mode**: Optionally restarts the Xbox App automatically after switching so your Main Xbox account immediately picks up the newly active Store account's game library and install licenses.
- **Optional Windows Region Binding**: Optionally bind a Windows region (`GeoID`) per profile (e.g. US, TR, AR, PH, JP, CN, etc.) or keep your current system region untouched.
- **Bilingual UI (English / 简体中文)**: Auto-detects your Windows UI language with an instant `EN / 中文` toggle button.
- **Automatic Windows Dark / Light Mode**: Follows your Windows 10/11 system theme automatically (including native Windows 11 dark title bar) and updates live when you switch themes.
- **Automatic Rollback Protection**: Saves an initial backup plus a rolling pre-switch backup before every switch, with 1-click **Rollback Last**.
- **CLI & Desktop Shortcut Support**:
  ```powershell
  MsStoreAccountSwitcher.exe --switch "Alt Account" --restart-xbox
  MsStoreAccountSwitcher.exe --switch "Main Account" --open-store
  ```
- **Ultra-Lightweight & Zero External Dependencies**: Built purely on built-in Windows .NET Framework 4.x (`csc.exe`) with no admin rights required.

---

## Quick Start (1-Minute Setup)

1. **Recommended for Passwordless / Authenticator Accounts**:
   - Open **Windows Settings → Accounts → Email & accounts → Accounts used by other apps** and sign into all your Microsoft accounts once so Windows `TokenBroker` keeps refresh tokens alive locally.
   - Optionally bind a **Windows Hello Passkey (PIN)** for each account at `account.microsoft.com/security` so even expired tokens can be refreshed with your local PIN instead of your phone.
2. **Capture Account #1**: Launch `MsStoreAccountSwitcher.exe` and click **+ Save Current Store Account**.
3. **Capture Account #2**: Open Microsoft Store → top-right avatar → **Sign out** → **Sign in** with your second account → return to this tool and click **+ Save Current Store Account**.
4. **Done!** Click **Silent Switch** on any saved account card to swap instantly.

---

## How It Works & Security

- **100% Local & Non-Invasive**: All configuration and snapshots are stored strictly in `%LOCALAPPDATA%\MsStoreAccountSwitcher\` under your own Windows user profile.
- **No Credential Theft or Decryption**: This tool **never** asks for, stores, reads, or decrypts passwords or private keys. Authentication continues to be handled exclusively by Microsoft's official Windows Web Account Manager (WAM / `TokenBroker`) and Windows Hello.
- **No Administrator Privileges Required**: Runs as standard user (`asInvoker`), touching only `HKCU` and `%LOCALAPPDATA%\Packages\Microsoft.WindowsStore_8wekyb3d8bbwe\`.

---

## Build from Source

No Visual Studio or extra .NET SDK is required on Windows 10/11 — the built-in .NET Framework 4.x compiler compiles everything in 2 seconds:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

To regenerate the multi-resolution Fluent `.ico` icon:

```powershell
powershell -ExecutionPolicy Bypass -File generate_icon.ps1
```

---

## Disclaimer

This project is an independent open-source utility and is not affiliated with or endorsed by Microsoft Corporation. All product names and trademarks belong to their respective owners.

## License

[MIT License](LICENSE)

# LIGHTBRINGER BROWSER

Independent, local-first, privacy-focused Windows desktop web browser built on .NET 10 LTS, WPF, WebView2 Evergreen, SQLite, and Velopack.

[![CI Build & Test](https://github.com/Roshan8005/LIGHTBRINGER-BROWSER/actions/workflows/ci.yml/badge.svg)](https://github.com/Roshan8005/LIGHTBRINGER-BROWSER/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/Roshan8005/LIGHTBRINGER-BROWSER)](https://github.com/Roshan8005/LIGHTBRINGER-BROWSER/releases/latest)
[![License: Apache-2.0](https://img.shields.io/badge/License-Apache--2.0-blue.svg)](LICENSE)

## Why This Exists

Modern browsers often blur the line between personal browsing, telemetry, and cloud accounts. Lightbringer Browser is built so people can browse, organize work, and use the internet with strict local profile isolation and zero hidden cloud sync.

## What Works Today

**Status:** Active (`v1.0.1` released)

- **Isolated Profiles:** Dedicated WebView2 `UserDataFolder`, cookies, LocalStorage, bookmarks, history, downloads, and settings per profile.
- **Ephemeral Private Browsing (`Ctrl+Shift+N`):** Isolated temporary profile directory deleted on close and swept at startup; zero SQLite history, session, download, or permission writes.
- **Workspaces & Tab Groups:** Organize tabs across workspaces with horizontal or vertical tab strips and 2-pane split-screen browsing.
- **Essential Browsing:** Configurable search engines (DuckDuckGo, Google, Bing, Brave, custom `{searchTerms}`), Netscape HTML bookmark import/export, history search & range delete, download manager with dangerous-extension confirmation and `Zone.Identifier` preservation.
- **Stability & Performance:** Unclean-exit crash recovery with lazy tab restore, idle background tab suspension, and pre-migration SQLite backups.
- **LIGHTBRINGER GLOBAL Homepage & Daily Tasks Drawer:** Offline-ready cosmic start page (`https://lightbringer.local/index.html` via virtual host mapping), customizable shortcuts, **Our Vision** modal, and a collapsible left-edge drawer featuring **Daily Tasks (10)** with a **Daily Refresh** countdown, platform filter chips, and **Connected Platforms** (public `https://` links stored locally per profile; zero passwords/tokens).
- **Control Center:** Read-only diagnostics, feature registry with 1-click rollback, and append-only audit logs.

### Screenshots

#### LIGHTBRINGER GLOBAL Homepage
![Lightbringer Global Homepage](docs/screenshots/homepage-global.png)

#### Left-Edge Daily Tasks (10) & Connected Platforms Drawer
![Daily Tasks and Connected Platforms Drawer](docs/screenshots/daily-tasks-drawer.png)

#### Settings Drawer, Control Center & TOTP Admin Panel Access
![Settings Drawer and Admin Panel Access](docs/screenshots/settings-drawer.png)

## Quick Start

**Download (Windows 10 / 11 x64):** [Latest Release (Setup / Portable ZIP)](https://github.com/Roshan8005/LIGHTBRINGER-BROWSER/releases/latest)

**Build from source** (requires Windows 10/11 `win-x64`, [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), and WebView2 Evergreen Runtime):

```powershell
git clone https://github.com/Roshan8005/LIGHTBRINGER-BROWSER.git
cd LIGHTBRINGER-BROWSER
dotnet restore Lightbringer.sln
dotnet build Lightbringer.sln -c Release
dotnet test Lightbringer.sln -c Release --no-build
dotnet run --project src/Lightbringer.Desktop -c Release
```

## Tech Stack & Roadmap

- **Tech Stack:** .NET 10 LTS, WPF, Microsoft Edge WebView2 Evergreen, SQLite, Velopack
- **Roadmap:** WinGet package distribution (`PR #512029`), continued profile/extension hardening, and automated UI regression coverage.

## Author & License

Built by **Roshan Kumar Sah** (`@Roshan8005`) — Radiologist & Independent Open-Source Builder in Bengaluru, India.  
Portfolio: [https://roshan8005.github.io](https://roshan8005.github.io) · GitHub: [https://github.com/Roshan8005](https://github.com/Roshan8005) · LinkedIn: [https://www.linkedin.com/in/roshan-kumar-sah-ai/](https://www.linkedin.com/in/roshan-kumar-sah-ai/)

Licensed under the [Apache License, Version 2.0](LICENSE) (see [NOTICE](NOTICE)).

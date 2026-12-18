# Privacy Policy — Lightbringer Browser (v1.0.0 Draft)

**Effective Date:** 2026-12-19  
**Product Owner:** Roshan Kumar Sah

## 1. Local-Only Storage
Lightbringer Browser stores your profiles, workspaces, bookmarks, browsing history, download records, site permissions, and preferences strictly locally on your Windows device inside `%LOCALAPPDATA%\Lightbringer\`.

## 2. Zero Hidden Telemetry
Lightbringer Browser v1.0.0 does not collect, sell, or transmit browsing telemetry, analytics, or crash dumps to external servers.

## 3. Private Browsing Limits
Private Browsing windows (`Ctrl+Shift+N`) use an ephemeral temporary folder (`%LOCALAPPDATA%\Lightbringer\TempPrivate\{guid}\`) and write **zero** rows to local SQLite history, session, download, or permission tables. Temporary data is deleted when the private window closes (and any crash leftovers are swept at startup).
- **Important:** Private mode protects local device privacy only. Websites you visit, your employer, and your internet service provider (ISP) can still observe your IP address and network traffic.

## 4. Update Checks
When you trigger an update check (or when configured in future releases), Lightbringer queries the official GitHub Releases feed over HTTPS. No personal browsing data is sent.

## 5. Future Optional AI Features (Phase 3)
Any future local or bring-your-own-key (BYOK) AI features in Phase 3 will be strictly opt-in.

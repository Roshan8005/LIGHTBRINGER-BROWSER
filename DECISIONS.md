# DECISIONS.md — Architecture Decision Records (ADRs)

## ADR-001: Target .NET 10 LTS (`net10.0-windows`)
- **Date:** 2026-12-19 | **Status:** Approved
- **Decision:** Lock `.NET 10 LTS` (`10.0.16`, EOS November 14, 2028). Avoid .NET 8 (EOS Nov 10, 2026) and .NET 11 STS for v1.0 stability.

## ADR-002: Microsoft.Web.WebView2 1.0.4402.50 (Evergreen Runtime)
- **Date:** 2026-12-19 | **Status:** Approved
- **Decision:** Use Evergreen WebView2 behind `IBrowserEngine` so Microsoft handles Chromium security patches. Check runtime availability at startup and fall back to Evergreen Bootstrapper prompt if missing.

## ADR-003: Lean 6-Project Phase 1 Solution
- **Date:** 2026-12-19 | **Status:** Approved
- **Decision:** Start with 6 cohesive `src/` projects + 3 `tests/` projects instead of 30 empty stubs. Split out `Automation`, `AI`, `Licensing` in Phase 2/3 when code exists.

## ADR-004: Velopack Packaging & Draft-Only CI Releases
- **Date:** 2026-12-19 | **Status:** Approved
- **Decision:** Use Velopack (`vpk pack`) with GitHub Releases for Setup EXE, portable ZIP, and delta updates. CI always publishes **draft** releases; Founder reviews signature & SHA-256 before publishing.

## ADR-005: Strictly Ephemeral Private Browsing
- **Date:** 2026-12-19 | **Status:** Approved
- **Decision:** Private windows use isolated temp WebView2 folders, skip all SQLite history/session/download writes, and rely on a startup sweeper to clean orphaned folders after crashes.

## ADR-006: Lean Phase 1 LCC Scope
- **Date:** 2026-12-19 | **Status:** Approved
- **Decision:** Milestone 7 delivers typed JSON config defaults, `feature_flags` registry, read-only diagnostics, and append-only `audit_logs`. Full Argon2id + TOTP MFA + RBAC auth moves to Phase 2 so v1.0 stability ships first.

## ADR-007: Proprietary License & Azure Artifact Signing
- **Date:** 2026-12-19 | **Status:** Superseded by ADR-008
- **Decision:** Lock Lightbringer Browser as a Proprietary / All Rights Reserved project (`LICENSE` + private repository, compiled binaries governed by `EULA.md`) and use **Azure Artifact Signing** ($9.99/mo Basic) for Authenticode + RFC 3161 timestamping instead of SignPath Foundation OSS.

## ADR-008: Public Open-Source under Apache-2.0 & SignPath Foundation Signing
- **Date:** 2026-12-19 | **Status:** Approved (Supersedes ADR-007)
- **Decision:** Release Lightbringer Browser as public open-source under **Apache-2.0** (`LICENSE` + mandatory `NOTICE` attribution to Roshan Kumar Sah at `https://github.com/Roshan8005/LIGHTBRINGER-BROWSER`) and use **SignPath Foundation** (free OSS OV code signing) for Authenticode + RFC 3161 timestamping.

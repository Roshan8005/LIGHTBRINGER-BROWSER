# SignPath Foundation — Free Open-Source Code Signing Application

Submit your free open-source OV code signing application at **https://signpath.org/** using the exact copy-paste details below:

- **Organization / Project Name:** `Lightbringer Browser`
- **Maintainer / Founder:** `Roshan Kumar Sah`
- **Source Repository URL:** `https://github.com/Roshan8005/LIGHTBRINGER-BROWSER`
- **License:** `Apache License 2.0 (Apache-2.0)` (`LICENSE` + `NOTICE` in repository root)
- **Project Description:** Independent, local-first Windows desktop web browser built on .NET 10 LTS, WPF, SQLite, and Evergreen WebView2.
- **Primary Artifact to Sign:** `LightbringerBrowser-win-Setup.exe` (and `Lightbringer.Desktop.exe` / Velopack `.nupkg` binaries)
- **Build System:** GitHub Actions (`.github/workflows/release.yml`, deterministic self-contained `win-x64` build from public repository tag `v*.*.*`)
- **Privacy Policy URL:** `https://github.com/Roshan8005/LIGHTBRINGER-BROWSER/blob/main/PRIVACY_POLICY.md`

## After SignPath Approval
1. Add your SignPath organization ID, project slug, and `SIGNPATH_API_TOKEN` as GitHub repository secrets.
2. Replace the placeholder echo in `.github/workflows/release.yml` (`Sign Artifacts` step) with the official `signpath/github-action-submit-signing-request` action.
3. Re-tag a release (e.g., `v1.0.1`) and verify `LightbringerBrowser-win-Setup.exe` carries a valid SignPath Foundation Authenticode signature with RFC 3161 timestamp.

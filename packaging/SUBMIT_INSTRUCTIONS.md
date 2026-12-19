# Submitting Lightbringer Browser to WinGet (`microsoft/winget-pkgs`)

Once `LightbringerBrowser-win-Setup.exe` is signed (via SignPath Foundation) or ready for submission, run these commands to fork and open a PR to `microsoft/winget-pkgs`:

```powershell
# 1. Fork and clone microsoft/winget-pkgs (requires gh CLI)
gh repo fork microsoft/winget-pkgs --clone=true
cd winget-pkgs

# 2. Create a release branch
git checkout -b roshankumarsah-lightbringerbrowser-1.0.0

# 3. Copy manifests into the canonical WinGet directory
$dest = "manifests/r/RoshanKumarSah/LightbringerBrowser/1.0.0"
New-Item -ItemType Directory -Force -Path $dest | Out-Null
Copy-Item "G:\LIGHTBRINGER-BROWSER\packaging\winget\RoshanKumarSah.LightbringerBrowser*.yaml" $dest

# 4. Validate locally
winget validate --manifest $dest

# 5. Commit, push, and create PR
git add $dest
git commit -m "New package: RoshanKumarSah.LightbringerBrowser version 1.0.0"
git push -u origin roshankumarsah-lightbringerbrowser-1.0.0
gh pr create --repo microsoft/winget-pkgs --title "New package: RoshanKumarSah.LightbringerBrowser version 1.0.0" --body "Adds Lightbringer Browser v1.0.0 (Apache-2.0)."
```

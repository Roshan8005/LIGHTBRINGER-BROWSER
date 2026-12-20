# Android Permanent Signing Key Setup (Zero Secrets in Git)

Follow these 3 steps once on your local PC to generate a permanent Android upload/release keystore and store it in GitHub Actions Secrets. **Never commit `.keystore` files or passwords to Git.**

## Step 1: Generate Your Permanent Keystore Locally
```powershell
New-Item -ItemType Directory -Force -Path "$env:USERPROFILE\.lightbringer-keys" | Out-Null
keytool -genkeypair -v `
  -keystore "$env:USERPROFILE\.lightbringer-keys\lightbringer-release.keystore" `
  -alias lightbringer-upload `
  -keyalg RSA -keysize 2048 -validity 10000
```
*(Save your keystore password and key password in a password manager. Back up `lightbringer-release.keystore` somewhere safe — if lost, Google Play updates cannot be signed for the same App ID.)*

## Step 2: Upload Base64 Keystore & Passwords to GitHub Secrets
```powershell
$b64 = [Convert]::ToBase64String([IO.File]::ReadAllBytes("$env:USERPROFILE\.lightbringer-keys\lightbringer-release.keystore"))
$b64 | gh secret set ANDROID_KEYSTORE_BASE64 --repo Roshan8005/LIGHTBRINGER-BROWSER
gh secret set ANDROID_KEY_ALIAS --repo Roshan8005/LIGHTBRINGER-BROWSER --body "lightbringer-upload"
gh secret set ANDROID_KEYSTORE_PASSWORD --repo Roshan8005/LIGHTBRINGER-BROWSER
gh secret set ANDROID_KEY_PASSWORD --repo Roshan8005/LIGHTBRINGER-BROWSER
```

## Step 3: Trigger a Permanently Signed Android Build
```powershell
gh workflow run mobile.yml --repo Roshan8005/LIGHTBRINGER-BROWSER --ref develop
```
Once all 4 secrets exist, `.github/workflows/mobile.yml` automatically signs `com.roshankumarsah.lightbringer-Signed.apk` with your permanent key.

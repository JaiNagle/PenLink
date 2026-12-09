# Releasing PenLink

## One-time setup: an Android signing key

Android only installs an update if it is signed with the same key as the version already installed. Make one key, keep it safe, and use it for every release. **If you lose it, people will have to uninstall PenLink before they can install a newer version.**

1. Create the key (pick your own passwords when `keytool` asks):

   ```powershell
   cd android
   & "$env:JAVA_HOME\bin\keytool.exe" -genkeypair -v -keystore penlink-release.jks -alias penlink -keyalg RSA -keysize 4096 -validity 10000
   ```

2. Create `android\keystore.properties`:

   ```properties
   storeFile=penlink-release.jks
   storePassword=<the store password>
   keyAlias=penlink
   keyPassword=<the key password>
   ```

3. Back up both files somewhere safe, such as a password manager. `.gitignore` already keeps `*.jks` and `keystore.properties` out of git.

## Each release

1. Bump the versions:
   - `windows/PenLink/PenLink.csproj`: `<Version>`
   - `android/app/build.gradle.kts`: `versionName`, and increase `versionCode` by 1
   - `CHANGELOG.md`
2. Build everything:

   ```powershell
   powershell -ExecutionPolicy Bypass -File release.ps1
   ```

   This runs the Windows self-test, the Android unit tests and lint, and leaves the release files in `dist\`:
   - `PenLink-<version>-windows-x64.exe`: single file; no .NET install needed
   - `PenLink-<version>-android.apk`
   - `SHA256SUMS.txt`
3. Test on a real phone: draw with pressure, hover, the side button and Wi-Fi pairing.
4. Publish a GitHub release with the files from `dist\`.
5. Update the store listings (changelog file, winget manifest): see [packaging/LISTINGS.md](packaging/LISTINGS.md).

## Known release caveats

- **The Windows exe is not code-signed**, so Windows SmartScreen shows "Windows protected your PC" on first run. Users click **More info → Run anyway**. A code-signing certificate removes the warning.
- **The APK is installed by sideloading.** Users must allow "Install unknown apps" for their browser or file manager. Publishing on Google Play would also need a Play Console account and an Android App Bundle (`gradlew bundleRelease`).

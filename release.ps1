# Builds both apps, runs their checks, and puts the release files in dist\.
# Usage (from the repository root):  powershell -ExecutionPolicy Bypass -File release.ps1
# Native tools (dotnet, gradle) write progress to stderr, which Windows PowerShell 5 would
# treat as errors under "Stop"; failures are caught by checking exit codes instead.
$ErrorActionPreference = "Continue"
$root = $PSScriptRoot
$dist = Join-Path $root "dist"

function Step($text) { Write-Host "`n== $text" -ForegroundColor Cyan }
function Check($ok, $what) { if (-not $ok) { throw "$what failed" } }

Remove-Item -Recurse -Force $dist -ErrorAction SilentlyContinue
if (Test-Path $dist) { throw "Couldn't clear dist\ (is PenLink running from it? Exit it from the tray first)." }
New-Item -ItemType Directory $dist | Out-Null

# ---- Windows ----
Step "Windows: publish single-file PenLink.exe"
Push-Location (Join-Path $root "windows\PenLink")
# Always build from clean: an incremental publish can reuse a stale exe wrapper whose
# version and copyright details don't match the project.
Remove-Item -Recurse -Force bin, obj -ErrorAction SilentlyContinue
dotnet publish -c Release -o (Join-Path $dist "windows") -nologo
Check ($LASTEXITCODE -eq 0) "dotnet publish"
Pop-Location

Step "Windows: self-test"
& (Join-Path $dist "windows\PenLink.exe") --selftest | Write-Host
Check ($LASTEXITCODE -eq 0) "Windows self-test"
$winVersion = (Get-Item (Join-Path $dist "windows\PenLink.exe")).VersionInfo.ProductVersion.Split('+')[0]
# The exe can stay locked for a moment after the self-test (process exit, antivirus scan).
$moved = $false
for ($i = 0; $i -lt 15 -and -not $moved; $i++) {
    try {
        Move-Item (Join-Path $dist "windows\PenLink.exe") (Join-Path $dist "PenLink-$winVersion-windows-x64.exe") -ErrorAction Stop
        $moved = $true
    } catch { Start-Sleep -Seconds 1 }
}
Check $moved "Moving PenLink.exe"
Remove-Item -Recurse (Join-Path $dist "windows")

# ---- Android ----
Push-Location (Join-Path $root "android")
if (-not $env:JAVA_HOME) { Write-Warning "JAVA_HOME is not set; Gradle needs JDK 17 or newer." }
$signed = Test-Path "keystore.properties"
if (-not $signed) {
    Write-Warning "android\keystore.properties not found: the APK will be signed with the DEBUG key. Fine for testing, not for publishing. See RELEASING.md."
}

Step "Android: unit tests, lint, release build"
.\gradlew.bat testDebugUnitTest lintRelease assembleRelease --console=plain
Check ($LASTEXITCODE -eq 0) "Gradle build"
Pop-Location

$gradle = Get-Content (Join-Path $root "android\app\build.gradle.kts") -Raw
$apkVersion = [regex]::Match($gradle, 'versionName = "([^"]+)"').Groups[1].Value
$apkName = if ($signed) { "PenLink-$apkVersion-android.apk" } else { "PenLink-$apkVersion-android-UNSIGNED-TEST.apk" }
Copy-Item (Join-Path $root "android\app\build\outputs\apk\release\app-release.apk") (Join-Path $dist $apkName)

# ---- checksums ----
Step "Checksums"
Get-ChildItem $dist -File | ForEach-Object {
    "{0}  {1}" -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLower(), $_.Name
} | Set-Content (Join-Path $dist "SHA256SUMS.txt")

Step "Done"
Get-ChildItem $dist | ForEach-Object { "{0,-50} {1,8:N1} MB" -f $_.Name, ($_.Length / 1MB) } | Write-Host


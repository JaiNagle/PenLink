# Getting PenLink listed

The files for each listing are in this repository. Submitting them is a manual step for the maintainer. Each one goes to someone else's site or repository.

## GitHub repository page

Run once:

```powershell
gh repo edit JaiNagle/PenLink --description "Use an Android phone and its stylus as a pressure-sensitive drawing tablet for Windows. Free and open source." --add-topic drawing-tablet,s-pen,stylus,windows-ink,pen-tablet,krita,android,windows,galaxy-s24-ultra,graphics-tablet --enable-discussions
```

Then in **Settings → General → Social preview**, upload a 1280×640 image (for example the phone pad screenshot next to the PenLink window).

## winget (Windows Package Manager)

Manifests: [`winget/manifests/j/JaiNagle/PenLink/1.0.0/`](winget/manifests/j/JaiNagle/PenLink/1.0.0/). They pass `winget validate`.

1. Fork [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs).
2. Copy the `manifests/j/JaiNagle/PenLink/1.0.0` folder into the same path in your fork.
3. Open a pull request. A bot installs and checks the package, and then a moderator merges it. This usually takes a few days.

After that, anyone can run `winget install JaiNagle.PenLink`.

**For later releases**, [wingetcreate](https://github.com/microsoft/winget-create) makes the pull request for you:

```powershell
wingetcreate update JaiNagle.PenLink --version 1.1.0 --urls https://github.com/JaiNagle/PenLink/releases/download/v1.1.0/PenLink-1.1.0-windows-x64.exe --submit
```

## IzzyOnDroid (quickest Android store)

IzzyOnDroid takes the signed APK straight from GitHub Releases and reads the store text and screenshots from [`fastlane/metadata/android/en-US/`](../fastlane/metadata/android/en-US/).

1. Open an issue at <https://gitlab.com/IzzyOnDroid/repo/-/issues> using the **"App inclusion request"** template, with the repository link and the package name `io.github.jainagle.penlink`.
2. Answer any follow-up questions. Izzy checks that the app has no trackers or proprietary libraries. PenLink has neither.

## F-Droid (main open-source store)

F-Droid builds the app from source and signs it with **its own key**. So the F-Droid build and the GitHub build can't update each other. Users must pick one source, which is normal for F-Droid apps.

1. Fork <https://gitlab.com/fdroid/fdroiddata>.
2. Add [`fdroid/io.github.jainagle.penlink.yml`](fdroid/io.github.jainagle.penlink.yml) as `metadata/io.github.jainagle.penlink.yml`.
3. Run `fdroid lint io.github.jainagle.penlink` and `fdroid build io.github.jainagle.penlink`. The [F-Droid quick start](https://f-droid.org/docs/Submitting_to_F-Droid_Quick_Start_Guide/) explains how, and a Docker image makes it easier on Windows. Then open a merge request.

The recipe builds the `v1.0.1` tag, which is the first version with the app ID `io.github.jainagle.penlink` and the store text in `fastlane/metadata/`. Publish that release before submitting to IzzyOnDroid or F-Droid. Version 1.0.0 used the old ID `com.penlink` and must not be listed.

## Updating the metadata for a new release

- Bump `versionCode` and `versionName` in `android/app/build.gradle.kts`.
- Add `fastlane/metadata/android/en-US/changelogs/<versionCode>.txt` (500 characters at most).
- Add a new winget manifest folder for the version, or use `wingetcreate update`.

# HCG Mail for iPhone and iPad

This folder contains the **working iOS application** for HCG Mail: the Xcode-toolchain build of the app, its
iPhone/iPad interface, the iOS platform code, the app icon asset catalog, Info.plist, entitlements, tests, build
scripts and this setup guide. App Store Connect metadata (listing, screenshots, privacy answers) will also live here.

It is the same HCG Mail as the desktop app. The mail engine (IMAP/SMTP, Microsoft Graph, MIME, sanitizer, TLS
validation) and all view models are **referenced** from [`../Desktop/src/`](../Desktop/src/);
nothing is copied. [`../docs/packaging/ios-executable.md`](../docs/packaging/ios-executable.md) only describes direct installation of this same app.

## Quick start on your Mac (build and sign it yourself)

1. **Tools:** Xcode 27.2 (selected, licence accepted), .NET 10 SDK, then from this folder:
   `scripts/install-workload.sh && scripts/doctor.sh`.
2. **Simulator, no Apple account needed:** open `HCGMail.xcodeproj` in Xcode and run the scheme
   **HCG Mail Simulator**, or run `scripts/run-simulator.sh`.
   - The Xcode project only drives the .NET build.
   - It makes simulator and **unsigned** device builds.
   - Signed device builds come from the commands below, not from Xcode's Run or Archive.
3. **Your signing, kept out of git.** You need:
   - an *Apple Development* certificate in your login keychain (Xcode › Settings › Accounts › Manage Certificates);
   - a development provisioning profile for `com.hakmicapitalgroup.hcgmail` that includes your iPhone.

   If you have no profile, DEVICE_INSTALL.md §3 lets Xcode create one in two minutes. Then:
   ```bash
   cp signing.local.example.props signing.local.props     # git-ignored; enter your identity and profile names
   security find-identity -v -p codesigning               # the exact "Apple Development: …" name
   ```
4. **Install on a connected iPhone** (Developer Mode on, Mac trusted):
   - `scripts/install-device.sh`, which builds Release, checks the signature, installs and launches;
   - or build the archive and IPA at fixed paths:
     ```bash
     dotnet publish src/HCG.Mail.iOS/HCG.Mail.iOS.csproj -c Release -f net10.0-ios -r ios-arm64 \
       -p:ArchiveOnBuild=true -p:ArchiveDir="$PWD/../../artifacts/ios/archive/HCGMail.iOS.xcarchive" \
       -p:BuildIpa=true -p:IpaPackagePath="$PWD/../../artifacts/ios/ipa/HCGMail.iOS.ipa"
     ```
     Install the IPA with Xcode › Devices, `xcrun devicectl device install app`, or HCG Impactor
     (`--impactor check <ipa> --device usb`, then `--impactor install <ipa> --device usb --launch`, without `--sign`).
5. **Test it:** [PHYSICAL_DEVICE_QUALIFICATION.md](PHYSICAL_DEVICE_QUALIFICATION.md), steps P1–P14.

Certificates, private keys, provisioning profiles, `.ipa`/`.xcarchive` files and `signing.local.props` are all
git-ignored. Nothing in this repository uploads to TestFlight or the App Store.

## Status

| | State |
|---|---|
| **Implemented** | Account setup with connection diagnostics and Keychain storage · accounts, folders, message list with paging, pull-to-refresh and search · HTML and plain-text reading with inline (cid) images · compose, drafts, reply, reply all, forward, attachments (document picker / share sheet) · read/unread, flag, archive, delete · iPhone navigation and adaptive iPad layouts (split view, slide-over, rotation) · settings, Mail Health, banners and explicit failure states · safe area, keyboard, Dynamic Type and Reduce Motion · background suspend/resume · Microsoft accounts through the shared MSAL code with an iOS adapter |
| **Toolchain** | **Xcode 27.2, the iOS 27.2 SDK, workload 27.2.10000 and Avalonia 12.2** (UIScene life cycle, required from the iOS 27 SDK). Confirmed by the `iOS` workflow on GitHub's `xcode-27` runner (run [45467617023](https://github.com/F1r3srp3nt/HCG-Mail/actions/runs/45467617023), pull request #20): Xcode 27.2 (27B52), .NET SDK 10.0.403. |
| **Compiled** | **Simulator (Debug): yes**, by the scripts and by the Xcode schemes. **Device (ios-arm64, Release, full AOT): yes** — the App Store configuration compiles in its own CI job (about 20 minutes) and its check passes: `iphoneos27.2` SDK, scene manifest, icon, launch screen, privacy manifest, URL scheme. It is built unsigned because CI holds no certificates. Mobile library and tests also build on Linux. |
| **Tested (headless)** | 44 tests render the real mobile views at iPhone, iPhone SE and iPad sizes (preview mailbox, no network): layouts, rotation, split view, text size (100/130/150 %), safe area, keyboard, nothing clipped on iPhone SE, 44-point touch targets, VoiceOver names on icon buttons, navigation, compose/send/draft, reply/forward, message actions, attachments → share sheet, link confirmation, account setup, Microsoft "pending" state, settings, suspend/resume, all 13 rendering fixtures at iPhone width |
| **Tested against a real mail server** | **Yes, on a local test server** (Dovecot IMAP + Postfix SMTP over TLS with a CRL-checked certificate, disposable test mailboxes `ola@`/`kari@hcgmail.test`; delivery is local only). With production services and the mobile UI: add an account through the setup sheet and its connection test → connect → folders and inbox → open an HTML message (scripts and tracker removed, remote content blocked) → compose and send → refresh shows it in Inbox and Sent → **relaunch** reconnects with the stored password → remove the account: confirmation, account, stored password and history gone, mail on the server untouched → relaunch shows the welcome screen. A second test cuts the connection mid-session: the list stays readable with an offline notice and Retry, then recovers. Log files are checked to contain neither the password nor the address. Run on Linux (headless UI) — **not yet on a simulator or a device, and not against a public provider (e.g. Domene.no)**. |
| **Simulator-tested** | **Yes, automatically, in CI** (iPhone 18 Pro simulator, iOS 27.2): the app installs and starts; the self-test passed — Keychain save/replace/read/delete, app data directory, settings and account list saved and reloaded as JSON, sanitizer, Microsoft configuration (reported as not set up), TLS revocation fallback, **scene life cycle** (one window scene, Avalonia's view controller, main view shown) and **safe area applied once** (Dynamic Island 62 pt and home indicator 34 pt, the shell filling the screen). Preview-mode screenshots on the iPhone 18 Pro and an iPad, and App Store screenshots on the iPhone 18 Pro Max (1320×2868). **Not yet used interactively by a person.** |
| **Device-tested** | **Pending**, run by the owner on their own iPhone ([PHYSICAL_DEVICE_QUALIFICATION.md](PHYSICAL_DEVICE_QUALIFICATION.md)). The signed device archive and IPA path is verified in CI with ad-hoc signing (iOS workflow › *Compile for devices*). |
| **Microsoft sign-in** | **Pending.** The code is in place; builds without a client ID show Microsoft sign-in as "not set up" (no fake login). Needs the Entra app registration to include an iOS redirect URI (below). |
| **App Store** | Not submitted. Nothing is uploaded automatically. |

## What this is (and is not)

HCG Mail for iOS is a **.NET for iOS application** that hosts the shared **Avalonia** user interface. It is compiled
with Apple's toolchain — the iOS SDK from Xcode, `actool` for the icon asset catalog, `ibtool` for the launch screen,
Apple's linker and `codesign` — driven by the .NET iOS workload (`dotnet build` / `dotnet publish`). It is **not** a
SwiftUI app. Xcode is required on the Mac because it provides the SDK, simulators and signing tools.

**`HCGMail.xcodeproj`** is an Xcode entry point to that same build: its schemes **HCG Mail** (build for a simulator,
or an unsigned compile for devices) and **HCG Mail Simulator** (build, install and start in the Simulator) run
`scripts/xcode-build.sh`, which calls the .NET build. It contains no second copy of the app. *Product › Archive* is
not supported from it; the App Store archive and `.ipa` come from `scripts/export-ipa.sh`. Exactly what works from
Xcode, and the release steps, are in **[APP_STORE_SUBMISSION.md](APP_STORE_SUBMISSION.md)**.

```
HCG Mail Project/iOS/
  HCGMail.xcodeproj                Xcode entry point (schemes "HCG Mail", "HCG Mail Simulator") → scripts/xcode-build.sh
  APP_STORE_SUBMISSION.md          release and submission handoff
  HCG.Mail.iOS.sln                 shared projects + the three iOS-side projects
  Directory.Build.props            finds the shared code (HcgSharedRoot / HCG_SHARED_ROOT), imports the desktop settings
  Directory.Build.targets          build diagnostics HCG001–HCG004
  Directory.Packages.props         the desktop's pinned package versions + Avalonia.iOS
  toolchain.props                  required Xcode, pinned iOS workload, minimum iOS (read by scripts and CI)
  global.json                      .NET 10 SDK
  src/HCG.Mail.Mobile/             iPhone/iPad interface (net10.0, no iOS APIs — testable anywhere)
    MobileServices.cs                composition root (shared engine + mobile services)
    ViewModels/                      MobileShellViewModel (navigation, layout, insets, text size), overlays
    Views/                           mailboxes, message list, reader, compose, account setup, Microsoft,
                                     settings, Mail Health, welcome, shell; MobileMessageBodyView (HtmlLabel)
    Services/                        sheets & alerts (IDialogService), banners, link opener
    Platform/IMobilePlatform.cs      everything the UI needs from iOS
  src/HCG.Mail.iOS/                the iOS app (net10.0-ios)
    AppDelegate.cs, Main.cs          start-up, Microsoft redirect hand-off, self-test hook
    Platform/                        IosKeychainCredentialVault, IosPlatform (share sheet, browser, Dynamic Type,
                                     Reduce Motion, idiom), IosMicrosoftAuth (MSAL for iOS)
    Assets.xcassets/AppIcon.appiconset   the HCG Mail icon (1024 px, opaque)
    Info.plist, Entitlements.plist, PrivacyInfo.xcprivacy, LaunchScreen.storyboard
    SelfTest.cs                      simulator/device checks (HCG_MAIL_SELF_TEST=1)
  tests/HCG.Mail.Mobile.Tests/     headless tests of the mobile interface
  scripts/                         doctor (diagnostics), workload install, simulator build/run, IPA export, icon,
                                   verify-app-selection.py (one iOS app in the repository)
```

## Pinned versions

| Component | Version | Where it is pinned |
|---|---|---|
| .NET SDK | .NET 10 (`10.0.100` or newer: `global.json` rolls forward to the newest installed 10.0 SDK; CI used 10.0.403) | `global.json` |
| .NET iOS workload | `Microsoft.NET.Sdk.iOS` manifest **27.2.10000** (iOS 27.2 SDK bindings) | `HcgIosWorkloadManifest` in `toolchain.props`, installed by `scripts/install-workload.sh` |
| Xcode | **27.2** (the workload builds only with Xcode 27.2) | `HcgRequiredXcode` in `toolchain.props`; CI runs on GitHub's `xcode-27` image and selects `/Applications/Xcode_27.2.app` |
| Minimum iOS | 16.0 (iPhone and iPad) | `HcgMinimumIos` in `toolchain.props` → `SupportedOSPlatformVersion` |
| Avalonia / Avalonia.iOS | 12.2.0 (UIScene life cycle: `AvaloniaAppDelegate` + `UIApplicationSceneManifest` in `Info.plist`) | `../Desktop/Directory.Packages.props` + `Directory.Packages.props` here |
| MailKit / MimeKit, HtmlSanitizer, MSAL.NET | 4.18.2, 9.2.1039, 4.91.1 | `../Desktop/Directory.Packages.props` |

All package versions are central; the iOS projects cannot drift from the desktop app. When you move to a newer
Xcode, change `HcgRequiredXcode` and `HcgIosWorkloadManifest` together in `toolchain.props`.

## Build diagnostics

Each cause has its own message, so a missing workload is never mistaken for a signing problem.
`scripts/doctor.sh` checks all categories up front (it also runs on Linux and says what can be done there):

| Category | Reported as | Fix |
|---|---|---|
| Shared sources | `error HCG001` — the mail engine / view models in `HCG Mail Project/Desktop/` were not found | Build from a complete HCG-Mail clone, or pass `-p:HcgSharedRoot=<path>` / set `HCG_SHARED_ROOT` |
| Host | `error HCG002` — the iOS app is being built on Linux or Windows | Build on a Mac; elsewhere run `dotnet test tests/HCG.Mail.Mobile.Tests` |
| Deployment target | `error HCG003` — `SupportedOSPlatformVersion` below 16.0 | Keep `HcgMinimumIos` |
| Signing (devices only) | `HCG004` message, then the SDK's "No valid iOS code signing keys" if none is installed | Pass `CodesignKey`/`CodesignProvision` or use `scripts/export-ipa.sh`; simulators need none |
| .NET iOS workload | SDK `NETSDK1147` / doctor `[workload]` | `scripts/install-workload.sh` |
| Xcode | "builds with Xcode 27.2, and none is installed" / doctor `[xcode]` | Install and select Xcode 27.2 (DEVICE_INSTALL.md §1). If you must keep another Xcode selected, put 27.2 next to it as `/Applications/Xcode_27.2.app`: the scripts use it for the .NET compile step only |

Paths are never machine-specific: the shared code is found relative to `Directory.Build.props`.

## Set up a Mac

```bash
# 1. Xcode 27.2 (App Store or developer.apple.com/download/all), selected, licence accepted once:
sudo xcode-select -s /Applications/Xcode.app && sudo xcodebuild -license accept
#    No second Xcode is needed any more (Xcode 26.3 was, until the move to Avalonia 12 and the UIScene life cycle).

# 2. .NET 10 SDK (https://dotnet.microsoft.com/download/dotnet/10.0 or: brew install --cask dotnet-sdk)

# 3. The pinned iOS workload, then check everything:
cd "HCG-Mail/HCG Mail Project/iOS"
scripts/install-workload.sh
scripts/doctor.sh                          # sources, host, SDK, workload, Xcode, deployment, signing
```

## Build and run in the Simulator

No Apple account or certificate is needed for the Simulator.

```bash
scripts/build-simulator.sh                 # Debug build; prints the .app path (artifacts/ios/simulator/Debug)
scripts/run-simulator.sh                   # install and start on the newest iPhone simulator
scripts/run-simulator.sh --ipad            # … on an iPad simulator
scripts/run-simulator.sh "iPhone 17 Pro"   # … on a named simulator (xcrun simctl list devices)
scripts/run-simulator.sh --self-test       # Keychain round trip, sandbox, sanitizer, configuration → PASS/FAIL
scripts/run-simulator.sh --preview --screen inbox --screenshot iphone.png   # Debug only: sample mailbox, no network;
                                           # waits until the app reports the screen is open (also reader, compose)
scripts/run-simulator.sh --ipad --exclusive …   # shut down other booted simulators first
```

Each stage (find, boot, install, launch, ready, screenshot) has a time limit and is logged as `HCG-SIM: <stage> …`.
If one fails or runs out of time, the script prints the simulator's state, the CoreSimulator logs and the Mac's load
and memory, stops what it started, and exits non-zero. The limits are in the comment at the top of the script.
Why the simulators run one at a time, and how to reuse this in another HCG iOS project: [SIMULATOR_CI.md](SIMULATOR_CI.md).

Equivalent raw commands:

```bash
dotnet build src/HCG.Mail.iOS/HCG.Mail.iOS.csproj -c Debug -f net10.0-ios -r iossimulator-arm64
xcrun simctl boot "iPhone 17"; open -a Simulator
xcrun simctl install booted src/HCG.Mail.iOS/bin/Debug/net10.0-ios/iossimulator-arm64/HCGMail.iOS.app
xcrun simctl launch booted com.hakmicapitalgroup.hcgmail
```

Use `iossimulator-x64` on an Intel Mac. The shared code and the mobile UI tests also run without a Mac:

```bash
dotnet test tests/HCG.Mail.Mobile.Tests                       # Linux, macOS or Windows
HCG_MAIL_SCREENSHOT_DIR=/tmp/shots dotnet test tests/HCG.Mail.Mobile.Tests   # + iPhone/iPad PNGs
```

The complete workflow (add account → inbox → read → send → relaunch → remove) runs against a disposable local
Dovecot/Postfix server, never a real mailbox. On Linux, as root in a throw-away container or VM:

```bash
sudo apt-get install -y dovecot-imapd dovecot-lmtpd postfix
sudo ../Desktop/tests/integration-server/setup-local-mail-server.sh start
HCG_MAIL_E2E=1 dotnet test tests/HCG.Mail.Mobile.Tests --filter "FullyQualifiedName~RealServer"
sudo ../Desktop/tests/integration-server/setup-local-mail-server.sh cleanup
```

Testing with a real provider mailbox (for example a Domene.no test account) is a manual step for the account
owner; the tests and scripts never sign in to, or send from, a real account.

## Run on your own iPhone or iPad (development signing)

Step by step, including the one-time Apple account setup: **[DEVICE_INSTALL.md](DEVICE_INSTALL.md)**.

```bash
scripts/install-device.sh --list    # paired devices
scripts/install-device.sh           # build (Release), check, install and start on the connected iPhone
```

Before building, the script finds your Apple Development certificate and a development profile that includes the
device. If there is none, it says how to let Xcode create them. It then checks
the signed app with `verify-ios-build.py` and installs it with `xcrun devicectl`, by cable or over Wi-Fi.

## Release IPA (TestFlight / App Store) — built, never uploaded

```bash
export HCG_IOS_SIGNING_IDENTITY="Apple Distribution: Hakmi Capital Group (<TEAMID>)"
export HCG_IOS_PROVISIONING_PROFILE="<App Store profile name or UUID>"
export HCG_IOS_BUILD_NUMBER=1            # increase for every upload
export HCG_IOS_MARKETING_VERSION=1.0.0   # optional: the App Store version (default: 0.1.0 from Directory.Build.props)
export HCG_MICROSOFT_CLIENT_ID=<GUID>    # optional: enables Microsoft sign-in
scripts/export-ipa.sh
#   → artifacts/ios/ipa/HCGMail.iOS.ipa                      signed .ipa (upload this with Transporter)
#   → artifacts/ios/archive/HCGMail.iOS.xcarchive   (double-click to add it to Xcode's Organizer)
#   → artifacts/ios/verification.txt                         every check, for the release record
```

Before building, the script checks that the identity and the provisioning profile belong together and to the bundle
ID `com.hakmicapitalgroup.hcgmail`; afterwards it checks the signed app (`scripts/verify-ios-build.py`). It stops
after producing the files. Uploading and submitting for review are manual, founder-approved steps — see
[APP_STORE_SUBMISSION.md](APP_STORE_SUBMISSION.md). Certificates, `.p12`/`.p8` files and provisioning profiles must
stay in the Mac's keychain / `~/Library` — `.gitignore` blocks them and build output from being committed.

## App icon

`src/HCG.Mail.iOS/Assets.xcassets/AppIcon.appiconset/AppIcon-1024.png` is a single 1024 × 1024 opaque, square,
unrounded icon (iOS applies the rounded mask). `Info.plist` points `XSAppIconAssets` at the catalog, the .NET iOS
build compiles it with `actool` into `Assets.car`, and `scripts/build-simulator.sh` fails if `Assets.car` is missing.

> **About `HCG-Mail-Xcode-Pack.zip`:** the request mentioned an attached Xcode pack, but no such file reached this
> work session. The icon was therefore generated from the official artwork already in the repository,
> `HCG Mail Project/Desktop/assets/branding/hcg-mail-app-icon-source.png` (the HCG Mail icon supplied on
> 2026-11-12), with `scripts/make-app-icon.py`. To use the pack instead, replace the contents of
> `AppIcon.appiconset/` with the pack's `AppIcon.appiconset` (keep `Contents.json` valid) and rebuild.

## Microsoft accounts (Outlook.com, Hotmail, Microsoft 365)

The iOS app uses the same MSAL code, scopes (`User.Read`, `Mail.ReadWrite`, `Mail.Send`) and error messages as the
desktop app; `IosMicrosoftAuth` only builds the iOS client: sign-in in the system authentication session
(ASWebAuthenticationSession — HCG Mail never sees the password), tokens in the iOS Keychain (group
`com.microsoft.adalcache`). It is unrelated to HCG Connect.

To enable it, in the existing Microsoft Entra app registration (see
[`docs/MICROSOFT_ACCOUNTS.md`](../Desktop/docs/MICROSOFT_ACCOUNTS.md)) add the platform
**iOS / macOS** with bundle ID `com.hakmicapitalgroup.hcgmail`; Entra then lists the redirect URI
`msauth.com.hakmicapitalgroup.hcgmail://auth`. The client ID reaches the build through the shared
`oauth-clients.props` (committed value, `oauth-clients.local.props`, `HCG_MICROSOFT_CLIENT_ID`, or
`-p:HcgMicrosoftClientId=<GUID>`), including Xcode archives made by `scripts/export-ipa.sh`. Without a client ID, or
if Info.plist lacks the URL scheme, the app says Microsoft sign-in is *not set up* and offers no sign-in button.
Microsoft sign-in has not been tested on iOS yet.

**Google accounts** are not offered on iPhone/iPad yet: they need a separate iOS OAuth client in Google Cloud (see
[`docs/GOOGLE_ACCOUNTS.md`](../Desktop/docs/GOOGLE_ACCOUNTS.md#ios-later)). The shared view
models see Google as unavailable, and no Google button is shown. Gmail can be added with IMAP and an app password where
the account allows one.

## Security and privacy

* **Passwords:** iOS Keychain only (`IosKeychainCredentialVault`, Security framework `SecItem*`), generic-password
  items with `kSecAttrAccessibleWhenUnlockedThisDeviceOnly`, not synchronised to iCloud, not restored to other
  devices. No command-line tools, no plaintext files. Settings and the account list (no secrets, no mail) are in
  `Library/Application Support/HCG Mail`.
* **TLS:** the shared `MailClientFactory` — certificate chain, host name and revocation are always checked, never
  disabled. iOS uses the same Apple trust evaluation as macOS, so the signature-verified CRL fallback that is
  already used on macOS (see [`docs/TLS_REVOCATION.md`](../Desktop/docs/TLS_REVOCATION.md))
  is enabled on iOS too; it can only confirm "not revoked", never relax a check.
* **Untrusted message content:** the shared sanitizer removes scripts, forms, event handlers, iframes/objects and
  dangerous URLs; HtmlRenderer has no script engine. `MessageHtmlBridge` (shared with the desktop) answers every
  load: `cid:`/`data:` images from the message, remote images only after *Load remote images*, never stylesheets
  or fonts; links open only after a confirmation showing the real host, http(s) only. A plain-text view and an
  automatic plain-text fallback exist for every message.
* **Attachments** are saved to the app's temporary folder and handed to the share sheet; HCG Mail never opens or
  runs them. Temporary files are deleted at the next start.
* **Entitlements:** only `keychain-access-groups` (the app's own group and MSAL's). No push, background modes,
  iCloud or app groups. **Privacy manifest:** no tracking, no collected data; required-reason API declarations for
  the .NET runtime.

## Background behaviour

iOS suspends apps shortly after they leave the screen, so HCG Mail **does not check for mail in the background and
sends no notifications**. Refreshing stays manual (pull down or the refresh button) unless the user chooses
automatic checking in Settings, which runs only while the app is on screen. On leaving the screen the optional timer
stops; on return the open folder is refreshed once only if automatic checking is on. Connections that iOS closed
are re-established by the next action (IMAP sessions reconnect automatically).

## Accessibility

Every tappable control is at least 44 × 44 points (checked by a test); icon-only buttons have accessible names;
the interface scales with the iOS text size (Dynamic Type, up to 160 %, switching to a simpler layout when needed);
Reduce Motion stops the only animation (the refresh spinner); the keyboard and safe areas never cover content.
VoiceOver has not been tested on a device yet.

## App Store notes (for the founder)

The full checklist is [APP_STORE_SUBMISSION.md](APP_STORE_SUBMISSION.md). In short:

* Export compliance: the app only uses standard TLS from the operating system. Answer the encryption question in
  App Store Connect accordingly; `ITSAppUsesNonExemptEncryption` is deliberately not set without that decision.
* App privacy ("nutrition label"): no data collected by Hakmi Capital Group; mail and credentials stay on the device.
* Review notes need a test mailbox that Apple can use; do not give reviewers a real HCG mailbox.

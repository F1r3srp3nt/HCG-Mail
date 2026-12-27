# HCG brand assets

## Application icon — supplied ✅

The HCG Mail application icon (brushed-metal envelope with "HCG" lettering, cyan glow and circuit traces on black)
was supplied by the founder on 2026-11-12, replacing the earlier "HCG MAIL" globe icon. It is used for the Windows
executable, the taskbar/Start menu and all window title bars.

| File | Purpose |
|---|---|
| `assets/branding/hcg-mail-app-icon-source.png` | Original artwork as supplied (1254 × 1254, square) |
| `assets/icons/hcg-mail-1024.png` | Square master: the artwork scaled to 1024 × 1024 with rounded corners (radius 18 %), transparent outside the tile |
| `assets/icons/hcg-mail.ico` | Windows icon, 16 / 24 / 32 / 48 / 64 / 128 / 256 px |
| `src/HCG.Mail.App/Assets/Icons/hcg-mail.ico`, `hcg-mail.png` (256 px) | Copies built into the app (`ApplicationIcon` in `HCG.Mail.App.csproj`, `Icon=` on each window) |

To update the icon, replace the source artwork and regenerate the master and `.ico`: scale to 1024 px (Lanczos),
apply the rounded-corner mask (anti-aliased), export the sizes above. Nothing is stretched; the artwork is already
square. Other platforms' icons are produced from the 1024 px master by HCG Executable Maker.

## HCG logo — supplied ✅

The official HCG logo (angular chrome "HCG" lettering with electric-blue light) was supplied by the founder as
`hcg-logo-source.png` (1933 × 814, the logo photographed on black). It is never redrawn: every visible pixel of the
transparent versions comes from that file, made by `make-transparent-logo.py` (reproducible: numpy, scipy, Pillow).

| File | Purpose |
|---|---|
| `assets/branding/hcg-logo-source.png` | Original artwork as supplied (approved source for HCG Representation) |
| `assets/branding/hcg-logo-transparent.png` | Transparent master, 1933 × 795, all of its light (flares to the edges) |
| `assets/branding/hcg-logo-transparent-compact.png` | Transparent master for UI use, 1624 × 694: the letters plus a margin, flares faded at the edges |
| `assets/branding/variants/hcg-logo-{512,1024}w.png` | The compact master downscaled (Lanczos) |
| `src/HCG.Mail.App/Assets/Branding/hcg-logo.png` | In-app copy, 562 × 240 (≈ 6× the 38 px display height) for sharp high-DPI rendering |
| `docs/images/branding/hcg-logo-backgrounds.png` | Check sheet: white, light grey, both sidebars, black, blue, red, green and amber backgrounds; large, 38 px and 76 px |

How the transparency is made:
* **Letters** (the metal bodies with their dark bevel lines and recesses) are **opaque**, with the source's own pixels,
  so the metal keeps its colours on light, dark and coloured backgrounds.
* **The blue light** (glow, highlights, flares) keeps the source's light as transparency, so it fades into any background
  without a dark fringe. The faint ambient haze of the photo background is dropped.
* On black, the master reproduces the source exactly (the script checks it: mean difference 0.00/255).
* No backing plate in any theme (the earlier graphite plate in HCG Classic is gone); proportions preserved.

Known limit: the glow in the source is photographed light. On white at large sizes it shows as a soft blue halo, and the
lowest, blue-lit faces of the letters cannot be separated from that light by colour. At the app's sizes it reads cleanly
in both themes. A perfect light-background version needs the layered or vector original of the logo.

## HCG Mail wordmark — supplied ✅

The complete official HCG Mail wordmark ("HCG" and "MAIL" in angular chrome lettering with cyan light) was supplied by
the founder on 2026-12-01 as a transparent WebP. It is used as one image, never redrawn, recoloured or re-proportioned.

| File | Purpose |
|---|---|
| `assets/branding/hcg-mail-wordmark-source.webp` | Original artwork as supplied (2000 × 667, RGBA: letters nearly opaque, the light as partial transparency) |
| `assets/branding/hcg-mail-wordmark.png` | Master: the source cropped to its visible extent plus 12 px (1898 × 489, ratio 3.88); pixels and transparency unchanged |
| `src/HCG.Mail.Presentation/Assets/Branding/hcg-mail-wordmark.png` | The one in-app copy, shared by desktop and iOS, 960 × 247: the master scaled uniformly, about 4.6 × its 208 px sidebar width |
| `assets/branding/make-wordmark.py` | Makes both from the source and checks the ratio (Pillow, numpy) |

Where it is used (desktop):
* **Sidebar brand mark** (`HCG.Mail.Presentation/Views/BrandMark.axaml`): the wordmark, and under it, smaller, "a Hakmi Capital Group Product"
  in the brand typeface, starting under the H. The pair scales down as a whole when the sidebar is narrow, so it is
  never clipped. Accessible name and tooltip of the image: "HCG Mail". It is the only wordmark in the window.
* **Title bar** (`Views/MainWindow.axaml`): the application icon (16–18 px) and the product name "HCG Mail" as live
  text, centred, so it keeps clear of the system caption text and the macOS traffic lights (left) and the caption
  buttons (right). Not hit-testable: the whole bar still drags the window. `Window.Title` is "HCG Mail".
* **Welcome card** (`Views/ReaderPane.axaml`, a new user without an account): the heading "Welcome to" followed by the
  same wordmark image (38 px high, never squeezed; in a narrow reader pane it wraps below the text). Screen readers get
  one heading, "Welcome to HCG Mail". The generic HCG logo is no longer shown in the main window.
* **Settings › About** shows the same brand mark.

Where it is used (iPhone and iPad, `iOS/src/HCG.Mail.Mobile/Views`):
* **Welcome** (`WelcomeView.axaml`): "Welcome to" and the wordmark (up to 54 pt high) with the endorsement line below. It
  wraps below the text on an iPhone and is one line on an iPad. VoiceOver reads one heading, "Welcome to HCG Mail".
* **Mailboxes** (`MailboxesView.axaml`, the iPad sidebar) and **Settings › About** (`SettingsView.axaml`): the same
  `BrandMark` control as the desktop sidebar.
* The Home Screen name and icon, the plain launch screen and the start-up failure page (which must not depend on any
  asset) are unchanged.

Everything brand-related is defined once: names, endorsement, accessible text and asset paths in
`src/HCG.Mail.Presentation/Brand.cs`; the brand typeface in the `Hcg.Font.Brand` resource
(`src/HCG.Mail.Presentation/Themes/Palette.axaml`). Inter is used until HCG's licensed custom font is added there.

| Still wanted (optional) | Format | Notes |
|---|---|---|
| Layered or vector original of the HCG logo | AI, SVG, PSD or PDF with separate layers | a perfect light-background version (glow as its own layer) |
| Vector original of the HCG Mail wordmark | SVG or PDF | crisp at any size; the raster master is sharp up to about 4 × the sidebar size |
| HCG's licensed brand font | OTF/TTF with its licence | replaces Inter in `Hcg.Font.Brand` |
| macOS icon | `.icns` from a 1024 px master | `.app` bundle — `assets/icons/hcg-mail-1024.png` can be used |

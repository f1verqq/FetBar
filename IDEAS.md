# Next upgrades (proposed, not built)

Ordered by how much they help someone who just installed StayBar.

## 1. A real installer and a signed exe
- **Value:** today a beginner has to trust an unsigned exe (SmartScreen warns) or run build.bat; a signed installer (or winget / Scoop) is the difference between trying it and giving up.
- **Effort:** medium. A small installer plus a code-signing certificate, and a release workflow on GitHub.
- **Risk:** low technically; a certificate costs money every year.

## 2. System tray icons
- **Value:** the biggest gap against the Windows taskbar. Discord, Steam, OneDrive and VPN clients live in the tray, and people miss them on day one.
- **Effort:** high. StayBar has to become a tray host (its own `Shell_TrayWnd`) and forward the AppBar messages Explorer expects.
- **Risk:** high. Getting it wrong breaks other apps' tray icons, or Explorer itself, so it needs a safe fallback.

## 3. Notification badges on app icons
- **Value:** unread counts on Mail, Teams or WhatsApp are something people check without thinking.
- **Effort:** medium to high. The Windows notification listener needs package identity, which means packaging StayBar (MSIX) or a workaround.
- **Risk:** medium. It needs a permission prompt, and the counts depend on what each app reports.

## 4. Translations
- **Value:** the plain-language rewrite only helps people who read English; the first languages would open StayBar to many more beginners.
- **Effort:** medium. Move the inline strings into one table, then translate. The Settings search already works on whatever text is shown.
- **Risk:** low; longer words in some languages need a layout check (the widths now come from the measured text).

## 5. True jump lists
- **Value:** right-clicking an app should show its own recent files and tasks (Word's documents, a browser's new private window), like the Windows taskbar.
- **Effort:** medium. Read the automatic and custom destinations (`IAutomaticDestinationList`, `ICustomDestinationList`) instead of guessing recent files from file associations.
- **Risk:** low to medium; those COM interfaces are undocumented in places and may change between Windows versions.

## 6. Keyboard and screen reader access to the bar
- **Value:** today the bar is mouse-only. Win+T-style focus with arrow keys, and UI Automation names for every item, make it usable for more people.
- **Effort:** medium. Focus handling on a no-activate window and a UI Automation provider for the drawn items.
- **Risk:** low; it must never steal focus from the app you're typing in.

## 7. A vertical bar on the left or right edge
- **Value:** wide screens have room to spare at the sides, and some people want the Windows 10 style back.
- **Effort:** high. Every widget layout assumes a horizontal row; each one needs a vertical arrangement.
- **Risk:** medium; doubling the layouts doubles what can look broken, so it should start with a few widgets.

## 8. GPU screen capture for Liquid Glass
- **Value:** live glass at 60 fps with less CPU, so it could stay on in Balanced on more PCs and on battery.
- **Effort:** high. `Windows.Graphics.Capture` plus a Direct3D 11 interop layer, written without the Windows SDK, as StayBar is built.
- **Risk:** medium; it needs Windows 10 2004 or later, and a yellow capture border may appear on some builds.

## Done since this list was written
- **Translations** (4): Español, Українська, Русский and Català, from `lang\*.txt`; Settings > General > Language.
- **True jump lists** (5): the app menu shows the app's own Recent and Frequent items; the custom tasks are still to do.
- **Keyboard access** (6, in part): Settings and the gallery work with Tab, arrows, Enter and Space, with focus rings and screen reader names. The bar itself is still mouse only.
- **Installer** (1, in part): `install.ps1` / `uninstall.ps1` and a GitHub workflow that builds every push and publishes a release zip on a version tag. The exe is not code-signed yet.

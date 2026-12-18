# CardioLog

CardioLog is a private, offline-first blood-pressure journal for the browser and iPhone home screen. It keeps every reading on the device, supports English and Russian, and produces charts, an A4 print report, and CSV/JSON exports without sending health data to a server.

## Кратко по-русски

CardioLog — приватный офлайн-дневник артериального давления для браузера и главного экрана iPhone. Все измерения хранятся только на устройстве; приложение работает на английском и русском, строит графики, печатает отчёт на A4 и экспортирует данные в CSV/JSON. Скопируйте ссылку на опубликованное приложение в Safari и добавьте его на экран «Домой», чтобы пользоваться им как PWA.

## Why it is private

- **No backend for health data.** CardioLog is a static Blazor WebAssembly app. Readings are written to IndexedDB in your browser profile and never uploaded by the app.
- **No analytics or third-party trackers.** Chart.js and the app assets are bundled with the site.
- **No network translation.** English and Russian dictionaries are compiled into the app; there are no satellite assemblies or translation APIs.
- **Optional actions are explicit.** Exporting a backup, printing, launching an Apple Shortcut, or backing up to GitHub requires you to initiate it (or enable auto-sync deliberately).
- **Offline by design.** A production service worker caches the app shell, framework files, icons, and styles. After the first successful load, routes such as Analytics and Report continue to work without a network connection.
- **Local means local.** Clearing browser/site data, deleting the installed web app, or losing the device can remove readings. Export a JSON backup regularly if the data matters to you.

## Features

- Quick entry for systolic, diastolic, and pulse values with date/time, context tag, optional note, validation, and a recent-readings list.
- Live English/Russian switching (`auto`, `en`, `ru`) with localized dates, numbers, validation messages, chart labels, report text, and CSV headers.
- Light, dark, and system-following themes, including a synchronized iOS status-bar color and theme-aware Chart.js rendering.
- Analytics for 7, 14, 30, and 90 days, custom ranges, or all readings:
  - overall, morning, and evening averages;
  - pulse pressure and high-pressure day counts;
  - minimum and maximum readings with timestamps;
  - an interactive Chart.js trend chart with localized threshold lines.
- A clean A4 report with summary statistics, a chart snapshot, and a reading table for printing or saving as PDF.
- CSV export with a UTF-8 BOM and semicolon delimiter for spreadsheet apps, plus JSON backup/restore with merge support.
- Optional GitHub backup to a private repository through the Contents API, with manual push/pull and non-blocking auto-sync after saving.
- Configurable high-pressure thresholds and an optional Apple Health Shortcuts bridge.
- Installable PWA with standalone display, offline navigation, and a responsive mobile layout.
- Canonical context tags (`Morning`, `Evening`, `Spike`, `Medication`, `Other`) in storage and JSON backups; translated labels are display-only.

## Stack

- .NET 10 / C# / Blazor WebAssembly
- IndexedDB for local storage
- Chart.js for charts
- JavaScript interop for browser language, printing, downloads, shortcuts, and storage helpers
- Service worker + web app manifest for offline/PWA behavior
- GitHub Actions and GitHub Pages for CI and hosting

## Local development

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download) and a current Chromium- or WebKit-based browser.

```powershell
dotnet restore
dotnet run
```

`dotnet run` uses the `http` launch profile and opens `http://localhost:5220`. The development service worker is network-only so edits are picked up immediately.

Build and publish the same way CI does:

```powershell
dotnet build CardioLog.csproj -c Release --warnaserror
dotnet publish CardioLog.csproj -c Release -o publish
```

The publish output is `publish/wwwroot`. Serve that folder with any static file host. The checked-in `index.html` uses `<base href="/" />`; the GitHub Pages workflow rewrites it for a repository subpath. To test offline behavior, use a production build over `localhost` (or HTTPS), load the app once, then switch DevTools to offline and reload.

## Deploying to GitHub Pages

1. In the repository, open **Settings → Pages** and set **Build and deployment → Source** to **GitHub Actions**.
2. Push to `main` (or run the **Deploy GitHub Pages** workflow manually).
3. The workflow `.github/workflows/deploy-pages.yml`:
   - restores and builds with `--warnaserror`;
   - publishes the Blazor WebAssembly app;
   - rewrites `<base href>` to `/<repository-name>/`;
   - refreshes the `index.html` hash in `service-worker-assets.js` so the service worker integrity check still passes;
   - copies `index.html` to `404.html` for deep-link fallback;
   - adds `.nojekyll` and uploads the site with the official Pages actions.
4. Once Pages is enabled, the site is available at `https://<owner>.github.io/<repository>/` — for this repository, `https://hc-nc.github.io/CardioLog/`.

The separate `.github/workflows/ci.yml` runs on pushes, pull requests, and manual dispatches. It restores, builds with warnings as errors, publishes, and asserts that the expected app, framework, PWA, and chart assets exist in the output.

## Install on iPhone (PWA)

1. Open the deployed HTTPS URL in **Safari**.
2. Tap **Share → Add to Home Screen**, confirm the name **CardioLog**, and tap **Add**.
3. Launch CardioLog from the home screen. It opens in standalone mode without Safari chrome.
4. After the first successful load, the service worker serves the app offline, including direct navigation to Analytics, Report, and Settings.
5. Add a reading once while online, then enable Airplane Mode and reopen the app to confirm offline behavior.

The installed web app has its own local storage container. Export a JSON backup from **Settings → Backup & Restore** before clearing website data, uninstalling the web app, or changing devices.

## Connect `LogPressure` to Apple Health (optional)

CardioLog does not write to Apple Health directly. When enabled, it asks iOS to run a Shortcut after a reading is saved, passing the values as text in the form `Sys;Dia;Pulse;Date` (for example `128;82;69;2026-12-08 21:07`), where `Date` is the reading's local timestamp in `yyyy-MM-dd HH:mm` format.

1. In the iPhone **Shortcuts** app, create a new shortcut and name it `LogPressure`.
2. In the shortcut details, allow it to receive **Text** input from Quick Actions so the URL-provided values are accepted.
3. Add a **Split Text** action, split the Shortcut Input by the custom separator `;`, and keep the four resulting items.
4. Add a **Log Health Sample** action for **Blood Pressure**:
   - systolic = item 1 from the split text;
   - diastolic = item 2;
   - **Date** = item 4 (the reading's local `yyyy-MM-dd HH:mm` timestamp).
5. Optionally add a **Log Health Sample** action for **Heart Rate** using item 3 for the value and item 4 for its **Date** field. Available sample types depend on the iOS version.
6. In CardioLog, open **Settings → Apple Health Shortcuts**, enable the bridge, set the shortcut name to `LogPressure`, and save.
7. Save a test reading. iOS may ask for permission the first time the shortcut runs; approve it and verify the sample in the Health app.

The bridge is best-effort: iOS can decline custom-scheme launches, and the reading is always saved locally first. GitHub backup is opt-in as well: configure a private repository, branch, file path, and a fine-grained token with Contents read/write permission in **Settings → GitHub Backup**. The token stays in local IndexedDB and is redacted from the uploaded JSON.

## GitHub backup

- **Push backup** reads the current file SHA from the GitHub Contents API and then creates or updates the configured JSON file. A missing file is created without a SHA, and an existing file is updated with its SHA so GitHub can reject conflicting writes.
- **Pull backup** downloads the file, decodes the Base64 payload, and merges readings by ID. Existing local readings are kept, and the result reports how many new readings were added.
- **Auto-sync** can push a fresh backup after each locally saved reading. Auto-sync runs in the background; offline entries are saved locally and are never blocked or failed by GitHub availability.


## Data formats

- CSV: UTF-8 with BOM, semicolon delimiter, localized headers, local timestamps in invariant `yyyy-MM-dd HH:mm`, and canonical tag values.
- JSON: `schemaVersion`, `exportedAt`, `measurements`, and `settings`. Context tags stay canonical (`Morning`, `Evening`, `Spike`, `Medication`, `Other`) regardless of the display language.
- Backups can be merged back through **Settings → Backup & Restore**. Readings already present in the local store (matching ID) are skipped, and the import reports how many new readings were added.

## Project layout

```text
Components/        Layout, navigation, period selector, Chart.js wrapper
Models/            Readings, settings, analytics result types
Pages/             Home, Analytics, ExportReport, Settings, NotFound
Services/          Storage, analytics, export/share, localization, shortcuts, GitHub sync
wwwroot/           HTML, CSS, JS interop, icons, chart.js, manifest, service worker
.github/workflows/ CI validation and GitHub Pages deployment
```

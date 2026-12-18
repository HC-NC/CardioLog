using System.Globalization;
using CardioLog.Models;
using Microsoft.JSInterop;

namespace CardioLog.Services;

/// <summary>
/// Compiled, self-contained English/Russian localization backed by the local
/// IndexedDB settings store for the persisted language preference.
/// </summary>
public sealed class LocalizationService : ILocalizationService
{
    private const string LanguageAuto = "auto";
    private const string LanguageEnglish = "en";
    private const string LanguageRussian = "ru";

    private static readonly CultureInfo EnglishCulture = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo RussianCulture = CultureInfo.GetCultureInfo("ru-RU");

    private static readonly IReadOnlyDictionary<LocalizationKey, string> English =
        new Dictionary<LocalizationKey, string>
        {
            [LocalizationKey.BrandHomeAria] = "CardioLog home",
            [LocalizationKey.PrimaryNavigationAria] = "Primary",
            [LocalizationKey.NavLog] = "Log",
            [LocalizationKey.NavAnalytics] = "Analytics",
            [LocalizationKey.NavReport] = "Report",
            [LocalizationKey.NavSettings] = "Settings",
            [LocalizationKey.CommonTryAgain] = "Try again",
            [LocalizationKey.CommonSaving] = "Saving…",
            [LocalizationKey.CommonWorking] = "Working…",
            [LocalizationKey.CommonOptional] = "optional",
            [LocalizationKey.UnitMmHg] = "mmHg",
            [LocalizationKey.UnitBpm] = "bpm",
            [LocalizationKey.LabelSystolic] = "Systolic",
            [LocalizationKey.LabelDiastolic] = "Diastolic",
            [LocalizationKey.LabelSystolicEntry] = "Systolic",
            [LocalizationKey.LabelDiastolicEntry] = "Diastolic",
            [LocalizationKey.LabelPulse] = "Pulse",
            [LocalizationKey.LabelPulsePressure] = "Pulse pressure",
            [LocalizationKey.LabelSysShort] = "Sys",
            [LocalizationKey.LabelDiaShort] = "Dia",
            [LocalizationKey.LabelPpShort] = "PP",
            [LocalizationKey.LabelDateAndTime] = "Date & time",
            [LocalizationKey.LabelContext] = "Context",
            [LocalizationKey.LabelNote] = "Note",
            [LocalizationKey.LabelTag] = "Tag",
            [LocalizationKey.LabelMarker] = "Marker",
            [LocalizationKey.LabelHigh] = "High",
            [LocalizationKey.LabelNormal] = "Normal",
            [LocalizationKey.CountDayOne] = "day",
            [LocalizationKey.CountDayFew] = "days",
            [LocalizationKey.CountDayMany] = "days",

            [LocalizationKey.TagMorning] = "Morning",
            [LocalizationKey.TagEvening] = "Evening",
            [LocalizationKey.TagSpike] = "Spike",
            [LocalizationKey.TagMedication] = "Medication",
            [LocalizationKey.TagOther] = "Other",

            [LocalizationKey.NotFoundPageTitle] = "CardioLog · Not found",
            [LocalizationKey.NotFoundHeading] = "Page not found",
            [LocalizationKey.NotFoundSubtitle] = "That page does not exist. Return to the quick entry screen to keep logging.",
            [LocalizationKey.NotFoundAction] = "Go to quick entry",

            [LocalizationKey.HomePageTitle] = "CardioLog · Quick entry",
            [LocalizationKey.HomeEyebrow] = "Quick entry",
            [LocalizationKey.HomeHeading] = "Log your pressure",
            [LocalizationKey.HomeSubtitle] = "A reading takes about ten seconds. Everything stays on this device.",
            [LocalizationKey.HomeLoading] = "Loading your readings…",
            [LocalizationKey.HomeStorageUnavailable] = "Local storage could not be opened. Check that private browsing or site-storage restrictions are not blocking IndexedDB, then try again.",
            [LocalizationKey.HomeLoadError] = "Could not open local storage. {0}",
            [LocalizationKey.HomeNotePlaceholder] = "e.g. after a walk",
            [LocalizationKey.HomeSaveReading] = "Save reading",
            [LocalizationKey.HomeRecentHeading] = "Recent readings",
            [LocalizationKey.HomeRecentLimit] = "Last 5",
            [LocalizationKey.HomeNoReadings] = "No readings yet. Your first entry will appear here.",
            [LocalizationKey.HomeDeleteTitle] = "Delete reading",
            [LocalizationKey.HomeDeleteReadingAria] = "Delete reading from {0}",
            [LocalizationKey.HomeSaveError] = "Could not save the reading. {0}",
            [LocalizationKey.HomeSavedStatus] = "Saved {0}/{1} {2} · {3} {4}.",
            [LocalizationKey.HomeDeletedStatus] = "Reading deleted.",
            [LocalizationKey.HomeAlreadyDeletedStatus] = "That reading was already removed.",
            [LocalizationKey.HomeDeleteError] = "Could not delete the reading. {0}",
            [LocalizationKey.HomeStatusHigh] = "At or above threshold ({0}/{1})",
            [LocalizationKey.HomeStatusNormal] = "Below threshold",
            [LocalizationKey.HomeDateTimeRequired] = "Enter a valid date and time.",
            [LocalizationKey.HomeSysRange] = "Systolic must be between 40 and 300 mmHg.",
            [LocalizationKey.HomeDiaRange] = "Diastolic must be between 20 and 200 mmHg.",
            [LocalizationKey.HomePulseRange] = "Pulse must be between 20 and 250 bpm.",
            [LocalizationKey.HomeSysHigher] = "Systolic must be higher than diastolic.",
            [LocalizationKey.HomeContextRequired] = "Choose a context tag.",
            [LocalizationKey.HomeGitHubSyncSuccess] = "GitHub backup updated.",
            [LocalizationKey.HomeGitHubSyncError] = "Saved locally. GitHub backup did not complete. {0}",
            [LocalizationKey.HomeEditReading] = "Edit",
            [LocalizationKey.HomeEditReadingAria] = "Edit reading from {0}",
            [LocalizationKey.HomeEditingStatus] = "Editing reading from {0}.",
            [LocalizationKey.HomeUpdateReading] = "Update reading",
            [LocalizationKey.HomeUpdatedStatus] = "Updated {0}/{1} {2} · {3} {4}.",
            [LocalizationKey.HomeCancelEdit] = "Cancel",
            [LocalizationKey.HomeUndoDelete] = "Undo",
            [LocalizationKey.HomeDeleteUndone] = "Reading restored.",
            [LocalizationKey.HomeSysHint] = "Allowed 40–300 {0}",
            [LocalizationKey.HomeDiaHint] = "Allowed 20–200 {0}",
            [LocalizationKey.HomePulseHint] = "Allowed 20–250 {0}",

            [LocalizationKey.SafetyNoticeAria] = "Storage and backup safety",
            [LocalizationKey.SafetyNoticeTitle] = "Keep your readings safe",
            [LocalizationKey.SafetyNoticeNonStandalone] = "Open CardioLog from its Home Screen icon. Regular Safari tabs may have website data removed.",
            [LocalizationKey.SafetyNoticeBackupStale] = "No recent backup. Export a backup or enable GitHub sync.",
            [LocalizationKey.SafetyNoticeStorageNotPersisted] = "This browser has not guaranteed persistent storage for your readings.",
            [LocalizationKey.SafetyNoticeBackupAction] = "Open backup settings",
            [LocalizationKey.SafetyNoticeDismiss] = "Dismiss safety notice",

            [LocalizationKey.UpdateBannerAria] = "Application update",
            [LocalizationKey.UpdateAvailable] = "Update available",
            [LocalizationKey.UpdateReload] = "Reload",

            [LocalizationKey.PeriodGroupAria] = "Analytics period",
            [LocalizationKey.PeriodDays7] = "7D",
            [LocalizationKey.PeriodDays14] = "14D",
            [LocalizationKey.PeriodDays30] = "30D",
            [LocalizationKey.PeriodDays90] = "90D",
            [LocalizationKey.PeriodCustom] = "Custom",
            [LocalizationKey.PeriodAll] = "All",
            [LocalizationKey.PeriodFrom] = "From",
            [LocalizationKey.PeriodTo] = "To",

            [LocalizationKey.AnalyticsPageTitle] = "CardioLog · Analytics",
            [LocalizationKey.AnalyticsEyebrow] = "Insights",
            [LocalizationKey.AnalyticsHeading] = "Analytics",
            [LocalizationKey.AnalyticsSubtitle] = "Averages, peaks, and trends from your local readings.",
            [LocalizationKey.AnalyticsLoading] = "Loading your analytics…",
            [LocalizationKey.AnalyticsLoadError] = "Could not load your readings. {0}",
            [LocalizationKey.AnalyticsCalculateError] = "Could not calculate analytics. {0}",
            [LocalizationKey.AnalyticsEmptyRange] = "No readings between {0}.",
            [LocalizationKey.AnalyticsEmptyHint] = "Log a reading or choose a different period to see trends.",
            [LocalizationKey.AnalyticsLogAction] = "Log a reading",
            [LocalizationKey.AnalyticsMetricsAria] = "Summary metrics",
            [LocalizationKey.AnalyticsOverallAverage] = "Overall average",
            [LocalizationKey.AnalyticsMorningAverage] = "Morning average",
            [LocalizationKey.AnalyticsEveningAverage] = "Evening average",
            [LocalizationKey.AnalyticsAvgPulsePressure] = "Avg pulse pressure",
            [LocalizationKey.AnalyticsSystolicMinusDiastolic] = "Systolic minus diastolic",
            [LocalizationKey.AnalyticsHighPressureDays] = "High-pressure days",
            [LocalizationKey.AnalyticsAtOrAbove] = "At or above {0}/{1} {2}",
            [LocalizationKey.AnalyticsThresholdDistribution] = "Threshold distribution",
            [LocalizationKey.AnalyticsBelowThreshold] = "Below threshold",
            [LocalizationKey.AnalyticsAtOrAboveThreshold] = "At or above threshold",
            [LocalizationKey.AnalyticsDistributionCount] = "{0} of {1} readings",
            [LocalizationKey.AnalyticsMinimums] = "Minimums",
            [LocalizationKey.AnalyticsMaximums] = "Maximums",
            [LocalizationKey.AnalyticsReadingsOverTime] = "Readings over time",
            [LocalizationKey.AnalyticsAverageSubtitle] = "Pulse {0} {1} · PP {2}",
            [LocalizationKey.AnalyticsNoMorningReadings] = "No morning readings",
            [LocalizationKey.AnalyticsNoEveningReadings] = "No evening readings",
            [LocalizationKey.AnalyticsSelectedPeriod] = "the selected period",

            [LocalizationKey.ChartEmpty] = "No readings to chart for this period.",
            [LocalizationKey.ChartError] = "Chart could not be rendered. {0}",
            [LocalizationKey.ChartAriaOne] = "Blood pressure line chart with {0} reading. Systolic and diastolic lines, with dashed threshold lines at {1} over {2} {3}.",
            [LocalizationKey.ChartAriaFew] = "Blood pressure line chart with {0} readings. Systolic and diastolic lines, with dashed threshold lines at {1} over {2} {3}.",
            [LocalizationKey.ChartAriaMany] = "Blood pressure line chart with {0} readings. Systolic and diastolic lines, with dashed threshold lines at {1} over {2} {3}.",
            [LocalizationKey.ChartSystolicThreshold] = "Systolic threshold ({0})",
            [LocalizationKey.ChartDiastolicThreshold] = "Diastolic threshold ({0})",

            [LocalizationKey.ReportPageTitle] = "CardioLog · Report",
            [LocalizationKey.ReportEyebrow] = "For your doctor",
            [LocalizationKey.ReportHeading] = "Report & export",
            [LocalizationKey.ReportSubtitle] = "Choose a date range, then print a clean A4 summary or export the raw data.",
            [LocalizationKey.ReportLoading] = "Loading your report…",
            [LocalizationKey.ReportLoadError] = "Could not load your report data. {0}",
            [LocalizationKey.ReportBuildError] = "Could not build the report. {0}",
            [LocalizationKey.ReportPrintAction] = "Print / Save PDF",
            [LocalizationKey.ReportExportCsvAction] = "Export CSV",
            [LocalizationKey.ReportExportJsonAction] = "Export JSON",
            [LocalizationKey.ReportSortTitle] = "Switch table sort order",
            [LocalizationKey.ReportNewestFirst] = "Newest first",
            [LocalizationKey.ReportOldestFirst] = "Oldest first",
            [LocalizationKey.ReportSheetAria] = "Printable blood pressure report",
            [LocalizationKey.ReportTitle] = "Blood pressure report",
            [LocalizationKey.ReportGenerated] = "Generated {0}",
            [LocalizationKey.ReportHighThreshold] = "High threshold: {0} / {1} {2}",
            [LocalizationKey.ReportSummaryAria] = "Summary",
            [LocalizationKey.ReportSummaryHeading] = "Summary",
            [LocalizationKey.ReportMorningEveningAverage] = "Morning / Evening average",
            [LocalizationKey.ReportLowestReading] = "Lowest reading",
            [LocalizationKey.ReportHighestReading] = "Highest reading",
            [LocalizationKey.ReportExtremes] = "Sys {0} · Dia {1} · Pulse {2} · PP {3}",
            [LocalizationKey.ReportTrendAria] = "Blood pressure trend",
            [LocalizationKey.ReportTrendHeading] = "Trend",
            [LocalizationKey.ReportChartAlt] = "Blood pressure trend chart showing systolic and diastolic readings with dashed threshold lines",
            [LocalizationKey.ReportReadingsAria] = "Readings",
            [LocalizationKey.ReportReadingsHeading] = "Readings ({0})",
            [LocalizationKey.ReportLegend] = "High = Sys ≥ {0} or Dia ≥ {1} {2}",
            [LocalizationKey.ReportNoReadings] = "No readings in this range. Choose another period or log a reading first.",
            [LocalizationKey.ReportMorningEveningNone] = "No tagged morning or evening readings",
            [LocalizationKey.ReportMorningEveningNoMorning] = "No morning readings",
            [LocalizationKey.ReportMorningEveningNoEvening] = "No evening readings",
            [LocalizationKey.ReportMorningEveningBoth] = "Average of tagged morning and evening readings",
            [LocalizationKey.ReportPrintError] = "Could not open the print dialog. {0}",
            [LocalizationKey.ReportCsvExportError] = "Could not export CSV. {0}",
            [LocalizationKey.ReportJsonExportError] = "Could not export JSON. {0}",
            [LocalizationKey.ReportCsvExportedOne] = "Exported {0} reading to CSV.",
            [LocalizationKey.ReportCsvExportedFew] = "Exported {0} readings to CSV.",
            [LocalizationKey.ReportCsvExportedMany] = "Exported {0} readings to CSV.",
            [LocalizationKey.ReportJsonExportedOne] = "Exported {0} reading to JSON.",
            [LocalizationKey.ReportJsonExportedFew] = "Exported {0} readings to JSON.",
            [LocalizationKey.ReportJsonExportedMany] = "Exported {0} readings to JSON.",
            [LocalizationKey.CsvHeaderDateTime] = "Date/Time",
            [LocalizationKey.CsvHeaderSys] = "Sys",
            [LocalizationKey.CsvHeaderDia] = "Dia",
            [LocalizationKey.CsvHeaderPulse] = "Pulse",
            [LocalizationKey.CsvHeaderPulsePressure] = "PulsePressure",
            [LocalizationKey.CsvHeaderTag] = "Tag",
            [LocalizationKey.CsvHeaderNote] = "Note",

            [LocalizationKey.SettingsPageTitle] = "CardioLog · Settings",
            [LocalizationKey.SettingsEyebrow] = "Preferences",
            [LocalizationKey.SettingsHeading] = "Settings",
            [LocalizationKey.SettingsSubtitle] = "Thresholds, Apple Shortcuts, local backups, and GitHub sync.",
            [LocalizationKey.SettingsLoading] = "Loading your settings…",
            [LocalizationKey.SettingsLoadError] = "Could not load your settings. {0}",
            [LocalizationKey.SettingsLanguageHeading] = "Language",
            [LocalizationKey.SettingsLanguageSubtitle] = "Choose the interface language. Your readings stay unchanged.",
            [LocalizationKey.SettingsLanguageLabel] = "Interface language",
            [LocalizationKey.SettingsLanguageAuto] = "Auto (browser language)",
            [LocalizationKey.SettingsLanguageEnglish] = "English",
            [LocalizationKey.SettingsLanguageRussian] = "Русский",
            [LocalizationKey.SettingsLanguageSaved] = "Language preference saved.",
            [LocalizationKey.SettingsLanguageSaveError] = "Could not save the language preference. {0}",
            [LocalizationKey.SettingsThemeHeading] = "Appearance",
            [LocalizationKey.SettingsThemeSubtitle] = "Choose how CardioLog looks. Auto follows your device setting.",
            [LocalizationKey.SettingsThemeLabel] = "Theme",
            [LocalizationKey.SettingsThemeAuto] = "Auto (system)",
            [LocalizationKey.SettingsThemeLight] = "Light",
            [LocalizationKey.SettingsThemeDark] = "Dark",
            [LocalizationKey.SettingsThemeSaved] = "Theme preference saved.",
            [LocalizationKey.SettingsThemeSaveError] = "Could not save the theme preference. {0}",
            [LocalizationKey.SettingsThresholdsHeading] = "Thresholds",
            [LocalizationKey.SettingsThresholdsSubtitle] = "Readings at or above either threshold are flagged as high.",
            [LocalizationKey.SettingsHighSysLabel] = "High systolic",
            [LocalizationKey.SettingsHighDiaLabel] = "High diastolic",
            [LocalizationKey.SettingsSaveThresholds] = "Save thresholds",
            [LocalizationKey.SettingsThresholdsSaved] = "Thresholds saved: {0}/{1} {2}.",
            [LocalizationKey.SettingsThresholdsSaveError] = "Could not save thresholds. {0}",
            [LocalizationKey.SettingsThresholdSysRange] = "Systolic threshold must be between 70 and 260 mmHg.",
            [LocalizationKey.SettingsThresholdDiaRange] = "Diastolic threshold must be between 40 and 160 mmHg.",
            [LocalizationKey.SettingsThresholdDiaLower] = "Diastolic threshold must be lower than the systolic threshold.",
            [LocalizationKey.SettingsReportNoteHeading] = "Report header note",
            [LocalizationKey.SettingsReportNoteSubtitle] = "Add an optional line to the top of the printed A4 report, such as a clinic, doctor, or appointment reference.",
            [LocalizationKey.SettingsReportNoteLabel] = "Header note",
            [LocalizationKey.SettingsReportNotePlaceholder] = "For Dr. Ivanova — appointment 20 Dec",
            [LocalizationKey.SettingsReportNoteHint] = "Stored on this device and included in JSON and GitHub backups. It is not included in CSV exports.",
            [LocalizationKey.SettingsSaveReportNote] = "Save header note",
            [LocalizationKey.SettingsReportNoteSaved] = "Report header note saved.",
            [LocalizationKey.SettingsReportNoteSaveError] = "Could not save the report header note. {0}",
            [LocalizationKey.SettingsReportNoteTooLong] = "Header note must be {0} characters or fewer.",
            [LocalizationKey.SettingsHealthHeading] = "Apple Health Shortcuts",
            [LocalizationKey.SettingsHealthSubtitle] = "Send each saved reading to an iOS Shortcut after it is stored locally.",
            [LocalizationKey.SettingsEnableShortcut] = "Launch my Shortcut after saving a reading",
            [LocalizationKey.SettingsShortcutNameLabel] = "Shortcut name",
            [LocalizationKey.SettingsSaveShortcut] = "Save shortcut settings",
            [LocalizationKey.SettingsShortcutSavedOn] = "Saved. Readings will launch “{0}” after they are stored.",
            [LocalizationKey.SettingsShortcutSavedOff] = "Saved. Shortcut launching is disabled.",
            [LocalizationKey.SettingsShortcutSaveError] = "Could not save shortcut settings. {0}",
            [LocalizationKey.SettingsShortcutRequired] = "Enter the name of the Apple Shortcut to launch.",
            [LocalizationKey.SettingsShortcutTooLong] = "Shortcut name must be 120 characters or fewer.",
            [LocalizationKey.SettingsSetupSummary] = "How to set up the iOS Shortcut",
            [LocalizationKey.SettingsSetupStep1] = "Open Shortcuts on your iPhone and create a new shortcut named {0} (or use any name and enter the same name above).",
            [LocalizationKey.SettingsSetupStep2] = "Enable Show in Share Sheet and accept Text as input.",
            [LocalizationKey.SettingsSetupStep3] = "The text CardioLog sends has the format SYS;DIA;PULSE;DATE, for example 120;80;72;2026-12-08 21:07 (date in yyyy-MM-dd HH:mm). Use Split Text with the separator ;, then read items 1, 2, 3, and 4 with Get Item from List.",
            [LocalizationKey.SettingsSetupStep4] = "Pass items 1 and 2 to Log Health Sample for blood pressure and item 3 to Log Health Sample for heart rate, setting the Date field to item 4 in each action; or append the values to a note.",
            [LocalizationKey.SettingsSetupStep5] = "Return to CardioLog, enable the toggle above, and save. CardioLog always stores the reading in IndexedDB first; the shortcut is a best-effort follow-up.",
            [LocalizationKey.SettingsBackupHeading] = "Backup & Restore",
            [LocalizationKey.SettingsBackupSubtitle] = "Export every reading and setting as a JSON backup, or merge a previous backup into this device.",
            [LocalizationKey.SettingsLastBackup] = "Last backup: {0}",
            [LocalizationKey.SettingsLastBackupNever] = "No backup recorded yet.",
            [LocalizationKey.SettingsExportBackup] = "Export Full Backup (JSON)",
            [LocalizationKey.SettingsImportBackupLabel] = "Import JSON backup",
            [LocalizationKey.SettingsImportBackupHint] = "Existing readings are kept; only readings with new IDs are added. Maximum file size 10 MB.",
            [LocalizationKey.SettingsBackupExportedOne] = "Exported a full backup with {0} reading.",
            [LocalizationKey.SettingsBackupExportedFew] = "Exported a full backup with {0} readings.",
            [LocalizationKey.SettingsBackupExportedMany] = "Exported a full backup with {0} readings.",
            [LocalizationKey.SettingsBackupExportError] = "Could not export the backup. {0}",
            [LocalizationKey.SettingsBackupImportTooLarge] = "That backup is larger than the 10 MB limit.",
            [LocalizationKey.SettingsBackupImportInvalid] = "That file is not a valid CardioLog JSON backup.",
            [LocalizationKey.SettingsBackupMergedOne] = "Merged {0} new reading into your log.",
            [LocalizationKey.SettingsBackupMergedFew] = "Merged {0} new readings into your log.",
            [LocalizationKey.SettingsBackupMergedMany] = "Merged {0} new readings into your log.",
            [LocalizationKey.SettingsBackupImportError] = "Could not import the backup. {0}",
            [LocalizationKey.SettingsGitHubHeading] = "GitHub Backup",
            [LocalizationKey.SettingsGitHubSubtitle] = "Back up every reading to a private GitHub repository, or restore a backup from it. The token stays on this device and is never uploaded.",
            [LocalizationKey.SettingsGitHubRepoLabel] = "Repository",
            [LocalizationKey.SettingsGitHubBranchLabel] = "Branch",
            [LocalizationKey.SettingsGitHubPathLabel] = "File path",
            [LocalizationKey.SettingsGitHubTokenLabel] = "Personal access token",
            [LocalizationKey.SettingsGitHubTokenHint] = "Stored locally in IndexedDB on this device. Anyone with access to this browser profile can read it; use a fine-grained token limited to this repository with Contents read and write permission.",
            [LocalizationKey.SettingsGitHubAutoSync] = "Automatically back up to GitHub after each saved reading",
            [LocalizationKey.SettingsSaveGitHub] = "Save GitHub settings",
            [LocalizationKey.SettingsGitHubSaved] = "GitHub settings saved on this device.",
            [LocalizationKey.SettingsGitHubRepoInvalid] = "Repository must use the owner/repo format.",
            [LocalizationKey.SettingsGitHubPathInvalid] = "File path must be a relative repository path.",
            [LocalizationKey.SettingsGitHubSaveError] = "Could not save GitHub settings. {0}",
            [LocalizationKey.SettingsGitHubBranchInvalid] = "Branch name is not valid for GitHub.",
            [LocalizationKey.SettingsGitHubTokenRequired] = "Enter a personal access token with Contents access to the repository.",
            [LocalizationKey.SettingsPushBackup] = "Push backup",
            [LocalizationKey.SettingsPullBackup] = "Pull backup",
            [LocalizationKey.SettingsPushing] = "Pushing backup…",
            [LocalizationKey.SettingsPulling] = "Pulling backup…",
            [LocalizationKey.SettingsGitHubPushError] = "GitHub push failed. {0}",
            [LocalizationKey.SettingsGitHubPullError] = "GitHub pull failed. {0}",
            [LocalizationKey.SettingsGitHubPushSuccess] = "Backup pushed to {0} on branch {1}.",
            [LocalizationKey.SettingsGitHubPullMergedOne] = "Restored {0} new reading from GitHub.",
            [LocalizationKey.SettingsGitHubPullMergedFew] = "Restored {0} new readings from GitHub.",
            [LocalizationKey.SettingsGitHubPullMergedMany] = "Restored {0} new readings from GitHub.",
            [LocalizationKey.SettingsGitHubAuthError] = "GitHub rejected the token. Check that it is valid and has not expired.",
            [LocalizationKey.SettingsGitHubPermissionError] = "GitHub denied access. The token needs Contents read and write permission for this repository.",
            [LocalizationKey.SettingsGitHubRepoNotFound] = "Repository, branch, or backup file was not found. Check the GitHub settings and try again.",
            [LocalizationKey.SettingsGitHubConflict] = "The backup file changed on GitHub while pushing. Try again to overwrite it with your latest data.",
            [LocalizationKey.SettingsGitHubRequestFailed] = "GitHub returned an unexpected response. Try again later.",
            [LocalizationKey.SettingsGitHubOffline] = "Could not reach GitHub. Check your connection; your data stays saved on this device.",
            [LocalizationKey.SettingsGitHubInvalidBackup] = "The file on GitHub is not a valid CardioLog backup.",
            [LocalizationKey.SettingsGitHubSchemaError] = "The GitHub backup uses an unsupported schema version.",
            [LocalizationKey.SettingsGitHubPushComplete] = "GitHub push complete.",
            [LocalizationKey.SettingsGitHubPullComplete] = "GitHub pull complete.",
            [LocalizationKey.SettingsGitHubUnavailable] = "GitHub sync did not complete."
        };

    private static readonly IReadOnlyDictionary<LocalizationKey, string> Russian =
        new Dictionary<LocalizationKey, string>
        {
            [LocalizationKey.BrandHomeAria] = "Главная CardioLog",
            [LocalizationKey.PrimaryNavigationAria] = "Основная навигация",
            [LocalizationKey.NavLog] = "Журнал",
            [LocalizationKey.NavAnalytics] = "Аналитика",
            [LocalizationKey.NavReport] = "Отчёт",
            [LocalizationKey.NavSettings] = "Настройки",
            [LocalizationKey.CommonTryAgain] = "Повторить",
            [LocalizationKey.CommonSaving] = "Сохранение…",
            [LocalizationKey.CommonWorking] = "Выполнение…",
            [LocalizationKey.CommonOptional] = "необязательно",
            [LocalizationKey.UnitMmHg] = "мм рт. ст.",
            [LocalizationKey.UnitBpm] = "уд/мин",
            [LocalizationKey.LabelSystolic] = "Систолическое",
            [LocalizationKey.LabelDiastolic] = "Диастолическое",
            [LocalizationKey.LabelSystolicEntry] = "Верхнее",
            [LocalizationKey.LabelDiastolicEntry] = "Нижнее",
            [LocalizationKey.LabelPulse] = "Пульс",
            [LocalizationKey.LabelPulsePressure] = "Пульсовое давление",
            [LocalizationKey.LabelSysShort] = "Сис",
            [LocalizationKey.LabelDiaShort] = "Диа",
            [LocalizationKey.LabelPpShort] = "ПД",
            [LocalizationKey.LabelDateAndTime] = "Дата и время",
            [LocalizationKey.LabelContext] = "Контекст",
            [LocalizationKey.LabelNote] = "Заметка",
            [LocalizationKey.LabelTag] = "Метка",
            [LocalizationKey.LabelMarker] = "Отметка",
            [LocalizationKey.LabelHigh] = "Высокое",
            [LocalizationKey.LabelNormal] = "Норма",
            [LocalizationKey.CountDayOne] = "день",
            [LocalizationKey.CountDayFew] = "дня",
            [LocalizationKey.CountDayMany] = "дней",

            [LocalizationKey.TagMorning] = "Утро",
            [LocalizationKey.TagEvening] = "Вечер",
            [LocalizationKey.TagSpike] = "Скачок",
            [LocalizationKey.TagMedication] = "Лекарства",
            [LocalizationKey.TagOther] = "Другое",

            [LocalizationKey.NotFoundPageTitle] = "CardioLog · Страница не найдена",
            [LocalizationKey.NotFoundHeading] = "Страница не найдена",
            [LocalizationKey.NotFoundSubtitle] = "Такой страницы нет. Вернитесь к быстрой записи, чтобы продолжить вести журнал.",
            [LocalizationKey.NotFoundAction] = "Перейти к быстрой записи",

            [LocalizationKey.HomePageTitle] = "CardioLog · Быстрая запись",
            [LocalizationKey.HomeEyebrow] = "Быстрая запись",
            [LocalizationKey.HomeHeading] = "Запишите давление",
            [LocalizationKey.HomeSubtitle] = "Одно измерение занимает около десяти секунд. Все данные остаются на этом устройстве.",
            [LocalizationKey.HomeLoading] = "Загрузка показаний…",
            [LocalizationKey.HomeStorageUnavailable] = "Не удалось открыть локальное хранилище. Проверьте, что приватный режим или ограничения хранилища сайта не блокируют IndexedDB, затем повторите попытку.",
            [LocalizationKey.HomeLoadError] = "Не удалось открыть локальное хранилище. {0}",
            [LocalizationKey.HomeNotePlaceholder] = "например, после прогулки",
            [LocalizationKey.HomeSaveReading] = "Сохранить показание",
            [LocalizationKey.HomeRecentHeading] = "Последние показания",
            [LocalizationKey.HomeRecentLimit] = "Последние 5",
            [LocalizationKey.HomeNoReadings] = "Показаний пока нет. Первая запись появится здесь.",
            [LocalizationKey.HomeDeleteTitle] = "Удалить показание",
            [LocalizationKey.HomeDeleteReadingAria] = "Удалить показание от {0}",
            [LocalizationKey.HomeSaveError] = "Не удалось сохранить показание. {0}",
            [LocalizationKey.HomeSavedStatus] = "Сохранено: {0}/{1} {2} · {3} {4}.",
            [LocalizationKey.HomeDeletedStatus] = "Показание удалено.",
            [LocalizationKey.HomeAlreadyDeletedStatus] = "Это показание уже было удалено.",
            [LocalizationKey.HomeDeleteError] = "Не удалось удалить показание. {0}",
            [LocalizationKey.HomeStatusHigh] = "На пороге или выше ({0}/{1})",
            [LocalizationKey.HomeStatusNormal] = "Ниже порога",
            [LocalizationKey.HomeDateTimeRequired] = "Укажите корректные дату и время.",
            [LocalizationKey.HomeSysRange] = "Систолическое давление должно быть от 40 до 300 мм рт. ст.",
            [LocalizationKey.HomeDiaRange] = "Диастолическое давление должно быть от 20 до 200 мм рт. ст.",
            [LocalizationKey.HomePulseRange] = "Пульс должен быть от 20 до 250 уд/мин.",
            [LocalizationKey.HomeSysHigher] = "Систолическое давление должно быть выше диастолического.",
            [LocalizationKey.HomeContextRequired] = "Выберите метку контекста.",
            [LocalizationKey.HomeGitHubSyncSuccess] = "Резервная копия в GitHub обновлена.",
            [LocalizationKey.HomeGitHubSyncError] = "Сохранено локально. Резервная копия в GitHub не создана. {0}",
            [LocalizationKey.HomeEditReading] = "Изменить",
            [LocalizationKey.HomeEditReadingAria] = "Изменить показание от {0}",
            [LocalizationKey.HomeEditingStatus] = "Изменение показания от {0}.",
            [LocalizationKey.HomeUpdateReading] = "Обновить показание",
            [LocalizationKey.HomeUpdatedStatus] = "Обновлено: {0}/{1} {2} · {3} {4}.",
            [LocalizationKey.HomeCancelEdit] = "Отмена",
            [LocalizationKey.HomeUndoDelete] = "Вернуть",
            [LocalizationKey.HomeDeleteUndone] = "Показание восстановлено.",
            [LocalizationKey.HomeSysHint] = "Допустимо 40–300 {0}",
            [LocalizationKey.HomeDiaHint] = "Допустимо 20–200 {0}",
            [LocalizationKey.HomePulseHint] = "Допустимо 20–250 {0}",

            [LocalizationKey.SafetyNoticeAria] = "Безопасность хранения и резервных копий",
            [LocalizationKey.SafetyNoticeTitle] = "Сохраните свои показания",
            [LocalizationKey.SafetyNoticeNonStandalone] = "Открывайте CardioLog с иконки на экране «Домой». Safari может удалить данные сайтов из обычных вкладок.",
            [LocalizationKey.SafetyNoticeBackupStale] = "Давно не было резервной копии. Экспортируйте копию или включите синхронизацию с GitHub.",
            [LocalizationKey.SafetyNoticeStorageNotPersisted] = "Браузер не гарантирует постоянное хранение ваших показаний.",
            [LocalizationKey.SafetyNoticeBackupAction] = "Открыть настройки резервных копий",
            [LocalizationKey.SafetyNoticeDismiss] = "Скрыть уведомление",
            [LocalizationKey.UpdateBannerAria] = "Обновление приложения",
            [LocalizationKey.UpdateAvailable] = "Доступно обновление",
            [LocalizationKey.UpdateReload] = "Перезагрузить",
            [LocalizationKey.PeriodGroupAria] = "Период аналитики",
            [LocalizationKey.PeriodDays7] = "7 дн.",
            [LocalizationKey.PeriodDays14] = "14 дн.",
            [LocalizationKey.PeriodDays30] = "30 дн.",
            [LocalizationKey.PeriodDays90] = "90 дн.",
            [LocalizationKey.PeriodCustom] = "Вручную",
            [LocalizationKey.PeriodAll] = "Все",
            [LocalizationKey.PeriodFrom] = "С",
            [LocalizationKey.PeriodTo] = "По",

            [LocalizationKey.AnalyticsPageTitle] = "CardioLog · Аналитика",
            [LocalizationKey.AnalyticsEyebrow] = "Обзор",
            [LocalizationKey.AnalyticsHeading] = "Аналитика",
            [LocalizationKey.AnalyticsSubtitle] = "Средние значения, пики и динамика по вашим локальным показаниям.",
            [LocalizationKey.AnalyticsLoading] = "Загрузка аналитики…",
            [LocalizationKey.AnalyticsLoadError] = "Не удалось загрузить показания. {0}",
            [LocalizationKey.AnalyticsCalculateError] = "Не удалось рассчитать аналитику. {0}",
            [LocalizationKey.AnalyticsEmptyRange] = "Нет показаний за период: {0}.",
            [LocalizationKey.AnalyticsEmptyHint] = "Добавьте показание или выберите другой период, чтобы увидеть динамику.",
            [LocalizationKey.AnalyticsLogAction] = "Записать показание",
            [LocalizationKey.AnalyticsMetricsAria] = "Сводные показатели",
            [LocalizationKey.AnalyticsOverallAverage] = "Среднее в целом",
            [LocalizationKey.AnalyticsMorningAverage] = "Среднее утром",
            [LocalizationKey.AnalyticsEveningAverage] = "Среднее вечером",
            [LocalizationKey.AnalyticsAvgPulsePressure] = "Среднее пульсовое давление",
            [LocalizationKey.AnalyticsSystolicMinusDiastolic] = "Систолическое минус диастолическое",
            [LocalizationKey.AnalyticsHighPressureDays] = "Дни повышенного давления",
            [LocalizationKey.AnalyticsAtOrAbove] = "На уровне или выше {0}/{1} {2}",
            [LocalizationKey.AnalyticsThresholdDistribution] = "Распределение по порогам",
            [LocalizationKey.AnalyticsBelowThreshold] = "Ниже порога",
            [LocalizationKey.AnalyticsAtOrAboveThreshold] = "На уровне порога или выше",
            [LocalizationKey.AnalyticsDistributionCount] = "{0} из {1} показаний",
            [LocalizationKey.AnalyticsMinimums] = "Минимумы",
            [LocalizationKey.AnalyticsMaximums] = "Максимумы",
            [LocalizationKey.AnalyticsReadingsOverTime] = "Показания во времени",
            [LocalizationKey.AnalyticsAverageSubtitle] = "Пульс {0} {1} · ПД {2}",
            [LocalizationKey.AnalyticsNoMorningReadings] = "Нет утренних показаний",
            [LocalizationKey.AnalyticsNoEveningReadings] = "Нет вечерних показаний",
            [LocalizationKey.AnalyticsSelectedPeriod] = "выбранный период",

            [LocalizationKey.ChartEmpty] = "Нет показаний для графика за этот период.",
            [LocalizationKey.ChartError] = "Не удалось построить график. {0}",
            [LocalizationKey.ChartAriaOne] = "Линейный график давления: {0} показание. Линии систолического и диастолического давления и пунктирные линии порогов {1} и {2} {3}",
            [LocalizationKey.ChartAriaFew] = "Линейный график давления: {0} показания. Линии систолического и диастолического давления и пунктирные линии порогов {1} и {2} {3}",
            [LocalizationKey.ChartAriaMany] = "Линейный график давления: {0} показаний. Линии систолического и диастолического давления и пунктирные линии порогов {1} и {2} {3}",
            [LocalizationKey.ChartSystolicThreshold] = "Порог систолического ({0})",
            [LocalizationKey.ChartDiastolicThreshold] = "Порог диастолического ({0})",

            [LocalizationKey.ReportPageTitle] = "CardioLog · Отчёт",
            [LocalizationKey.ReportEyebrow] = "Для врача",
            [LocalizationKey.ReportHeading] = "Отчёт и экспорт",
            [LocalizationKey.ReportSubtitle] = "Выберите диапазон дат, затем распечатайте аккуратную сводку на A4 или экспортируйте исходные данные.",
            [LocalizationKey.ReportLoading] = "Загрузка отчёта…",
            [LocalizationKey.ReportLoadError] = "Не удалось загрузить данные для отчёта. {0}",
            [LocalizationKey.ReportBuildError] = "Не удалось сформировать отчёт. {0}",
            [LocalizationKey.ReportPrintAction] = "Печать / Сохранить PDF",
            [LocalizationKey.ReportExportCsvAction] = "Экспорт CSV",
            [LocalizationKey.ReportExportJsonAction] = "Экспорт JSON",
            [LocalizationKey.ReportSortTitle] = "Изменить порядок строк в таблице",
            [LocalizationKey.ReportNewestFirst] = "Сначала новые",
            [LocalizationKey.ReportOldestFirst] = "Сначала старые",
            [LocalizationKey.ReportSheetAria] = "Печатный отчёт об артериальном давлении",
            [LocalizationKey.ReportTitle] = "Отчёт об артериальном давлении",
            [LocalizationKey.ReportGenerated] = "Сформировано {0}",
            [LocalizationKey.ReportHighThreshold] = "Верхний порог: {0} / {1} {2}",
            [LocalizationKey.ReportSummaryAria] = "Сводка",
            [LocalizationKey.ReportSummaryHeading] = "Сводка",
            [LocalizationKey.ReportMorningEveningAverage] = "Среднее утром / вечером",
            [LocalizationKey.ReportLowestReading] = "Минимальное показание",
            [LocalizationKey.ReportHighestReading] = "Максимальное показание",
            [LocalizationKey.ReportExtremes] = "Сис {0} · Диа {1} · Пульс {2} · ПД {3}",
            [LocalizationKey.ReportTrendAria] = "Динамика артериального давления",
            [LocalizationKey.ReportTrendHeading] = "Динамика",
            [LocalizationKey.ReportChartAlt] = "График динамики давления с линиями систолического и диастолического давления и пунктирными линиями порогов",
            [LocalizationKey.ReportReadingsAria] = "Показания",
            [LocalizationKey.ReportReadingsHeading] = "Показания ({0})",
            [LocalizationKey.ReportLegend] = "Высокое = Сис ≥ {0} или Диа ≥ {1} {2}",
            [LocalizationKey.ReportNoReadings] = "В этом диапазоне нет показаний. Выберите другой период или сначала добавьте показание.",
            [LocalizationKey.ReportMorningEveningNone] = "Нет показаний с метками «Утро» или «Вечер»",
            [LocalizationKey.ReportMorningEveningNoMorning] = "Нет утренних показаний",
            [LocalizationKey.ReportMorningEveningNoEvening] = "Нет вечерних показаний",
            [LocalizationKey.ReportMorningEveningBoth] = "Среднее по показаниям с метками «Утро» и «Вечер»",
            [LocalizationKey.ReportPrintError] = "Не удалось открыть окно печати. {0}",
            [LocalizationKey.ReportCsvExportError] = "Не удалось экспортировать CSV. {0}",
            [LocalizationKey.ReportJsonExportError] = "Не удалось экспортировать JSON. {0}",
            [LocalizationKey.ReportCsvExportedOne] = "В CSV экспортировано {0} показание.",
            [LocalizationKey.ReportCsvExportedFew] = "В CSV экспортировано {0} показания.",
            [LocalizationKey.ReportCsvExportedMany] = "В CSV экспортировано {0} показаний.",
            [LocalizationKey.ReportJsonExportedOne] = "В JSON экспортировано {0} показание.",
            [LocalizationKey.ReportJsonExportedFew] = "В JSON экспортировано {0} показания.",
            [LocalizationKey.ReportJsonExportedMany] = "В JSON экспортировано {0} показаний.",
            [LocalizationKey.CsvHeaderDateTime] = "Дата и время",
            [LocalizationKey.CsvHeaderSys] = "Сис",
            [LocalizationKey.CsvHeaderDia] = "Диа",
            [LocalizationKey.CsvHeaderPulse] = "Пульс",
            [LocalizationKey.CsvHeaderPulsePressure] = "Пульсовое давление",
            [LocalizationKey.CsvHeaderTag] = "Метка",
            [LocalizationKey.CsvHeaderNote] = "Заметка",

            [LocalizationKey.SettingsPageTitle] = "CardioLog · Настройки",
            [LocalizationKey.SettingsEyebrow] = "Параметры",
            [LocalizationKey.SettingsHeading] = "Настройки",
            [LocalizationKey.SettingsSubtitle] = "Пороги, команды Apple, локальные резервные копии и синхронизация GitHub.",
            [LocalizationKey.SettingsLoading] = "Загрузка настроек…",
            [LocalizationKey.SettingsLoadError] = "Не удалось загрузить настройки. {0}",
            [LocalizationKey.SettingsLanguageHeading] = "Язык",
            [LocalizationKey.SettingsLanguageSubtitle] = "Выберите язык интерфейса. Записи в журнале не изменятся.",
            [LocalizationKey.SettingsLanguageLabel] = "Язык интерфейса",
            [LocalizationKey.SettingsLanguageAuto] = "Автоматически (язык браузера)",
            [LocalizationKey.SettingsLanguageEnglish] = "English",
            [LocalizationKey.SettingsLanguageRussian] = "Русский",
            [LocalizationKey.SettingsLanguageSaved] = "Язык сохранён.",
            [LocalizationKey.SettingsLanguageSaveError] = "Не удалось сохранить выбор языка. {0}",
            [LocalizationKey.SettingsThemeHeading] = "Оформление",
            [LocalizationKey.SettingsThemeSubtitle] = "Выберите, как выглядит CardioLog. «Авто» следует настройке устройства.",
            [LocalizationKey.SettingsThemeLabel] = "Тема",
            [LocalizationKey.SettingsThemeAuto] = "Авто (системная)",
            [LocalizationKey.SettingsThemeLight] = "Светлая",
            [LocalizationKey.SettingsThemeDark] = "Тёмная",
            [LocalizationKey.SettingsThemeSaved] = "Настройка темы сохранена.",
            [LocalizationKey.SettingsThemeSaveError] = "Не удалось сохранить настройку темы. {0}",
            [LocalizationKey.SettingsThresholdsHeading] = "Пороги",
            [LocalizationKey.SettingsThresholdsSubtitle] = "Показания на уровне любого из порогов или выше отмечаются как повышенные.",
            [LocalizationKey.SettingsHighSysLabel] = "Высокое систолическое",
            [LocalizationKey.SettingsHighDiaLabel] = "Высокое диастолическое",
            [LocalizationKey.SettingsSaveThresholds] = "Сохранить пороги",
            [LocalizationKey.SettingsThresholdsSaved] = "Пороги сохранены: {0}/{1} {2}",
            [LocalizationKey.SettingsThresholdsSaveError] = "Не удалось сохранить пороги. {0}",
            [LocalizationKey.SettingsThresholdSysRange] = "Порог систолического давления должен быть от 70 до 260 мм рт. ст.",
            [LocalizationKey.SettingsThresholdDiaRange] = "Порог диастолического давления должен быть от 40 до 160 мм рт. ст.",
            [LocalizationKey.SettingsThresholdDiaLower] = "Порог диастолического давления должен быть ниже порога систолического.",
            [LocalizationKey.SettingsReportNoteHeading] = "Примечание в шапке отчёта",
            [LocalizationKey.SettingsReportNoteSubtitle] = "Добавьте необязательную строку в верхнюю часть печатного отчёта A4: клинику, врача или номер приёма.",
            [LocalizationKey.SettingsReportNoteLabel] = "Текст в шапке",
            [LocalizationKey.SettingsReportNotePlaceholder] = "Для врача Ивановой — приём 20 декабря",
            [LocalizationKey.SettingsReportNoteHint] = "Хранится на этом устройстве и включается в резервные копии JSON и GitHub. В экспорт CSV не входит.",
            [LocalizationKey.SettingsSaveReportNote] = "Сохранить примечание",
            [LocalizationKey.SettingsReportNoteSaved] = "Примечание в шапке отчёта сохранено.",
            [LocalizationKey.SettingsReportNoteSaveError] = "Не удалось сохранить примечание в шапке отчёта. {0}",
            [LocalizationKey.SettingsReportNoteTooLong] = "Примечание должно содержать не более {0} символов.",
            [LocalizationKey.SettingsHealthHeading] = "Команды Apple Health",
            [LocalizationKey.SettingsHealthSubtitle] = "Передавайте каждое сохранённое показание в команду iOS после локального сохранения.",
            [LocalizationKey.SettingsEnableShortcut] = "Запускать мою команду после сохранения показания",
            [LocalizationKey.SettingsShortcutNameLabel] = "Название команды",
            [LocalizationKey.SettingsSaveShortcut] = "Сохранить настройки команды",
            [LocalizationKey.SettingsShortcutSavedOn] = "Сохранено. После записи показаний будет запускаться команда «{0}».",
            [LocalizationKey.SettingsShortcutSavedOff] = "Сохранено. Запуск команды отключён.",
            [LocalizationKey.SettingsShortcutSaveError] = "Не удалось сохранить настройки команды. {0}",
            [LocalizationKey.SettingsShortcutRequired] = "Укажите название команды Apple, которую нужно запускать.",
            [LocalizationKey.SettingsShortcutTooLong] = "Название команды должно содержать не более 120 символов.",
            [LocalizationKey.SettingsSetupSummary] = "Как настроить команду в iOS",
            [LocalizationKey.SettingsSetupStep1] = "Откройте приложение «Команды» на iPhone и создайте новую команду с именем {0} (или выберите любое имя и укажите его выше).",
            [LocalizationKey.SettingsSetupStep2] = "Включите «Показывать в меню обмена» и выберите «Текст» в качестве входных данных.",
            [LocalizationKey.SettingsSetupStep3] = "CardioLog передаёт текст в формате SYS;DIA;PULSE;DATE, например 120;80;72;2026-12-08 21:07 (дата в формате yyyy-MM-dd HH:mm). Используйте «Разделить текст» с разделителем ;, затем получите элементы 1, 2, 3 и 4 действием «Получить элемент списка».",
            [LocalizationKey.SettingsSetupStep4] = "Передайте элементы 1 и 2 в действие «Записать образец Health» для давления, а элемент 3 — для пульса; в каждом действии укажите элемент 4 в поле «Дата». Или добавьте значения в заметку.",
            [LocalizationKey.SettingsSetupStep5] = "Вернитесь в CardioLog, включите переключатель выше и сохраните. CardioLog всегда сначала записывает показание в IndexedDB; запуск команды выполняется по возможности и не влияет на сохранение.",
            [LocalizationKey.SettingsBackupHeading] = "Резервное копирование",
            [LocalizationKey.SettingsBackupSubtitle] = "Экспортируйте все показания и настройки в JSON-копию или объедините предыдущую копию с данными этого устройства.",
            [LocalizationKey.SettingsLastBackup] = "Последняя резервная копия: {0}",
            [LocalizationKey.SettingsLastBackupNever] = "Резервная копия ещё не создавалась.",
            [LocalizationKey.SettingsExportBackup] = "Экспортировать полную копию (JSON)",
            [LocalizationKey.SettingsImportBackupLabel] = "Импортировать резервную копию JSON",
            [LocalizationKey.SettingsImportBackupHint] = "Существующие показания сохраняются; добавляются только записи с новыми идентификаторами. Максимальный размер файла — 10 МБ.",
            [LocalizationKey.SettingsBackupExportedOne] = "Полная резервная копия экспортирована: {0} показание.",
            [LocalizationKey.SettingsBackupExportedFew] = "Полная резервная копия экспортирована: {0} показания.",
            [LocalizationKey.SettingsBackupExportedMany] = "Полная резервная копия экспортирована: {0} показаний.",
            [LocalizationKey.SettingsBackupExportError] = "Не удалось экспортировать резервную копию. {0}",
            [LocalizationKey.SettingsBackupImportTooLarge] = "Размер резервной копии превышает ограничение 10 МБ.",
            [LocalizationKey.SettingsBackupImportInvalid] = "Этот файл не является корректной резервной копией CardioLog в формате JSON.",
            [LocalizationKey.SettingsBackupMergedOne] = "В журнал добавлено {0} новое показание.",
            [LocalizationKey.SettingsBackupMergedFew] = "В журнал добавлено {0} новых показания.",
            [LocalizationKey.SettingsBackupMergedMany] = "В журнал добавлено {0} новых показаний.",
            [LocalizationKey.SettingsBackupImportError] = "Не удалось импортировать резервную копию. {0}",
            [LocalizationKey.SettingsGitHubHeading] = "Резервная копия GitHub",
            [LocalizationKey.SettingsGitHubSubtitle] = "Сохраняйте все показания в приватном репозитории GitHub или восстанавливайте из него резервную копию. Токен остаётся на этом устройстве и никогда не загружается.",
            [LocalizationKey.SettingsGitHubRepoLabel] = "Репозиторий",
            [LocalizationKey.SettingsGitHubBranchLabel] = "Ветка",
            [LocalizationKey.SettingsGitHubPathLabel] = "Путь к файлу",
            [LocalizationKey.SettingsGitHubTokenLabel] = "Личный токен доступа",
            [LocalizationKey.SettingsGitHubTokenHint] = "Хранится локально в IndexedDB на этом устройстве. Любой, у кого есть доступ к этому профилю браузера, может его прочитать; используйте детализированный токен, ограниченный этим репозиторием, с правом чтения и записи содержимого.",
            [LocalizationKey.SettingsGitHubAutoSync] = "Автоматически создавать резервную копию в GitHub после каждого сохранения",
            [LocalizationKey.SettingsSaveGitHub] = "Сохранить настройки GitHub",
            [LocalizationKey.SettingsGitHubSaved] = "Настройки GitHub сохранены на этом устройстве.",
            [LocalizationKey.SettingsGitHubRepoInvalid] = "Репозиторий должен быть указан в формате owner/repo.",
            [LocalizationKey.SettingsGitHubPathInvalid] = "Путь к файлу должен быть относительным путём в репозитории.",
            [LocalizationKey.SettingsGitHubSaveError] = "Не удалось сохранить настройки GitHub. {0}",
            [LocalizationKey.SettingsGitHubBranchInvalid] = "Имя ветки недопустимо для GitHub.",
            [LocalizationKey.SettingsGitHubTokenRequired] = "Введите личный токен доступа с правом чтения содержимого репозитория.",
            [LocalizationKey.SettingsPushBackup] = "Отправить копию",
            [LocalizationKey.SettingsPullBackup] = "Загрузить копию",
            [LocalizationKey.SettingsPushing] = "Отправка резервной копии…",
            [LocalizationKey.SettingsPulling] = "Загрузка резервной копии…",
            [LocalizationKey.SettingsGitHubPushError] = "Не удалось отправить данные в GitHub. {0}",
            [LocalizationKey.SettingsGitHubPullError] = "Не удалось загрузить данные из GitHub. {0}",
            [LocalizationKey.SettingsGitHubPushSuccess] = "Резервная копия отправлена в {0}, ветка {1}.",
            [LocalizationKey.SettingsGitHubPullMergedOne] = "Из GitHub восстановлено {0} новое показание.",
            [LocalizationKey.SettingsGitHubPullMergedFew] = "Из GitHub восстановлено {0} новых показания.",
            [LocalizationKey.SettingsGitHubPullMergedMany] = "Из GitHub восстановлено {0} новых показаний.",
            [LocalizationKey.SettingsGitHubAuthError] = "GitHub отклонил токен. Проверьте, что он действителен и не истёк.",
            [LocalizationKey.SettingsGitHubPermissionError] = "GitHub отказал в доступе. Токену нужны права чтения и записи содержимого этого репозитория.",
            [LocalizationKey.SettingsGitHubRepoNotFound] = "Репозиторий, ветка или файл резервной копии не найдены. Проверьте настройки GitHub и повторите попытку.",
            [LocalizationKey.SettingsGitHubConflict] = "Файл резервной копии изменился на GitHub во время отправки. Повторите попытку, чтобы перезаписать его актуальными данными.",
            [LocalizationKey.SettingsGitHubRequestFailed] = "GitHub вернул неожиданный ответ. Повторите попытку позже.",
            [LocalizationKey.SettingsGitHubOffline] = "Не удалось связаться с GitHub. Проверьте подключение; данные остаются сохранёнными на этом устройстве.",
            [LocalizationKey.SettingsGitHubInvalidBackup] = "Файл на GitHub не является корректной резервной копией CardioLog.",
            [LocalizationKey.SettingsGitHubSchemaError] = "Резервная копия на GitHub использует неподдерживаемую версию схемы.",
            [LocalizationKey.SettingsGitHubPushComplete] = "Отправка в GitHub завершена.",
            [LocalizationKey.SettingsGitHubPullComplete] = "Загрузка из GitHub завершена.",
            [LocalizationKey.SettingsGitHubUnavailable] = "Синхронизация с GitHub не завершена."
        };

    private static readonly IReadOnlyDictionary<string, LocalizationKey> TagKeys =
        new Dictionary<string, LocalizationKey>(StringComparer.Ordinal)
        {
            ["Morning"] = LocalizationKey.TagMorning,
            ["Evening"] = LocalizationKey.TagEvening,
            ["Spike"] = LocalizationKey.TagSpike,
            ["Medication"] = LocalizationKey.TagMedication,
            ["Other"] = LocalizationKey.TagOther
        };

    private readonly IStorageService _storage;
    private readonly IJSRuntime _js;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private readonly SemaphoreSlim _languageLock = new(1, 1);

    private bool _initialized;
    private string _preference = LanguageAuto;
    private string _language = LanguageEnglish;
    private CultureInfo _culture = EnglishCulture;

    static LocalizationService()
    {
        foreach (var key in Enum.GetValues<LocalizationKey>())
        {
            if (!English.ContainsKey(key) || !Russian.ContainsKey(key))
            {
                throw new InvalidOperationException($"Missing translation for {key}.");
            }
        }
    }

    public LocalizationService(IStorageService storage, IJSRuntime js)
    {
        _storage = storage;
        _js = js;
    }

    public string Language => _language;

    public string LanguagePreference => _preference;

    public CultureInfo Culture => _culture;

    public event Action? OnLanguageChanged;

    public string this[LocalizationKey key] => Get(key);

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        await _initializationLock.WaitAsync();
        try
        {
            if (_initialized)
            {
                return;
            }

            var settings = await _storage.GetSettingsAsync();
            var preference = NormalizePreference(settings.Language);
            var language = await ResolveEffectiveLanguageAsync(preference);

            _preference = preference;
            ApplyEffectiveLanguage(language);
            await ApplyDocumentLanguageAsync();

            _initialized = true;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    public async Task SetLanguagePreferenceAsync(string preference)
    {
        var normalized = NormalizePreference(preference);
        await InitializeAsync();

        var notify = false;
        await _languageLock.WaitAsync();
        try
        {
            var stored = await _storage.GetSettingsAsync();
            if (!string.Equals(stored.Language, normalized, StringComparison.Ordinal))
            {
                var updated = stored with { Language = normalized };
                await _storage.SaveSettingsAsync(updated);
            }

            var effectiveLanguage = await ResolveEffectiveLanguageAsync(normalized);
            notify = !string.Equals(_preference, normalized, StringComparison.Ordinal)
                || !string.Equals(_language, effectiveLanguage, StringComparison.Ordinal);

            _preference = normalized;
            ApplyEffectiveLanguage(effectiveLanguage);
            await ApplyDocumentLanguageAsync();
        }
        finally
        {
            _languageLock.Release();
        }

        if (notify)
        {
            OnLanguageChanged?.Invoke();
        }
    }

    public string Get(LocalizationKey key)
    {
        var dictionary = string.Equals(_language, LanguageRussian, StringComparison.Ordinal) ? Russian : English;
        return dictionary.TryGetValue(key, out var value) ? value : key.ToString();
    }

    public string Format(LocalizationKey key, params object?[] args) =>
        string.Format(_culture, Get(key), args);

    public string FormatPlural(
        int count,
        LocalizationKey one,
        LocalizationKey few,
        LocalizationKey many,
        params object?[] args) =>
        string.Format(_culture, Plural(count, one, few, many), args);

    public string Plural(
        int count,
        LocalizationKey one,
        LocalizationKey few,
        LocalizationKey many)
    {
        if (string.Equals(_language, LanguageRussian, StringComparison.Ordinal))
        {
            var lastTwo = Math.Abs(count) % 100;
            if (lastTwo is >= 11 and <= 14)
            {
                return Get(many);
            }

            return (lastTwo % 10) switch
            {
                1 => Get(one),
                2 or 3 or 4 => Get(few),
                _ => Get(many)
            };
        }

        return Math.Abs(count) == 1 ? Get(one) : Get(few);
    }

    public string TranslateContextTag(string? canonicalTag)
    {
        if (string.IsNullOrWhiteSpace(canonicalTag))
        {
            return Get(LocalizationKey.TagOther);
        }

        var trimmed = canonicalTag.Trim();
        return TagKeys.TryGetValue(trimmed, out var key) ? Get(key) : trimmed;
    }

    public string FormatDate(DateOnly date) => date.ToString(DatePattern, _culture);

    public string FormatShortDate(DateOnly date) => date.ToString(ShortDatePattern, _culture);

    public string FormatDateTime(DateTimeOffset timestamp) =>
        timestamp.ToLocalTime().ToString(FullDateTimePattern, _culture);

    public string FormatShortDateTime(DateTimeOffset timestamp) =>
        timestamp.ToLocalTime().ToString(ShortDateTimePattern, _culture);

    public string FormatContextDateTime(DateTimeOffset timestamp)
    {
        var local = timestamp.ToLocalTime();
        var pattern = local.Year == DateTimeOffset.Now.Year ? ShortDateTimePattern : FullDateTimePattern;
        return local.ToString(pattern, _culture);
    }

    public string FormatDateRange(DateRange? range)
    {
        if (range is null)
        {
            return Get(LocalizationKey.AnalyticsSelectedPeriod);
        }

        if (range.Start == range.End)
        {
            return FormatDate(range.Start);
        }

        if (range.Start.Year == range.End.Year)
        {
            return $"{FormatShortDate(range.Start)} – {FormatDate(range.End)}";
        }

        return $"{FormatDate(range.Start)} – {FormatDate(range.End)}";
    }

    private string ShortDatePattern => IsRussian ? "d MMM" : "MMM d";

    private string DatePattern => IsRussian ? "d MMM yyyy" : "MMM d, yyyy";

    private string ShortDateTimePattern => IsRussian ? "d MMM, HH:mm" : "MMM d, HH:mm";

    private string FullDateTimePattern => IsRussian ? "d MMM yyyy, HH:mm" : "MMM d, yyyy, HH:mm";

    private bool IsRussian => string.Equals(_language, LanguageRussian, StringComparison.Ordinal);

    private void ApplyEffectiveLanguage(string language)
    {
        _language = string.Equals(language, LanguageRussian, StringComparison.Ordinal)
            ? LanguageRussian
            : LanguageEnglish;
        _culture = _language == LanguageRussian ? RussianCulture : EnglishCulture;
    }

    private static string NormalizePreference(string? preference)
    {
        var normalized = preference?.Trim().ToLowerInvariant();
        return normalized switch
        {
            LanguageEnglish => LanguageEnglish,
            LanguageRussian => LanguageRussian,
            _ => LanguageAuto
        };
    }

    private async Task<string> ResolveEffectiveLanguageAsync(string preference)
    {
        if (preference == LanguageEnglish || preference == LanguageRussian)
        {
            return preference;
        }

        var browserLanguage = await GetBrowserLanguageAsync();
        return browserLanguage.StartsWith("ru", StringComparison.OrdinalIgnoreCase)
            ? LanguageRussian
            : LanguageEnglish;
    }

    private async Task<string> GetBrowserLanguageAsync()
    {
        try
        {
            return await _js.InvokeAsync<string>("cardioLog.localization.getBrowserLanguage") ?? string.Empty;
        }
        catch (Exception)
        {
            // Language detection is best effort; default to English if JS is unavailable.
            return LanguageEnglish;
        }
    }

    private async Task ApplyDocumentLanguageAsync()
    {
        try
        {
            await _js.InvokeVoidAsync("cardioLog.localization.setDocumentLanguage", _language);
        }
        catch (Exception)
        {
            // The document language attribute is an accessibility enhancement only.
        }
    }
}

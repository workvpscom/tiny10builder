namespace Tiny10Builder.Core;

public static class CleanupCatalog
{
    private static readonly HashSet<string> NotInOriginalPreset = new(StringComparer.Ordinal)
    {
        "language-extras", "legacy-capabilities", "store", "hello-face", "fax-scan", "powershell2", "internet-printing",
        "security-ui", "xbox-services", "background-services", "scheduled-tasks"
    };

    public static IReadOnlyList<CleanupOption> Options { get; } =
    [
        App("cortana", "Cortana", "Remove the packaged Cortana app. Windows Search is preserved.", true, true, "Microsoft.549981C3F5F10"),
        App("mail", "Mail and Calendar", "Remove the Mail / Calendar apps.", true, true, "microsoft.windowscommunicationsapps"),
        App("xbox", "Xbox and gaming overlays", "Remove Xbox apps and Game Bar. Gaming sign-in and recording may be unavailable.", true, true,
            "Microsoft.XboxApp", "Microsoft.Xbox.TCUI", "Microsoft.XboxGameOverlay",
            "Microsoft.XboxGamingOverlay", "Microsoft.XboxIdentityProvider", "Microsoft.XboxSpeechToTextOverlay"),
        App("news-weather", "Weather", "Remove the packaged Weather app; local Windows Search is preserved.", true, true, "Microsoft.BingWeather"),
        App("office-promos", "Office Hub and OneNote", "Remove the Microsoft 365 Office Hub and the OneNote app.", true, true,
            "Microsoft.MicrosoftOfficeHub", "Microsoft.Office.OneNote"),
        App("solitaire", "Solitaire", "Remove bundled games.", true, true, "Microsoft.MicrosoftSolitaireCollection"),
        App("phone", "Your Phone", "Remove phone integration. Cross-device features may stop working.", true, true, "Microsoft.YourPhone"),
        App("feedback", "Feedback, tips and help", "Remove Feedback Hub, Get Help, and introductory apps.", true, true,
            "Microsoft.WindowsFeedbackHub", "Microsoft.GetHelp", "Microsoft.Getstarted"),
        App("social", "People and Skype", "Remove optional organizer and communication apps.", true, true,
            "Microsoft.People", "Microsoft.SkypeApp"),
        App("wallet", "Wallet", "Remove the Microsoft Wallet app.", true, true, "Microsoft.Wallet"),
        App("maps", "Maps", "Remove the Maps app.", true, true, "Microsoft.WindowsMaps"),
        App("mixed-reality", "3D Viewer and Mixed Reality", "Remove 3D Viewer and the Mixed Reality Portal.", true, true,
            "Microsoft.Microsoft3DViewer", "Microsoft.MixedReality.Portal"),
        App("media", "Media Player and Movies", "Remove bundled media playback apps; codecs and shared frameworks remain.", false, true,
            "Microsoft.ZuneMusic", "Microsoft.ZuneVideo"),
        App("utilities", "Clock, Recorder and Sticky Notes", "Remove optional personal utilities.", false, true,
            "Microsoft.WindowsAlarms", "Microsoft.WindowsSoundRecorder", "Microsoft.MicrosoftStickyNotes"),
        App("paint", "Paint 3D", "Remove the packaged Paint 3D app. Classic Paint is a separate capability and is kept.", false, true, "Microsoft.MSPaint"),
        App("camera", "Camera", "Remove the Camera app, not camera drivers.", false, true, "Microsoft.WindowsCamera"),
        App("store", "Microsoft Store and App Installer", "Remove the Store, its purchase app and App Installer. Double-click installation of .appx and .msix files stops working.", false, true,
            "Microsoft.WindowsStore", "Microsoft.StorePurchaseApp", "Microsoft.DesktopAppInstaller"),
        new("edge-files", "Remove Edge browser", "Delete the Edge browser, EdgeUpdate and related Edge trees. Updates may reinstall Edge.",
            "Advanced / original builder", OptionKind.File, false, false, []),
        new("onedrive-files", "Remove OneDrive setup binaries", "Remove both architecture-specific OneDrive installers from the offline image.",
            "Advanced / original builder", OptionKind.File, false, false, []),
        new("language-extras", "Speech, OCR and handwriting payloads", "Remove optional language capabilities in every image language; retain basic language support.",
            "Optional features", OptionKind.Capability, false, false,
            ["Language.Handwriting", "Language.OCR", "Language.Speech", "Language.TextToSpeech"]),
        new("legacy-capabilities", "Retired accessories and wallpaper payloads", "Remove WordPad, Steps Recorder, Math Recognizer and legacy Media Player where installed.",
            "Optional features", OptionKind.Capability, false, true,
            ["Microsoft.Windows.WordPad", "App.StepsRecorder", "MathRecognizer", "Media.WindowsMediaPlayer"]),
        new("quickassist", "Quick Assist", "Remove Microsoft's remote-assistance client capability.",
            "Optional features", OptionKind.Capability, false, true, ["App.Support.QuickAssist"]),
        new("hello-face", "Windows Hello Face", "Remove facial recognition sign-in.",
            "Optional features", OptionKind.Capability, false, true, ["Hello.Face"]),
        new("fax-scan", "Windows Fax and Scan", "Remove the Fax and Scan client. Printing is preserved.",
            "Optional features", OptionKind.Capability, false, true, ["Print.Fax.Scan"]),
        Feature("xps", "XPS printing", "Disable optional XPS printing and remove its payload.", false, true, "Printing-XPSServices-Features"),
        Feature("workfolders", "Work Folders", "Disable enterprise Work Folders sync and remove its payload.", false, true, "WorkFolders-Client"),
        Feature("legacy", "Legacy Internet Explorer", "Disable the retired Internet Explorer optional feature where present.", true, true,
            "Internet-Explorer-Optional-amd64"),
        Feature("powershell2", "Windows PowerShell 2.0 engine", "Remove the retired PowerShell 2.0 engine. Windows PowerShell 5.1 is preserved.", false, true,
            "MicrosoftWindowsPowerShellV2", "MicrosoftWindowsPowerShellV2Root"),
        Feature("internet-printing", "Internet Printing Client", "Disable printing over HTTP. Local, network and PDF printing are preserved.", false, true,
            "Printing-Foundation-InternetPrinting-Client"),
        Policy("ads", "Ads, recommendations and sponsored apps", "Suppress consumer content, Settings suggestions, Explorer promotions and welcome tips.", true, true),
        Policy("privacy", "Optional diagnostics and personalization", "Keep required diagnostic data. Disable advertising ID, personalized suggestions and input collection.", true, true),
        Policy("widgets", "News and Interests", "Disable the News and Interests taskbar feed by policy.", true, true),
        Policy("taskbar", "Taskbar buttons", "Hide Meet Now, People, Cortana and Task View, and show Search as an icon.", true, true),
        Policy("security-ui", "Windows Security icon and notifications", "Hide the Windows Security tray icon and its notifications. Use only where Defender is disabled.", false, true),
        Policy("search", "Web search and search highlights", "Turn off web suggestions, cloud search and dynamic search highlights; keep local search.", true, true),
        Policy("onedrive", "OneDrive sync and backup prompts", "Disable OneDrive sync by policy. OneDrive binaries are retained; use this only if you do not need sync.", true, true),
        Policy("edge", "Edge first-run and promotional UI", "Suppress first-run, sidebar and recommendations. Preserve Edge.", true, true),
        Policy("oobe", "Setup privacy and finish-setting-up nags", "Suppress privacy setup and post-sign-in setup suggestions without creating accounts or accepting the EULA.", true, true),
        Policy("cleanup", "Component cleanup", "Regular mode preserves servicing. Core additionally resets the update base before its irreversible component pruning.", true, true),
        Policy("reserved-storage", "Disable reserved storage", "Stop reserving disk space for updates. This can leave less space available during servicing.", false, false),
        Policy("device-encryption", "Disable automatic device encryption", "Prevent automatic BitLocker device encryption; do not use if you require encryption by default.", false, false),
        Service("xbox-services", "Xbox and game recording services", "Disable Xbox Live and game broadcast services.",
            "XblAuthManager", "XblGameSave", "XboxGipSvc", "XboxNetApiSvc", "BcastDVRUserService"),
        Service("background-services", "Telemetry, maps, location, error reporting and SysMain", "Disable background services with little use on a virtual machine. No diagnostic data is sent.",
            "DiagTrack", "MapsBroker", "lfsvc", "WerSvc", "SysMain"),
        new("scheduled-tasks", "Telemetry, maps, family and Xbox tasks", "Remove scheduled tasks for customer experience, compatibility telemetry, maps, Family Safety and Xbox saves.",
            "Windows settings", OptionKind.ScheduledTask, false, true,
            [
                @"Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser",
                @"Microsoft\Windows\Application Experience\ProgramDataUpdater",
                @"Microsoft\Windows\Autochk\Proxy",
                @"Microsoft\Windows\Customer Experience Improvement Program\Consolidator",
                @"Microsoft\Windows\Customer Experience Improvement Program\UsbCeip",
                @"Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector",
                @"Microsoft\Windows\Maps\MapsToastTask",
                @"Microsoft\Windows\Maps\MapsUpdateTask",
                @"Microsoft\Windows\Shell\FamilySafetyMonitor",
                @"Microsoft\Windows\Shell\FamilySafetyRefreshTask",
                @"Microsoft\XblGameSave\XblGameSaveTask"
            ])
    ];

    private static CleanupOption App(string id, string title, string description, bool balanced, bool minimal, params string[] targets)
        => new(id, title, description, "Bundled apps", OptionKind.App, balanced, minimal, targets);
    private static CleanupOption Feature(string id, string title, string description, bool balanced, bool minimal, params string[] targets)
        => new(id, title, description, "Optional features", OptionKind.Feature, balanced, minimal, targets);
    private static CleanupOption Policy(string id, string title, string description, bool balanced, bool minimal)
        => new(id, title, description, "Windows settings", OptionKind.Policy, balanced, minimal, []);
    private static CleanupOption Service(string id, string title, string description, params string[] targets)
        => new(id, title, description, "Windows settings", OptionKind.Service, false, true, targets);

    /// <summary>Distinct targets of the selected options of one kind, in catalog order.</summary>
    public static string[] TargetsFor(IReadOnlyCollection<string> selectedOptions, OptionKind kind) => Options
        .Where(o => o.Kind == kind && selectedOptions.Contains(o.Id)).SelectMany(o => o.Targets).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public static string[] ForPreset(CleanupPreset preset) => Options
        .Where(o => preset switch
        {
            CleanupPreset.Balanced => o.Balanced,
            CleanupPreset.Minimal => o.Minimal,
            CleanupPreset.Original => !NotInOriginalPreset.Contains(o.Id),
            _ => false
        })
        .Select(o => o.Id).ToArray();

    public static string[] ForMode(BuildMode mode) => mode switch
    {
        BuildMode.Tiny11 => ForPreset(CleanupPreset.Original),
        BuildMode.Tiny11Core => Options.Where(o => o.Minimal || o.Id is
            "language-extras" or "onedrive-files" or
            "reserved-storage" or "device-encryption")
            .Select(o => o.Id).ToArray(),
        BuildMode.Custom => [],
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    public static BuildMode ModeForRecipe(BuildRecipe recipe)
    {
        if (recipe.Mode is { } mode) return mode;
        var preset = recipe.Flavor == BuildFlavor.Core ? BuildMode.Tiny11Core : BuildMode.Tiny11;
        return recipe.ExpertActions.Length == 0 &&
            recipe.SelectedOptions.ToHashSet(StringComparer.Ordinal).SetEquals(ForMode(preset))
            ? preset : BuildMode.Custom;
    }

    public static bool MatchesApp(CleanupOption option, ProvisionedApp app) =>
        option.Kind == OptionKind.App && option.Targets.Any(target =>
            app.DisplayName.Equals(target, StringComparison.OrdinalIgnoreCase) &&
            app.PackageName.StartsWith(target + "_", StringComparison.OrdinalIgnoreCase));
}

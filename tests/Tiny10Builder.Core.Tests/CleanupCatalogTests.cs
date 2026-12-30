using Tiny10Builder.Core;
using Xunit;

namespace Tiny10Builder.Core.Tests;

public sealed class CleanupCatalogTests
{
    private static readonly string[] Win11OnlyIds =
        ["copilot", "copilot-app", "devhome", "outlook", "outlook-new", "teams", "teams-new", "terminal", "recall-feature", "clipchamp", "oem"];

    private static string[] Fixture(string file, string prefix) =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "fixtures", "win10-19045", file))
            .Where(line => line.StartsWith(prefix, StringComparison.Ordinal))
            .Select(line => line[(line.IndexOf(" : ", StringComparison.Ordinal) + 3)..].Trim()).ToArray();

    [Fact]
    public void Core_has_no_hardware_bypass_and_none_of_the_Windows_11_only_ids()
    {
        var core = CleanupCatalog.ForMode(BuildMode.Tiny11Core);
        Assert.DoesNotContain("hardware-bypass", core);
        foreach (var id in Win11OnlyIds) Assert.DoesNotContain(id, core);
        Assert.DoesNotContain(CleanupCatalog.Options, o => o.Id == "hardware-bypass" || Win11OnlyIds.Contains(o.Id));
    }

    [Fact]
    public void Core_keeps_the_required_ids_and_leaves_photos_calculator_and_codecs_alone()
    {
        var core = CleanupCatalog.ForMode(BuildMode.Tiny11Core);
        foreach (var id in new[] { "language-extras", "onedrive-files", "reserved-storage", "device-encryption" })
            Assert.Contains(id, core);
        var removedApps = CleanupCatalog.Options.Where(o => core.Contains(o.Id) && o.Kind == OptionKind.App)
            .SelectMany(o => o.Targets).ToArray();
        foreach (var kept in new[] { "Microsoft.WindowsCalculator", "Microsoft.Windows.Photos", "Microsoft.ScreenSketch" })
            Assert.DoesNotContain(kept, removedApps);
        Assert.DoesNotContain(removedApps, t => t.StartsWith("Microsoft.VCLibs", StringComparison.Ordinal) ||
            t.EndsWith("Extension", StringComparison.Ordinal) || t.StartsWith("Microsoft.WebMedia", StringComparison.Ordinal));
    }

    [Fact]
    public void Core_removes_the_Windows_10_apps_that_exist_in_the_image()
    {
        var core = CleanupCatalog.ForMode(BuildMode.Tiny11Core);
        var removed = CleanupCatalog.Options.Where(o => core.Contains(o.Id) && o.Kind == OptionKind.App).SelectMany(o => o.Targets).ToArray();
        foreach (var app in new[] { "Microsoft.549981C3F5F10", "Microsoft.Microsoft3DViewer", "Microsoft.MixedReality.Portal", "Microsoft.SkypeApp",
                     "Microsoft.XboxApp", "Microsoft.YourPhone", "Microsoft.ZuneMusic", "Microsoft.MicrosoftSolitaireCollection",
                     "Microsoft.MicrosoftStickyNotes", "Microsoft.People", "Microsoft.WindowsMaps", "Microsoft.BingWeather",
                     "Microsoft.MicrosoftOfficeHub", "Microsoft.Office.OneNote", "Microsoft.GetHelp", "Microsoft.WindowsFeedbackHub",
                     "Microsoft.Wallet", "Microsoft.WindowsAlarms", "Microsoft.WindowsSoundRecorder", "microsoft.windowscommunicationsapps",
                     "Microsoft.MSPaint", "Microsoft.WindowsCamera", "Microsoft.WindowsStore", "Microsoft.StorePurchaseApp",
                     "Microsoft.DesktopAppInstaller" })
            Assert.Contains(app, removed, StringComparer.OrdinalIgnoreCase);
    }

    private static string[] CoreTargets(OptionKind kind)
    {
        var core = CleanupCatalog.ForMode(BuildMode.Tiny11Core);
        return CleanupCatalog.Options.Where(o => core.Contains(o.Id) && o.Kind == kind).SelectMany(o => o.Targets).ToArray();
    }

    [Fact]
    public void Core_removes_unused_capabilities_and_features_but_keeps_classic_tools()
    {
        var capabilities = CoreTargets(OptionKind.Capability);
        foreach (var target in new[] { "App.Support.QuickAssist", "Hello.Face", "Print.Fax.Scan" }) Assert.Contains(target, capabilities);
        foreach (var kept in new[] { "Microsoft.Windows.MSPaint", "Microsoft.Windows.Notepad", "OpenSSH.Client", "Language.Basic" })
            Assert.DoesNotContain(kept, capabilities);
        var features = CoreTargets(OptionKind.Feature);
        foreach (var target in new[] { "MicrosoftWindowsPowerShellV2", "MicrosoftWindowsPowerShellV2Root", "Printing-Foundation-InternetPrinting-Client" })
            Assert.Contains(target, features);
        Assert.True(Array.IndexOf(features, "MicrosoftWindowsPowerShellV2") < Array.IndexOf(features, "MicrosoftWindowsPowerShellV2Root"));
        Assert.DoesNotContain("Printing-PrintToPDFServices-Features", features);
    }

    [Fact]
    public void Core_disables_unused_services_but_keeps_backup_time_search_printing_and_remote_desktop()
    {
        var services = CoreTargets(OptionKind.Service);
        foreach (var target in new[] { "XblAuthManager", "XblGameSave", "XboxGipSvc", "XboxNetApiSvc", "BcastDVRUserService",
                     "MapsBroker", "lfsvc", "WerSvc", "DiagTrack", "SysMain" })
            Assert.Contains(target, services);
        foreach (var kept in new[] { "VSS", "W32Time", "WSearch", "Spooler", "TermService" }) Assert.DoesNotContain(kept, services);
    }

    [Fact]
    public void Core_removes_telemetry_maps_family_and_xbox_scheduled_tasks_by_relative_path()
    {
        var tasks = CoreTargets(OptionKind.ScheduledTask);
        foreach (var target in new[]
                 {
                     @"Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser",
                     @"Microsoft\Windows\Customer Experience Improvement Program\Consolidator",
                     @"Microsoft\Windows\Maps\MapsUpdateTask", @"Microsoft\Windows\Shell\FamilySafetyMonitor",
                     @"Microsoft\XblGameSave\XblGameSaveTask"
                 })
            Assert.Contains(target, tasks);
        Assert.All(tasks, task => Assert.False(task.StartsWith('\\') || task.Contains("..")));
    }

    [Fact]
    public void Core_declutters_the_taskbar()
    {
        Assert.Contains("taskbar", CleanupCatalog.ForMode(BuildMode.Tiny11Core));
        var values = PolicyCatalog.ForOption("taskbar").ToDictionary(v => v.Name, v => v.Value);
        Assert.Equal(1, values["HideSCAMeetNow"]);
        Assert.Equal(1, values["HidePeopleBar"]);
        Assert.Equal(0, values["ShowCortanaButton"]);
        Assert.Equal(0, values["ShowTaskViewButton"]);
        Assert.Equal(1, values["SearchboxTaskbarMode"]);
    }

    [Fact]
    public void Options_that_assume_Core_are_not_part_of_the_regular_build()
    {
        var regular = CleanupCatalog.ForMode(BuildMode.Tiny11);
        foreach (var id in new[] { "store", "security-ui", "xbox-services", "background-services", "scheduled-tasks",
                     "hello-face", "fax-scan", "powershell2", "internet-printing" })
        {
            Assert.Contains(id, CleanupCatalog.ForMode(BuildMode.Tiny11Core));
            Assert.DoesNotContain(id, regular);
        }
    }

    [Fact]
    public void Removing_the_OneDrive_installer_also_removes_its_default_profile_autorun()
    {
        Assert.Equal(new PolicyValueRemoval(PolicyHive.DefaultUser, @"Software\Microsoft\Windows\CurrentVersion\Run", "OneDriveSetup"),
            Assert.Single(PolicyCatalog.RemovalsForOption("onedrive-files")));
        Assert.Empty(PolicyCatalog.RemovalsForOption("widgets"));
    }

    [Fact]
    public void Every_app_target_exists_in_the_Windows_10_provisioned_package_list()
    {
        var packages = Fixture("appx.txt", "PackageName");
        Assert.NotEmpty(packages);
        foreach (var target in CleanupCatalog.Options.Where(o => o.Kind == OptionKind.App).SelectMany(o => o.Targets))
            Assert.Contains(packages, p => p.StartsWith(target + "_", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Every_capability_target_exists_in_the_Windows_10_capability_list()
    {
        var capabilities = Fixture("caps.txt", "Capability Identity");
        Assert.NotEmpty(capabilities);
        foreach (var target in CleanupCatalog.Options.Where(o => o.Kind == OptionKind.Capability).SelectMany(o => o.Targets))
            Assert.Contains(capabilities, c => c.StartsWith(target + ".", StringComparison.OrdinalIgnoreCase) ||
                                               c.StartsWith(target + "~", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Every_feature_target_exists_in_the_Windows_10_feature_list()
    {
        var features = Fixture("feat.txt", "Feature Name");
        Assert.NotEmpty(features);
        foreach (var target in CleanupCatalog.Options.Where(o => o.Kind == OptionKind.Feature).SelectMany(o => o.Targets))
            Assert.Contains(target, features, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void Policy_catalog_has_no_setup_hardware_bypass_or_Windows_11_only_values()
    {
        var all = CleanupCatalog.Options.SelectMany(o => PolicyCatalog.ForOption(o.Id)).ToArray();
        Assert.DoesNotContain(all, v => v.Key.Contains("LabConfig") || v.Key.Contains("MoSetup") ||
            v.Key.Contains("UnsupportedHardwareNotificationCache") || v.Name.StartsWith("Bypass", StringComparison.Ordinal));
        Assert.DoesNotContain(all, v => v.Name is "TaskbarMn" or "ShowCopilotButton" || v.Key.Contains("WindowsCopilot") ||
            v.Key.Contains("WindowsAI") || v.Key.Contains("Windows Chat") ||
            v.Key.EndsWith(@"\Dsh", StringComparison.Ordinal));
        Assert.Empty(PolicyCatalog.ForOption("hardware-bypass"));
    }

    [Fact]
    public void Core_recipe_unattend_contains_no_hardware_bypass_keys()
    {
        var recipe = new BuildRecipe { Flavor = BuildFlavor.Core, CoreAcknowledged = true,
            SelectedOptions = CleanupCatalog.ForMode(BuildMode.Tiny11Core), PreferLocalAccount = true };
        var image = new WindowsImage(6, "Windows 10 Pro", "", "x64", new Version(10, 0, 19045, 1), "Professional", "Client", 1);
        var text = UnattendBuilder.Create(image, recipe);
        foreach (var marker in new[] { "LabConfig", "MoSetup", "BypassTPM", "BypassSecureBoot", "BypassCPU", "BypassRAM", "BypassStorage" })
            Assert.DoesNotContain(marker, text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void An_old_recipe_naming_hardware_bypass_is_rejected_with_a_clear_message()
    {
        var recipe = new BuildRecipe { SelectedOptions = ["hardware-bypass"] };
        var error = Assert.Throws<InvalidDataException>(() => recipe.ValidateOptions());
        Assert.Contains("hardware-bypass", error.Message);
    }
}

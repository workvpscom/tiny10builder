using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Tiny10Builder.Core;

[SupportedOSPlatform("windows")]
internal static class OfflineScheduledTasks
{
    private const string TaskCache = @"Microsoft\Windows NT\CurrentVersion\Schedule\TaskCache";
    private static readonly string[] IdIndexes = ["Tasks", "Plain", "Logon", "Boot", "Maintenance"];

    /// <summary>
    /// Unregisters each task from the offline SOFTWARE hive and deletes its definition file. <paramref name="tasks"/> are paths
    /// relative to the Task Scheduler root, without a leading backslash. Tasks that are not in the image are logged and skipped.
    /// </summary>
    internal static void Remove(string mount, RegistryKey software, IReadOnlyList<string> tasks, Action<string> log)
    {
        foreach (var task in tasks)
        {
            Unregister(software, task, log);
            ImageOperations.Remove(mount, Path.Combine(@"Windows\System32\Tasks", task), log);
        }
    }

    private static void Unregister(RegistryKey software, string task, Action<string> log)
    {
        string? id;
        using (var registration = software.OpenSubKey($@"{TaskCache}\Tree\{task}"))
        {
            if (registration is null) { log($"Not present: scheduled task {task}"); return; }
            id = registration.GetValue("Id") as string;
        }
        if (Guid.TryParseExact(id, "B", out _))
            foreach (var index in IdIndexes) DeleteKeyIfPresent(software, $@"{TaskCache}\{index}", id);
        var separator = task.LastIndexOf('\\');
        DeleteKeyIfPresent(software, $@"{TaskCache}\Tree\{task[..separator]}", task[(separator + 1)..]);
        log($"Scheduled task removed: {task}");
    }

    private static void DeleteKeyIfPresent(RegistryKey software, string parentPath, string name)
    {
        using (var existing = software.OpenSubKey($@"{parentPath}\{name}"))
            if (existing is null) return;
        using var parent = OfflineRegistry.OpenWriteKey(software, parentPath);
        OfflineRegistry.DeleteKeyTree(parent, name);
    }
}

using System;
using System.IO;
using System.Reflection;
using BepInEx.Unity.IL2CPP;
using BepInEx.Logging;
using EFT;
using StripperClips.Pure;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("StripperClips.Fika")]

namespace StripperClips;

internal static class FikaRuntime
{
    internal const string PluginId = "com.fika.core";
    internal const string IntegrationName = "StripperClips.Fika.dll";
    internal static Func<Player, bool>? Ready;
    internal static Func<Player, bool>? Connected;
    internal static Func<Player, bool>? StanagReady;
    internal static event Action<Player, StanagVisual>? StanagChanged;
    internal static event Action<Player, ReloadVisual>? VisualChanged;
    internal static event Action? RaidEnded;
    internal static Action? Tick;
    private static long _lastAction;

    internal static bool IsCoop(Player player) => player.GetType().Assembly.GetName().Name == "Fika.Core";
    internal static bool CanReload(Player player) => !IsCoop(player) || Ready?.Invoke(player) == true;
    internal static bool CanLoadStanag(Player player) => !IsCoop(player) || StanagReady?.Invoke(player) == true;

    internal static void NotifyStanag(Player owner, StanagVisual visual)
    {
        try { StanagChanged?.Invoke(owner, visual); }
        catch (Exception error) { StripperReload.Log.LogWarning("Fika magazine loading notification failed: " + error.Message); }
    }

    internal static long NextAction()
    {
        _lastAction = Math.Max(_lastAction + 1, DateTime.UtcNow.Ticks);
        return _lastAction;
    }

    internal static void Notify(Player owner, ReloadVisual visual)
    {
        try { VisualChanged?.Invoke(owner, visual); }
        catch (Exception error) { StripperReload.Log.LogWarning("Fika reload notification failed: " + error.Message); }
    }

    internal static void EndRaid() => RaidEnded?.Invoke();

    // StripperClips.Fika.dll references Fika.Core, so it is loaded only once a supported Fika is. Without it a Fika
    // player is refused clip reloads and STANAG loading (CanReload, CanLoadStanag).
    internal static void TryStart(ManualLogSource log)
    {
        if (!IL2CPPChainloader.Instance.Plugins.TryGetValue(PluginId, out var fika) || fika.Instance == null) return;
        var version = fika.Metadata.Version;
        if (version.Major != 3 || version.Minor != 0)
        {
            log.LogWarning("StripperClips co-op reloads require Fika 3.0; found " + version + ".");
            return;
        }
        var path = Path.Combine(Path.GetDirectoryName(typeof(FikaRuntime).Assembly.Location)!, IntegrationName);
        if (!File.Exists(path))
        {
            log.LogWarning(IntegrationName + " is missing; co-op clip reloads are unavailable.");
            return;
        }
        try { Activator.CreateInstance(Assembly.LoadFrom(path).GetType("StripperClips.Fika.FikaIntegration", throwOnError: true)!); }
        catch (Exception error) { log.LogError("StripperClips Fika integration could not start: " + error); }
    }
}

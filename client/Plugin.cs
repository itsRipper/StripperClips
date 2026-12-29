using System.IO;
using BepInEx;
using StripperClips.Framework;

namespace StripperClips;

[BepInPlugin("itsripper.stripperclips", "StripperClips", "2.0.0")]
[BepInDependency("com.sptushonka.core")]
public sealed class Plugin : ModPlugin
{
    protected override void Configure()
    {
        var prefer = Config.Bind("Reload", "PreferClips", true, "Prefer stripper clips when reloading. Disable to retain native reload priority.");
        ReloadPatches.PreferClips = () => prefer.Value;
        var trace = Config.Bind("Debug", "TransitionTrace", false, "Log FND_CLIP_TRANSITION lines (rendered weapon pose around the start and end of a reload).");
        WeaponClipAction.Trace = line => { if (trace.Value) Log.LogInfo(line); };
        var stanagTrace = Config.Bind("Debug", "StanagTrace", false, "Log STANAG magazine-loading phases.");
        Stanag.MagazinePresentation.Trace = () => stanagTrace.Value;
        StripperReload.Log = Log;
        StripperReload.ClipsFolder = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location)!, "clips");
        WeaponClipAction.Install();
        ReloadPatches.Install();
        Stanag.MagazineLoad.Install();
        Features.Add(new Session());
    }

    // End the raid scope before unloading the clip packages.
    protected override void OnShutdown()
    {
        base.OnShutdown();
        Stanag.MagazineLoad.EndRaid();
        StripperReload.Unload();
    }

    protected override void OnStarted() => FikaRuntime.TryStart(Log);

    private sealed class Session : IRaidFeature, IRaidTick
    {
        public void Tick(float deltaTime) => FikaRuntime.Tick?.Invoke();

        public void OnRaidStart(RaidScope raid)
        {
            StripperReload.LocalPlayer = raid.MainPlayer;
            raid.OnEnd(() =>
            {
                WeaponClipAction.Active?.Stop("raid_end");
                Stanag.MagazineLoad.EndRaid();
                StripperReload.Reset();
                StripperReload.LocalPlayer = null;
                Stanag.MagazineTransfer.EndRaid();
                FikaRuntime.EndRaid();
            });
        }
    }
}

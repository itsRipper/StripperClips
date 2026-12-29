using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace StripperClips.Framework;

public abstract class ModPlugin : BasePlugin
{
    protected FeatureHost Features { get; private set; } = null!;

    protected ModDriver Driver { get; private set; } = null!;

    protected virtual string SupportedBuild => SupportedGame.VerifiedBuild;

    protected abstract void Configure();

    // Runs once every plugin has loaded.
    protected virtual void OnStarted() { }

    protected virtual void OnShutdown() => Features.Shutdown();

    public sealed override void Load()
    {
        if (!SupportedGame.Check(Log, SupportedBuild)) return;
        var metadata = MetadataHelper.GetMetadata(this);
        Features = new FeatureHost(Log);
        Driver = AddComponent<ModDriver>();
        try { Configure(); }
        finally { ModulePatch.Summarise(metadata.Name); }
        // Only now: a mod whose Configure failed must not run half configured.
        Driver.Plugin = this;
        Log.LogInfo(TraceLine.Format("FND_PLUGIN_READY", ("guid", metadata.GUID), ("version", metadata.Version)));
    }

    internal void Tick(float deltaTime) => Features.Update(deltaTime);

    internal void Started() => OnStarted();

    internal void Shutdown() => OnShutdown();
}

// BasePlugin is not a component on IL2CPP and gets no Unity messages.
public sealed class ModDriver : MonoBehaviour
{
    internal ModPlugin? Plugin;

    public ModDriver(IntPtr pointer) : base(pointer) { }

    private void Start() => Plugin?.Started();

    private void Update() => Plugin?.Tick(Time.deltaTime);

    private void OnDestroy() => Plugin?.Shutdown();
}

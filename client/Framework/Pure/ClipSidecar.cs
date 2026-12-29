using System;
using System.IO;
using System.Text.Json;

namespace StripperClips.Framework;

public sealed class ClipSidecar
{
    public string format = "", name = "", bundle = "", asset = "", source = "", sha256 = "";
    public float fps, length;
    public int frames;
    public string[] paths = Array.Empty<string>();
    public Event[] events = Array.Empty<Event>();
    public Prop[] props = Array.Empty<Prop>();

    public sealed class Prop
    {
        public string id = "", slot = "", source = "";
        public float[] lp = { 0, 0, 0 }, lr = { 0, 0, 0, 1 }, ls = { 1, 1, 1 };
        public bool visible;
    }

    public sealed class Event
    {
        public float time;
        public string name = "", type = "", value = "";
        public bool native;
    }

    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true };

    public static ClipSidecar Parse(string json, string origin)
    {
        var sidecar = JsonSerializer.Deserialize<ClipSidecar>(json, Options) ?? throw new InvalidDataException("empty sidecar " + origin);
        if (sidecar.format != "foundation-clip-sidecar/1") throw new InvalidDataException("not a foundation clip sidecar: " + origin);
        return sidecar;
    }
}

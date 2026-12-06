using System;
using System.Collections.Generic;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;

namespace AnoMech.Windows.Learn;

// Learn Mode's large text, rasterised at its own size: scaling the default font up blurs it.
// Handles build on first use, so nothing is allocated unless Learn Mode draws.
internal static class LearnFonts
{
    private static readonly Dictionary<float, IFontHandle> handles = [];

    public static IDisposable Push(float scale)
    {
        if (!handles.TryGetValue(scale, out var handle))
            handles[scale] = handle = Plugin.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(e =>
                e.OnPreBuild(toolkit => toolkit.AddDalamudDefaultFont(UiBuilder.DefaultFontSizePx * scale)));
        return handle.Push();
    }

    public static void Dispose()
    {
        foreach (var handle in handles.Values) handle.Dispose();
        handles.Clear();
    }
}

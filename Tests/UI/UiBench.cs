using System.Diagnostics;
using System.Reflection;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Lumina;
using MarketVoyager;

internal sealed class InstalledPlugin(string name, bool loaded = true) : IExposedPlugin
{
    public string Name => name;
    public string InternalName => name;
    public bool IsLoaded => loaded;
    public bool IsOutdated => false;
    public bool IsTesting => false;
    public bool IsOrphaned => false;
    public bool IsDecommissioned => false;
    public bool IsBanned => false;
    public bool IsDev => false;
    public bool IsThirdParty => true;
    public Dalamud.Plugin.Internal.Types.Manifest.ILocalPluginManifest Manifest => throw new NotSupportedException();
    public Version Version => new(1, 0);
    public bool HasMainUi => false;
    public bool HasConfigUi => false;
    public void OpenMainUi() => throw new NotSupportedException();
    public void OpenConfigUi() => throw new NotSupportedException();
}

internal static class UiBench
{
    public static void Run(Plugin plugin, GameData game)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var update = typeof(Plugin).GetMethod("Update", flags)!.CreateDelegate<Action<IFramework>>(plugin);
        var draw = typeof(Plugin).GetMethod("Draw", flags)!.CreateDelegate<Action>(plugin);
        var query = typeof(Plugin).GetField("registeredQuery", flags)!;
        var list = Dummy.Config.Lists[0];
        list.Items = game.GetExcelSheet<Lumina.Excel.Sheets.Item>()!.Where(x => x.ItemSearchCategory.RowId != 0)
            .Take(1000).Select(x => new BuyRule { ItemId = x.RowId }).ToList();
        Dummy.Installed = [.. Enumerable.Range(1, 98).Select(i => new InstalledPlugin($"Fixture{i}")),
            new InstalledPlugin("Lifestream"), new InstalledPlugin("vnavmesh")];
        void Frame() { ImGui.NewFrame(); draw(); ImGui.Render(); }
        Console.WriteLine($"Version {typeof(Plugin).Assembly.GetName().Version}, .NET {Environment.Version}, {list.Items.Count} rules");
        Measure("Idle update", 500000, () => update(null!), false);
        Measure("Registered", 400, Frame);
        query.SetValue(plugin, "missing-query-987654");
        Measure("No matches", 400, Frame);
        query.SetValue(plugin, "ア");
        Measure("Filtered", 400, Frame);
    }

    private static void Measure(string label, int n, Action run, bool rendered = true)
    {
        for (int i = 0; i < n / 2; i++) run();
        var times = new double[9];
        var startReads = Dummy.PluginReads;
        var saves = Dummy.Saves;
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        for (int pass = 0; pass < times.Length; pass++)
        {
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < n; i++) run();
            times[pass] = Stopwatch.GetElapsedTime(start).TotalNanoseconds / n;
        }
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        Array.Sort(times);
        Console.WriteLine($"{label}: {times[4]:F1} ns/op, {bytes / (9.0 * n):F1} B/op, " +
            $"plugin reads {Dummy.PluginReads - startReads}/{9*n}, writes {Dummy.Saves - saves}, vertices {(rendered ? ImGui.GetDrawData().TotalVtxCount : 0)}");
    }
}

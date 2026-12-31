using System.Reflection;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using MarketVoyager;

internal static unsafe class CommandChecks
{
    private static string? copied;
    private static int writes;

    [UnmanagedCallersOnly]
    private static void Copy(nint _, byte* value)
    {
        copied = Marshal.PtrToStringUTF8((nint)value);
        writes++;
    }

    [UnmanagedCallersOnly]
    private static byte* Empty(nint _) => null;

    public static void Run(Plugin plugin, Action frame, Action<bool, string> check, string[] languages, Action<string> render)
    {
        var io = ImGui.GetIO();
        io.SetClipboardTextFn = (delegate* unmanaged<nint, byte*, void>)&Copy;
        io.GetClipboardTextFn = (delegate* unmanaged<nint, byte*>)&Empty;
        const string root = "/marketvoyager";
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var open = typeof(Plugin).GetField("open", flags)!;
        var runner = typeof(Plugin).GetField("runner", flags)!.GetValue(plugin)!;
        var state = runner.GetType().GetProperty("State")!;
        var command = Dummy.Commands.Single();
        check(command.Key == root && !(bool)open.GetValue(plugin)!, "Only the advertised command is registered");
        command.Value.Handler(root, "");
        check((bool)open.GetValue(plugin)!, "The root command opens the window");
        state.SetValue(runner, Enum.Parse(state.PropertyType, "Search"));
        int saves = Dummy.Saves;
        void Click(float x, float y)
        {
            io.AddMousePosEvent(x,y); frame();
            io.AddMouseButtonEvent(0,true); frame();
            io.AddMouseButtonEvent(0,false); frame(); frame();
        }
        string[] ids = ["Lists","Settings","PluginCommandReference","DependencyInfo","LanguageSettings","Support"];
        string[] titles = ["コマンド","Commands","Befehle","Commandes","명령어","命令","指令"];
        uint commandId = 0;
        for (int lang = 0; lang < languages.Length; lang++)
        {
            string code = languages[lang];
            Dummy.Config.Language = code;
            frame(); frame();
            var bar = ImGui.GetCurrentContext().TabBars.Buf[0];
            check(bar.Tabs.Size == ids.Length, "Six tabs " + code);
            for (int index = 0; index < ids.Length; index++)
            {
                var tab = bar.Tabs[index];
                string label = Marshal.PtrToStringUTF8((nint)(bar.TabsNames.Buf.Data + tab.NameOffset))!;
                check(label.EndsWith("###" + ids[index], StringComparison.Ordinal), "Unexpected tab " + label);
                if (index == 2) check(label == titles[lang] + "###PluginCommandReference", "Translated command title " + code);
            }
            var reference = bar.Tabs[2];
            if (lang == 0)
            {
                commandId = reference.ID;
                Click(bar.BarRect.Min.X + reference.Offset + reference.Width / 2, (bar.BarRect.Min.Y + bar.BarRect.Max.Y) / 2);
            }
            io.AddMousePosEvent(0,0); frame(); frame();
            check(ImGui.GetCurrentContext().TabBars.Buf[0].SelectedTabId == commandId, "Commands active " + code);
            render(code);
            var tables = ImGui.GetCurrentContext().Tables.Buf;
            int found = 0;
            for (int i = 0; i < tables.Size; i++)
            {
                var table = tables[i];
                if (table.LastFrameActive != ImGui.GetFrameCount() || table.ColumnsCount != 4 || table.CurrentRow != 2) continue;
                found++;
                float x = table.Columns.Data[3].WorkMinX + 10, y = (table.RowPosY1 + table.RowPosY2) / 2;
                int before = writes;
                Click(x, y - (table.RowPosY2 - table.RowPosY1));
                check(copied == root && writes == before + 1, "Root copy " + code);
                Click(x, y);
                check(copied == root + " stop" && writes == before + 2, "Subcommand copy " + code);
            }
            check(found == 1, "One command table with one subcommand level " + code);
            check(state.GetValue(runner)!.ToString()=="Search" && Dummy.Saves == saves, "Copy never stops the run or writes settings");
        }
        command.Value.Handler(root,"stop");
        check(state.GetValue(runner)!.ToString()=="Stopped", "The registered stop branch stops the run");
    }
}

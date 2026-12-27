using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using ECommons.Reflection;
using ICE.IPC;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ICE.Ui.MainUi.HelpFolder
{
    internal class helpSelect_Required
    {
        public static void Draw()
        {
            ImGui.TextWrapped("请按所需功能安装下列插件。缺少对应插件时，相关功能将无法正常使用。");

            ImGui.Separator();
            ImGuiEx.IconWithText(FontAwesomeIcon.Hammer, "制作");
            HasPlugin("https://love.puni.sh/ment.json", "Artisan");

            ImGui.Separator();
            ImGuiEx.IconWithText(FontAwesomeIcon.Feather, "采集");
            ImGui.Text("大地使者（园艺工、采矿工、捕鱼人）");
            MovementPlugins();
            ImGui.Dummy(new Vector2(0, 10));
            ImGui.Text("仅限捕鱼人");
            HasPlugin("https://love.puni.sh/ment.json", "AutoHook");

            ImGui.Separator();
            ImGuiEx.IconWithText(FontAwesomeIcon.Running, "基地活动自动化");
            MovementPlugins();

            ImGui.Separator();
            ImGui.TextWrapped("练级时推荐安装此可选插件。练级模式下会自动从兵装库和背包中选择并更换装备。");
            ImGuiEx.IconWithText(FontAwesomeIcon.Leaf, "Stylist");
            HasPlugin("https://raw.githubusercontent.com/NightmareXIV/MyDalamudPlugins/main/pluginmaster.json", "Stylist");
        }

        // Only one of these is needed. MappingTheRealm is used when both are there
        private static void MovementPlugins()
        {
            ImGui.TextWrapped("MappingTheRealm 负责移动；当它不可用时由 vnavmesh 作为备用，因此两者至少安装一个。");
            HasPlugin(MappingTheRealmIPC.Repo, MappingTheRealmIPC.Name);
            HasPlugin(NavmeshIPC.Repo, NavmeshIPC.Name);
        }

        public static void HasPlugin(string repo, string pluginName)
        {
            bool isInstalled = DalamudReflector.HasRepo($"{repo}");
            if (isInstalled)
            {
                FontAwesome.Print(EColor.Green, FontAwesome.Check);
                ImGui.SameLine();
                ImGui.Text($"已添加 {pluginName} 仓库");
            }
            else
            {
                FontAwesome.Print(EColor.Red, FontAwesome.Cross);
                ImGui.SameLine();
                if (ImGui.Button($"添加 {pluginName} 仓库"))
                {
                    DalamudReflector.AddRepo(repo, true);
                    DalamudReflector.SaveDalamudConfig();
                }
            }

            bool hasPlugin = Utils.HasPlugin($"{pluginName}");

            if (hasPlugin)
            {
                FontAwesome.Print(EColor.Green, FontAwesome.Check);
                ImGui.SameLine();
                ImGui.Text($"已安装 {pluginName}");
            }
            else
            {
                FontAwesome.Print(EColor.Red, FontAwesome.Cross);
                ImGui.SameLine();
                using (ImRaii.Disabled(installingPlugin))
                {
                    if (ImGui.Button($"安装 {pluginName}"))
                    {
                        _ = InstallPlugin(repo, pluginName);
                    }
                }
            }
        }

        private static bool installingPlugin = false;
        private static async Task InstallPlugin(string repo, string pluginName)
        {
            if (installingPlugin) return; // Already installing

            installingPlugin = true;
            try
            {
                await DalamudReflector.AddPlugin(repo, pluginName);
                DalamudReflector.SaveDalamudConfig();
            }
            finally
            {
                installingPlugin = false;
            }
        }
    }
}

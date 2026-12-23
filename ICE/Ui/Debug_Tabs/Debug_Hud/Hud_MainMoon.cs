using static ECommons.UIHelpers.AddonMasterImplementations.AddonMaster;

namespace ICE.Ui.Debug_Tabs.Debug_Hud
{
    internal class Hud_MainMoon
    {
        public static void Draw()
        {
            if (GenericHelpers.TryGetAddonMaster<WKSHud>("WKSHud", out var HudAddon))
            {
                if (ImGui.Button("任务"))
                {
                    HudAddon.Mission();
                }

                ImGui.SameLine();

                if (ImGui.Button("机甲行动"))
                {
                    HudAddon.Mech();
                }

                ImGui.SameLine();

                if (ImGui.Button("探索成果"))
                {
                    HudAddon.Steller();
                }

                ImGui.SameLine();

                if (ImGui.Button("基础设施"))
                {
                    HudAddon.Infrastructor();
                }

                ImGui.SameLine();

                if (ImGui.Button("研究任务"))
                {
                    HudAddon.Research();
                }

                ImGui.SameLine();

                if (ImGui.Button("宇宙探索职业进度"))
                {
                    HudAddon.ClassTracker();
                }
            }
            else
            {
                ImGui.Text("正在等待\"WKSHud\"显示");
            }
        }
    }
}

using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility.Raii;
using ECommons.GameHelpers;
using ICE.Ui.MainUi;
using ICE.Ui.MainUi.HelpFolder;
using ICE.Ui.MainUi.ModeSelect_Modes;
using ICE.Ui.MainUi.Settings;
using ICE.Ui.MainUi.Settings.Settings_Misc;
using ICE.Ui.MainUi.Settings.Settings_Table;
using System.Collections.Generic;
using System.Reflection;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ToolTip;

namespace ICE.Ui
{
    internal class MainWindow : Window
    {
        public MainWindow() :
#if DEBUG
        base($"Ice 的宇宙探索 {P.GetType().Assembly.GetName().Version} [调试版] ###ICEMainWindow2")
#else
        base($"Ice 的宇宙探索 {P.GetType().Assembly.GetName().Version} ###ICEMainWindow2")
#endif
        {
            Flags = ImGuiWindowFlags.NoScrollbar;
            SizeConstraints = new()
            {
                MinimumSize = new Vector2(500, 500),
                MaximumSize = new Vector2(4000, 4000),
            };
            TitleBarButtons.Add(new() { ShowTooltip = () => ImGui.SetTooltip("♥ Ko-fi（请我喝杯冰咖啡）"), Icon = FontAwesomeIcon.Heart, IconOffset = new(1, 1), Click = _ => GenericHelpers.ShellStart("https://ko-fi.com/ice643269") });

            P.windowSystem.AddWindow(this);

            AllowPinning = true;
            AllowClickthrough = true;
        }

        public void Dispose()
        {
            P.windowSystem.RemoveWindow(this);
        }

        public override void Draw()
        {
            using var style = ImRaii.PushStyle(ImGuiStyleVar.ChildRounding, 10).Push(ImGuiStyleVar.ChildBorderSize, 1);

            SelectableSidebar.Draw();

            ImGui.SameLine(0, 5);

            var windowSizeRemaining = ImGui.GetContentRegionAvail();
            using (var mainBody = ImRaii.Child("mainBody_WindowV3", windowSizeRemaining, true))
            {
                if (!mainBody.Success) return;
                MainBody();
            }
        }

        private static readonly Dictionary<WindowSelection, Action> SelectedView = new()
        {
            // Cosmic Helper
            [WindowSelection.MissionSetup] = () =>  Mission_Setup.Draw(),
            [WindowSelection.CosmicAgenda] = () => Cosmic_Agenda.Draw(),
            [WindowSelection.ExpeditionLogs] = () => Expedition_Log.Draw(),

            // Settings
            [WindowSelection.StopWhen] = () => StopWhen.Draw(),
            [WindowSelection.GatheringProfiles] = () => GatherSettings.Draw(),
            [WindowSelection.MissionPriority] = () => Priority_Settings.Draw(),
            [WindowSelection.CharacterSettings] = () => Character_Settings.Draw(),
            [WindowSelection.MiscSettings] = () => SettingsUi.Draw(),
            [WindowSelection.TravelSettings] = () => TravelSettings.Draw(),

            // Hub Activities
            [WindowSelection.CreditShopping] = () => Shop_Credits.Draw(),
            [WindowSelection.GambaShopping] = () => GambaWheel.Draw(),
            [WindowSelection.DroneShopping] = () => Shop_Dronebit.Draw(),
            [WindowSelection.MountShopping] = () => Shop_Tokens.Draw(),

            // Help Section
            [WindowSelection.Plugin_Install] = () => helpSelect_Required.Draw(),
            [WindowSelection.Plugin_Logs] = () => helpSelect_Logs.Draw_Helper(),
            [WindowSelection.Plugin_Tips] = () => helpSelect_Tips.Draw(),
        };

        private static void MainBody()
        {
            var selectedWindow = C.SelectedTab;

            if (SelectedView.TryGetValue(selectedWindow, out var drawAction))
            {
                drawAction();
            }
            else
            {
                ImGui.Text("嘿嘿");
            }
        }

        public static void ModeSelection()
        {
            bool standard = C.SelectedMode == ModeSelect.Standard;
            bool relicMode = C.SelectedMode == ModeSelect.RelicMode;
            bool xpLeveling = C.SelectedMode == ModeSelect.LevelMode;
            bool goldMode = C.SelectedMode == ModeSelect.MissionGoldMode;
            bool agendaMode = C.SelectedMode == ModeSelect.AgendaMode;

            ImGui.Text("选择模式");
            ImGui.Separator();

            if (ImGui.RadioButton("标准", standard))
            {
                C.SelectedMode = ModeSelect.Standard;
                C.Save();
            }
            ImGuiEx.HelpMarker(HelpInfoText(ModeSelect.Standard));
            if (ImGui.RadioButton("工具强化", relicMode))
            {
                C.SelectedMode = ModeSelect.RelicMode;
                C.Save();
            }
            ImGuiEx.HelpMarker(HelpInfoText(ModeSelect.RelicMode));

            if (ImGui.RadioButton("练级", xpLeveling))
            {
                C.SelectedMode = ModeSelect.LevelMode;
                C.Save();
            }
            ImGuiEx.HelpMarker(HelpInfoText(ModeSelect.LevelMode));
            if (ImGui.RadioButton("补齐金星", goldMode))
            {
                C.SelectedMode = ModeSelect.MissionGoldMode;
                C.Save();
            }
            ImGuiEx.HelpMarker(HelpInfoText(ModeSelect.MissionGoldMode));
            if (ImGui.RadioButton("日程模式", agendaMode))
            {
                C.SelectedMode = ModeSelect.AgendaMode;
                C.Save();
            }
            ImGuiEx.HelpMarker(HelpInfoText(ModeSelect.AgendaMode));
        }
        public static string HelpInfoText(ModeSelect mode)
        {
            return mode switch
            {
                ModeSelect.Standard =>
                    "标准模式 \n" +
                    "-> 自行选择要反复执行的任务。默认优先级如下：\n" +
                    "-> 紧急 -> 临时 [连续/限时/天气] -> 基础 [A->D] -> 熟练（若有）\n" +
                    "-> 勾选想执行的任务后即可开始。\n" +
                    "-> 如需调整顺序，请前往设置 -> 任务优先级。",
                ModeSelect.LevelMode =>
                    "练级模式\n" +
                    "-> 根据当前职业的等级段，自动选择适合练级的任务。\n" +
                    "-> 这些任务由作者根据完成耗时挑选。\n" +
                    "-> 制作职业优先选择所需作业量最少的任务。" +
                    "-> 采集职业优先选择操作简单、所需技能少的任务。\n" +
                    "**此模式会临时自动调整相关设置**",
                ModeSelect.RelicMode =>
                    "工具强化模式\n" +
                    "-> 自动选择适合强化宇宙工具的任务。\n" +
                    "-> 根据下一阶段需要的研究数据计算各任务的优先级。\n" +
                    "-> 如只想执行指定任务，请启用相应选项并勾选任务。",
                ModeSelect.AgendaMode =>
                    "按顺序执行多项目标。例如依次强化所有职业的宇宙工具。\n" +
                    "也可以先强化裁衣匠的工具 -> 用园艺工刷技巧点 -> 用锻铁匠刷信用点。\n" +
                    "适合想\"按这个顺序执行\"的情况。\n" +
                    "注意：请勿长时间无人值守。其他玩家可能注意到你的行为，账号被封禁的风险由你自行承担。",
                ModeSelect.MissionGoldMode =>
                    "补齐金星模式\n" +
                    "-> 仅自动选择尚未获得金星评级的任务。\n" +
                    "-> 若为连续任务，会先完成必要的前置任务，必要时也会执行后续任务。\n" +
                    "-> 没有可刷新的任务时，会反复切换选项卡，等待临时或紧急任务出现。\n" +
                    "**如已启用跨职业临时任务或紧急任务，此模式也会遵循相应设置。",
                _ => "???? 缺少模式说明，请向作者反馈。"
            };
        }
    }
}

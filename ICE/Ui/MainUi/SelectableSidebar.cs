using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using ECommons.GameHelpers;
using ICE.Ui.MainUi.ModeSelect_Modes;
using ICE.Ui.MainUi.ModeSelect_Modes.CosmicTable;
using ICE.Utilities;
using ICE.Utilities.Cosmic_Helper;
using ICE.Utilities.ImGuiTools;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TerraFX.Interop.Windows;

namespace ICE.Ui.MainUi
{
    internal class SelectableSidebar
    {
        public static void Draw()
        {
            var scale = ImGuiHelpers.GlobalScale;
            int baseSize = 200;
            var scaledWidth = baseSize * scale;
            var height = ImGui.GetContentRegionAvail().Y;

            using (var MainUi_Sidebar = ImRaii.Child("MainUi_Sidebar", new Vector2(scaledWidth, height), true))
            {
                PluginIcon();

                // this is here to be running globally while window is loaded vs only while expanded
                bool autoSelectMoon = C.AutoSelectMoon;
                AutoSelectMoonUpdate(autoSelectMoon);

                bool autoSelectedJob = C.AutoPickCurrentJob;
                AutoSelectClass(autoSelectedJob);

                if (ImGui_Ice.Sidebar_CollaspableHeader("宇宙探索助手", SidebarTabs.CosmicHelper, icon: FontAwesomeIcon.ListAlt))
                {
                    ImGui_Ice.DrawSelectable_Icon(FontAwesomeIcon.List, "任务设置", WindowSelection.MissionSetup);
                    ImGui_Ice.DrawSelectable_Icon(FontAwesomeIcon.ClipboardList, "探索日程", WindowSelection.CosmicAgenda);
                    ImGui_Ice.DrawSelectable_Icon(FontAwesomeIcon.Trophy, "探索记录", WindowSelection.ExpeditionLogs);
                }
                if (ImGui_Ice.Sidebar_CollaspableHeader("选择星球", SidebarTabs.PlanetSelection, FontAwesomeIcon.Moon))
                {
                    if (ImGui_Ice.SliderButton("AutoSelectMoon", "自动跟随", ref autoSelectMoon))
                    {
                        C.AutoSelectMoon = autoSelectMoon;
                        C.Save();
                    }
                    ImGui.PushFont(UiBuilder.IconFont);
                    var infoIconWidth = ImGui.CalcTextSize(FontAwesomeIcon.InfoCircle.ToIconString()).X;
                    ImGui.PopFont();
                    ImGui.SameLine(ImGui.GetContentRegionAvail().X + ImGui.GetCursorPosX() - infoIconWidth);
                    ImGui.PushFont(UiBuilder.IconFont);
                    ImGui.TextDisabled(FontAwesomeIcon.InfoCircle.ToIconString());
                    ImGui.PopFont();
                    if (ImGui.IsItemHovered())
                    {
                        ImGui.BeginTooltip();
                        ImGui.Text("筛选任务列表和悬浮窗中\n显示的星球。");
                        ImGui.EndTooltip();
                    }
                    ImGui.Dummy(new(0, 3));

                    float iconSize = 26 * scale;
                    float iconSpacing = 4;
                    float leftOffset = 10f; // Simple offset from the current position

                    ImGui.SetCursorPosX(ImGui.GetCursorPosX() + leftOffset);

                    // Moon list driven by CosmicMoonRegistry — add a moon there instead of copying IDs here
                    for (int i = 0; i < CosmicMoonRegistry.All.Length; i++)
                    {
                        if (i > 0) ImGui.SameLine(0, iconSpacing);

                        var moon = CosmicMoonRegistry.All[i];
                        bool isEnabled = C.ItemFilter.HasFlag(moon.PlanetFilter);
                        var texture = Svc.Texture.GetFromManifestResource(Assembly.GetExecutingAssembly(), moon.IconResource).GetWrapOrEmpty();

                        if (ImGui_Ice.DrawStyledImageButton(texture, new Vector2(iconSize, iconSize), isEnabled))
                        {
                            C.ItemFilter = isEnabled
                                ? C.ItemFilter & ~moon.PlanetFilter  // was on → turn off 
                                : C.ItemFilter | moon.PlanetFilter;  // was off → turn on
                            C.AutoSelectMoon = false;
                            if (Mission_Setup.MissionTable != null)
                                Mission_Setup.MissionTable.SetFilterDirty();

                            C.Save();
                        }

                        if (ImGui.IsItemHovered())
                        {
                            ImGui.SetTooltip(moon.DisplayName);
                        }
                    }
                }
                if (ImGui_Ice.Sidebar_CollaspableHeader("基地活动", SidebarTabs.HubActivites, icon: FontAwesomeIcon.Home))
                {
                    ImGui_Ice.DrawSelectable_Image(65112, "信用点兑换", WindowSelection.CreditShopping);
                    ImGui_Ice.DrawSelectable_Image(65127, "宇宙好运道", WindowSelection.GambaShopping);

                    if (ShowDronebitSettings())
                        ImGui_Ice.DrawSelectable_Image(65138, "无人机设置", WindowSelection.DroneShopping);

                    ImGui_Ice.DrawSelectable_Image(26176, "坐骑兑换", WindowSelection.MountShopping);
                }
                if (ImGui_Ice.Sidebar_CollaspableHeader("设置", SidebarTabs.Settings, icon: FontAwesomeIcon.Cog))
                {
                    ImGui_Ice.DrawSelectable_Icon(FontAwesomeIcon.Stop, "停止条件...", WindowSelection.StopWhen);
                    ImGui_Ice.DrawSelectable_Icon(FontAwesomeIcon.Leaf, "采集配置", WindowSelection.GatheringProfiles);
                    ImGui_Ice.DrawSelectable_Icon(FontAwesomeIcon.SortAmountUp, "任务优先级", WindowSelection.MissionPriority);
                    ImGui_Ice.DrawSelectable_Icon(FontAwesomeIcon.Route, "移动与寻路", WindowSelection.TravelSettings);
                    ImGui_Ice.DrawSelectable_Icon(FontAwesomeIcon.PersonBurst, "角色设置", WindowSelection.CharacterSettings);
                    ImGui_Ice.DrawSelectable_Icon(FontAwesomeIcon.UserCog, "其他设置", WindowSelection.MiscSettings);
                }

                var currentClass = C.SelectedJob;
                var currentJob = (uint)Player.Job;
                if (CosmicHelper.ClassInfoDict.TryGetValue((uint)Player.Job, out var jobClass))
                {
                    if (currentClass != currentJob)
                    {
                        C.SelectedJob = currentJob;
                        C.SaveDebounced();
                    }
                }


                var classIcon = ImGui_Ice.GetGreyscaleJob(currentClass);
                if (ImGui_Ice.Sidebar_CollaspableHeader("选择职业", SidebarTabs.ClassSelection, imageTexture: classIcon))
                {
                    int itemsPerRow = 4;
                    int currentItem = 0;

                    float iconSize = 26 * scale;
                    float iconSpacing = 4;
                    float leftOffset = 10f; // Simple offset from the current position

                    if (ImGui_Ice.SliderButton("AutoSelectJob", "跟随当前职业", ref autoSelectedJob))
                    {
                        C.AutoPickCurrentJob = autoSelectedJob;
                        C.Save();
                    }

                    ImGui.Dummy(new(0, 3));

                    for (uint i = 8; i < 19; ++i)
                    {
                        // Set cursor position at start of each new row
                        if (currentItem % itemsPerRow == 0)
                            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + leftOffset);

                        ImGui_Ice.DrawJobButtons(i, CosmicHelper.ClassInfoDict[i]);

                        currentItem++;

                        if (currentItem % itemsPerRow != 0 && i != 18)
                            ImGui.SameLine(0, iconSpacing);
                    }
                }
                if (ImGui_Ice.Sidebar_CollaspableHeader("当前工具研究进度", SidebarTabs.ExpInfo, FontAwesomeIcon.ArrowUpRightDots))
                {
                    ImGui_Ice.Draw_ExpTable(currentClass);
                }
                if (ImGui_Ice.Sidebar_CollaspableHeader("帮助", SidebarTabs.HelpInfo, FontAwesomeIcon.QuestionCircle))
                {
                 // ImGui_Ice.DrawSelectable_Icon(FontAwesomeIcon.HandHoldingHand, "Plugin Tips", WindowSelection.Plugin_Tips);
                    ImGui_Ice.DrawSelectable_Icon(FontAwesomeIcon.QuestionCircle, "插件要求", WindowSelection.Plugin_Install);
                    ImGui_Ice.DrawSelectable_Icon(FontAwesomeIcon.Book, "插件日志", WindowSelection.Plugin_Logs);
                    if (ImGuiEx.IconButtonWithText(FontAwesomeIcon.Toolbox, "刷新职业信息", size: new(ImGui.GetContentRegionAvail().X, 30)))
                    {
                        CosmicHelper.Task_UpdateRelicMissionInfo();
                    }
                }
#if DEBUG

#endif
            }
        }
        private static bool ShowDronebitSettings()
        {
            if (!PlayerHelper.IsInCosmicZone())
                return true;

            return CosmicMoonRegistry.TryGetMoon((uint)Svc.ClientState.TerritoryType, out var moon)
                && moon.HasCosmodrome;
        }

        private static void PluginIcon()
        {
            string PluginIcon = "ICE.Resources.Icon.png";

            // Image/Icon of the plugin
            var pluginIcon = Svc.Texture.GetFromManifestResource(Assembly.GetExecutingAssembly(), PluginIcon).GetWrapOrEmpty();

            if (pluginIcon != null)
            {
                // Getting the image size via the texture wrap (using the * after to manipulate the size cause, she big)
                Vector2 imageSize = new Vector2(pluginIcon.Width, pluginIcon.Height) * 0.35f;

                // Calculate the offset/centering here
                float sidebarWidth = ImGui.GetContentRegionAvail().X;
                float offsetX = (sidebarWidth - imageSize.X) / 2.0f;

                // Center and drawing the image now
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + offsetX);
                ImGui.Image(pluginIcon.Handle, imageSize);
                if (ImGui.IsItemHovered())
                {
                    if (Window_ExternalDetails.jokeId == -1)
                    {
                        var random = new Random();
                        Window_ExternalDetails.jokeId = random.Next(0, Window_ExternalDetails.JokeList.Count);
                    }
                    ImGui.SetTooltip(Window_ExternalDetails.JokeList[Window_ExternalDetails.jokeId]);
                }
                else
                {
                    Window_ExternalDetails.jokeId = -1;
                }

                // Add spacing after image
                ImGui.Dummy(new Vector2(0, 10));
                ImGui.Separator();
                ImGui.Dummy(new Vector2(0, 10));
            }
        }
        public static void AutoSelectMoonUpdate(bool autoSelectMoon)
        {
            if (!autoSelectMoon) return;

            // When you land on a hub, auto-select only that moon in the mission filter
            var moonFlags = CosmicMoonRegistry.All
                .Select(m => ((Func<bool>)(() => Player.Territory.RowId == m.TerritoryId), m.PlanetFilter))
                .ToArray();

            var planetFlags = CosmicMoonRegistry.All.Aggregate(ItemFilter.NoItems, (flags, m) => flags | m.PlanetFilter);

            foreach (var (IsInZone, Flag) in moonFlags)
            {
                if (!IsInZone()) continue;

                var desired = (C.ItemFilter & ~planetFlags) | Flag;
                if (C.ItemFilter != desired)
                {
                    C.ItemFilter = desired;
                    if (Mission_Setup.MissionTable != null)
                        Mission_Setup.MissionTable.SetFilterDirty();
                    C.SaveDebounced();
                }
                return;
            }
        }
        public static void AutoSelectClass(bool autoSelectClass)
        {
            var jobId = (uint)Player.Job;

            if (!autoSelectClass) return;
            if (!CosmicHelper.ClassInfoDict.TryGetValue(jobId, out var jobClass)) return;

            var currentFlag = jobClass.JobFlag;

            // Check if any flags other than the current job are active
            bool needsUpdated = (C.JobFilter & ~currentFlag) != JobFilter.None
                             || (C.JobFilter & currentFlag) == JobFilter.None;

            if (needsUpdated)
            {
                C.JobFilter = currentFlag;
                C.Save();
                if (Mission_Setup.MissionTable != null)
                    Mission_Setup.MissionTable.SetFilterDirty();
            }
        }
    }
}

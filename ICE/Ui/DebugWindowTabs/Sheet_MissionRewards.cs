using Lumina.Excel.Sheets;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace ICE.Ui.DebugWindowTabs
{
    internal class Sheet_MissionRewards
    {
        public static void Draw()
        {
            List<uint> SheetMissionIds = new() { 1, 22, 566, 625 };

            ImGuiTableFlags tableFlags = ImGuiTableFlags.RowBg |
                            ImGuiTableFlags.Borders |
                            ImGuiTableFlags.Reorderable |
                            ImGuiTableFlags.Hideable |
                            ImGuiTableFlags.SizingFixedFit;

            if (ImGui.BeginTable("Mission Reward Sheet", 18, tableFlags))
            {
                // Setup columns - these names won't be directly visible
                ImGui.TableSetupColumn("任务 ID");
                ImGui.TableSetupColumn("列 0");
                ImGui.TableSetupColumn("列 1");
                ImGui.TableSetupColumn("列 2");
                ImGui.TableSetupColumn("列 3");
                ImGui.TableSetupColumn("列 4");
                ImGui.TableSetupColumn("列 5");
                ImGui.TableSetupColumn("列 6");
                ImGui.TableSetupColumn("列 7");
                ImGui.TableSetupColumn("列 8");
                ImGui.TableSetupColumn("列 9");
                ImGui.TableSetupColumn("列 10");
                ImGui.TableSetupColumn("列 11");
                ImGui.TableSetupColumn("列 12");
                ImGui.TableSetupColumn("列 13");
                ImGui.TableSetupColumn("列 14");
                ImGui.TableSetupColumn("列 15");
                ImGui.TableSetupColumn("列 16");
                ImGui.TableSetupColumn("列 17");

                // Draw custom header row with tooltips
                ImGui.TableNextRow(ImGuiTableRowFlags.Headers);

                // Column 0: Mission ID
                ImGui.TableSetColumnIndex(0);
                ImGui.TableHeader("任务 ID");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("行 ID");
                    ImGui.EndTooltip();
                }

                // Column 1
                ImGui.TableSetColumnIndex(1);
                ImGui.TableHeader("宇宙信用点");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知0");
                    ImGui.EndTooltip();
                }

                // Column 2
                ImGui.TableSetColumnIndex(2);
                ImGui.TableHeader("星球信用点");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知1");
                    ImGui.EndTooltip();
                }

                // Column 3
                ImGui.TableSetColumnIndex(3);
                ImGui.TableHeader("奖励 [0]");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知2");
                    ImGui.EndTooltip();
                }

                // Column 4
                ImGui.TableSetColumnIndex(4);
                ImGui.TableHeader("奖励 [1]");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知3");
                    ImGui.EndTooltip();
                }

                // Column 5
                ImGui.TableSetColumnIndex(5);
                ImGui.TableHeader("奖励 [2]");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知4");
                    ImGui.EndTooltip();
                }

                // Column 6
                ImGui.TableSetColumnIndex(6);
                ImGui.TableHeader("奖励数量");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知8");
                    ImGui.EndTooltip();
                }

                // Column 7
                ImGui.TableSetColumnIndex(7);
                ImGui.TableHeader("工具 [0]");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知9");
                    ImGui.EndTooltip();
                }

                // Column 8
                ImGui.TableSetColumnIndex(8);
                ImGui.TableHeader("工具 [1]");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知10");
                    ImGui.EndTooltip();
                }

                // Column 9
                ImGui.TableSetColumnIndex(9);
                ImGui.TableHeader("工具 [2]");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知11");
                    ImGui.EndTooltip();
                }

                // Column 10
                ImGui.TableSetColumnIndex(10);
                ImGui.TableHeader("数据类型 [0]");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知12");
                    ImGui.EndTooltip();
                }

                // Column 11
                ImGui.TableSetColumnIndex(11);
                ImGui.TableHeader("数据类型 [1]");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知13");
                    ImGui.EndTooltip();
                }

                // Column 12
                ImGui.TableSetColumnIndex(12);
                ImGui.TableHeader("数据类型 [2]");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知14");
                    ImGui.EndTooltip();
                }

                // Column 13
                ImGui.TableSetColumnIndex(13);
                ImGui.TableHeader("奖励物品 ID");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知15");
                    ImGui.EndTooltip();
                }

                // Column 14
                ImGui.TableSetColumnIndex(14);
                ImGui.TableHeader("经验倍率 [0]");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知16");
                    ImGui.EndTooltip();
                }

                // Column 15
                ImGui.TableSetColumnIndex(15);
                ImGui.TableHeader("经验倍率 [1]");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知17");
                    ImGui.EndTooltip();
                }

                // Column 16
                ImGui.TableSetColumnIndex(16);
                ImGui.TableHeader("经验倍率 [2]");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知18");
                    ImGui.EndTooltip();
                }

                // Column 17
                ImGui.TableSetColumnIndex(17);
                ImGui.TableHeader("? ? ?");
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.Text("未知19");
                    ImGui.EndTooltip();
                }

                foreach (var id in SheetMissionIds)
                {
                    if (Svc.Data.GetExcelSheet<WKSMissionReward>().TryGetRow(id, out var rewardSheet))
                    {
                        ImGui.TableNextRow();

                        ImGui.TableSetColumnIndex(0);
                        ImGui.Text($"{rewardSheet.RowId}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.CosmoCredits}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.PlanetCredits}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.ResearchReward[0]}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.ResearchReward[1]}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.ResearchReward[2]}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.ItemCount}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.Tool[0].Value.RowId}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.Tool[1].Value.RowId}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.Tool[2].Value.RowId}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.ResearchReward[0]}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.ResearchReward[1]}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.ResearchReward[2]}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.Item.RowId}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.ExpModifier[0]}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.ExpModifier[1]}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.ExpModifier[2]}");

                        ImGui.TableNextColumn();
                        ImGui.Text($"{rewardSheet.Unknown19}");
                    }
                }

                ImGui.EndTable();
            }
        }
    }
}

using ECommons.ExcelServices.TerritoryEnumeration;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using ICE.Utilities.Cosmic_Helper;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ICE.Ui.Debug_Tabs.Debug_Ui
{
    internal class Ui_IPCTesting
    {
        private static int Radius = 10;
        private static int XLoc = 0;
        private static int YLoc = 0;
        private static string PandoraFeature = "";
        private static int amount = 1000;

        private static string importString = new string('\0', 2048); // Pre-allocate buffer
        private static string SwapToPreset = string.Empty;
        private static uint missionId = 0;
        private static uint baitId = 0;
        private static bool baitSwapped = false;
        private static uint MMSAmount = 20;
        private static uint MMMaxUse = 1;
        private static bool tempMM = true;


        private static string SettingChange = "";
        private static bool SettingState = false;

        public static unsafe void Draw()
        {
            ImGui.Text($"Artisan 忙碌中？{P.Artisan.IsBusy()}");
            ImGui.Text($"{EzThrottler.GetRemainingTime("[Main Item(s)] Starting Main Craft")}");
            if (ImGui.Button("使用 Artisan 制作"))
            {
                P.Artisan.CraftItem(36026, 1);
            }

            ImGui.SetNextItemWidth(125);
            ImGui.InputInt("半径", ref Radius);
            ImGui.SetNextItemWidth(125);
            ImGui.InputInt("X 坐标", ref XLoc);
            ImGui.SetNextItemWidth(125);
            ImGui.InputInt("Y 坐标", ref YLoc);

            if (ImGui.Button($"测试半径"))
            {
                var agent = AgentMap.Instance();

                Utils.SetGatheringRing(agent->CurrentTerritoryId, XLoc, YLoc, Radius);
            }

            ImGui.Separator();
            ImGui.InputText("Pandora 功能", ref PandoraFeature);
            if (ImGui.Button("暂停功能"))
            {
                P.Pandora.PauseFeature(PandoraFeature, amount);
            }

            ImGui.Separator();
            ImGui.Text("AutoHook");
            ImGui.SetNextItemWidth(150);
            ImGui.InputText("预设字符串", ref importString, 2048);
            if (ImGui.Button("导入"))
            {
                P.AutoHook.ImportAndSelectPreset(importString);
                importString = string.Empty;
            }
            ImGui.SetNextItemWidth(150);
            ImGui.InputText("切换预设", ref SwapToPreset);
            if (ImGui.Button("切换"))
            {
                P.AutoHook.SetPreset(SwapToPreset);
            }
            if (ImGui.Button("临时应用"))
            {
                P.AutoHook.CreateAndSelectAnonymousPreset(importString);
            }
            ImGui.SetNextItemWidth(200);
            ImGui.InputUInt("选择要导入的任务", ref missionId);
            ImGui.InputUInt("钓饵 ID", ref baitId);
            if (ImGui.Button("切换钓饵"))
            {
                 SwapBait(baitId);
            }
            if (ImGui.Button("直接切换钓饵"))
            {
                if (CosmicHelper.CurrentBait() == 0)
                {
                    IceLogging.Debug("尚未装备该钓饵");
                }

                P.AutoHook.SwapBaitById(baitId);
            }
            if (ImGui.Button("简单测试"))
            {
                if (CosmicHelper.CurrentBait() == 0)
                {
                    IceLogging.Debug($"未装备钓饵");
                }
                else if (CosmicHelper.CurrentBait == null)
                {
                    IceLogging.Debug("钓饵为空，当前未执行任务");
                }
                else
                {
                    IceLogging.Debug($"当前钓饵：{CosmicHelper.CurrentBait}");
                }
            }

            if (ImGui.Button("启用 AutoHook"))
            {
                P.AutoHook.Ah_State(true);
            }
            if (ImGui.Button("停用 AutoHook"))
            {
                P.AutoHook.Ah_State(false);
            }

            ImGui.Separator();
            ImGui.Text($"ICE 运行中？ | {P.IceIpc.IsRunning()}");
            if (ImGui.Button("仅通过 IPC 执行任务"))
            {
                HashSet<uint> missionListIds = new() { 1, 3, 4, 7, 9, 11 };
                P.IceIpc.OnlyMissions(missionListIds);
            }
            if (ImGui.Button("切换到抽奖"))
            {
                SchedulerMain.State = IceState.Gambling;
            }

            ImGui.Separator();

            ImGui.SetNextItemWidth(150);
            ImGui.InputText("设置名称", ref SettingChange);
            ImGui.Checkbox("布尔值", ref SettingState);

            if (ImGui.Button("切换设置"))
            {
                P.IceIpc.ChangeSetting(SettingChange, SettingState);
            }
            if (ImGui.Button("设置临时值"))
            {
                P.Artisan.ChangeSolver(37084, "Progress Only Solver", true);
            }
            if (ImGui.Button("设置 Raphael 求解器"))
            {
                P.Artisan.ChangeSolver(37084, "Raphael Recipe Solver", true);
            }
            if (ImGui.Button("当前任务使用 Raphael"))
            {
                if (CosmicHelper.CurrentLunarMission != 0)
                {
                    foreach (var craftItem in CosmicHelper.CurrentMissionInfo.Crafts_Main)
                    {
                        P.Artisan.ChangeSolver(craftItem.Value.RecipeId, "Raphael Recipe Solver", true);
                    }
                    foreach (var preCraft in CosmicHelper.CurrentMissionInfo.Crafts_Pre)
                    {
                        P.Artisan.ChangeSolver(preCraft.Value.RecipeId, "Raphael Recipe Solver", true);
                    }
                }
            }
            if (ImGui.Button("当前任务仅推进作业"))
            {
                if (CosmicHelper.CurrentLunarMission != 0)
                {
                    foreach (var craftItem in CosmicHelper.CurrentMissionInfo.Crafts_Main)
                    {
                        P.Artisan.ChangeSolver(craftItem.Value.RecipeId, "Progress Only Solver", true);
                    }
                    foreach (var preCraft in CosmicHelper.CurrentMissionInfo.Crafts_Pre)
                    {
                        P.Artisan.ChangeSolver(preCraft.Value.RecipeId, "Progress Only Solver", true);
                    }
                }
            }
            ImGui.DragUInt("MM 使用步数", ref MMSAmount, 1, 0, 20);
            ImGui.DragUInt("MM 配方用量", ref MMMaxUse, 1, 0, 3);
            ImGui.Checkbox("临时设置 MM", ref tempMM);
            if (ImGui.Button("设置奇迹求解器"))
            {
                P.Artisan.ChangeStandardMinimumStepsBeforeMiracle(MMSAmount, tempMM);
                P.Artisan.ChangeStandardMaxMaterialMiracleUses(MMMaxUse, tempMM);
            }
            ImGui.SameLine();
            if (ImGui.Button("恢复临时 MM"))
            {
                P.Artisan.SetTempStandardMinimumStepsBeforeMiracleBackToNormal();
                P.Artisan.SetTempStandardMaxMaterialMiracleUsesBackToNormal();
            }

            if (ImGui.Button("恢复默认"))
            {
                if (CosmicHelper.CurrentLunarMission != 0)
                {
                    foreach (var craftItem in CosmicHelper.CurrentMissionInfo.Crafts_Main)
                    {
                        P.Artisan.SetTempSolverBackToNormal(craftItem.Value.RecipeId);
                    }
                    foreach (var preCraft in CosmicHelper.CurrentMissionInfo.Crafts_Pre)
                    {
                        P.Artisan.SetTempSolverBackToNormal(preCraft.Value.RecipeId);
                    }
                }
            }
            if (ImGui.Button("停用耐久模式"))
            {
                P.Artisan.SetEnduranceStatus(false);
            }
            if (ImGui.Button("测试通知"))
            {
                string message = "[I.C.E.] 请注意任务设置中的提醒。\n" +
                    "在奥克塞西亚自动钓鱼需要更新 AutoHook，请切换到测试版。";
                Svc.Chat.Print(new()
                {
                    Type = Dalamud.Game.Text.XivChatType.ErrorMessage,
                    Message = message,
                });
                Svc.Toasts.ShowNormal($"{message}");
            }
            if (ImGui.Button("测试投影"))
            {
                P.GlamourIpc.SetClownHead();
            }
            if (ImGui.Button("测试头部装备"))
            {
                P.GlamourIpc.SetHat();
            }
            if (ImGui.Button("测试开关面罩"))
            {
                P.GlamourIpc.SetVisor();
            }
        }

        private static void SwapBait(uint baitId)
        {
            _ = Task.Run(async () =>
            {
                baitSwapped = await TaskSwapBait(baitId);
            });

            _ = Task.Run(async () =>
            {
                await P.AutoHook.SwapBaitById(baitId);
            });
        }

        private static async Task<bool> TaskSwapBait(uint bait)
        {
            return await P.AutoHook.SwapBaitById(bait);
        }
    }
}

using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.Game.WKS;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using ICE.ExtraUtil;
using ICE.Scheduler.Handlers.PictoStuff;
using ICE.Utilities.Cosmic_Helper;
using ICE.Utilities.ImGuiTools;
using System.Collections.Generic;

namespace ICE.Ui.Debug_Tabs.Debug_Ui
{
    internal class Ui_PlayerInfo
    {
        private static uint best_LevelMission = 0;
        private static uint playerLevel = 90;

        private static int currentXp = 0;
        private static int neededXp = 100;
        private static int maxXp = 200;


        public static unsafe void Draw()
        {
            ImGui.SetNextItemWidth(200);
            ImGui.InputInt("当前经验值", ref currentXp);
            ImGui.SetNextItemWidth(200);
            ImGui.InputInt("所需经验值", ref neededXp);
            ImGui.SetNextItemWidth(200);
            ImGui.InputInt("经验上限", ref maxXp);
            ImGui_Ice.Draw_XPBar(currentXp, neededXp, maxXp, size: new Vector2(200, 10));

            ImGui.Separator();
            var currentProgress = WorldProgress();
            ImGui.Text($"服务器进度：{currentProgress}");

            ImGui.Text("玩家信息缺失，待补充");
            ImGui.Spacing();
            ImGui.AlignTextToFramePadding();
            ImGui.Text($"玩家位置：X:{Player.Position.X:N2}, Y:{Player.Position.Y:N2}, Z:{Player.Position.Z:N2}");
            ImGui.SameLine();
            if (ImGui.Button("复制 Vector2"))
            {
                ImGui.SetClipboardText($"{Player.Position.X:N2}f, {Player.Position.Z:N2}f");
            }
            ImGui.SameLine();
            if (ImGui.Button("复制 Vector3"))
            {
                ImGui.SetClipboardText($"{Player.Position.X:N2}f, {Player.Position.Y:N2}f, {Player.Position.Z:N2}f");
            }
            ImGui.Text($"职业：{Player.Job}");
            ImGui.Text($"职业 ID：{(uint)Player.Job}");
            ImGui.Text($"当前区域 ID：{Player.Territory.RowId}");
            if (PlayerHelper.IsInCosmicZone())
            {
                var manager = WKSManager.Instance();
                var currentMission = manager->State.CurrentMission.MissionUnitRowId;

                ImGui.Text($"当前任务：{currentMission}");
            }
            if (Svc.Targets.Target != null)
            {
                var currentTarget = Svc.Targets.Target;
                if (ImGui.Button($"名称：{currentTarget.Name}"))
                {
                    ImGui.SetClipboardText(currentTarget.Name.ToString());
                }
                if (ImGui.Button($"ID：{currentTarget.BaseId}"))
                {
                    ImGui.SetClipboardText(currentTarget.BaseId.ToString());
                }
                if (ImGui.Button($"位置：X: {currentTarget.Position.X:N2}, Y: {currentTarget.Position.Y:N2}, Z: {currentTarget.Position.Z:N2}"))
                {
                    ImGui.SetClipboardText($"{currentTarget.Position.X:N2}f, {currentTarget.Position.Y:N2}f, {currentTarget.Position.Z:N2}f");
                }
                ImGui.Text($"距离：{Player.DistanceTo(currentTarget):N2}");
            }

            ImGui.Text($"随身物品： ");
            foreach (var item in ConsumableInfo.GatherFood)
            {
                if (PlayerHelper.GetItemCount(item.Id, out var count) && count > 0)
                    ImGui.Text($"{item.Name} | {item.Id}");
            }
            if (ImGui.Button("使用采集食物"))
            {
                P.TaskManager.Enqueue(() => Task_Gather.UseFood());
            }
            if (ImGui.Button("设置全部练级任务"))
            {
                foreach (var mission in C.MissionConfig)
                {
                    if (!CosmicHelper.QuickLevelList.Contains(mission.Key))
                        mission.Value.Enabled = false;
                    else
                        mission.Value.Enabled = true;
                }
                C.SaveDebounced();
            }

            ImGui.SliderUInt("玩家等级", ref playerLevel, 10, 100);
            if (ImGui.Button("更新最佳任务"))
            {
                best_LevelMission = LevelTest();
            }
            ImGui.Text($"最佳练级任务：[{best_LevelMission}]");


            ClassInfo();

            DroidCheck();

            if (ImGui.CollapsingHeader("测试 Picto"))
            {
                PictoManager.DrawPicto();
            }

            ImGui.Text($"无人机就绪：{DroneReady()}");

            if (ImGui.Button("使用无人机"))
            {
                UseDrone();
            }
            if (ImGui.Button("测试前往指定位置"))
            {
                P.TaskManager.Enqueue(() => MovetoFlag());
            }
            ImGui.SameLine();
            if (ImGui.Button($"设置位置：{customDestination:N2}"))
            {
                customDestination = Player.Position;
            }
            if (ImGui.Button("强心剂测试"))
            {
                UseCordial();
            }

            bool CollectablesUnlocked = QuestCheck.CollectablesUnlocked();
            bool ReduceUnlocked = QuestCheck.ReductionUnlocked();
            ImGui.Text($"该角色已解锁收藏品：{CollectablesUnlocked}");
            ImGui.Text($"已解锁精选：{ReduceUnlocked}");
            // ImGui.Text($"Any need repaired: {PlayerHelper.AnyNeedsRepair(99)}");
        }

        private static unsafe void ClassInfo()
        {
            ImGui.Text("检查掌握技能");
            Dictionary<uint, uint> ManipClassInfo = new()
            {
                [8] = 4574,
                [9] = 4575,
                [10] = 4576,
                [11] = 4577,
                [12] = 4578,
                [13] = 4579,
                [14] = 4580,
                [15] = 4581,
            };

            foreach (var job in ManipClassInfo)
            {
                var isUnlocked = ActionManager.Instance()->GetActionStatus(ActionType.Action, job.Value, checkRecastActive: false, checkCastingActive: false) is 574 or 586;
                ImGui.Text($"职业 ID：{job.Key} | 已解锁：{isUnlocked}");
                // 573 | Not unlocked??? 
                // 574 | Is unlocked
                // 586 | Is unlocked for current class/ready to use
            }

            var canUseSkill = ActionManager.Instance()->GetActionStatus(ActionType.Action, 272, checkRecastActive: false, checkCastingActive: false);
            ImGui.Text($"技能状态 [272]：{canUseSkill}");

            ImGui.Separator();
            PlayerHelper.UpdateHasManip();

            ImGui.Text($"自定义忙碌状态：{PlayerHelper.CustomIsBusy}");
            foreach (var job in PlayerHelper.ManipClassInfo)
            {
                ImGui.Text($"职业 ID：{job.Key} | 已解锁：{job.Value.HasUnlocked}");
            }
        }

        private static uint LevelTest()
        {
            uint bestMission = 0;

            foreach (var mission in C.MissionConfig)
            {
                var id = mission.Key;

                if (!CosmicHelper.QuickLevelList.Contains(id))
                    continue;

                if (CosmicHelper.SheetMissionDict.TryGetValue(id, out var missionInfo))
                {
                    var attribute = missionInfo.Attributes;
                    var missionLevel = missionInfo.Level;

                    // if (!missionInfo.Jobs.Contains((uint)Player.Job))
                        // continue;

                    int playerTier = playerLevel >= 90 ? 90 : playerLevel >= 50 ? 50 : 10;

                    if (missionLevel != playerTier)
                        continue;

                    bestMission = id;
                }
            }

            return bestMission;
        }

        private static void DroidCheck()
        {
            if (ImGui.CollapsingHeader("对象信息"))
            {
                foreach (var obect in Svc.Objects.OrderBy(x => Player.DistanceTo(x.Position)))
                {
                    ImGui.Text($"名称：{obect.Name}：{obect.BaseId}");
                }
            }
        }

        private static unsafe bool DroneReady()
        {
            var actionManager = ActionManager.Instance();

            // For regular items
            uint itemId = 50414; // your item ID
            var actionStatus = actionManager->GetActionStatus(
                ActionType.Item,
                itemId
            );

            // actionStatus == 0 means the item is ready to use
            // any other value indicates it's not ready (on cooldown, requirements not met, etc.)
            if (actionStatus == 0)
            {
                return true;
            }
            else if (Task_ArtifactSearch.IsTreasureDetected())
            {
                return true;
            }
            else
            {
                return false;
            }
        }
        private static unsafe void UseDrone()
        {
            uint itemId = 50414;
            var inventoryManager = InventoryManager.Instance();

            // Array of inventory types to check
            var inventoryTypes = new[]
            {
                InventoryType.Inventory1,
                InventoryType.Inventory2,
                InventoryType.Inventory3,
                InventoryType.Inventory4
            };

            foreach (var invType in inventoryTypes)
            {
                var container = inventoryManager->GetInventoryContainer(invType);
                if (container == null) continue;

                for (int i = 0; i < container->Size; i++)
                {
                    var item = container->GetInventorySlot(i);
                    if (item != null && item->ItemId == itemId)
                    {
                        // Use the item from inventory
                        AgentInventoryContext.Instance()->UseItem(item->ItemId, invType, (uint)i, 0);
                        return;
                    }
                }
            }

            // If we get here, item wasn't found
            PluginLog.Warning($"所有背包中均未找到物品 {itemId}");
        }

        private static Vector3 customDestination = Vector3.Zero;

        private static bool? MovetoFlag()
        {
            if (Task_NavmeshMove.Task_NavTo(customDestination, stayMounted: true).Value)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        private static unsafe uint WorldProgress()
        {
            var wks = WKSManager.Instance();
            if (wks == null)
                return 0;

            return wks->State.DevGrade;
        }
        public static unsafe bool UseCordial()
        {
            string tag = "Cordial Check";

            if (!PlayerHelper.CustomIsBusy)
            {
                IceLogging.Debug("Cordial Checkers", tag);
                IceLogging.Debug($"最低采集力：{PlayerHelper.GetGp()} <= {C.CordialMinGp}", tag);

                Dictionary<uint, (string Name, int GpGain)> cordials = new()
                {
                    [12669] = ("高级强心剂", 400),
                    [1006141] = ("HQ 强心剂", 350),
                    [6141] = ("NQ 强心剂", 300),
                    [1016911] = ("HQ 稀释强心剂", 200),
                    [16911] = ("NQ 稀释强心剂", 150),
                };

                foreach (var cordial in C.inverseCordialPrio ? cordials.Reverse() : cordials)
                {
                    IceLogging.Verbose($"正在检查强心剂：{cordial.Value.Name}", tag);
                    bool hq = cordial.Key >= 1_000_000;
                    uint baseId = hq ? cordial.Key - 1_000_000 : cordial.Key;

                    if (PlayerHelper.GetItemCount(cordial.Key, out var amount, hq, !hq) && amount > 0)
                    {
                        // Find the actual inventory slot and use it directly
                        var inventoryManager = InventoryManager.Instance();
                        var inventoryTypes = new[]
                        {
                                InventoryType.Inventory1, InventoryType.Inventory2,
                                InventoryType.Inventory3, InventoryType.Inventory4
                            };

                        foreach (var invType in inventoryTypes)
                        {
                            var container = inventoryManager->GetInventoryContainer(invType);
                            if (container == null) continue;

                            for (int i = 0; i < container->Size; i++)
                            {
                                var item = container->GetInventorySlot(i);
                                if (item == null) continue;
                                if (item->ItemId == baseId && (hq == false || item->Flags.HasFlag(InventoryItem.ItemFlags.HighQuality)))
                                {
                                    IceLogging.Verbose($"正在使用强心剂：ID：{cordial.Key} | 名称：{cordial.Value.Name}", tag);
                                    // AgentInventoryContext.Instance()->UseItem(item->ItemId, invType, (uint)i, 0);
                                    return true;
                                }
                            }
                        }
                    }
                    else
                    {
                        IceLogging.Verbose($"{cordial.Value.Name} | 数量：{amount}");
                    }
                }
            }
            else
            {
                if (EzThrottler.Throttle("Cordial Busy"))
                    IceLogging.Debug("玩家忙碌中，跳过强心剂检查", tag);
                return false;
            }
            return false;
        }
    }
}

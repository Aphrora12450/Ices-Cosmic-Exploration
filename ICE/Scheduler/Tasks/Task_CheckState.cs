using Dalamud.Game.ClientState.Conditions;
using ECommons.GameHelpers;
using ICE.Sounds;
using ICE.Utilities.Cosmic_Helper;
using TerraFX.Interop.Windows;
using static ECommons.UIHelpers.AddonMasterImplementations.AddonMaster;

namespace ICE.Scheduler.Tasks
{
    internal static class Task_CheckState
    {
        public static void Enqueue()
        {

            P.TaskManager.Enqueue(() => CheckStateV2(), "Checking to see what state we should be in");
        }

        private static void UpdateMissionState(uint missionId)
        {
            // Clearing the current mission modifiers.
            SchedulerMain.MissionState = MissionAttributes.None;

            // Grabbing the mission info from the dictionary entry
            var missionDictInfo = CosmicHelper.SheetMissionDict[missionId];

            // Updating the Mission state to be the same as the current mission that's fired.
            SchedulerMain.MissionState = missionDictInfo.Attributes;
        }
        private static bool? CheckStateV2()
        {
            string tag = "Task: Check State";

            IceLogging.Verbose("Updating the mission completion status", tag);
            CosmicHelper.Update_MissionCompletion();

            IceLogging.Verbose("We've started fresh from start (or atleast was in a state to start). So we're going to see where we need to go from here", tag);

            var currentMode = Mission_Settings.RelicRun != null ? ModeSelect.AgendaMode : C.SelectedMode;
            var currentMissionId = CosmicHelper.CurrentLunarMission;
            if (CosmicHelper.CurrentLunarMission != 0)
                UpdateMissionState(currentMissionId);

            if (GenericHelpers.TryGetAddonMaster<WKSLottery>("WKSLottery", out var lottery) && lottery.IsAddonReady)
            {
                IceLogging.Info("正在进行宇宙好运道抽奖，等待结束。", tag);
                SchedulerMain.State = IceState.Gambling;
                return true;
            }
            else if (currentMissionId != 0)
            {
                IceLogging.Verbose($"Currently in the middle of a mission: {CosmicHelper.CurrentLunarMission}. Checking the state of what we should do");
                if (GenericHelpers.TryGetAddonMaster<WKSMissionInfomation>("WKSMissionInfomation", out var missionInfo) && missionInfo.IsAddonReady)
                {
                    IceLogging.Debug($"Mission Infomation was active, checking if a mission is timed out.");
                    if (CosmicHandler.IsMissionTimedOut())
                    {
                        // Mission time has reached 0, checking the score/aborting if necessary
                        IceLogging.Info("任务已超时，切换至放弃任务状态。", "[Task: Check State]");
                        SchedulerMain.State = IceState.AbandonMission;
                        P.TaskManager.Tasks.Clear();
                        return true;
                    }
                    else
                    {
                        IceLogging.Debug($"Mission isn't timed out... checking other states");
                        UpdateMissionState(currentMissionId);
                        C.MissionConfig.TryGetValue(currentMissionId, out var config);

                        var s = SchedulerMain.MissionState;
                        bool dualMission = (s.HasFlag(MissionAttributes.Craft) && (s.HasFlag(MissionAttributes.Gather) || s.HasFlag(MissionAttributes.Fish)));
                        // In the middle of a dual mission. 
                        // First, checking to see if you're in the middle of a gathering or crafting action
                        if (C.OnlyGrabMission_Debug || UnsupportedMissions.Ids.Contains(currentMissionId))
                        {
                            // TODO: Remove this once properly coded
                            if (s.HasFlag(MissionAttributes.Fish))
                            {
                                IceLogging.Info("当前尚不支持，切换到手动模式。");
                            }
                            else
                            {
                                IceLogging.Info($"已启用手动模式或仅接取任务，切换到手动模式。");
                            }
                            SchedulerMain.State = IceState.ManualMode;
                        }
                        else if (dualMission)
                        {
                            IceLogging.Info("进入双职业制作任务。", "[Task: Check State]");
                            Mission_Settings.ResetNodeCounter();
                            SchedulerMain.State = IceState.DualClass;
                        }
                        else if (Svc.Condition[ConditionFlag.Crafting] || P.Artisan.IsBusy())
                        {
                            IceLogging.Info("当前为制作职业，正在制作或准备开始制作。", "[Task: Check State]");
                            SchedulerMain.State = IceState.Craft;
                        }
                        else if (Svc.Condition[ConditionFlag.Gathering])
                        {
                            Mission_Settings.ResetNodeCounter();
                            IceLogging.Info("当前为采集职业，转入采集操作。", "[Task: Check State]");
                            SchedulerMain.State = IceState.Gather;
                        }
                        else if (s.HasFlag(MissionAttributes.Fish))
                        {
                            IceLogging.Debug("We seem to be in the middle of a fishing mission. Going to check presets");
							var missionConfig = C.MissionConfig[currentMissionId];
							if (config.Use_BuildinPreset)
							{
								IceLogging.Debug("Use Built-In Presets Checked. Resetting/Importing presets.");
								P.AutoHook.DeleteAllAnonymousPresets();
								Task_ExecuteMission.FishingTask(currentMissionId);
							}
							else
							{
								IceLogging.Debug("Use Built-In Presets Unchecked. Setting configured preset.");
								string presetName = missionConfig.AutoHookPresetName;
								P.AutoHook.SetPreset(presetName);
							}
                            SchedulerMain.State = IceState.ScoreCheck;
                        }
                        else
                        {
                            // Not currently in the middle of an action, so time to check score and go from there.
                            IceLogging.Debug("Not in the middle of an action, swapping to score checking", "[Task_CheckState]");
                            SchedulerMain.State = IceState.ScoreCheck;
                        }

                        return true;
                    }
                }
                else
                {
                    // The mission info (the one that contains the timer + current score while a mission is active) isn't loaded. Going to fix that.
                    if (EzThrottler.Throttle("Attempting to open the mission information window"))
                    {
                        IceLogging.Info("当前已有任务，正在打开任务信息窗口。", "[Check State]");
                        CosmicHelper.OpenStellarMission();
                    }
                    return false;
                }
            }
            else if (currentMode == ModeSelect.AgendaMode)
            {
                // A relic run only stops at its stage goal; the credit and gold stops belong to the user's own agenda.
                if (Mission_Settings.RelicRun == null)
                {
                    if (C.StopOnceHitLunarCredits)
                    {
                        var territory = Player.Territory.RowId;
                        if (!CosmicMoonRegistry.TryGetPlanetCreditItemId(territory, out var itemId))
                            return false;

                        PlayerHelper.GetItemCount(itemId, out var credits);
                        if (credits >= C.LunarCreditsCap)
                        {
                            string message = $"星球信用点已达到或超过设定上限。\n" +
                                             $"正在停止 I.C.E.";
                            Notification(message);
                            SchedulerMain.State = IceState.Idle;
                            return true;
                        }
                    }
                    if (C.StopOnceHitCosmoCredits && !C.BuyItems)
                    {
                        if (GenericHelpers.TryGetAddonMaster<WKSHud>("WKSHud", out var hud) && hud.IsAddonReady && (hud.CosmoCredit >= C.CosmoCreditsCap))
                        {
                            Notification($"宇宙信用点已达 {hud.CosmoCredit}，插件已停止。");
                            SchedulerMain.State = IceState.Idle;
                            return true;
                        }
                    }

                    if (TryStopWhenStandardMissionsGolded(tag) == true)
                        return true;
                }

                IceLogging.Verbose("We're currently in agenda mode. We need to check to see if we have anything even in the agenda before we continue", tag);
                if (Mission_Settings.Agenda.Count > 0)
                {
                    IceLogging.Verbose($"We have a task list that we need to complete! Going to swap over to check and see what goal we need to complete");
                    P.TaskManager.Enqueue(() => AgendaCheck(), "Start Mode: Agenda Check");
                    return true;
                }
                else
                {
                    IceLogging.Error($"当前为日程模式，但日程为空。若已设置好日程，" +
                        $"请向作者反馈 <3", tag);
                    Notification($"当前日程为空，请先添加项目。");
                    SchedulerMain.State = IceState.Idle;
                    P.TaskManager.Tasks.Clear();
                    return true;
                }
            }
            else
            {
                Mission_Settings.Mode = currentMode;
                var jobId = Mission_Settings.SelectedJob;

                IceLogging.Info("正在按预选模式运行，直至收到停止指令。\n" +
                    $"所选模式：{currentMode}\n" +
                    $"基础任务主职业：{jobId}", tag);
                IceLogging.Info("正在检查 [停止条件] 和 [任务前准备]。", tag);

                var cosmicClassInfo = CosmicHelper.Cosmic_ClassInfo();
                if (C.StopWhenLevel)
                {
                    var level = Player.GetLevel((Job)jobId);
                    if (level >= C.TargetLevel)
                    {
                        string message = "已启用达到指定等级时停止。 \n" +
                                        $"当前等级：{Player.Level}，目标：{C.TargetLevel}";
                        Notification(message);

                        SchedulerMain.State = IceState.Idle;
                        return true;
                    }
                }
                if (C.StopOnceHitCosmicScore)
                {
                    var currentScore = cosmicClassInfo[jobId].Score;
                    if (currentScore >= C.CosmicScoreCap)
                    {
                        string message = "已启用技巧点达标时停止。 \n" +
                            $"当前技巧点：{currentScore}，目标：{C.CosmicScoreCap}";
                        Notification(message);
                        SchedulerMain.State = IceState.Idle;
                        return true;
                    }
                }
                if (C.StopOnceHitLunarCredits)
                {
                    var territory = Player.Territory.RowId;
                    if (!CosmicMoonRegistry.TryGetPlanetCreditItemId(territory, out var itemId))
                        return false;

                    PlayerHelper.GetItemCount(itemId, out var credits);
                    if (credits >= C.LunarCreditsCap)
                    {
                        string message = $"星球信用点已达到或超过上限，正在停止。";
                        Notification(message);

                        SchedulerMain.State = IceState.Idle;
                        return true;
                    }
                }
                if (C.StopOnceHitCosmoCredits && !C.BuyItems)
                {
                    if (PlayerHelper.GetItemCount(CosmicHelper.CosmoCreditItemId, out var amount) && amount >= C.CosmoCreditsCap)
                    {
                        Notification($"宇宙信用点已达 {amount}，插件已停止。");
                        SchedulerMain.State = IceState.Idle;
                        return true;
                    }
                }
                if (C.StopOnceRelicFinished)
                {
                    var relicInfo = cosmicClassInfo[(uint)jobId];
                    bool potentionalTurnin = relicInfo.Stage_Current < relicInfo.Stage_Next;
                    bool canTurnin = true;

                    IceLogging.Verbose("Reporting back relic level", tag);
                    IceLogging.Verbose($"当前阶段：{relicInfo.Stage_Current} | 下一阶段：{relicInfo.Stage_Next}", tag);

                    if (potentionalTurnin)
                    {
                        IceLogging.Verbose("工具可能已可报告，以下为研究数据进度。", tag);

                        var totalExpCount = relicInfo.CurrentExp.Count();
                        if (totalExpCount != 0)
                        {
                            IceLogging.Verbose($"数据类型总数：{relicInfo.CurrentExp.Count()}");
                            foreach (var exp in relicInfo.CurrentExp)
                            {
                                IceLogging.Verbose($"类型 [{exp.Key}] | 当前：[{exp.Value.Current}] / 所需：[{exp.Value.Needed}] | 上限：[{exp.Value.Max}]", tag);
                                canTurnin &= exp.Value.Current >= exp.Value.Needed;
                            }

                            if (canTurnin)
                            {
                                IceLogging.Verbose("研究似乎已完成，正在确认是否需要报告。", tag);
                                if (C.TurninRelic)
                                {
                                    IceLogging.Verbose("已启用自动报告，稍后将向研明威报告。", tag);
                                }
                                else
                                {
                                    Notification("已可报告研究！请前往报告或关闭相应停止条件。");
                                    SchedulerMain.State = IceState.Idle;
                                    return true;
                                }
                            }
                        }
                        else
                        {
                            if (EzThrottler.Throttle("Force update exp"))
                            {
                                IceLogging.Verbose("研究数据缺失，尝试强制刷新。");
                                CosmicHelper.Task_UpdateRelicMissionInfo();
                            }
                            return false;
                        }
                    }
                    else
                    {
                        bool isCapped = true;

                        IceLogging.Verbose("Checking Max Relic Exp", tag);
                        var totalExpCount = relicInfo.CurrentExp.Count();
                        if (totalExpCount != 0)
                        {
                            IceLogging.Verbose($"数据类型总数：{relicInfo.CurrentExp.Count()}");
                            foreach (var exp in relicInfo.CurrentExp)
                            {
                                IceLogging.Verbose($"类型 [{exp.Key}] | 当前：[{exp.Value.Current}] / 上限：[{exp.Value.Max}]", tag);
                                isCapped &= exp.Value.Current == exp.Value.Max;
                            }

                            if (isCapped)
                            {
                                Notification("宇宙工具已强化至最高阶段，已停止。");
                                SchedulerMain.State = IceState.Idle;
                                P.TaskManager.Tasks.Clear();
                                return true;
                            }
                        }
                        else
                        {
                            if (EzThrottler.Throttle("Force update exp"))
                            {
                                IceLogging.Verbose("研究数据缺失，尝试强制刷新。");
                                CosmicHelper.Task_UpdateRelicMissionInfo();
                            }
                            return false;
                        }
                    }
                }
                if (C.StopAtRelicLv)
                {
                    var relicInfo = cosmicClassInfo[(uint)jobId];
                    // if 15 <= 20
                    if (C.RelicLv <= relicInfo.Stage_Current)
                    {
                        Notification($"宇宙工具当前阶段为 {relicInfo.Stage_Current}，目标阶段为 {C.RelicLv}，已停止。");
                        SchedulerMain.State = IceState.Idle;
                        return true;
                    }
                }
                if (C.StopWhenMasteryComplete)
                {
                    var mastery = cosmicClassInfo[jobId];
                    if (C.MasteryCap <= mastery.Mastery)
                    {
                        Notification($"当前熟练点为 {mastery.Mastery}，目标为 {C.MasteryCap}，已停止。");
                        SchedulerMain.State = IceState.Idle;
                        return true;
                    }
                }

                if (TryStopWhenStandardMissionsGolded(tag) == true)
                    return true;

                IceLogging.Info("未触发停止条件，继续检查后续操作。", tag);
                P.TaskManager.Enqueue(() => HubActivityCheck(), "Checking for reasons to go to hub");
            }

            return true;
        }
        private static bool? TryStopWhenStandardMissionsGolded(string tag)
        {
            if (!C.StopOnceStandardMissionsGolded || !PlayerHelper.IsInCosmicZone())
                return null;

            var jobId = Mission_Settings.SelectedJob;
            var territory = Player.Territory.RowId;
            var (golded, total) = CosmicHelper.CountStandardMissionGold(jobId, territory);
            if (total == 0 || golded < total)
                return null;

            var jobName = CosmicHelper.ClassInfoDict.TryGetValue(jobId, out var jobClass) ? jobClass.JobName : jobId.ToString();
            var moonName = CosmicMoonRegistry.GetDisplayName(territory);
            string message = $"已启用基础任务均获金星时停止。\n" +
                             $"全部 {total} 个基础任务均已获得金星，职业为 {jobName}，星球为 {moonName}（{golded}/{total}）。";
            Notification(message);
            SchedulerMain.State = IceState.Idle;
            P.TaskManager.Tasks.Clear();
            return true;
        }
        private static bool? AgendaCheck()
        {
            string tag = "[Agenda Check]";

            var agenda = Mission_Settings.Agenda;
            var relicProgress = CosmicHelper.Cosmic_ClassInfo();
            PlayerHelper.GetItemCount(CosmicHelper.CosmoCreditItemId, out var creditAmount);
            int planetCreditAmount = 10000;
            var territory = Player.Territory.RowId;
            if (PlayerHelper.IsInCosmicZone())
            {
                if (CosmicMoonRegistry.TryGetPlanetCreditItemId(territory, out var planetCreditId))
                    PlayerHelper.GetItemCount(planetCreditId, out planetCreditAmount);
            }

            // Dronebits exist on Oizys and Auxesia only — TryGetValue avoids throwing on Sinus/Phaenna
            int dronebitAmount = 5000;
            if (CosmicMoonRegistry.TryGetDronebit(territory, out var dronebit))
                PlayerHelper.GetItemCount(dronebit.creditId, out dronebitAmount);

            IceLogging.Verbose("Checking to see which one we're going to start (if any)", tag);

            foreach (var entry in agenda)
            {
                IceLogging.Verbose($"Checking:\n" +
                    $"Job: {entry.SelectedJob}\n" +
                    $"Agenda: {entry.SelectedMode}");

                var job = entry.SelectedJob;
                var relicInfo = relicProgress[job];

                var relicLevel = relicInfo.Stage_Current;
                var classScore = relicInfo.Score;
                var masteryScore = relicInfo.Mastery;
                var level = Player.GetLevel((Job)job);

                bool MaxLevelExp = true;
                foreach (var exp in relicInfo.CurrentExp)
                {
                    if (relicInfo.Stage_Current < relicInfo.Stage_Next)
                    {
                        MaxLevelExp = false;
                        break;
                    }

                    if (exp.Value.Current != exp.Value.Max)
                    {
                        MaxLevelExp = false;
                        break;
                    }
                }

                var sheetInfo = CosmicHelper.SheetMissionDict.Where(x => x.Value.Jobs.Contains(job))
                    .Where(x => x.Value.TerritoryId == Player.Territory.RowId);

                var totalCompleted = sheetInfo.Where(x => x.Value.CompletionStatus is CosmicHelper.Status.Completed).ToList().Count();
                var totalMissions = sheetInfo.Count();

                var goal = entry.SelectedOption;
                bool achieved = false;

                if (CosmicMoonRegistry.IsMaxRelicPlaylistGoal(goal))
                    achieved = relicLevel >= CosmicMoonRegistry.GetMaxRelicGoal(goal);
                else
                achieved = goal switch
                {
                    PlaylistOptions.SelectedRelicLv => relicLevel >= entry.SelectedRelicLevel,
                    PlaylistOptions.CreditAmount => creditAmount >= entry.CreditAmount,
                    PlaylistOptions.PlanetAmount => planetCreditAmount >= entry.PlanetAmount,
                    PlaylistOptions.DronebitAmount => dronebitAmount >= entry.DronebitAmount,
                    PlaylistOptions.ClassLevel => level >= entry.ClassLevel,
                    PlaylistOptions.ClassScore => classScore >= entry.ClassScore,
                    PlaylistOptions.ToolMaxExp => MaxLevelExp,
                    PlaylistOptions.GoldClassMissions => totalCompleted == totalMissions,
                    PlaylistOptions.MasteryScore => masteryScore >= entry.ClassScore,
                    _ => true
                };

                if (!achieved)
                {
                    var progress = goal switch
                    {
                        _ when CosmicMoonRegistry.IsMaxRelicPlaylistGoal(goal) => $"{relicLevel}/{CosmicMoonRegistry.GetMaxRelicGoal(goal)}",
                        PlaylistOptions.SelectedRelicLv => $"{relicLevel}/{entry.SelectedRelicLevel}",
                        PlaylistOptions.CreditAmount => $"{creditAmount}/{entry.CreditAmount}",
                        PlaylistOptions.PlanetAmount => $"{planetCreditAmount}/{entry.PlanetAmount}",
                        PlaylistOptions.DronebitAmount => $"{dronebitAmount}/{entry.DronebitAmount}",
                        PlaylistOptions.ClassLevel => $"{level}/{entry.ClassLevel}",
                        PlaylistOptions.ClassScore => $"{classScore}/{entry.ClassScore}",
                        PlaylistOptions.ToolMaxExp or PlaylistOptions.GoldClassMissions => $"{achieved}",
                        PlaylistOptions.MasteryScore => $"{masteryScore}/{entry.ClassScore}",
                        _ => "?"
                    };
                    IceLogging.Info($"已找到优先目标：{goal}，准备执行。", tag);
                    IceLogging.Debug($"[Goal Check] {goal}: {progress} (achieved={achieved})", tag);
                    Mission_Settings.Mode = entry.SelectedMode;
                    Mission_Settings.SelectedJob = entry.SelectedJob;
                    P.TaskManager.Enqueue(() => HubActivityCheck(), "Checking for reason to go to hub");
                    return true;
                }
                else
                {
                    IceLogging.Info($"目标已完成，跳过。目标：{goal} 职业：{job}", tag);
                }
            }

            IceLogging.Info("日程已全部完成，正在停止。", tag);
            P.TaskManager.Tasks.Clear();
            SchedulerMain.State = IceState.Idle;

            return true;
        }
        private static bool? HubActivityCheck()
        {
            string tag = "Task Check State: Hub Activity Check";

            IceLogging.Verbose("Starting Hub Activity Checks", tag);

            var territoryId = Player.Territory.RowId;
            var relicProgress = CosmicHelper.Cosmic_ClassInfo();

            bool BuyDrones = false;
            bool GambaWheel = false;
            bool BuyItems = false;
            bool RepairVendor = false;
            bool TurninRelic = false;

            bool repairSelfGear = PlayerHelper.NeedsRepair(Char_Info.RepairPercent);
            bool repairAllGear = PlayerHelper.AnyNeedsRepair(Char_Info.RepairPercent) && Char_Info.RepairAllGear;

            var eventInfo = CosmicHandler.EventInfo();
            var worldState = eventInfo.Value.wksEvent;

            if (C.DisableHub_Critical && worldState is CosmicHandler.WKSEvents.RedAlert_Progressing)
            {
                IceLogging.Info("当前有紧急任务，按设置跳过基地活动。\n" +
                    "准备接取任务", tag);
                SchedulerMain.State = IceState.GrabMission;

                return true;
            }

            IceLogging.Verbose($"修理职业：{repairSelfGear} | 修理全部：{repairAllGear}", tag);

            bool selfRepairCraft = Char_Info.SelfRepairCrafter && CosmicHelper.CrafterJobList.Contains((uint)Player.Job);
            bool selfRepairGathering = Char_Info.SelfRepairGather && CosmicHelper.GatheringJobList.Contains((uint)Player.Job);

            bool spiritbonded = C.SelfSpiritbondGather 
                && CosmicHelper.GatheringJobList.Contains((uint)Player.Job)
                && Task_Spiritbond.IsSpiritbondReadyAny();

            if (repairSelfGear || repairAllGear)
            {
                IceLogging.Verbose($"装备需要修理，正在确认修理方式。", tag);
                if (Char_Info.RepairAtVendor)
                {
                    IceLogging.Debug("已设置由 NPC 修理，将其加入基地活动。", tag);
                    RepairVendor = true;
                }
                else
                {
                    IceLogging.Verbose($"制作职业自行修理：{selfRepairCraft} | 采集职业自行修理：{selfRepairGathering}");
                    if (selfRepairCraft || selfRepairGathering)
                    {
                        IceLogging.Debug("当前可自行修理。退出 -> 自行修理", tag);
                        SchedulerMain.State = IceState.Repair;
                        return true;
                    }
                }
            }

            if (spiritbonded)
            {
                IceLogging.Verbose("有精炼度已满的装备，准备精制魔晶石。", tag);
                SchedulerMain.State = IceState.Spiritbond;
                return true;
            }

            if (CosmicMoonRegistry.TryGetDronebit(territoryId, out var dronebitAmount))
            {
                BuyDrones = C.Cosmodrone_Buy && Task_ArtifactSearch.CanBuyDroneBoxes();
                IceLogging.Verbose($"购买能源包？{BuyDrones}", tag);
            }
            if (CosmicMoonRegistry.TryGetPlanetCreditItemId(territoryId, out var gambaCredits) && PlayerHelper.GetItemCount(gambaCredits, out var gambaAmount))
            {
                IceLogging.Verbose($"{C.GambaAtAmount} >= {gambaAmount} && 任务间隙抽奖 {C.GambaBetweenRuns}");
                GambaWheel = C.GambaAtAmount <= gambaAmount && C.GambaBetweenRuns;
            }
            if (C.BuyItems)
            {
                if (PlayerHelper.GetItemCount(CosmicHelper.CosmoCreditItemId, out var creditAmount))
                {
                    BuyItems = creditAmount >= C.CosmoBuyAtAmount && Task_BuyCosmoItems.CanPurchaseAnyItem();
                }
            }
            if (Task_BuyCosmoItems.CanExchangeTokens() || Task_BuyCosmoItems.CanExchangeMount())
            {
                BuyItems = true;
            }
            if (C.TurninRelic || Mission_Settings.RelicRun != null)
            {
                var jobId = Mission_Settings.SelectedJob;
                var relicInfo = relicProgress[jobId];

                bool isUpgradable = relicInfo.Stage_Current < relicInfo.Stage_Next;
                IceLogging.Verbose("正在汇报宇宙工具进度", tag);
                IceLogging.Verbose($"职业：[{CosmicHelper.GetJobName(jobId)} | {jobId}]", tag);
                IceLogging.Verbose($"当前阶段：[{relicInfo.Stage_Current}] | 下一阶段 [{relicInfo.Stage_Next}]");

                if (isUpgradable)
                {
                    var totalExpCount = relicInfo.CurrentExp.Count();
                    IceLogging.Verbose($"数据类型总数：{relicInfo.CurrentExp.Count()}");
                    if (totalExpCount != 0)
                    {
                        bool canTurnin = true;
                        foreach (var exp in relicInfo.CurrentExp)
                        {
                            IceLogging.Verbose($"类型 [{exp.Key}] | 当前：[{exp.Value.Current}] / 所需：[{exp.Value.Needed}] | 上限：[{exp.Value.Max}]", tag);
                            canTurnin &= exp.Value.Current >= exp.Value.Needed;
                        }
                        TurninRelic = isUpgradable && canTurnin;
                        IceLogging.Verbose($"需要报告研究？ | [{TurninRelic}]", tag);
                    }
                    else
                    {
                        if (EzThrottler.Throttle("Force update exp"))
                        {
                            IceLogging.Verbose("研究数据缺失，尝试强制刷新。", tag);
                        }
                        return false;
                    }
                }
            }

            if (BuyDrones || GambaWheel || BuyItems || RepairVendor || TurninRelic)
            {
                IceLogging.Info("需要返回基地，准备执行以下活动。\n" +
                                  $"可购买能源包：{BuyDrones}\n" +
                                  $"宇宙好运道：{GambaWheel}\n" +
                                  $"兑换宇宙信用点物品/坐骑：{BuyItems}\n" +
                                  $"找 NPC 修理：{RepairVendor}\n" +
                                  $"报告研究：{TurninRelic}", tag);
                Task_HubActivities.CanBuyDrones = BuyDrones;
                Task_HubActivities.CanGamba = GambaWheel;
                Task_HubActivities.CosmoBuy = BuyItems;
                Task_HubActivities.RepairNpc = RepairVendor;
                Task_HubActivities.RelicTurnin = TurninRelic;
                SchedulerMain.State = IceState.HubReturn;
            }
            else
            {
                IceLogging.Info("无需返回基地，继续检查可接取的任务。");
                SchedulerMain.State = IceState.GrabMission;
            }

            return true;
        }
        private static void Notification(string chatMessage)
        {
            string chatTag = "[I.C.E.]";
            IceLogging.ChatInfo(chatMessage, chatTag);
            if (C.PlaySoundAlert)
                _ = SoundPlayer.PlaySoundAsync();
            P.NotificationIPC.NotifyUser();
        }
    }
}

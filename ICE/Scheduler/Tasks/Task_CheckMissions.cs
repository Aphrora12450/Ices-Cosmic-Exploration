using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.Game.WKS;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using ICE.Sounds;
using ICE.Utilities.Cosmic_Helper;
using ICE.Utilities.GatheringHelper;
using ICE.Utilities.GatheringHelper.RouteLoader;
using System.Collections.Generic;
using System.Linq;
using static ECommons.UIHelpers.AddonMasterImplementations.AddonMaster;

namespace ICE.Scheduler.Tasks
{
    internal static class Task_CheckMissions
    {
        public enum MissionKind
        {
            Critical,
            Weather,
            Timed,
            Sequence,
            Ex,
            Master,
            A,
            B,
            C,
            D,
            Unknown,
        }

        private static Dictionary<MissionKind, List<uint>> MissionLibrary = new()
        {
            [MissionKind.Critical] = new(),
            [MissionKind.Weather] = new(),
            [MissionKind.Timed] = new(),
            [MissionKind.Sequence] = new(),
            [MissionKind.Ex] = new(),
            [MissionKind.Master] = new(),
            [MissionKind.A] = new(),
            [MissionKind.B] = new(),
            [MissionKind.C] = new(),
            [MissionKind.D] = new(),
            [MissionKind.Unknown] = new(),
        };

        private static readonly Random _random = new Random();

        public static void Enqueue()
        {
            P.TaskManager.EnqueueMulti
                (
                    new(() => RefreshMissionLibrary(), "Refreshing the mission library"),
                    new(() => OpenMissionUi(), "Opening Mission Ui"),
                    new(() => CheckTabs(), "Checking tabs for valid missions")
                );
        }
        private static void ReOpenMissionUi(string tag)
        {
            if (GenericHelpers.TryGetAddonMaster<WKSMission>("WKSMission", out var missionUi) && missionUi.IsAddonReady)
                return;

            if (GenericHelpers.TryGetAddonMaster<WKSHud>("WKSHud", out var moonHud) && moonHud.IsAddonReady)
            {
                if (EzThrottler.Throttle("Opening the mission ui"))
                {
                    IceLogging.Info("正在打开探索任务选择界面", tag);
                    moonHud.Mission();
                }
            }
        }

        private static readonly MissionKind[] HuntSpecialMissionKinds =
            [MissionKind.Critical, MissionKind.Weather, MissionKind.Timed, MissionKind.Sequence];

        private static readonly MissionKind[] StandardMissionKinds =
            [MissionKind.Ex, MissionKind.A, MissionKind.B, MissionKind.C, MissionKind.D];

        private static int EnabledStandardMissionCount()
        {
            var count = 0;
            foreach (var rank in StandardMissionKinds)
                count += MissionLibrary[rank].Count;
            return count;
        }

        /// <summary>
        /// Gold completion grind only: idle-wait when special missions remain ungolded,
        /// none are on the board, and there are no standard missions left to reroll for.
        /// </summary>
        private static bool WaitingForSpecialMissions() =>
            Mission_Settings.Mode == ModeSelect.MissionGoldMode
            && HuntSpecialMissionKinds.Any(kind => MissionLibrary[kind].Count > 0)
            && EnabledStandardMissionCount() == 0;

        private static void EnterWaitForSpecialMissions(string tag)
        {
            if (SchedulerMain.State != IceState.Waiting)
            {
                IceLogging.Info("补齐金星：等待任务板上出现限时、天气或紧急任务。", tag);
                SchedulerMain.State = IceState.Waiting;
            }

            CosmicHandler.EnsureStandardMissionTab(Mission_Settings.SelectedJob);
            P.TaskManager.Tasks.Clear();
        }

        public static void EnqueueWaitRecheck()
        {
            P.TaskManager.Enqueue(() => WaitForSpecialMissionRecheck(), "Waiting for special mission availability");
        }

        private static bool? WaitForSpecialMissionRecheck()
        {
            string tag = "[Check Missions: Wait for Special]";

            if (!EzThrottler.Throttle("Recheck special missions", 15_000))
                return false;

            CosmicHandler.EnsureStandardMissionTab(Mission_Settings.SelectedJob);
            IceLogging.Verbose("重新检查任务板上的限时、天气和紧急任务", tag);
            SchedulerMain.State = IceState.GrabMission;
            return true;
        }
        private static MissionKind LibraryInfo(KeyValuePair<uint, CosmicHelper.CosmicInfo> mission)
        {
            MissionKind entry = MissionKind.Unknown;
            var attribute = mission.Value.Attributes;
            var rank = mission.Value.Rank;

            if (attribute.HasFlag(MissionAttributes.ProvisionalWeather))
                entry = MissionKind.Weather;
            else if (attribute.HasFlag(MissionAttributes.ProvisionalTimed))
                entry = MissionKind.Timed;
            else if (attribute.HasFlag(MissionAttributes.ProvisionalSequential))
                entry = MissionKind.Sequence;
            else if (attribute.HasFlag(MissionAttributes.Critical))
                entry = MissionKind.Critical;
            else if (mission.Value.IsMaster)
                entry = MissionKind.Master;
            else if (rank != 0)
            {
                entry = rank switch
                {
                    5 => MissionKind.Ex,
                    4 => MissionKind.A,
                    3 => MissionKind.B,
                    2 => MissionKind.C,
                    1 => MissionKind.D,
                    _ => MissionKind.Unknown,
                };
            }

            return entry;
        }
        public static bool? RefreshMissionLibrary()
        {
            string tag = "Task Check Mission: Refresh Mission Library";

            foreach (var entry in MissionLibrary)
            {
                entry.Value.Clear();
            }

            var playerTerritory = Player.Territory.RowId;

            var enabledPerMoon = string.Join("\n",
                CosmicMoonRegistry.All.Select(m =>
                    $"{m.DisplayName} [{m.TerritoryId}] = [{CosmicMoonRegistry.CountEnabledMissions(m.TerritoryId)}]"));

            IceLogging.Info("以下列出当前星球及各星球已启用的任务。\n" +
                "若当前模式无需预先启用任务，可忽略此信息。\n" +
                $"{enabledPerMoon}\n" +
                $"当前区域 ID：{playerTerritory}");

            var modeSelected = Mission_Settings.Mode;
            foreach (var mission in CosmicHelper.SheetMissionDict)
            {
                if (mission.Value.TerritoryId != Player.Territory.RowId)
                    continue;

                bool provisional = mission.Value.IsProvisional;

                var missionId = mission.Key;

                if (C.MissionConfig.TryGetValue(missionId, out var config))
                {
                    if (modeSelected == ModeSelect.LevelMode && CosmicHelper.QuickLevelList.Contains(mission.Key))
                    {
                        var job = Mission_Settings.SelectedJob;
                        var jobLevel = Player.GetLevel((Job)job);
                        var missionLevel = mission.Value.Level;

                        if (!mission.Value.Jobs.Contains(job))
                            continue;

                        // Short end of it all, making sure to see what tier the player should be doing
                        // Taking the players level and making sure it matches to the tier
                        // 90+ = 90
                        // 50-89 = 50
                        // 10-49 = 10
                        int playerTier = jobLevel >= 90 ? 90 : jobLevel >= 50 ? 50 : 10;

                        if (missionLevel != playerTier)
                            continue;
                        else
                        {
                            MissionLibrary[LibraryInfo(mission)].Add(missionId);
                        }
                    }
                    else if (modeSelected == ModeSelect.RelicMode)
                    {
                        if (provisional)
                            continue;

                        if (mission.Value.IsCritical && !C.Relic_IncludeCriticals)
                            continue;

                        var jobLevel = Math.Min(Player.GetLevel((Job)mission.Value.Jobs.First()), Player.GetLevel((Job)mission.Value.Jobs.Last()));
                        if (jobLevel < mission.Value.Level)
                            continue;

                        if (C.XPRelicOnlyEnabled)
                        {
                            if (config.Enabled && mission.Value.Jobs.Contains(Mission_Settings.SelectedJob))
                                MissionLibrary[LibraryInfo(mission)].Add(missionId);
                        }
                        else
                        {
                            if (mission.Value.Jobs.Contains(Mission_Settings.SelectedJob))
                                MissionLibrary[LibraryInfo(mission)].Add(missionId);
                        }
                    }
                    else if (modeSelected == ModeSelect.Standard)
                    {
                        if (!config.Enabled)
                            continue;

                        var jobLevel = Math.Min(Player.GetLevel((Job)mission.Value.Jobs.First()), Player.GetLevel((Job)mission.Value.Jobs.Last()));
                        if (jobLevel < mission.Value.Level)
                            continue;

                        if (provisional)
                        {
                            if (C.GrindAllProvisionals)
                            {
                                MissionLibrary[LibraryInfo(mission)].Add(missionId);
                            }
                            else if (mission.Value.Jobs.Contains(Mission_Settings.SelectedJob))
                            {
                                MissionLibrary[LibraryInfo(mission)].Add(missionId);
                            }
                        }
                        else if (mission.Value.Attributes.HasFlag(MissionAttributes.Critical))
                        {
                            if (C.GrindOffClassRedAlert)
                                MissionLibrary[LibraryInfo(mission)].Add(missionId);
                            else if (mission.Value.Jobs.Contains(Mission_Settings.SelectedJob))
                                MissionLibrary[LibraryInfo(mission)].Add(missionId);
                        }
                        else
                        {
                            if (mission.Value.Jobs.Contains(Mission_Settings.SelectedJob))
                                MissionLibrary[LibraryInfo(mission)].Add(missionId);
                        }
                    }
                    else if (modeSelected == ModeSelect.MissionGoldMode)
                    {
                        if (MissionGolded(missionId))
                            continue;

                        if (mission.Value.Attributes.HasFlag(MissionAttributes.Critical))
                        {
                            if (C.GrindOffClassRedAlert)
                                MissionLibrary[LibraryInfo(mission)].Add(missionId);
                            else if (mission.Value.Jobs.Contains(Mission_Settings.SelectedJob))
                                MissionLibrary[LibraryInfo(mission)].Add(missionId);
                        }
                        else if (provisional)
                        {
                            if (C.GrindAllProvisionals || mission.Value.Jobs.Contains(Mission_Settings.SelectedJob))
                            {
                                if (mission.Value.SequenceMissions_Previous.Count() != 0 || mission.Value.SequenceMissions_Next.Count() != 0)
                                {
                                    foreach (var prevSeqMission in mission.Value.SequenceMissions_Previous)
                                    {
                                        var seqMission = CosmicHelper.SheetMissionDict.Where(x => x.Key == prevSeqMission).FirstOrDefault();
                                        if (!MissionLibrary[LibraryInfo(seqMission)].Contains(prevSeqMission))
                                            MissionLibrary[LibraryInfo(seqMission)].Add(prevSeqMission);
                                    }
                                    foreach (var nextSeqMission in mission.Value.SequenceMissions_Next)
                                    {
                                        var seqMission = CosmicHelper.SheetMissionDict.Where(x => x.Key == nextSeqMission).FirstOrDefault();
                                        if (!MissionLibrary[LibraryInfo(seqMission)].Contains(nextSeqMission))
                                            MissionLibrary[LibraryInfo(seqMission)].Add(nextSeqMission);
                                    }
                                }
                                MissionLibrary[LibraryInfo(mission)].Add(missionId);
                            }
                        }
                        else if (mission.Value.Jobs.Contains(Mission_Settings.SelectedJob))
                            MissionLibrary[LibraryInfo(mission)].Add(missionId);
                    }
                }
                else
                {
                    IceLogging.Error("配置缺少一项任务，请向作者反馈。\n" +
                        $"任务 ID：{mission.Key} | 第一职业：{mission.Value.Jobs.First()} | 类别：{mission.Value.Rank}");
                }
            }

            if (MissionLibrary.All(x => x.Value.Count == 0))
            {
                if (modeSelected == ModeSelect.RelicMode && C.XPRelicOnlyEnabled)
                {
                    IceLogging.ChatInfo("工具强化已启用\"仅执行已启用的任务\"，但未选择当前职业的任务。请勾选任务、切换职业或关闭此项。", "[I.C.E.]");
                    if (C.PlaySoundAlert)
                    {
                        _ = SoundPlayer.PlaySoundAsync();
                    }
                }
                else
                {
                    IceLogging.Verbose("目前没有可执行的任务。请确认已启用任务，若仍有问题请反馈。\n" +
                        $"配置模式：{C.SelectedMode} | 本次执行模式：{Mission_Settings.Mode}", tag);
                }

                SchedulerMain.State = IceState.Idle;
                P.TaskManager.Tasks.Clear();
                return true;
            }
            else
            {
                IceLogging.Verbose("任务排序已结束，正在统计当前任务数。", tag);
                foreach (var key in MissionLibrary)
                {
                    IceLogging.Verbose($"[{key.Key}] = {key.Value.Count()}", tag);
                }
                IceLogging.Verbose("再次排序，确认所有任务均已设置优先级。", tag);
                foreach (var key in MissionLibrary.Keys.ToList())
                {
                    MissionLibrary[key] = MissionLibrary[key]
                        .OrderBy(x =>
                        {
                            var jobs = CosmicHelper.SheetMissionDict[x].Jobs;
                            var bestIndex = jobs
                                .Select(job => C.JobPrio.IndexOf(job))
                                .Where(i => i >= 0)
                                .DefaultIfEmpty(int.MaxValue)
                                .Min();
                            return bestIndex;
                        })
                        .ToList();
                }

                IceLogging.Verbose($"Mission finder says we have a valid mission list. So we gonna go find one", tag);
                IceLogging.Verbose($"Stardard tab missions job: {Mission_Settings.SelectedJob}");
                return true;
            }
        }
        public static bool? OpenMissionUi()
        {
            string tag = "[Task Check Mission: Open Mission UI]";

            if (GenericHelpers.TryGetAddonMaster<Talk>("Talk", out var talkUi) && talkUi.IsAddonReady)
            {
                if (EzThrottler.Throttle("Closing the talk"))
                {
                    IceLogging.Info("已显示对话窗口，正在继续对话。", tag);
                    talkUi.Click();
                }

                return false;
            }

            if (CosmicHandler.CanQueryMissionsWithoutUi())
            {
                CosmicHandler.EnsureStandardMissionTab(Mission_Settings.SelectedJob);

                if (WaitingForSpecialMissions())
                {
                    IceLogging.Verbose("Mission agent is active — reading the board without opening WKSMission UI", tag);
                    return true;
                }
            }

            if (GenericHelpers.TryGetAddonMaster<WKSMission>("WKSMission", out var hud) && hud.IsAddonReady)
            {
                IceLogging.Info("已显示任务选择界面，继续执行。", tag);
                return true;
            }

            ReOpenMissionUi(tag);

            return false;
        }
        public static bool? CheckTabs()
        {
            string tag = "Check Missions: Check Tabs";
            var priority = C.MissionTypePrio;

            if (GenericHelpers.TryGetAddonMaster<WKSMission>("WKSMission", out var x) && x.IsAddonReady
                || CosmicHandler.CanQueryMissionsWithoutUi())
            {
                foreach (var type in C.MissionTypePrio)
                {
                    switch (type)
                    {
                        case MissionTypes.Critical:
                        {
                            if (MissionLibrary[MissionKind.Critical].Count > 0)
                            {
                                P.TaskManager.Enqueue(() => CheckMissions(MissionLibrary[MissionKind.Critical], type), "Checking Critical tab for missions");
                            }
                            break;
                        }
                        case MissionTypes.Provisional:
                        {
                            List<uint> provisionals = new();
                            foreach (var ProvisionalPrio in C.MissionPrio)
                            {
                                MissionKind key = ProvisionalPrio switch
                                {
                                    ProvisionalTypes.ProvisionalWeather => MissionKind.Weather,
                                    ProvisionalTypes.ProvisionalSequential => MissionKind.Sequence,
                                    ProvisionalTypes.ProvisionalTimed => MissionKind.Timed,
                                    _ => MissionKind.Unknown
                                };

                                if (MissionLibrary.TryGetValue(key, out var missionList))
                                {
                                    foreach (var jobId in C.JobPrio)
                                    {
                                        // Add missions that match this provisional type AND this job
                                        foreach (var missionId in missionList)
                                        {
                                            if (CosmicHelper.SheetMissionDict.TryGetValue(missionId, out var missionInfo) && missionInfo.Jobs.Contains(jobId) && !provisionals.Contains(missionId))
                                            {
                                                provisionals.Add(missionId);
                                            }
                                        }
                                    }
                                }
                            }
                            if (provisionals.Count > 0)
                            {
                                P.TaskManager.Enqueue(() => CheckMissions(provisionals, type), "Checking Provisional tab for missions");
                            }
                            break;
                        }
                        case MissionTypes.Standard:
                        {
                            var mode = Mission_Settings.Mode;
                            if (mode is ModeSelect.MissionGoldMode)
                            {
                                List<uint> basicMissions = new();
                                List<MissionKind> MissionRanks = new() { MissionKind.D, MissionKind.C, MissionKind.B, MissionKind.A, MissionKind.Ex };
                                foreach (var rank in MissionRanks)
                                {
                                    if (MissionLibrary.TryGetValue(rank, out var missionList))
                                    {
                                        foreach (var mission in missionList)
                                        {
                                            if (!basicMissions.Contains(mission))
                                                basicMissions.Add(mission);
                                        }
                                    }
                                }
                                P.TaskManager.Enqueue(() => CheckMissions(basicMissions, type, Mission_Settings.SelectedJob));
                                /*
                                foreach (var job in C.JobPrio)
                                {
                                    if (job == Mission_Settings.SelectedJob)
                                        continue;
                                    else
                                        P.TaskManager.Enqueue(() => CheckMissions(basicMissions, type, job));
                                }
                                */
                                break;
                            }
                            else
                            {
                                List<uint> basicMissions = new();
                                List<MissionKind> MissionRanks = new() { MissionKind.Ex, MissionKind.A, MissionKind.B, MissionKind.C, MissionKind.D };
                                foreach (var rank in MissionRanks)
                                {
                                    if (MissionLibrary.TryGetValue(rank, out var missionList))
                                    {
                                        foreach (var mission in missionList)
                                        {
                                            if (!basicMissions.Contains(mission))
                                                basicMissions.Add(mission);
                                        }
                                    }
                                }
                                P.TaskManager.Enqueue(() => CheckMissions(basicMissions, type), "Checking Basic Mission tab for missions");
                                break;
                            }
                        }
                        case MissionTypes.DroneSearch:
                        {
                            if (C.Cosmodrone_Run && CosmicMoonRegistry.TryGetMoon(Player.Territory.RowId, out var hub) && hub.HasCosmodrome)
                            {
                                P.TaskManager.Enqueue(() => Task_ArtifactSearch.RefreshMapInfo(), "Inserting Drone Task");
                            }
                            break;
                        }
                        case MissionTypes.ToolMastery:
                        {
                            if (MissionLibrary[MissionKind.Master].Count > 0)
                            {
                                P.TaskManager.Enqueue(() => CheckMissions(MissionLibrary[MissionKind.Master], type), "Checking for master missions");
                            }
                            break;
                        }
                    }
                }

                // Tool Mastery missions live in their own in-game tab (no dedicated getter),
                // so handle them explicitly regardless of MissionTypePrio ordering.
                if (MissionLibrary[MissionKind.Master].Count > 0)
                {
                    P.TaskManager.Enqueue(() => CheckMissions(MissionLibrary[MissionKind.Master], MissionTypes.ToolMastery), "Checking Tool Mastery tab for missions");
                }

                P.TaskManager.Enqueue(() => FindReroll(), "Find mission to reroll for");
            }
            else
            {
                ReOpenMissionUi(tag);
            }
            return true;
        }
        private static bool? CheckMissions(List<uint> missionList, MissionTypes type, uint Goldjob = 0)
        {
            string tag = "[Check Missions: Queue]";
            void LogInfo(uint missionId)
            {
                var sheetInfo = CosmicHelper.SheetMissionDict[missionId];
                bool provisional = sheetInfo.IsProvisional;
                var redAlert = sheetInfo.IsCritical;
                string jobs = string.Join(", ", sheetInfo.Jobs);

                IceLogging.Info($"已找到任务！结束当前操作后将接取以下任务：\n " +
                    $"[Id] = {missionId}\n" +
                    $"[Selected Job] = {Mission_Settings.SelectedJob}\n" +
                    $"[Mission Job] = {jobs}\n" +
                    $"Red Alert: {redAlert}\n" +
                    $"Provisional: {provisional}", tag);
            }

            if (CosmicHandler.CanQueryMissionsWithoutUi() || (GenericHelpers.TryGetAddonMaster<WKSMission>("WKSMission", out var missionInfo) && missionInfo.IsAddonReady))
            {
                var basicMissionList = CosmicHandler.Basic_AvailableMissions();
                var specialMissionList = CosmicHandler.Provisional_AvailableMissions();
                var criticalMissions = CosmicHandler.Critical_AvailableMissions();
                var masteryMissions = CosmicHandler.Mastery_AvailableMissions();
                var mode = Mission_Settings.Mode;

                var job = Goldjob != 0 ? Goldjob : Mission_Settings.SelectedJob;

                if (CorrectJobTab(job))
                {
                    if (mode == ModeSelect.LevelMode)
                    {
                        var levelingMission = missionList.FirstOrDefault();
                        var levelingInfo = CosmicHelper.SheetMissionDict[levelingMission];

                        IceLogging.Verbose($"练级任务：职业：{Mission_Settings.SelectedJob} | 任务：{levelingMission} | 等级：{levelingInfo.Level}");

                        if (levelingInfo.Attributes.HasFlag(MissionAttributes.Collectables) && !QuestCheck.CollectablesUnlocked())
                        {
                            string warningText = "尚未解锁收藏品，无法继续。 \n" +
                                "请前往伊修加德基础层完成“一流工匠的新工作”。";

                            IceLogging.Info(warningText, tag);
                            Svc.Chat.Print(new()
                            {
                                Message = warningText,
                                Name = "I.C.E.",
                                Type = Dalamud.Game.Text.XivChatType.Notice
                            });
                            SchedulerMain.DisablePlugin();
                        }

                        if (basicMissionList.Contains(levelingMission))
                        {
                            LogInfo(levelingMission);
                            Insert_GrabMissionTask(levelingMission);
                            return true;
                        }

                        IceLogging.Verbose($"We seem to have not found the mission. Going to double check to make sure we have the tab unlocked", tag);

                        var highestRank = basicMissionList.Max(x => CosmicHelper.SheetMissionDict[x].Rank);
                        var level = Player.GetLevel((Job)Mission_Settings.SelectedJob);
                        uint missionId = 0;

                        if (level >= 50 && highestRank < 2)
                        {
                            IceLogging.Verbose("We need to unlock the Lv. 50 Missions [C Rank] so we get better exp gains", tag);
                            missionId = basicMissionList
                                .Where(x => CosmicHelper.Unlock_MissionList.Contains(x))
                                .Where(x => CosmicHelper.SheetMissionDict[x].Drank)
                                .Where(x => CosmicHelper.SheetMissionDict[x].CompletionStatus is CosmicHelper.Status.None)
                                .FirstOrDefault();
                            IceLogging.Verbose($"Lv. 50 Mission: {missionId}", tag);
                        }
                        else if (level >= 90 && highestRank < 3)
                        {
                            IceLogging.Verbose("We need to unlock the Lv. 90 Missions [B Rank] so we get better exp gains", tag);
                            missionId = basicMissionList
                                .Where(x => CosmicHelper.Unlock_MissionList.Contains(x))
                                .Where(x => CosmicHelper.SheetMissionDict[x].CRank)
                                .Where(x => CosmicHelper.SheetMissionDict[x].CompletionStatus is CosmicHelper.Status.None)
                                .FirstOrDefault();
                            IceLogging.Verbose($"Lv. 90 Mission: {missionId}", tag);
                        }

                        if (missionId != 0)
                        {
                            IceLogging.Verbose("We found a mission that we need to complete for one reason or another, going to queue it up for leveling!", tag);
                            LogInfo(missionId);
                            Insert_GrabMissionTask(missionId);
                            return true;
                        }
                        else
                        {
                            IceLogging.Verbose("For one reason or another, we seem to have reached the bottom. Which either means rerolling for specific mission or just rerolling for unlocking purposes", tag);
                            return true;
                        }
                    }
                    else if (mode == ModeSelect.RelicMode)
                    {
                        var relicInfo = CosmicHelper.Cosmic_ClassInfo();
                        var classInfo = relicInfo[job];

                        var jobLv = Player.GetLevel((Job)job);

                        var urgency = new Dictionary<int, float>();
                        IceLogging.Verbose("Relic mode was enabled. So going to do checks to see what exp we need", tag);
                        IceLogging.Verbose($"Current Stage is the max stage? {classInfo.Stage_Current == classInfo.Stage_Next}", tag);
                        IceLogging.Verbose($"Exp Current Tallies: [Check before finding missions]", tag);
                        foreach (var exp in classInfo.CurrentExp)
                        {
                            IceLogging.Verbose($"Kind: [{exp.Key}] | Current: {exp.Value.Current} / Needed: {exp.Value.Needed} | Max: {exp.Value.Max}", tag);
                            if (classInfo.Stage_Current != classInfo.Stage_Next)
                                urgency[exp.Key] = exp.Value.Needed > 0 ? 1f - (float)exp.Value.Current / exp.Value.Needed : 0f;
                            else
                                urgency[exp.Key] = 1f - (float)exp.Value.Current / exp.Value.Max;
                        }
                        if (urgency.Count() == 0 || urgency.All(x => x.Value <= 0))
                        {
                            IceLogging.Verbose("We seem to be still grinding out relic exp (either by choice or cause someone didn't turnin) so we're going to just assign it to go for maxing exp", tag);
                            foreach (var exp in classInfo.CurrentExp)
                                urgency[exp.Key] = 1f - (float)exp.Value.Current / exp.Value.Max;
                        }
                        
                        if (urgency.All(x => x.Value <= 0))
                        {
                            IceLogging.Verbose("We seem to be completed with the exp, but also, I don't have a mode setup for score farming yet. So setting the last exp value to be 1 so it just grabs a mission", tag);
                            var lastEntry = urgency.LastOrDefault();
                            urgency[lastEntry.Key] = 1;
                        }

                        IceLogging.Verbose("Going to check to see if we need to complete a specific mission...", tag);

                        var highestRank = basicMissionList.Max(x => CosmicHelper.SheetMissionDict[x].Rank);

                        bool TryQueueFirstIncomplete(Func<uint, bool> rankFilter, string rankLabel)
                        {
                            var mission = basicMissionList
                                .Where(x => CosmicHelper.SheetMissionDict[x].CompletionStatus < CosmicHelper.Status.Completed)
                                .Where(x => rankFilter(x))
                                .FirstOrDefault();

                            if (mission != 0)
                            {
                                IceLogging.Verbose($"Found an incomplete mission, queuing it now [{rankLabel}]", tag);
                                Insert_GrabMissionTask(mission);
                                return true;
                            }
                            return false;
                        }

                        bool TryQueueFirstNonGold(Func<uint, bool> rankFilter, string rankLabel)
                        {
                            var mission = basicMissionList
                                .Where(x => CosmicHelper.SheetMissionDict[x].CompletionStatus < CosmicHelper.Status.Gold)
                                .Where(x => rankFilter(x))
                                .FirstOrDefault();

                            if (mission != 0)
                            {
                                IceLogging.Verbose($"Found a mission that can be golded, queuing it [{rankLabel}]", tag);
                                Insert_GrabMissionTask(mission);
                                return true;
                            }
                            return false;
                        }

                        bool isDRank(uint x) => CosmicHelper.SheetMissionDict[x].Drank;
                        bool isCRank(uint x) => CosmicHelper.SheetMissionDict[x].CRank;
                        bool isBRank(uint x) => CosmicHelper.SheetMissionDict[x].BRank;

                        if (jobLv >= 100 && highestRank < 4)
                        {
                            IceLogging.Verbose("Hey! Lv 100 Missions still need to be unlocked, so going to check to see what need to do unlock those..", tag);
                            if (highestRank < 2)
                            {
                                IceLogging.Verbose("ABSOLUTELY no ranks are unlocked yet (We're at D Rank Currently) Going to start with that and work our way up.", tag);
                                if (TryQueueFirstIncomplete(isDRank, "D Rank")) return true;
                            }
                            else if (highestRank < 3)
                            {
                                IceLogging.Verbose("Status Report. C Ranks are unlocked, but missing B Ranks, so we're going to aim to complete a C Rank.", tag);
                                if (TryQueueFirstIncomplete(isCRank, "C Rank")) return true;
                            }
                            else
                            {
                                IceLogging.Verbose("Woooooo B Ranks unlocked! Checking to see if there's a gold need to be completed, or just general completions.", tag);

                                var goldCount = CosmicHelper.SheetMissionDict
                                    .Where(x => x.Value.TerritoryId == Player.Territory.RowId)
                                    .Where(x => x.Value.BRank)
                                    .Where(x => x.Value.CompletionStatus == CosmicHelper.Status.Gold)
                                    .Where(x => x.Value.Jobs.Contains(job))
                                    .Count();

                                var completedStatus = CosmicHelper.SheetMissionDict
                                    .Where(x => x.Value.TerritoryId == Player.Territory.RowId)
                                    .Where(x => x.Value.BRank)
                                    .Where(x => x.Value.CompletionStatus > CosmicHelper.Status.None)
                                    .Where(x => x.Value.Jobs.Contains(job))
                                    .Count();
                                IceLogging.Verbose($"Status | Gold [{goldCount} / 3] | Completed: [{completedStatus} / 5]", tag);

                                if (goldCount < 3)
                                {
                                    IceLogging.Verbose($"Missing Gold to help unlock B Ranks... so going to find one with that ideally", tag);
                                    if (TryQueueFirstNonGold(isBRank, "B Rank")) return true;
                                }

                                if (completedStatus < 5)
                                {
                                    IceLogging.Verbose($"We just need to complete more B Rank Missions (So close...).", tag);
                                    if (TryQueueFirstIncomplete(isBRank, "B Rank")) return true;
                                }
                            }
                        }
                        else if (jobLv >= 90 && highestRank < 3)
                        {
                            IceLogging.Verbose("We've hit Lv 90, and we STILL don't have B ranks unlocked, so going to focus that down.", tag);
                            if (TryQueueFirstIncomplete(isCRank, "C Rank")) return true;
                        }
                        else if (jobLv >= 50 && highestRank < 2)
                        {
                            IceLogging.Verbose("We've atleast hit Lv. 50, and Absolutely no ranks unlocked right now besides D Ranks, going to focus on getting that done.", tag);
                            if (TryQueueFirstIncomplete(isDRank, "D Rank")) return true;
                        }


                        IceLogging.Verbose($"Relic Mode, Exp Requirements/Results", tag);
                        foreach (var exp in urgency)
                        {
                            IceLogging.Verbose($"{exp.Key}：数值：{exp.Value:N2}", tag);
                        }

                        var filteredList = missionList.Where(x => CosmicHelper.SheetMissionDict[x].RelicXpInfo.Any(kvp => urgency.ContainsKey(kvp.Key) && urgency[kvp.Key] > 0));
                        if (filteredList.Count() == 0)
                        {
                            if (EzThrottler.Throttle("No viable missions throttle"))
                                IceLogging.Info("当前没有可接取的任务能提供所需研究数据。\n" +
                                                "请确认是否位于正确的星球。 ", tag);

                            return true;
                        }
                        else
                        {
                            uint bestMissionId = 0;
                            float bestScore = float.NegativeInfinity;

                            foreach (var missionId in filteredList)
                            {
                                if (CosmicHelper.SheetMissionDict.TryGetValue(missionId, out var sheetInfo) && (basicMissionList.Contains(missionId) || specialMissionList.Contains(missionId)))
                                {
                                    bool allLeveled = true;
                                    foreach (var classes in sheetInfo.Jobs)
                                    {
                                        var classLv = Player.GetLevel((Job)classes);
                                        IceLogging.Verbose($"{classes}：等级 {classLv}");
                                        allLeveled &= classLv >= sheetInfo.Level;
                                    }

                                    if (!allLeveled)
                                    {
                                        IceLogging.Verbose($"等级不足，跳过任务 {missionId} [玩家：{jobLv} | 任务：{sheetInfo.Level}]。\n");
                                        continue;
                                    }


                                    float score = 0;
                                    foreach (var reward in sheetInfo.RelicXpInfo)
                                    {
                                        if (urgency.TryGetValue(reward.Key, out var info))
                                        {
                                            float contribution = info * reward.Value;
                                            if (contribution > 0)
                                            {
                                                score += contribution;
                                            }
                                        }
                                    }
                                    if (score > bestScore)
                                    {
                                        bestScore = score;
                                        bestMissionId = missionId;
                                    }
                                }
                            }

                            if (bestMissionId != 0)
                            {
                                LogInfo(bestMissionId);
                                Insert_GrabMissionTask(bestMissionId);
                                return true;
                            }
                            else
                            {
                                IceLogging.Info("已检查全部任务，没有所需的研究数据，正在刷新任务。\n" +
                                    $"最高评价：{bestScore}\n" +
                                    $"备选任务：{bestMissionId}", tag);

                                return true;
                            }
                        }
                    }
                    else if (mode is ModeSelect.Standard or ModeSelect.MissionGoldMode)
                    {
                        if (type is MissionTypes.Standard)
                        {
                            IceLogging.Verbose($"正在检查基础任务。\n" +
                                $"已加载任务数：{missionList.Count()}\n" +
                                $"可执行任务数：{basicMissionList.Count()}", tag);

                            foreach (var missionId in missionList)
                            {
                                if (basicMissionList.Contains(missionId))
                                {
                                    LogInfo(missionId);
                                    Insert_GrabMissionTask(missionId);
                                    return true;
                                }
                            }

                            IceLogging.Info("基础任务选项卡中没有任务，继续执行。", tag);
                            return true;
                        }
                        else if (type is MissionTypes.Provisional)
                        {
                            IceLogging.Verbose($"Checking missions for the following mode:\n" +
                                $"Mode: {type}\n" +
                                $"Loaded mission count: {missionList.Count()}\n" +
                                $"可执行任务数：{specialMissionList.Count()}", tag);

                            foreach (var missionId in missionList)
                            {
                                if (specialMissionList.Contains(missionId))
                                {
                                    LogInfo(missionId);
                                    Insert_GrabMissionTask(missionId);
                                    return true;
                                }
                            }

                            IceLogging.Verbose($"No missions were found for: {type}. Continuing on", tag);
                            return true;
                        }
                        else if (type is MissionTypes.Critical)
                        {
                            IceLogging.Verbose($"Checking missions for the following mode:\n" +
                                $"Mode: {type}\n" +
                                $"Loaded mission count: {missionList.Count()}\n" +
                                $"Amount of available missions: {criticalMissions.Count()}", tag);

                            foreach (var missionId in missionList)
                            {
                                if (criticalMissions.Contains(missionId))
                                {
                                    LogInfo(missionId);
                                    Insert_GrabMissionTask(missionId);
                                    return true;
                                }
                            }

                            IceLogging.Info("未发现紧急任务，继续执行。", tag);
                            return true;
                        }
                        else if (type is MissionTypes.ToolMastery)
                        {
                            IceLogging.Verbose($"Checking missions for the following mode:\n" +
                                $"Mode: {type}\n" +
                                $"Loaded mission count: {missionList.Count()}\n" +
                                $"Amount of available missions: {masteryMissions.Count()}", tag);

                            foreach (var missionId in missionList)
                            {
                                if (masteryMissions.Contains(missionId))
                                {
                                    LogInfo(missionId);
                                    Insert_GrabMissionTask(missionId);
                                    return true;
                                }
                            }
                            return true;
                        }
                    }
                    else
                    {
                        if (EzThrottler.Throttle("Dumb dumb message"))
                            IceLogging.Verbose("Not a valid mode was found. ICE. FIX THIS", tag);
                    }
                }
            }
            else
            {
                ReOpenMissionUi(tag);
            }

            return false;
        }
        private static void Insert_GrabMissionTask(uint missionId)
        {
            P.TaskManager.Tasks.Clear();
            string tag = "Grab Mission";

            // Extract materia between missions if spiritbond is ready and next mission is not EX+
            if (C.SelfSpiritbondGather && Task_Spiritbond.IsSpiritbondReadyAny())
            {
                if (CosmicHelper.SheetMissionDict.TryGetValue(missionId, out var nextMission) && nextMission.Rank < 6)
                {
                    IceLogging.Info($"下一任务类别 {nextMission.Rank} 低于 EX+，先精制魔晶石。");
                    P.TaskManager.Enqueue(() => Task_Spiritbond.ExtractMateria(), "Extracting materia before next mission");
                }
            }

            if (CosmicHelper.SheetMissionDict.TryGetValue(missionId, out var sheetInfo))
            {
                bool isCollectable = sheetInfo.Attributes.HasFlag(MissionAttributes.Collectables);
                bool isReducable = sheetInfo.Attributes.HasFlag(MissionAttributes.ReducedItems);

                if (isCollectable && !QuestCheck.CollectablesUnlocked())
                {
                    string warningText = "尚未解锁收藏品，无法继续。 \n" +
                        "请前往伊修加德基础层完成“一流工匠的新工作”。";

                    IceLogging.Info(warningText, tag);
                    Svc.Chat.Print(new()
                    {
                        Message = warningText,
                        Name = "I.C.E.",
                        Type = Dalamud.Game.Text.XivChatType.Notice
                    });
                    SchedulerMain.DisablePlugin();
                }

                if (isReducable && !QuestCheck.ReductionUnlocked())
                {
                    string warningText = "尚未解锁精选，无法继续。 \n" +
                        "请前往摩杜纳完成“生命、精选，另一个答案”。";

                    IceLogging.Info(warningText, tag);
                    Svc.Chat.Print(new()
                    {
                        Message = warningText,
                        Name = "I.C.E.",
                        Type = Dalamud.Game.Text.XivChatType.Notice
                    });
                    SchedulerMain.DisablePlugin();
                }
            }

            P.TaskManager.EnqueueMulti
                (
                    new(() => CheckForMovementRequired(missionId), "Checking to see if we need to move to mission"),
                    new(() => Mission_ChangeJob(missionId), "Changing to correct job for mission"),
                    new(() => GrabMission(missionId), "Grabbing mission to initate")
                );
        }
        private static bool? Mission_ChangeJob(uint missionId)
        {
            IceLogging.Verbose("Starting to change job");

            var mission = CosmicHelper.SheetMissionDict[missionId];
            var jobId = mission.Jobs.First();

            if ((uint)Player.Job == jobId)
                return true;
            else
            {
                if (EzThrottler.Throttle("Swapping to job for mission"))
                {
                    GearsetHandler.TaskClassChange((Job)jobId);
                    IceLogging.Debug($"Swapping to job: {jobId}");
                }
                return false;
            }
        }
        private static Vector3 randomFishingHole = Vector3.Zero;
        private static bool? CheckForMovementRequired(uint missionId)
        {
            string tag = "[Check Missions: Movement Check]";

            var sheetInfo = CosmicHelper.SheetMissionDict[missionId];
            var missionConfig = C.MissionConfig[missionId];

            IceLogging.Info($"[MoveCheck] id={missionId} 属性=[{sheetInfo.Attributes}] 采集={sheetInfo.IsGatherMission} 钓鱼={sheetInfo.IsFishMission} 不支持={UnsupportedMissions.Ids.Contains(missionId)} 地图位置=({sheetInfo.MapPosition.X},{sheetInfo.MapPosition.Y})", tag);

            if (UnsupportedMissions.Ids.Contains(missionId))
            {
                IceLogging.Info("此任务处于手动模式或暂不支持，跳过自动寻路。", tag);
                return true;
            }
            else if (!Movement.Installed)
            {
                IceLogging.Error("缺少 MappingTheRealm 或 vnavmesh，寻路可能无法正常工作。请查看插件要求。");
                return true;
            }
            else if (sheetInfo.IsGatherMission)
            {
                var route = sheetInfo.Gather_MapKey;

                var gatherInfo = GatheringRouteLoader.GetRoute(route);

                if (gatherInfo == null || gatherInfo.Nodes.Count == 0)
                {
                    IceLogging.Error("任务信息不完整，已将其加入不支持的任务列表。", tag);
                    UnsupportedMissions.Ids.Add(missionId);
                    return true;
                }
                else
                {
                    var startNode = gatherInfo.Nodes[0];

                    foreach (var node in gatherInfo.Nodes)
                    {
                        if (Player.DistanceTo(node.Position) < 5)
                        {
                            IceLogging.Info("已接近采集点，准备接取任务。", tag);
                            return true;
                        }
                    }

                    IceLogging.Verbose("If we've gotten this far, that means we need to figure out a path to go to the node. Doing so now", tag);
                    var randomPosition = Task_NavmeshMove.Gather_RandomFanPosition(startNode);
                    Task_NavmeshMove.Enqueue_NavmeshTask(randomPosition);

                    return true;
                }
            }
            else if (sheetInfo.IsFishMission)
            {
                var location = sheetInfo.MapPosition;
                var territory = sheetInfo.TerritoryId;
                if (!GatheringUtil.MoonFishingLocations.TryGetValue(territory, out var zoneFishing)
                    || !zoneFishing.TryGetValue(location, out var fishingHole)
                    || fishingHole.Count == 0)
                {
                    IceLogging.Error("钓场不存在或缺少钓鱼点。请将此前的日志一并反馈给作者。\n" +
                        $"Mission ID: {missionId} | Map Position: {location} | Moon Territory: {territory}\n" +
                        $"Adding to the unsupported list so it's marked on your side for now", tag);
                    UnsupportedMissions.Ids.Add(missionId);
                    return true;
                }

                var customFishingHole = C.Personal_FishLocation.Where(x => x.MapCoords == location).FirstOrDefault();
                if (customFishingHole != null)
                {
                    var fishingLoc = customFishingHole.WorldPosition;

                    if (fishingLoc != null)
                    {
                        if (Player.DistanceTo(fishingLoc.Value) < 3)
                        {
                            IceLogging.Info($"已设置自定义钓鱼点，且已到达附近。{fishingLoc.Value}", tag);
                            randomFishingHole = Vector3.Zero;
                            return true;
                        }
                        else
                        {
                            IceLogging.Verbose($"We have a custom fishing hole set, and we're not within fishing range. Queueing up moving to it: {fishingLoc.Value}");
                            Task_NavmeshMove.Enqueue_NavmeshTask(fishingLoc.Value);
                            randomFishingHole = Vector3.Zero;
                            return true;
                        }
                    }
                }

                foreach (var fishingSpot in fishingHole)
                {
                    if (Player.DistanceTo(fishingSpot.FishingSpot) < 3)
                    {
                        IceLogging.Info($"已到达钓鱼点！当前位置：{fishingSpot.FishingSpot}", tag);
                        randomFishingHole = Vector3.Zero;
                        return true;
                    }
                }

                if (randomFishingHole == Vector3.Zero)
                {
                    var _random = new Random();
                    var randomIndex = _random.Next(fishingHole.Count);
                    if (EzThrottler.Throttle("Setting fishing hole destination"))
                    {
                        IceLogging.Debug($"Random number spot said we're going to the following fishing hole #: {randomIndex}");
                        randomFishingHole = fishingHole[randomIndex].FishingSpot;
                    }
                }
                else
                {
                    IceLogging.Verbose("If we've gotten this far, that means we need to figure out a path to go to the node. Doing so now");
                    Task_NavmeshMove.Enqueue_NavmeshTask(randomFishingHole);
                    randomFishingHole = Vector3.Zero;
                    return true;
                }
            }
            else if (C.PersonalReturnSpot)
            {
                if (sheetInfo.Attributes.HasFlag(MissionAttributes.Critical))
                {
                    IceLogging.Info($"当前为制作职业，执行紧急任务时留在原地。", tag);
                    return true;
                }
                else
                {
                    var territory = Player.Territory.RowId;
                    if (C.CrafterLocations.TryGetValue(territory, out var location))
                    {
                        IceLogging.Verbose("If we've gotten this far, that means we need to figure out a path to go to the node. Doing so now");
                        Task_NavmeshMove.Enqueue_NavmeshTask(location);
                        return true;
                    }
                    else
                    {
                        IceLogging.Debug("No location is set for this place, so continuing on", tag);
                        return true;
                    }
                }
            }
            else
            {
                IceLogging.Info("此任务无需采集或紧急移动，跳过自动寻路。", tag);
                return true;
            }

            return false;
        }
        private static int retryCheck = 0;
        private static bool? GrabMission(uint missionId, bool reroll = false)
        {
            string tag = "[Check Missions: Grab Mission]";

            if (CosmicHelper.CurrentLunarMission != 0)
            {
                retryCheck = 0;
                Mission_Settings.ResetNodeCounter();

                if (reroll)
                {
                    SchedulerMain.State = IceState.AbandonMission;
                    Task_AbandonMission.ForceAbandon = true;
                }
                else
                {
                    SchedulerMain.State = IceState.ExecutingMission;
                    Task_AbandonMission.ForceAbandon = false;
                }
                Mission_Settings.nodeTotal = 0;
                P.TaskManager.Tasks.Clear();
                IceLogging.Debug($"State upon exiting: {SchedulerMain.State}");
                return true;
            }
            else
            {
                if (GenericHelpers.TryGetAddonMaster<WKSMission>("WKSMission", out var missionInfo) && missionInfo.IsAddonReady)
                {
                    List<uint> viableMissions = new();
                    viableMissions.Add(missionId);

                    var sheetInfo = CosmicHelper.SheetMissionDict[missionId];
                    var allmissions = CosmicHandler.All_AvailableMissions();
                    if (allmissions.Contains(missionId))
                    {
                        if (EzThrottler.Throttle("Selecting Mission", 1000))
                            InitiateMission(missionId);
                    }
                    else
                    {
                        if (EzThrottler.Throttle("Reporting Current Missions"))
                        {
                            IceLogging.Verbose("未找到任务，列出当前所有可见任务。", tag);
                            foreach (var mission in allmissions.OrderBy(x => CosmicHelper.SheetMissionDict[x].Rank))
                            {
                                var allMissionInfo = CosmicHelper.SheetMissionDict[mission];
                                string jobs = string.Join(", ", allMissionInfo.Jobs);
                                IceLogging.Verbose($"Job: [{jobs}] | ID: [{mission}] [{allMissionInfo.Name}] | Rank: [{allMissionInfo.Rank}]", tag);
                            }

                            if (sheetInfo.Jobs.Count > 1)
                            {
                                if (EzThrottler.Throttle("Swapping tabs"))
                                {
                                    IceLogging.Verbose("We seem to be on a dual class mission, and it also seems like we're on the gathering class... and missing it from that list. So we're just gonna swap", tag);
                                    CorrectJobTab(sheetInfo.Jobs[0]);
                                }
                            }

                            if (FrameThrottler.Throttle("Counter added", 8))
                                retryCheck += 1;

                            if (retryCheck >= 4)
                            {
                                IceLogging.Verbose($"Mission could no longer be found: {missionId}, retrying the process", tag);
                                retryCheck = 0;
                                P.TaskManager.Tasks.Clear();
                                return true;
                            }
                        }
                    }

                }
                else
                {
                    ReOpenMissionUi(tag);
                }
            }

            return false;
        }
        private static unsafe void InitiateMission(uint missionId)
        {
            var WKSInstance = WKSManager.Instance();
            if (WKSInstance != null)
            {
                WKSInstance->MissionModule->InitiateMission((ushort)missionId);
            }
        }
        private static bool? FindReroll()
        {
            string tag = "[Check Missions: Find Reroll]";

            if (WaitingForSpecialMissions())
            {
                EnterWaitForSpecialMissions(tag);
                return true;
            }

            if (GenericHelpers.TryGetAddonMaster<WKSMission>("WKSMission", out var missionInfo) && missionInfo.IsAddonReady)
            {
                var testMission = missionInfo.StellerMissions.FirstOrDefault();
                uint missionToAbandon = 0;
                if (testMission != null)
                {
                    var attribute = CosmicHelper.SheetMissionDict[testMission.MissionId].Attributes;
                    bool nonStandard = attribute.HasFlag(MissionAttributes.ProvisionalSequential) || attribute.HasFlag(MissionAttributes.ProvisionalTimed) 
                                    || attribute.HasFlag(MissionAttributes.ProvisionalWeather) || attribute.HasFlag(MissionAttributes.Critical);
             
                    if (nonStandard)
                    {
                        if (FrameThrottler.Throttle("Selecting proper tab", 8))
                        {
                            missionInfo.BasicMissions();
                        }
                        return false;
                    }
                    else
                    {
                        List<uint> AExRank = new List<uint>();
                        List<uint> ARank = new List<uint>();
                        List<uint> BRank = new List<uint>();
                        List<uint> CRank = new List<uint>();
                        List<uint> DRank = new List<uint>();

                        IceLogging.Info($"正在放弃任务，对应选项卡的类别为 {CosmicHelper.SheetMissionDict[testMission.MissionId].Rank}。");

                        // Track mission appearance counts
                        foreach (var mission in missionInfo.StellerMissions)
                        {
                            var missionId = mission.MissionId;

                            // Increment appearance count
                            if (!Mission_Settings.missionApperenceCount.ContainsKey(missionId))
                                Mission_Settings.missionApperenceCount[missionId] = 0;
                            Mission_Settings.missionApperenceCount[missionId]++;

                            var rank = CosmicHelper.SheetMissionDict[missionId].Rank;
                            IceLogging.Verbose($"Checking: {missionId} | Rank: {rank}");

                            switch (rank)
                            {
                                case 6: // Master, treated as EX+ tier
                                case 5: AExRank.Add(missionId); break;
                                case 4: ARank.Add(missionId); break;
                                case 3: BRank.Add(missionId); break;
                                case 2: CRank.Add(missionId); break;
                                case 1:
                                default: DRank.Add(missionId); break;
                            }
                        }

                        bool CheckARanks = (MissionLibrary[MissionKind.Ex].Count > 0 || MissionLibrary[MissionKind.A].Count > 0) && (AExRank.Count > 0 || ARank.Count > 0);
                        bool CheckBRanks = (MissionLibrary[MissionKind.B].Count > 0 && BRank.Count > 0);
                        bool CheckCRanks = (MissionLibrary[MissionKind.C].Count > 0 && CRank.Count > 0);
                        bool CheckDRanks = (MissionLibrary[MissionKind.D].Count > 0 && DRank.Count > 0);

                        IceLogging.Verbose($"[Ex] = {AExRank.Count()}\n" +
                            $"[A] = {ARank.Count()}\n" +
                            $"[B] = {BRank.Count()}\n" +
                            $"[C] = {CRank.Count()}\n" +
                            $"[D] = {DRank.Count()}", tag);

                        List<MissionKind> ranks = new() { MissionKind.Ex, MissionKind.A, MissionKind.B, MissionKind.C, MissionKind.D };
                        var enabledCount = 0;
                        foreach (var rank in ranks)
                        {
                            enabledCount += MissionLibrary[rank].Count();
                        }

                        if (enabledCount == 0)
                        {
                            IceLogging.Info("以下职业未启用任何基础任务。\n" +
                                $"{Mission_Settings.SelectedJob}。将清空 -> 重置（用于检查限时等任务）");
                            P.TaskManager.Tasks.Clear();
                            return true;
                        }

                        var random = new Random();
                        void ShuffleList<T>(List<T> list, Random rnd)
                        {
                            for (int i = list.Count - 1; i > 0; i--)
                            {
                                int j = rnd.Next(i + 1);
                                (list[i], list[j]) = (list[j], list[i]);
                            }
                        }

                        ShuffleList(AExRank, random);
                        ShuffleList(ARank, random);
                        ShuffleList(BRank, random);
                        ShuffleList(CRank, random);
                        ShuffleList(DRank, random);

                        // small function to find a frequent mission that might be locking us
                        uint FindFrequentMission(List<uint> missionList, int threshold = 3)
                        {
                            foreach (var missionId in missionList)
                            {
                                if (CosmicHelper.SheetMissionDict.TryGetValue(missionId, out var mission))
                                {
                                    if (mission.Jobs.Count == 2)
                                    {
                                        if (!(Player.GetLevel((Job)mission.Jobs[0]) >= 100 && Player.GetLevel((Job)mission.Jobs[1]) >= 100))
                                            continue;
                                    }
                                }

                                if (Mission_Settings.missionApperenceCount.TryGetValue(missionId, out int count) && count >= threshold)
                                {
                                    return missionId;
                                }
                            }
                            return 0;
                        }

                        if (CheckARanks)
                        {
                            // Check for frequent missions in A/AEx ranks first
                            uint frequentAEx = FindFrequentMission(AExRank, Mission_Settings.rerollThreshold);
                            uint frequentA = FindFrequentMission(ARank, Mission_Settings.rerollThreshold);

                            if (AExRank.Count > 2)
                            {
                                if (frequentAEx != 0)
                                {
                                    missionToAbandon = frequentAEx;
                                    IceLogging.Debug($"放弃频繁出现的 AEX 任务（已出现 {Mission_Settings.missionApperenceCount[frequentAEx]} 次）", tag);
                                    Mission_Settings.previousAbandonRank = 5;
                                }
                                else
                                {
                                    IceLogging.Debug($"Only AEX Rank missions are available. Forcing an AEX rank to be accepted");
                                    missionToAbandon = AExRank.First();
                                    Mission_Settings.previousAbandonRank = 5;
                                }
                            }
                            else if (ARank.Count > 2)
                            {
                                if (frequentA != 0)
                                {
                                    missionToAbandon = frequentA;
                                    IceLogging.Debug($"放弃频繁出现的 A 类任务（已出现 {Mission_Settings.missionApperenceCount[frequentA]} 次）", tag);
                                    Mission_Settings.previousAbandonRank = 4;
                                }
                                else
                                {
                                    IceLogging.Debug($"Only A Rank missions are available. Forcing an A rank to be accepted", tag);
                                    missionToAbandon = ARank.First();
                                    Mission_Settings.previousAbandonRank = 4;
                                }
                            }
                            else
                            {
                                if (Mission_Settings.previousAbandonRank == 5)
                                {
                                    if (frequentA != 0)
                                    {
                                        missionToAbandon = frequentA;
                                        IceLogging.Debug($"放弃频繁出现的 A 类任务（已出现 {Mission_Settings.missionApperenceCount[frequentA]} 次）", tag);
                                        Mission_Settings.previousAbandonRank = 4;
                                    }
                                    else
                                    {
                                        missionToAbandon = ARank.First();
                                        IceLogging.Debug($"Abandoning Rank 4 Mission.");
                                        Mission_Settings.previousAbandonRank = 4;
                                    }
                                }
                                else if (Mission_Settings.previousAbandonRank == 4)
                                {
                                    if (frequentAEx != 0)
                                    {
                                        missionToAbandon = frequentAEx;
                                        IceLogging.Debug($"放弃频繁出现的 AEX 任务（已出现 {Mission_Settings.missionApperenceCount[frequentAEx]} 次）", tag);
                                        Mission_Settings.previousAbandonRank = 5;
                                    }
                                    else
                                    {
                                        missionToAbandon = AExRank.First();
                                        IceLogging.Debug($"Abandoning Rank 5 Mission", tag);
                                        Mission_Settings.previousAbandonRank = 5;
                                    }
                                }
                                else
                                {
                                    missionToAbandon = ARank.First();
                                    IceLogging.Debug($"Starting off w/ abandoning an A rank", tag);
                                    Mission_Settings.previousAbandonRank = 4;
                                }
                            }
                        }
                        else if (CheckBRanks)
                        {
                            uint frequentB = FindFrequentMission(BRank, Mission_Settings.rerollThreshold);
                            if (frequentB != 0)
                            {
                                missionToAbandon = frequentB;
                                IceLogging.Debug($"放弃频繁出现的 B 类任务（已出现 {Mission_Settings.missionApperenceCount[frequentB]} 次）", tag);
                            }
                            else
                            {
                                missionToAbandon = BRank.First();
                            }
                            Mission_Settings.previousAbandonRank = 3;
                        }
                        else if (CheckCRanks)
                        {
                            uint frequentC = FindFrequentMission(CRank, Mission_Settings.rerollThreshold);
                            if (frequentC != 0)
                            {
                                missionToAbandon = frequentC;
                                IceLogging.Debug($"放弃频繁出现的 C 类任务（已出现 {Mission_Settings.missionApperenceCount[frequentC]} 次）", tag);
                            }
                            else
                            {
                                missionToAbandon = CRank.First();
                            }
                            Mission_Settings.previousAbandonRank = 2;
                        }
                        else if (CheckDRanks)
                        {
                            uint frequentD = FindFrequentMission(DRank, Mission_Settings.rerollThreshold);
                            if (frequentD != 0)
                            {
                                missionToAbandon = frequentD;
                                IceLogging.Debug($"放弃频繁出现的 D 类任务（已出现 {Mission_Settings.missionApperenceCount[frequentD]} 次）", tag);
                            }
                            else
                            {
                                missionToAbandon = DRank.First();
                            }
                            Mission_Settings.previousAbandonRank = 1;
                        }
                        else if (Mission_Settings.Mode == ModeSelect.LevelMode)
                        {
                            if (MissionLibrary[MissionKind.B].Count > 0)
                            {
                                IceLogging.Debug("Leveling mode is active. Need to find a valid C or D Rank mission", tag);
                                var mission = missionInfo.StellerMissions.Where(m => CosmicHelper.SheetMissionDict[m.MissionId].Level == 50).FirstOrDefault();

                                if (mission != null)
                                {
                                    missionToAbandon = mission.MissionId;
                                }
                                else
                                {
                                    mission = missionInfo.StellerMissions.Where(m => CosmicHelper.SheetMissionDict[m.MissionId].Level == 10).FirstOrDefault();

                                    if (mission != null)
                                        missionToAbandon = mission.MissionId;
                                }
                            }
                            else if (MissionLibrary[MissionKind.C].Count > 0)
                            {
                                var mission = missionInfo.StellerMissions.Where(m => CosmicHelper.SheetMissionDict[m.MissionId].Level == 10).FirstOrDefault();
                                if (mission != null)
                                    missionToAbandon = mission.MissionId;
                            }
                        }

                        if (missionToAbandon != 0)
                        {
                            P.TaskManager.EnqueueMulti
                                (
                                    new(() => Mission_ChangeJob(missionToAbandon)),
                                    new(() => GrabMission(missionToAbandon, true))
                                );
                            return true;
                        }
                    }
                }
                else
                {
                    if (FrameThrottler.Throttle("Selecting proper tab", 8))
                    {
                        missionInfo.BasicMissions();
                    }
                    return false;
                }
            }
            else
            {
                ReOpenMissionUi(tag);
            }

            return false;
        }
        private static unsafe bool MissionGolded(uint id)
        {
            var managerPtr = WKSManager.Instance();
            if (managerPtr == null) return false;

            var isGolded = managerPtr->IsMissionGolded(id);

            return isGolded;
        }

        // functions that are used across things
        private static unsafe bool CorrectJobTab(uint job, byte categoryTab = 0)
        {
            var agent = AgentWKSMission.Instance();
            if (agent == null)
            {
                if (EzThrottler.Throttle("AgentWKSMission Error", 2000))
                    IceLogging.Error("AgentWKSMission 返回空值，可能需要更新客户端结构。", "Task: Check Mission | Open Job Tab");

                return false;
            }

            return AgentWKSMissionEx.SetSelectedJobTab(agent, (byte)job, categoryTab);
        }
        private static void Notes()
        {
            /*
             * This is kind of my place to just... figure out how tf the logic is going to work. 
             * Right now, the logic is 
             * 1: Store all the missions in the dictionary.
             *   - This doesn't matter if what kind of mode, we're just storing it. It should... allow for re-rolling of missions even when in relic mode on weird edge cases (aka, only selected missions for some reason)
             * 2: Added in logic for checking each tab, and adding drone checking somewhere in there. 
             *   - The way this works should be: Check each tab for a mission. If one exist in that place, we're just going to clear the queue -> just proceed to the grab mission task 
             *   - If not, then it continues onto the next kind
             *   - Drone mode is in there as a general "Hey, we gonna check to see if we can open a drone/have a drone running -> find it between missions (this is nice cause it allows users to dictate when they're going to go looking for a box in case of weather. red alert...)
             * 3: If we get to this point in the queue and we STILL haven't grabbed a mission, it means that we need to reroll for one. 
             *   - Logic will be the same here as before. Check to see what ones need to be rerolled if possible
             *
            */
        }
    }
}

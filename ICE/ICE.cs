using ECommons.Automation.NeoTaskManager;
using ECommons.Configuration;
using ECommons.GameHelpers;
using ICE.ConfigFiles;
using ICE.IPC;
using ICE.Ui;
using ICE.Utilities.Cosmic_Helper;
using Pictomancy;
using System.Collections.Generic;
using Dalamud.IoC;
using Dalamud.Plugin.Services;
using ICE.Scheduler.Handlers.PictoStuff;
using ICE.Utilities.GatheringHelper.RouteLoader;
using System.Diagnostics;
using System.Threading.Tasks;
using ICE.Utilities.Sheets;

namespace ICE;

public sealed partial class ICE : IDalamudPlugin
{
    public static string Name => "ICE";

    internal static ICE P = null!;
    private Config config;
    public static Config C => P.config;
    public static PctContext PictoService;

    // Missing ECommons PluginService. Update to Svc when ECommons get updated
    [PluginService] public static IUnlockState UnlockState { get; set; } = null!;
    
    public MissionTimer MissionTimer { get; private set; }

    // Window's that I use, base window to the settings... need these to actually show shit 
    internal WindowSystem windowSystem;
    internal MainWindow mainWindow;
    internal OverlayWindow overlayWindow;
    internal DebugWindow debugWindow;
    internal InfoWindow infoWindow;
    internal Window_ExternalDetails externalDetails;

    // Taskmanager from Ecommons
    internal TaskManager TaskManager;

    // Internal IPC's that I use for... well plugins. 
    internal LifestreamIPC Lifestream;
    internal NavmeshIPC Navmesh;
    internal MappingTheRealmIPC MappingTheRealm;
    internal PandoraIPC Pandora;
    internal ArtisanIPC Artisan;
    internal VislandIPC Visland;
    internal AutoHookIPC AutoHook;
    internal GatherChillIPC GatherChill;
    internal IceCosmicExplorationIPC IceIpc;
    internal GlamourerIPC GlamourIpc;
    internal NotificationMasterIPC NotificationIPC;

    public ICE(IDalamudPluginInterface pi)
    {
        P = this;
        ECommonsMain.Init(pi, P, Module.DalamudReflector, ECommons.Module.ObjectFunctions);
        new ECommons.Schedulers.TickScheduler(Load);
        PictoService = PctService.Initialize(pi);
    }
    /// <summary>
    /// False until the sheet data and routes have finished loading in the background.<br></br>
    /// Nothing that reads that data (Tick, Draw, windows, commands, IPC) runs before this is true.
    /// </summary>
    internal static bool IsReady { get; private set; }
    private volatile bool disposed;

    public void Load()
    {
        var timer = Stopwatch.StartNew();

        EzConfig.Migrate<Config>();
        config = EzConfig.Init<Config>();

        //IPC's that are used (subscribers only, cheap to set up)
        Lifestream = new();
        Navmesh = new();
        MappingTheRealm = new();
        Pandora = new();
        Artisan = new();
        Visland = new();
        AutoHook = new();
        GatherChill = new();
        GlamourIpc = new(Svc.PluginInterface);
        NotificationIPC = new();

        TaskManager = new(new(showDebug: false, timeLimitMS: 10 * 60 * 3000));

        // timer stuff
        MissionTimer = new MissionTimer();

        Svc.Framework.Update += Tick;
        Svc.PluginInterface.UiBuilder.Draw += OnDraw;

        // Audio device probe has nothing to do with the rest of the data, so it gets its own thread.
        _ = Task.Run(async () =>
        {
            try { await Sounds.SoundPlayer.InitializeAsync().ConfigureAwait(false); }
            catch (Exception ex) { PluginLog.Warning($"音效播放器初始化失败：{ex.Message}"); }
        });

        // The heavy part of startup (Lumina sheets, embedded CSV/JSON, route files on disk) runs off the game thread,
        // so loading the plugin no longer freezes a frame. Anything that reads the config is resolved here first.
        var routeBasePath = GatheringRouteLoader.GetBasePath();
        IceLogging.Info($"游戏线程初始化耗时 {timer.ElapsedMilliseconds}ms，开始后台加载");

        _ = Task.Run(() =>
        {
            var bgTimer = Stopwatch.StartNew();

            ExcelHelper.Init();
            ConsumableInfo.Init();
            BuildSheetData();
            GatheringRouteLoader.LoadAllRoutes(routeBasePath);
            UpdateMissingGathering();

            IceLogging.Info($"后台加载数据耗时 {bgTimer.ElapsedMilliseconds}ms");
        }).ContinueWith(t =>
        {
            if (t.IsFaulted)
            {
                PluginLog.Error($"ICE 数据加载失败：\n{t.Exception}");
                return;
            }

            // Back on the game thread for config writes, windows, commands and IPC registration
            Svc.Framework.RunOnFrameworkThread(() =>
            {
                if (disposed)
                    return;

                try
                {
                    FinishLoad();
                }
                catch (Exception ex)
                {
                    PluginLog.Error($"ICE 未能完成加载：\n{ex}");
                }
            });
        });
    }

    private void FinishLoad()
    {
        var timer = Stopwatch.StartNew();

        ApplySheetDataToConfig();
        Task_Gamba.EnsureGambaWeightsInitialized();
        MigrateConfigSettings();
        CosmicHelper.Task_UpdateRelicMissionInfo();

        // After the sheets load, so AddMissions / etc. see every mission
        IceIpc = new();

        // all the windows
        windowSystem = new();
        mainWindow = new();
        overlayWindow = new();
        debugWindow = new();
        infoWindow = new();
        externalDetails = new();

        EzCmd.Add("/icecosmic", OnCommand, """
            打开插件界面
            /ice help - 显示全部指令
            /ice clear - 清空已选任务
            /ice stop - 停止 ICE
            /ice start - 启动 ICE
            /ice add | remove | toggle | only 
            /ice flag [id] - 打开地图并标记采集区域。
            """);
        EzCmd.Add("/ice", OnCommand);
        EzCmd.Add("/IceCosmic", OnCommand);

        Svc.PluginInterface.UiBuilder.Draw += windowSystem.Draw;
        Svc.PluginInterface.UiBuilder.OpenMainUi += OpenMainUi;
        Svc.PluginInterface.UiBuilder.OpenConfigUi += OpenConfigUi;
        Svc.ClientState.TerritoryChanged += OnTerritoryChange;

        IsReady = true;
        IceLogging.Info($"游戏线程收尾耗时 {timer.ElapsedMilliseconds}ms");
    }

    private void OpenMainUi() => mainWindow.IsOpen = true;

    private void OpenConfigUi()
    {
        mainWindow.IsOpen = true;
        C.SelectedTab = WindowSelection.MiscSettings;
    }

    private void Tick(object _)
    {
        if (!IsReady)
            return;
            
        GatherChillManager.Tick();
        IceCosmicExplorationIPC.CheckRelicRunEnded();
        if (Player.Available && PlayerHelper.IsInCosmicZone())
        {
            if (EzThrottler.Throttle("Update Character Stats"))
            {
                CosmicHelper.Task_UpdateRelicMissionInfo();
            }
            PlayerHandlers.Tick();
            if (SchedulerMain.State != IceState.Idle)
                SchedulerMain.Tick();
            WeatherForecastHandler.Tick();

            if (C.FakeIncreaseFisher)
            {
                GlamourIpc.SetClownHead();
            }
        }
        else if (!Player.Available)
        {
            if (SchedulerMain.State != IceState.Idle)
                PlayerHandlers.DisablePlugin();
            if (PlayerHandlers.PlayerFirstCosmicZone)
                PlayerHandlers.PlayerFirstCosmicZone = false;
        }

        if (PlayerHelper.IsInCosmicZone())
        {
            GenericManager.Tick();
            TextAdvancedManager.Tick();
            YesAlreadyManager.Tick();
        }
        else
        {
            if (SchedulerMain.State != IceState.Idle)
                SchedulerMain.DisablePlugin();
        }

        if (SchedulerMain.State == IceState.Idle && !GenericManager.Pandora_WasRestored)
        {
            if (EzThrottler.Throttle("Turning on pandora features"))
                GenericManager.RestorePandoraStates();
        }
    }

    private void OnTerritoryChange(uint TerritoryId)
    {
        bool isInCosmic = PlayerHelper.IsInCosmicZone();
        if (isInCosmic && !overlayWindow.IsOpen && C.ShowOverlay)
            P.overlayWindow.IsOpen = true;
        else if (!isInCosmic && overlayWindow.IsOpen)
            P.overlayWindow.IsOpen = false;
    }

    private void OnDraw()
    {
        if (IsReady && PlayerHelper.IsInCosmicZone() && Player.Available)
        {
            PictoManager.DrawPicto();
        }
    }

    public void Dispose()
    {
        disposed = true;
        IsReady = false;
        GenericHelpers.Safe(() => Svc.Framework.Update -= Tick);
        GenericHelpers.Safe(() => Svc.PluginInterface.UiBuilder.Draw -= OnDraw);
        if (windowSystem != null)
        {
            GenericHelpers.Safe(() => Svc.PluginInterface.UiBuilder.Draw -= windowSystem.Draw);
            GenericHelpers.Safe(() => Svc.PluginInterface.UiBuilder.OpenMainUi -= OpenMainUi);
            GenericHelpers.Safe(() => Svc.PluginInterface.UiBuilder.OpenConfigUi -= OpenConfigUi);
        }
        GenericHelpers.Safe(() => Svc.ClientState.TerritoryChanged -= OnTerritoryChange);
        GenericHelpers.Safe(TextAdvancedManager.UnlockTA);
        GenericHelpers.Safe(YesAlreadyManager.Unlock);
        GenericHelpers.Safe(GatherChillManager.Resume);
        GenericHelpers.Safe(Movement.StopRoute);
        GenericHelpers.Safe(PictoService.Dispose);
        ECommonsMain.Dispose();
    }

    private void OnCommand(string command, string args)
    {
        var subcommands = args.Split(' ');

        if (subcommands.Length == 0 || args == "")
        {
            mainWindow.IsOpen = !mainWindow.IsOpen;
            return;
        }

        var firstArg = subcommands[0];

        if (firstArg.ToLower() == "d" || firstArg.ToLower() == "debug")
        {
            debugWindow.IsOpen = true;
            return;
        }
        else if (firstArg.ToLower() == "i")
        {
            infoWindow.IsOpen = true;
            return;
        }
        else if (firstArg.ToLower() == "s" || firstArg.ToLower() == "settings")
        {
            mainWindow.IsOpen = true;
            C.SelectedTab = WindowSelection.MiscSettings;
            return;
        }
        else if (firstArg.ToLower() == "clear")
        {
            foreach (var mission in C.MissionConfig)
            {
                mission.Value.Enabled = false;
            }
            C.Save();
        }
        else if (firstArg.ToLower() == "stop")
        {
            SchedulerMain.DisablePlugin();
        }
        else if (firstArg.ToLower() == "start")
        {
            SchedulerMain.EnablePlugin();
        }
        else if (firstArg.ToLower() == "add")
        {
            uint[] ids = [.. subcommands.Skip(1).Select(uint.Parse)];
            var idSet = new HashSet<uint>(ids);
            if (ids.Length == 0) return;

            foreach (var id in idSet)
            {
                if (C.MissionConfig.TryGetValue(id, out var mission))
                {
                    mission.Enabled = true;
                }
            }
            C.Save();
        }
        else if (firstArg.ToLower() == "remove")
        {
            uint[] ids = [.. subcommands.Skip(1).Select(uint.Parse)];
            var idSet = new HashSet<uint>(ids);
            if (ids.Length == 0) return;

            foreach (var id in idSet)
            {
                if (C.MissionConfig.TryGetValue(id, out var mission))
                {
                    mission.Enabled = false;
                }
            }
            C.Save();
        }
        else if (firstArg.ToLower() == "toggle")
        {
            uint[] ids = [.. subcommands.Skip(1).Select(uint.Parse)];
            var idSet = new HashSet<uint>(ids);
            if (ids.Length == 0) return;

            foreach (var id in idSet)
            {
                if (C.MissionConfig.TryGetValue(id, out var mission))
                {
                    mission.Enabled = !mission.Enabled;
                }
            }
            C.Save();
        }
        else if (firstArg.ToLower() == "only")
        {
            uint[] ids = [.. subcommands.Skip(1).Select(uint.Parse)];
            var idSet = new HashSet<uint>(ids);
            if (ids.Length == 0) return;

            foreach (var mission in C.MissionConfig.Where(x => x.Value.Enabled))
            {
                mission.Value.Enabled = false;
            }
            foreach (var id in idSet)
            {
                if (C.MissionConfig.TryGetValue(id, out var mission))
                {
                    mission.Enabled = true;
                }
            }
        }
        else if (firstArg.ToLower() == "flag")
        {
            if (subcommands.Length != 2) return;
            if (!PlayerHelper.IsInCosmicZone()) return;

            int missionId = int.Parse(subcommands[1]);
            var info = CosmicHelper.SheetMissionDict.FirstOrDefault(mission => mission.Key == missionId);
            if (info.Value == default) return;
            if (info.Value.MarkerId == 0) return;

            Utils.SetGatheringRing(info.Value.TerritoryId, (int)info.Value.MapPosition.X, (int)info.Value.MapPosition.Y, info.Value.Radius, info.Value.Name);
        }
        else if (firstArg.ToLower() == "help")
        {
            string helpMessage = $"- - ICE 指令帮助 - - \n" +
                                 $"/ice help - 显示所有可用指令\n" +
                                 $"/ice -> 打开主设置窗口\n" +
                                 $"/ice s -> 打开设置菜单\n" +
                                 $" - - - 任务指令 - - - \n" +
                                 $"/ice stop - 停止 ICE\n" +
                                 $"/ice start - 启动 ICE \n" +
                                 $"以下指令可输入单个 ID 或连续输入多个 ID \n" +
                                 $"示例 /ice add 10 155 185\n" +
                                 $"/ice add (ids) - 启用指定任务\n" +
                                 $"/ice remove (ids) - 移除或停用指定任务\n" +
                                 $"/ice toggle (ids) - 切换指定任务的启用状态 " +
                                 $"/ice only (ids) - 仅启用指定任务 " +
                                 $"/ice flag (id) - 打开地图并标记任务位置（如有）。\n";
            Svc.Chat.Print(helpMessage);
        }
        else if (firstArg.ToLower() == "overlay")
        {
            overlayWindow.IsOpen = false;
            overlayWindow.IsOpen = true;
        }
    }

}

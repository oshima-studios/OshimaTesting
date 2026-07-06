using Milimoe.FunGame.Core.Api.Transmittal;
using Milimoe.FunGame.Core.Api.Utility;
using Milimoe.FunGame.Core.Library.SQLScript.Common;
using Oshima.Core.Configs;
using Oshima.FunGame.OshimaModules.Models;
using Oshima.FunGame.OshimaServers.Service;
using TaskScheduler = Milimoe.FunGame.Core.Api.Utility.TaskScheduler;

namespace Oshima.FunGame.Services.SystemServices
{
    public class SystemInitializedService(IServiceProvider serviceProvider, ILogger<SystemInitializedService> logger) : IHostedService
    {
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            using IServiceScope scope = serviceProvider.CreateScope();
            SQLHelper sql = scope.ServiceProvider.GetRequiredService<SQLHelper>();
            await sql.ExecuteAsync(ServerLoginLogs.Insert_ServerLoginLog(sql, "FunGameServer", ""));

            FunGameConstant.InitFunGame();
            FunGameSimulation.InitFunGameSimulation();
            FunGameService.RefreshNotice();
            TaskScheduler.Shared.AddTask("重置每日运势", new TimeSpan(0, 0, 0), () =>
            {
                logger.LogInformation("已重置所有人的今日运势");
                Daily.ClearDaily();
                // 刷新活动缓存
                FunGameService.GetEventCenter(null);
                FunGameService.RefreshNotice();
                FunGameService.PreRefreshStore();
            });
            TaskScheduler.Shared.AddTask("上九", new TimeSpan(9, 0, 0), () =>
            {
                logger.LogInformation("重置物品交易冷却时间/刷新地区天气");
                _ = FunGameService.AllowSellAndTrade();
                _ = FunGameService.UpdateRegionWeather();
            });
            TaskScheduler.Shared.AddTask("下三", new TimeSpan(15, 0, 0), () =>
            {
                logger.LogInformation("重置物品交易冷却时间/刷新地区天气");
                _ = FunGameService.AllowSellAndTrade();
                _ = FunGameService.UpdateRegionWeather();
            });
            TaskScheduler.Shared.AddRecurringTask("刷新存档缓存", TimeSpan.FromMinutes(1), () =>
            {
                FunGameService.RefreshSavedCache();
                FunGameService.RefreshClubData();
                OnlineService.RoomsAutoDisband();
                logger.LogDebug("刷新存档缓存");
            }, true);
            TaskScheduler.Shared.AddTask("刷新每日任务", new TimeSpan(4, 0, 0), () =>
            {
                // 刷新每日任务
                Task.Run(() =>
                {
                    FunGameService.RefreshDailyQuest();
                    logger.LogInformation("刷新每日任务");
                });
                Task.Run(() =>
                {
                    FunGameService.RefreshDailySignIn();
                    logger.LogInformation("刷新签到");
                });
                Task.Run(() =>
                {
                    FunGameService.RefreshStoreData();
                    logger.LogInformation("刷新商店");
                });
                Task.Run(() =>
                {
                    FunGameService.RefreshMarketData();
                    logger.LogInformation("刷新市场");
                });
                // 刷新活动缓存
                FunGameService.GetEventCenter(null);
                FunGameService.RefreshNotice();
            });
            TaskScheduler.Shared.AddRecurringTask("刷新boss", TimeSpan.FromHours(1), () =>
            {
                FunGameService.GenerateBoss();
                logger.LogInformation("刷新boss");
            }, true);
            TaskScheduler.Shared.AddRecurringTask("刷新活动缓存", TimeSpan.FromHours(4), () =>
            {
                FunGameService.GetEventCenter(null);
                logger.LogInformation("刷新活动缓存");
            }, true);

            WebAPIAuthenticator.WebAPICustomBearerTokenAuthenticator += CustomBearerTokenAuthenticator;

        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        private string CustomBearerTokenAuthenticator(string token)
        {
            if (GeneralSettings.TokenList.Contains(token))
            {
                return "APIUser";
            }
            return "";
        }
    }
}

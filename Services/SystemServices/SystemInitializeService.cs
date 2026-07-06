using Milimoe.FunGame.Core.Library.Constant;
using Oshima.FunGame.OshimaModules;
using Oshima.FunGame.Utilities;

namespace Oshima.FunGame.Services.SystemServices
{
    public class SystemInitializeService(ILogger<SystemInitializeService> logger, SQLConnectionConfig sqlConfig, BotConfig botConfig, CharacterModule characterModule, ItemModule itemModule, SkillModule skillModule) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            logger.LogInformation("正在初始化 . . .");
            logger.LogInformation("读取配置文件 . . .");
            sqlConfig.Init();
            botConfig.Init();
            logger.LogInformation("加载 FunGame 模组 . . .");
            characterModule.Load();
            itemModule.Load();
            skillModule.Load();
            logger.LogInformation("设置游戏平衡常数 . . .");
            General.GameplayEquilibriumConstant.InGameCurrency = "金币";
            General.GameplayEquilibriumConstant.InGameMaterial = "钻石";
            logger.LogInformation("初始化完毕！");
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Oshima.FunGame.Models;
using Oshima.FunGame.Services.BotServices;
using Oshima.FunGame.Utilities;
using Oshima.FunGame.WebAPI.Services;
using Rebex.Security.Cryptography;

namespace Oshima.FunGame.WebAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class QQBotController(IOptions<BotConfig> botConfig, ILogger<QQBotController> logger, QQBotService service, RainBOTService rainbotService) : ControllerBase
    {
        private BotConfig BotConfig { get; set; } = botConfig.Value;
        private ILogger<QQBotController> Logger { get; set; } = logger;
        private QQBotService Service { get; set; } = service;
        private RainBOTService RainBOTService { get; set; } = rainbotService;

        [HttpPost]
        public IActionResult Post([FromBody] Payload? payload)
        {
            if (payload is null)
            {
                return BadRequest("Payload 格式无效");
            }

            if (Logger.IsEnabled(LogLevel.Debug)) Logger.LogDebug("收到 Webhook 请求：{payload.Op}", payload.Op);

            try
            {
                if (payload.Op == 13)
                {
                    return HandleValidation(payload);
                }
                else if (payload.Op == 0)
                {
                    // 处理其他事件
                     return HandleEventAsync(payload);
                }
                else
                {
                    if (Logger.IsEnabled(LogLevel.Warning)) Logger.LogWarning("未处理操作码：{payload.Op}", payload.Op);
                }
                return Ok();
            }
            catch (Exception e)
            {
                if (Logger.IsEnabled(LogLevel.Error)) Logger.LogError("Error: {e}", e);
                return StatusCode(500, "服务器内部错误");
            }
        }

        private IActionResult HandleValidation(Payload payload)
        {
            ValidationRequest? validationPayload = JsonSerializer.Deserialize<ValidationRequest>(payload.Data.ToString() ?? "");
            if (validationPayload is null)
            {
                if (Logger.IsEnabled(LogLevel.Error)) Logger.LogError("反序列化验证 Payload 失败");
                return BadRequest("无效的验证 Payload 格式");
            }
            string seed = BotConfig.Secret;
            while (seed.Length < 32)
            {
                seed += seed;
            }
            seed = seed[..32];

            byte[] privateKeyBytes = Encoding.UTF8.GetBytes(seed);

            Ed25519 ed25519 = new();

            ed25519.FromSeed(privateKeyBytes);

            // 将你的消息转换为 byte[]
            byte[] message = Encoding.UTF8.GetBytes(validationPayload.EventTs + validationPayload.PlainToken);

            // 使用 Sign 方法签名消息
            byte[] result = ed25519.SignMessage(message);

            string signature = Convert.ToHexString(result).ToLower(CultureInfo.InvariantCulture);

            ValidationResponse response = new()
            {
                PlainToken = validationPayload.PlainToken,
                Signature = signature
            };
            string responseJson = JsonSerializer.Serialize(response);
            if (Logger.IsEnabled(LogLevel.Debug)) Logger.LogDebug("验证相应：{responseJson}", responseJson);
            return Ok(response);
        }

        private IActionResult HandleEventAsync(Payload payload)
        {
            if (Logger.IsEnabled(LogLevel.Debug)) Logger.LogDebug("处理事件：{EventType}, 数据：{Data}", payload.EventType, payload.Data);

            try
            {
                OtherData data = new()
                {
                    RequestUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}"
                };

                switch (payload.EventType)
                {
                    case "C2C_MESSAGE_CREATE":
                        C2CMessage? c2c = JsonSerializer.Deserialize<C2CMessage>(payload.Data.ToString() ?? "");
                        if (c2c != null)
                        {
                            try
                            {
                                c2c.Detail = c2c.Detail.Trim().TrimStart('/');
                                Task.Run(async () => await rainbotService.Handler(c2c));
                            }
                            catch (Exception ex)
                            {
                                Logger.LogError(ex, "处理 C2C_MESSAGE_CREATE 事件时发生异常：{ex.Message}", ex.Message);
                            }
                        }
                        break;
                    case "GROUP_MESSAGE_CREATE":
                        GroupMessage? fullGroup = JsonSerializer.Deserialize<GroupMessage>(payload.Data.ToString() ?? "");
                        if (fullGroup != null)
                        {
                            try
                            {
                                string checkAtBot = $"\u003c@{BotConfig.OpenId}\u003e";
                                if (fullGroup.Content.Contains(checkAtBot))
                                {
                                    fullGroup.Detail = fullGroup.Detail.Replace(checkAtBot, "").Trim().TrimStart('/');
                                    Task.Run(async () => await RainBOTService.Handler(fullGroup));
                                }
                                else
                                {
                                    Task.Run(async () => await RainBOTService.HandlerFullGroup(fullGroup));
                                }
                            }
                            catch (Exception ex)
                            {
                                Logger.LogError(ex, "处理 GROUP_MESSAGE_CREATE 事件时发生异常：{ex.Message}", ex.Message);
                            }
                        }
                        break;
                    case "GROUP_AT_MESSAGE_CREATE":
                        GroupMessage? group = JsonSerializer.Deserialize<GroupMessage>(payload.Data.ToString() ?? "");
                        if (group != null)
                        {
                            try
                            {
                                group.Detail = group.Detail.Trim().TrimStart('/');
                                Task.Run(async () => await RainBOTService.Handler(group));
                            }
                            catch (Exception ex)
                            {
                                Logger.LogError(ex, "处理 GROUP_AT_MESSAGE_CREATE 事件时发生异常：{ex.Message}", ex.Message);
                            }
                        }
                        break;
                    case "INTERACTION_CREATE":
                        InteractionEvent? interaction = JsonSerializer.Deserialize<InteractionEvent>(payload.Data.ToString() ?? "");
                        if (interaction != null)
                        {
                            // 提取按钮ID和数据
                            string buttonId = interaction.Data?.Resolved?.ButtonId ?? "";
                            string buttonData = interaction.Data?.Resolved?.ButtonData ?? "";

                            if (Logger.IsEnabled(LogLevel.Information))
                            {
                                Logger.LogInformation("收到按钮点击：ButtonId={buttonId}, Data={buttonData}, User={user}", buttonId, buttonData, interaction.UserOpenId);
                            }

                            // TODO
                            //if (interaction.ChatType == 1)
                            //{
                            //    Task.Run(async () => await Service.SendGroupMessageAsync(interaction.GroupOpenId, $"你点击了按钮：{buttonData}"));
                            //}
                            //else if (interaction.ChatType == 2)
                            //{
                            //    Task.Run(async () => await Service.SendC2CMessageAsync(interaction.UserOpenId, $"你点击了按钮：{buttonData}"));
                            //}
                        }
                        break;
                    default:
                        if (Logger.IsEnabled(LogLevel.Warning)) Logger.LogWarning("未定义事件：{EventType}", payload.EventType);
                        break;
                }
                return Ok();
            }
            catch (JsonException e)
            {
                if (Logger.IsEnabled(LogLevel.Error)) Logger.LogError("反序列化过程遇到错误：{e}", e);
                return BadRequest("无效的 JSON 格式");
            }
            catch (Exception e)
            {
                if (Logger.IsEnabled(LogLevel.Error)) Logger.LogError("Error: {e}", e);
                return StatusCode(500, "服务器内部错误");
            }
        }
    }
}

using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

/// <summary>
/// 排行榜平台规则（纯逻辑，无平台 SDK 依赖，EditMode 测试可直接覆盖）：
/// 成绩范围 [0, int32_MAX]；微信 KV key ≤128 字节、value ≤1024 字节；抖音 extra ≤128 字节。
/// </summary>
internal static class LeaderboardRules
{
    internal const int MaxScore = int.MaxValue;
    internal const int WeChatMaxKeyBytes = 128;
    internal const int WeChatMaxValueBytes = 1024;
    internal const int DouYinMaxExtraBytes = 128;

    internal static bool IsValidScore(long score) => score >= 0 && score <= MaxScore;

    internal static bool IsValidWeChatKey(string key)
        => !string.IsNullOrEmpty(key) && Encoding.UTF8.GetByteCount(key) <= WeChatMaxKeyBytes;

    internal static bool IsValidWeChatValue(string value)
        => !string.IsNullOrEmpty(value) && Encoding.UTF8.GetByteCount(value) <= WeChatMaxValueBytes;

    internal static bool IsValidDouYinExtra(string extra)
        => string.IsNullOrEmpty(extra) || Encoding.UTF8.GetByteCount(extra) <= DouYinMaxExtraBytes;
}

/// <summary>
/// 微信排行榜标准 value 构造：
/// {"wxgame":{"score":16,"update_time":1513080573},"extra":"..."}（update_time 为秒级时间戳；无 extra 时不输出该字段）。
/// </summary>
internal static class WeChatRankPayloadBuilder
{
    internal static string Build(int score, string extra, long updateTimeSeconds)
    {
        var payload = new Dictionary<string, object>
        {
            ["wxgame"] = new Dictionary<string, object>
            {
                ["score"] = score,
                ["update_time"] = updateTimeSeconds,
            },
        };
        if (!string.IsNullOrEmpty(extra))
        {
            payload["extra"] = extra;
        }
        return JsonConvert.SerializeObject(payload);
    }
}

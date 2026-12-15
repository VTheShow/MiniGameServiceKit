using System.Collections.Generic;

/// <summary>
/// 小游戏启动参数：冷启动来自平台 getLaunchOptions，每次回到前台（OnShow）刷新为本次进入的参数。
/// 分享回流统计（query 如 from=friend）、邀请码、买量/场景分析（scene）从 LifecycleService.LaunchInfo 读取。
/// </summary>
public class LaunchInfo
{
    /// <summary>
    /// 平台场景值（微信为数字字符串如 "1001"/"1007"/"1044"；抖音形如 "021001" 或 "xx3041"）。
    /// 各平台取值体系不同，不要跨平台硬编码比较。
    /// </summary>
    public string scene = string.Empty;

    /// <summary> 启动 query 参数（分享卡片携带的 query、邀请码、广告参数等） </summary>
    public Dictionary<string, string> query = new();

    /// <summary> 转发 shareTicket（微信获取群信息用，可能为空） </summary>
    public string shareTicket = string.Empty;

    /// <summary> 来源 AppId（从其他小游戏/公众号/App 跳转进入时由平台提供，可能为空） </summary>
    public string referrerAppId = string.Empty;

    /// <summary> 是否携带某个 query 参数（值为空串也算携带） </summary>
    public bool HasQuery(string key)
    {
        return query != null && !string.IsNullOrEmpty(key) && query.ContainsKey(key);
    }

    /// <summary> 读取 query 参数；参数不存在或值为空时返回 defaultValue </summary>
    public string GetQuery(string key, string defaultValue = null)
    {
        if (query != null && !string.IsNullOrEmpty(key) && query.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value))
        {
            return value;
        }
        return defaultValue;
    }
}

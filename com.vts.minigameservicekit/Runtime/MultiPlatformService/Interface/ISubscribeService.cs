using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 订阅消息服务：拉起平台订阅授权弹窗，用户同意后由游戏服务端在合适时机下发消息。
/// 客户端只负责「请求订阅 + 回传每个模板的授权结果」，消息下发依赖服务端（模板 ID 在平台后台配置）。
/// 注意：平台要求由用户手势触发，必须在按钮点击回调里同步调用，不能在启动时直接调用。
/// </summary>
public interface ISubscribeService
{
    /// <summary>
    /// 拉起一次性订阅消息授权弹窗（一次最多 3 个模板，超出会截断并打警告）。
    /// 微信：WX.RequestSubscribeMessage；抖音：TT.RequestSubscribeMessage（仅抖音/抖音极速版宿主）。
    /// </summary>
    /// <param name="templateIds">消息模板 ID 列表（微信公众平台 / 抖音开放平台后台获取）</param>
    /// <param name="callback">授权弹窗结束回调；results 为「模板ID → accept/reject/ban/filter/fail」</param>
    void RequestSubscribe(string[] templateIds, Action<SubscribeResult> callback);

    /// <summary>
    /// 拉起微信「系统订阅消息」授权（好友互动提醒 / 排行榜超越提醒 / 游戏更新提醒）。
    /// 仅微信支持，订阅一次永久有效；其他平台恒回调 success=false（不支持的平台不弹窗）。
    /// </summary>
    /// <param name="msgTypes">系统订阅消息类型，推荐用 WeChatSubscribeMsgType 常量</param>
    /// <param name="callback">results 为「消息类型 → accept/reject/ban」</param>
    void RequestSubscribeSystemMessage(string[] msgTypes, Action<SubscribeResult> callback);
}

/// <summary> 微信系统订阅消息类型常量（wx.requestSubscribeSystemMessage 的 msgTypeList） </summary>
public static class WeChatSubscribeMsgType
{
    /// <summary> 好友互动提醒（赠礼 / 挑战等） </summary>
    public const string Interactive = "SYS_MSG_TYPE_INTERACTIVE";
    /// <summary> 排行榜超越提醒 </summary>
    public const string Rank = "SYS_MSG_TYPE_RANK";
    /// <summary> 游戏更新提醒 </summary>
    public const string WhatsNew = "SYS_MSG_TYPE_WHATS_NEW";
}

/// <summary> 订阅授权结果 </summary>
[Serializable]
public class SubscribeResult
{
    /// <summary> 授权弹窗流程是否成功完成（不代表用户全部同意，逐项结果看 results） </summary>
    public bool success;
    /// <summary> 失败原因（success=false 时有值） </summary>
    public string errMsg;
    /// <summary> 每个模板/消息类型的授权结果：accept / reject / ban / filter / fail </summary>
    public Dictionary<string, string> results = new();

    /// <summary> 某个模板是否被用户同意订阅（值必须为 "accept"） </summary>
    public bool IsAccepted(string templateId)
    {
        return results != null && !string.IsNullOrEmpty(templateId)
            && results.TryGetValue(templateId, out var status) && status == "accept";
    }

    /// <summary> 是否至少有一项被同意订阅 </summary>
    public bool AnyAccepted
    {
        get
        {
            if (results == null) return false;
            foreach (var kv in results)
            {
                if (kv.Value == "accept") return true;
            }
            return false;
        }
    }
}

/// <summary> 订阅参数校验：平台单次最多 3 项，超出截断并告警；空列表返回 null </summary>
internal static class SubscribeIdUtil
{
    internal static string[] Normalize(string[] ids, string tag)
    {
        if (ids == null || ids.Length == 0)
        {
            Debug.LogWarning($"[{tag}] 订阅 ID 列表为空");
            return null;
        }
        if (ids.Length <= 3)
        {
            return ids;
        }
        Debug.LogWarning($"[{tag}] 一次最多订阅 3 项，已截断为前 3 项");
        var trimmed = new string[3];
        Array.Copy(ids, trimmed, 3);
        return trimmed;
    }
}

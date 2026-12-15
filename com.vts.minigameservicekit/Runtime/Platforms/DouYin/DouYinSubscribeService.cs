using System;
using System.Collections.Generic;
using UnityEngine;
using TTSDK;

/// <summary>
/// 抖音订阅消息服务：TT.RequestSubscribeMessage（TTSDK 6.0.0+，需在点击回调里同步调用）。
/// 仅支持抖音 / 抖音极速版宿主；系统订阅消息为微信特有，抖音恒回调 success=false。
/// </summary>
public class DouYinSubscribeService : ISubscribeService
{
    public void RequestSubscribe(string[] templateIds, Action<SubscribeResult> callback)
    {
        var ids = SubscribeIdUtil.Normalize(templateIds, "DouYinSubscribe");
        if (ids == null)
        {
            callback?.Invoke(new SubscribeResult { success = false, errMsg = "templateIds 不能为空" });
            return;
        }

        TT.RequestSubscribeMessage(
            new List<string>(ids),
            success: (data) =>
            {
                var result = new SubscribeResult { success = true };
                if (data != null)
                {
                    foreach (var kv in data)
                    {
                        if (kv.Key == "errMsg") continue;
                        result.results[kv.Key] = kv.Value;
                    }
                }
                callback?.Invoke(result);
            },
            failed: (errCode, errMsg) =>
            {
                Debug.LogWarning($"[DouYinSubscribe] 请求订阅消息失败 errCode={errCode} errMsg={errMsg}");
                callback?.Invoke(new SubscribeResult { success = false, errMsg = errMsg });
            });
    }

    public void RequestSubscribeSystemMessage(string[] msgTypes, Action<SubscribeResult> callback)
    {
        Debug.LogWarning("[DouYinSubscribe] 抖音不支持系统订阅消息（微信特有：好友互动/排行超越/更新提醒）");
        callback?.Invoke(new SubscribeResult { success = false, errMsg = "抖音不支持系统订阅消息" });
    }
}


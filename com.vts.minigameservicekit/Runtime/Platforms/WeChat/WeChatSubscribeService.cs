using System;
using UnityEngine;
using WeChatWASM;

/// <summary>
/// 微信订阅消息服务：
/// - RequestSubscribe：WX.RequestSubscribeMessage（一次性订阅，需在点击回调里同步调用）
/// - RequestSubscribeSystemMessage：WX.RequestSubscribeSystemMessage（系统订阅消息：好友互动/排行超越/更新提醒，订阅一次永久有效）
/// </summary>
public class WeChatSubscribeService : ISubscribeService
{
    public void RequestSubscribe(string[] templateIds, Action<SubscribeResult> callback)
    {
        var ids = SubscribeIdUtil.Normalize(templateIds, "WeChatSubscribe");
        if (ids == null)
        {
            callback?.Invoke(new SubscribeResult { success = false, errMsg = "templateIds 不能为空" });
            return;
        }

        var op = new RequestSubscribeMessageOption
        {
            tmplIds = ids,
            success = (res) =>
            {
                var result = new SubscribeResult { success = true };
                if (res != null)
                {
                    foreach (var kv in res)
                    {
                        // 成功结果本身是字典（含动态模板 ID 键），跳过 errMsg
                        if (kv.Key == "errMsg") continue;
                        result.results[kv.Key] = kv.Value?.ToString();
                    }
                }
                callback?.Invoke(result);
            },
            fail = (res) =>
            {
                Debug.LogWarning("[WeChatSubscribe] 请求订阅消息失败: " + res?.errMsg);
                callback?.Invoke(new SubscribeResult { success = false, errMsg = res?.errMsg });
            },
        };
        WX.RequestSubscribeMessage(op);
    }

    public void RequestSubscribeSystemMessage(string[] msgTypes, Action<SubscribeResult> callback)
    {
        var types = SubscribeIdUtil.Normalize(msgTypes, "WeChatSubscribe");
        if (types == null)
        {
            callback?.Invoke(new SubscribeResult { success = false, errMsg = "msgTypes 不能为空" });
            return;
        }

        var op = new RequestSubscribeSystemMessageOption
        {
            msgTypeList = types,
            success = (res) =>
            {
                var result = new SubscribeResult { success = true };
                if (res != null)
                {
                    foreach (var kv in res)
                    {
                        if (kv.Key == "errMsg") continue;
                        result.results[kv.Key] = kv.Value;
                    }
                }
                callback?.Invoke(result);
            },
            fail = (res) =>
            {
                Debug.LogWarning("[WeChatSubscribe] 请求系统订阅消息失败: " + res?.errMsg);
                callback?.Invoke(new SubscribeResult { success = false, errMsg = res?.errMsg });
            },
        };
        WX.RequestSubscribeSystemMessage(op);
    }
}


using System;
using UnityEngine;

/// <summary> 编辑器模拟订阅服务：所有模板/类型均模拟用户同意（便于联调「订阅后发奖/解锁」流程） </summary>
public class MockSubscribeService : ISubscribeService
{
    public void RequestSubscribe(string[] templateIds, Action<SubscribeResult> callback)
    {
        var ids = SubscribeIdUtil.Normalize(templateIds, "MockSubscribe");
        if (ids == null)
        {
            callback?.Invoke(new SubscribeResult { success = false, errMsg = "templateIds 不能为空" });
            return;
        }
        var result = new SubscribeResult { success = true };
        foreach (var id in ids)
        {
            result.results[id] = "accept";
        }
        Debug.Log($"[Mock] 模拟订阅消息授权通过: {string.Join(",", ids)}");
        callback?.Invoke(result);
    }

    public void RequestSubscribeSystemMessage(string[] msgTypes, Action<SubscribeResult> callback)
    {
        var types = SubscribeIdUtil.Normalize(msgTypes, "MockSubscribe");
        if (types == null)
        {
            callback?.Invoke(new SubscribeResult { success = false, errMsg = "msgTypes 不能为空" });
            return;
        }
        var result = new SubscribeResult { success = true };
        foreach (var type in types)
        {
            result.results[type] = "accept";
        }
        Debug.Log($"[Mock] 模拟系统订阅消息授权通过: {string.Join(",", types)}");
        callback?.Invoke(result);
    }
}

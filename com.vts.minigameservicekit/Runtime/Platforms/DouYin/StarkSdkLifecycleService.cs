using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TTSDK;

/// <summary>
/// 抖音平台共用生命周期服务：TT.GetAppLifeCycle 的 OnShow/OnHide + ExitMiniProgram。
/// - 启动参数：TT.GetLaunchOptionsSync 填冷启动参数，OnShow 的参数字典带回本次进入的 query/scene 并刷新
/// - 系统事件：TT.OnNetworkStatusChange（6.1.3+）/ TT.OnMemoryWarning（6.5.4+）；
///   StarkSDK 暂无全局错误与音频中断的 C# 接口，OnError / OnAudioInterruptionBegin / OnAudioInterruptionEnd 不会触发
/// </summary>
public abstract class StarkSdkLifecycleServiceBase : LifecycleServiceBase
{
    protected StarkSdkLifecycleServiceBase()
    {
        LaunchInfo = ReadLaunchOptions();

        var lifecycle = TT.GetAppLifeCycle();
        lifecycle.OnHide += OnAppHide;
        lifecycle.OnShow += OnAppShow;

        RegisterSystemEvents();
    }

    private void RegisterSystemEvents()
    {
        try
        {
            TT.OnNetworkStatusChange(res => InvokeNetworkStatusChange(res.IsConnected, res.NetworkType.ToString()));
            TT.OnMemoryWarning(res => InvokeMemoryWarning((int)res.level));
        }
        catch (Exception e)
        {
            // 低版本 TTSDK（< 6.5.4）可能没有 OnMemoryWarning，失败时不影响其余生命周期能力
            Debug.LogWarning("[StarkLifecycle] 注册系统事件监听失败（请确认 TTSDK 版本 >= 6.5.4）: " + e.Message);
        }
    }

    private static LaunchInfo ReadLaunchOptions()
    {
        var info = new LaunchInfo();
        try
        {
            var opt = TT.GetLaunchOptionsSync();
            if (opt == null)
            {
                return info;
            }
            info.scene         = opt.Scene != null ? opt.Scene.ToString() : string.Empty;
            info.shareTicket   = opt.ShareTicket != null ? opt.ShareTicket.ToString() : string.Empty;
            info.referrerAppId = ReadRefererAppId(opt.RefererInfo);
            if (opt.Query != null)
            {
                info.query = new Dictionary<string, string>(opt.Query);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[StarkLifecycle] 读取启动参数失败: " + e.Message);
        }
        return info;
    }

    private static string ReadRefererAppId(Dictionary<string, string> refererInfo)
    {
        if (refererInfo == null)
        {
            return string.Empty;
        }
        if (refererInfo.TryGetValue("appId", out var appId) && !string.IsNullOrEmpty(appId))
        {
            return appId;
        }
        if (refererInfo.TryGetValue("app_id", out appId) && !string.IsNullOrEmpty(appId))
        {
            return appId;
        }
        return string.Empty;
    }

    private void OnAppHide()
    {
        InvokeOnHide();
    }

    private void OnAppShow(Dictionary<string, object> param)
    {
        InvokeLaunchInfo(MergeShowInfo(param));
        InvokeOnShow();
    }

    /// <summary>
    /// 热启动参数合并：OnShow 参数字典来自平台桥接，结构可能随版本变化，全程做容错；
    /// 本次 query 为空时保留上次 query（避免从后台切回清空分享来源）。
    /// </summary>
    private LaunchInfo MergeShowInfo(Dictionary<string, object> param)
    {
        var current = LaunchInfo ?? new LaunchInfo();
        if (param == null)
        {
            return current;
        }
        try
        {
            var info = new LaunchInfo
            {
                scene          = current.scene,
                shareTicket    = current.shareTicket,
                referrerAppId  = current.referrerAppId,
                query          = new Dictionary<string, string>(current.query ?? new Dictionary<string, string>()),
            };

            if (param.TryGetValue("scene", out var sceneRaw) && sceneRaw != null)
            {
                var scene = sceneRaw.ToString();
                if (!string.IsNullOrEmpty(scene)) info.scene = scene;
            }
            if (param.TryGetValue("shareTicket", out var ticketRaw) && ticketRaw != null)
            {
                var ticket = ticketRaw.ToString();
                if (!string.IsNullOrEmpty(ticket)) info.shareTicket = ticket;
            }
            if (param.TryGetValue("query", out var queryRaw))
            {
                var query = ExtractQuery(queryRaw);
                if (query.Count > 0) info.query = query;
            }
            return info;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[StarkLifecycle] 解析 OnShow 启动参数失败: " + e.Message);
            return current;
        }
    }

    /// <summary> 把平台桥接的 query（字典型或 "a=b&c=d" 字符串）统一转成 Dictionary&lt;string,string&gt;，标量值才保留 </summary>
    private static Dictionary<string, string> ExtractQuery(object queryRaw)
    {
        var result = new Dictionary<string, string>();
        if (queryRaw == null)
        {
            return result;
        }
        if (queryRaw is string queryString)
        {
            foreach (var pair in queryString.Split('&'))
            {
                if (string.IsNullOrEmpty(pair)) continue;
                var idx = pair.IndexOf('=');
                var key = idx >= 0 ? pair.Substring(0, idx) : pair;
                var value = idx >= 0 ? pair.Substring(idx + 1) : string.Empty;
                if (string.IsNullOrEmpty(key)) continue;
                result[Uri.UnescapeDataString(key)] = Uri.UnescapeDataString(value);
            }
            return result;
        }
        if (queryRaw is IDictionary dict)
        {
            foreach (DictionaryEntry entry in dict)
            {
                var key = entry.Key?.ToString();
                if (string.IsNullOrEmpty(key) || entry.Value == null) continue;
                // 只收字符串/数值/布尔等标量，嵌套对象忽略
                if (entry.Value is string || entry.Value is ValueType)
                {
                    result[key] = entry.Value.ToString();
                }
            }
        }
        return result;
    }

    protected override void InternalQuit(Action onSuccess = null, Action<string> onFailed = null, Action onComplete = null)
    {
        TT.ExitMiniProgram(false, (success) =>
        {
            if (success)
            {
                onSuccess?.Invoke();
            }
            else
            {
                onFailed?.Invoke("退出小游戏被拒绝或取消");
            }
        });
        onComplete?.Invoke();
    }
}


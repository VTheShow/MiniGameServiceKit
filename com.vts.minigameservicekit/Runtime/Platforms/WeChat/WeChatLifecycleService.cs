using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using WeChatWASM;

/// <summary>
/// 微信生命周期服务：
/// - 启动参数：WX.GetLaunchOptionsSync 填冷启动参数，WX.OnShow 带回本次进入的 query/scene 并刷新
/// - 系统事件：WX.OnError / OnNetworkStatusChange / OnAudioInterruptionBegin/End / OnMemoryWarning
/// </summary>
public class WeChatLifecycleService : LifecycleServiceBase
{
    public WeChatLifecycleService()
    {
        // 冷启动参数：构造时立即填充，游戏在 onReady 里即可读到 LaunchInfo / GetLaunchQuery
        try
        {
            LaunchInfo = FromLaunchOptions(WX.GetLaunchOptionsSync());
        }
        catch (Exception e)
        {
            Debug.LogWarning("[WeChatLifecycle] 读取启动参数失败: " + e.Message);
        }

        WX.OnHide((res) => InvokeOnHide());
        WX.OnShow((res) =>
        {
            // res 携带本次进入的参数（分享卡片 query / scene 等）：先刷新 LaunchInfo 再通知 OnShow
            InvokeLaunchInfo(MergeShowInfo(res));
            InvokeOnShow();
        });

        RegisterSystemEvents();
    }

    private void RegisterSystemEvents()
    {
        try
        {
            WX.OnError(err => InvokeError(err?.message));

            WX.OnNetworkStatusChange(res => InvokeNetworkStatusChange(res.isConnected, res.networkType));

            WX.OnAudioInterruptionBegin(res => InvokeAudioInterruptionBegin());
            WX.OnAudioInterruptionEnd(res => InvokeAudioInterruptionEnd());

            WX.OnMemoryWarning(res => InvokeMemoryWarning((int)res.level));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[WeChatLifecycle] 注册系统事件监听失败: " + e.Message);
        }
    }

    private static LaunchInfo FromLaunchOptions(LaunchOptionsGame opt)
    {
        var info = new LaunchInfo();
        if (opt == null)
        {
            return info;
        }
        info.scene        = FormatScene(opt.scene, string.Empty);
        info.shareTicket  = opt.shareTicket ?? string.Empty;
        info.referrerAppId = opt.referrerInfo?.appId ?? string.Empty;
        if (opt.query != null)
        {
            info.query = new Dictionary<string, string>(opt.query);
        }
        return info;
    }

    /// <summary>
    /// 热启动参数合并：本次 query 为空对象（如从后台直接切回）时保留上次 query，避免把分享来源参数清空；
    /// scene / shareTicket / referrerAppId 缺失时同样沿用旧值。
    /// </summary>
    private LaunchInfo MergeShowInfo(OnShowListenerResult res)
    {
        var current = LaunchInfo ?? new LaunchInfo();
        if (res == null)
        {
            return current;
        }
        var info = new LaunchInfo
        {
            scene          = FormatScene(res.scene, current.scene),
            shareTicket    = string.IsNullOrEmpty(res.shareTicket) ? current.shareTicket : res.shareTicket,
            referrerAppId  = string.IsNullOrEmpty(res.referrerInfo?.appId) ? current.referrerAppId : res.referrerInfo.appId,
            query          = res.query != null && res.query.Count > 0
                ? new Dictionary<string, string>(res.query)
                : new Dictionary<string, string>(current.query ?? new Dictionary<string, string>()),
        };
        return info;
    }

    /// <summary> 微信 scene 是数字枚举（C# 侧为 double），统一转成整数字符串；无效值（0）沿用 fallback </summary>
    private static string FormatScene(double scene, string fallback)
    {
        return scene > 0 ? ((long)scene).ToString(CultureInfo.InvariantCulture) : fallback;
    }

    protected override void InternalQuit(Action onSuccess = null, Action<string> onFailed = null, Action onComplete = null)
    {
        var op = new ExitMiniProgramOption()
        {
            success = (res) => onSuccess?.Invoke(),
            fail = (res) => onFailed?.Invoke(res.errMsg),
            complete = (res) => onComplete?.Invoke(),
        };
        WX.ExitMiniProgram(op);
    }
}


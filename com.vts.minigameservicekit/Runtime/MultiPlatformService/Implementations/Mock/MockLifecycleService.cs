using System;
using UnityEngine;

// 模拟生命周期服务：编辑器内退出 = 停止播放；真机 = 退出应用
// 提供 SimulateXxx 方法供编辑器联调启动参数与系统事件回调
public class MockLifecycleService : LifecycleServiceBase
{
    public MockLifecycleService()
    {
        // 编辑器内没有真实平台启动参数，场景值标记为 mock，query 为空
        LaunchInfo = new LaunchInfo { scene = "mock" };
    }

    /// <summary> 编辑器联调：模拟一次带启动参数的回到前台（验证分享回流/邀请码解析） </summary>
    public void SimulateShow(LaunchInfo info)
    {
        Debug.Log($"[Mock] 模拟回到前台: scene={info?.scene}, query={(info?.query != null ? string.Join("&", info.query) : string.Empty)}");
        InvokeLaunchInfo(info);
        InvokeOnShow();
    }

    /// <summary> 编辑器联调：模拟切到后台 </summary>
    public void SimulateHide()
    {
        Debug.Log("[Mock] 模拟切到后台");
        InvokeOnHide();
    }

    /// <summary> 编辑器联调：模拟网络状态变化 </summary>
    public void SimulateNetworkStatusChange(bool isConnected, string networkType)
    {
        Debug.Log($"[Mock] 模拟网络状态变化: isConnected={isConnected}, networkType={networkType}");
        InvokeNetworkStatusChange(isConnected, networkType);
    }

    /// <summary> 编辑器联调：模拟全局错误事件 </summary>
    public void SimulateError(string message)
    {
        Debug.Log($"[Mock] 模拟全局错误事件: {message}");
        InvokeError(message);
    }

    /// <summary> 编辑器联调：模拟音频中断开始 </summary>
    public void SimulateAudioInterruptionBegin()
    {
        Debug.Log("[Mock] 模拟音频中断开始");
        InvokeAudioInterruptionBegin();
    }

    /// <summary> 编辑器联调：模拟音频中断结束 </summary>
    public void SimulateAudioInterruptionEnd()
    {
        Debug.Log("[Mock] 模拟音频中断结束");
        InvokeAudioInterruptionEnd();
    }

    /// <summary> 编辑器联调：模拟内存不足告警 </summary>
    public void SimulateMemoryWarning(int level)
    {
        Debug.Log($"[Mock] 模拟内存不足告警: level={level}");
        InvokeMemoryWarning(level);
    }

    protected override void InternalQuit(Action onSuccess = null, Action<string> onFailed = null, Action onComplete = null)
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
        onSuccess?.Invoke();
        onComplete?.Invoke();
    }
}

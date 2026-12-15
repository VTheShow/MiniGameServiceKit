using System;

/// <summary>
/// 版本更新服务：小游戏发版后客户端可能仍在跑旧包，启动时检查一次，
/// 新包下载完成后可自动重启（autoApply=true）或由游戏弹窗确认后再调用 ApplyUpdate。
/// 微信：WX.GetUpdateManager；抖音：TT.GetUpdateManager（TTSDK 6.0.8+）。
/// </summary>
public interface IUpdateService
{
    /// <summary> 新版本是否已下载完成、可调用 ApplyUpdate（false 时调用 ApplyUpdate 只会打警告） </summary>
    bool IsUpdateReady { get; }

    /// <summary>
    /// 检查更新并注册下载结果监听（建议在启动流程最早阶段调用一次）。
    /// 有新版本时平台会自动下载：下载完成回调 isReady=true；下载失败或检查异常回调 success=false。
    /// 无新版本时回调 success=true, hasUpdate=false。
    /// 重复调用不会重复注册监听：已有结论时直接回放上次结果。
    /// </summary>
    /// <param name="onComplete">结果回调（可能同步回调，也可能在平台事件到达时异步回调）</param>
    /// <param name="autoApply">下载完成是否自动 ApplyUpdate 重启游戏；默认 false，由游戏决定何时重启（推荐先弹窗提示）</param>
    void CheckUpdate(Action<UpdateCheckResult> onComplete = null, bool autoApply = false);

    /// <summary> 应用已就绪的新版本并重启小游戏（仅 IsUpdateReady 为 true 时有效） </summary>
    void ApplyUpdate();
}

/// <summary> 版本更新检查结果 </summary>
[Serializable]
public class UpdateCheckResult
{
    /// <summary> 检查流程是否正常完成（无新版本或新版本已就绪为 true；检查/下载失败为 false） </summary>
    public bool success;
    /// <summary> 是否存在新版本 </summary>
    public bool hasUpdate;
    /// <summary> 新版本是否已下载完成（可 ApplyUpdate） </summary>
    public bool isReady;
    /// <summary> 失败原因（success=false 时有值） </summary>
    public string errMsg;
}

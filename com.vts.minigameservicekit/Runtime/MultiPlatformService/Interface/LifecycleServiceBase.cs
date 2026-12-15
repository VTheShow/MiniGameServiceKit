using System;

public abstract class LifecycleServiceBase : ILifecycleService
{
    /// <summary> 游戏进入后台（切出游戏、按Home键等） </summary>
    public event Action OnHide;

    /// <summary> 游戏回到前台 </summary>
    public event Action OnShow;

    /// <summary> 请求退出游戏（会先触发 OnBeforeQuit 让你保存） </summary>
    public event Action OnBeforeQuit;

    /// <summary>
    /// 回到前台并携带本次启动参数（冷启动后的首次 OnShow 与每次热启动都会触发）。
    /// 构造完成后即可读 LaunchInfo（已填充冷启动参数）；在此回调里读到的是本次进入的最新值。
    /// </summary>
    public event Action<LaunchInfo> OnShowWithLaunchInfo;

    /// <summary> 全局错误事件（脚本/运行时报错）。微信支持；抖音 StarkSDK 暂无对应 C# 接口，不会触发 </summary>
    public event Action<string> OnError;

    /// <summary>
    /// 网络状态变化：isConnected 是否有网，networkType 网络类型（wifi / 2g / 3g / 4g / 5g / unknown / none 等，按平台文档取值）。
    /// 双平台支持（抖音需 TTSDK 6.1.3+）。
    /// </summary>
    public event Action<bool, string> OnNetworkStatusChange;

    /// <summary> 音频被系统占用而中断开始（来电/闹钟/语音视频通话/广告等），此时应暂停 BGM 与音效。微信支持；抖音不会触发 </summary>
    public event Action OnAudioInterruptionBegin;

    /// <summary> 音频中断结束，可恢复播放。微信支持；抖音不会触发 </summary>
    public event Action OnAudioInterruptionEnd;

    /// <summary>
    /// 内存不足告警等级：5=MODERATE / 10=LOW / 15=CRITICAL（仅 Android 有等级，iOS 等可能回调 0）。
    /// 收到后建议释放不用的 AssetBundle / 缓存资源。双平台支持（抖音需 TTSDK 6.5.4+）。
    /// </summary>
    public event Action<int> OnMemoryWarning;

    /// <summary>
    /// 当前启动参数：构造后即为冷启动参数，每次回到前台（OnShow）刷新为本次进入的参数。
    /// 分享回流 query 可用 GetLaunchQuery("from") 读取，或直接读 LaunchInfo.query / scene。
    /// </summary>
    public LaunchInfo LaunchInfo { get; protected set; } = new LaunchInfo();

    /// <summary> 读取启动 query 参数（等价于 LaunchInfo.GetQuery(key, defaultValue)） </summary>
    public string GetLaunchQuery(string key, string defaultValue = null)
    {
        return LaunchInfo != null ? LaunchInfo.GetQuery(key, defaultValue) : defaultValue;
    }

    protected void InvokeOnShow() => OnShow?.Invoke();
    protected void InvokeOnHide() => OnHide?.Invoke();

    /// <summary> 更新启动参数并通知 OnShowWithLaunchInfo（传 null 表示沿用当前 LaunchInfo） </summary>
    protected void InvokeLaunchInfo(LaunchInfo info)
    {
        if (info != null)
        {
            LaunchInfo = info;
        }
        OnShowWithLaunchInfo?.Invoke(LaunchInfo);
    }

    protected void InvokeError(string message) => OnError?.Invoke(message);

    protected void InvokeNetworkStatusChange(bool isConnected, string networkType)
        => OnNetworkStatusChange?.Invoke(isConnected, networkType);

    protected void InvokeAudioInterruptionBegin() => OnAudioInterruptionBegin?.Invoke();
    protected void InvokeAudioInterruptionEnd() => OnAudioInterruptionEnd?.Invoke();
    protected void InvokeMemoryWarning(int level) => OnMemoryWarning?.Invoke(level);

    public void QuitGame(Action onSuccess = null, Action<string> onFailed = null, Action onComplete = null)
    {
        OnBeforeQuit?.Invoke();
        InternalQuit(onSuccess, onFailed, onComplete);
    }
    protected abstract void InternalQuit(Action onSuccess = null, Action<string> onFailed = null, Action onComplete = null);
}

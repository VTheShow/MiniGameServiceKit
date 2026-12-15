using System;
using UnityEngine;
using TTSDK;

/// <summary>
/// 抖音版本更新服务：TT.GetUpdateManager（TTSDK 6.0.8+）。
/// 主动检查并下载新版本，下载完成回调 isReady=true；可 autoApply 或由游戏弹窗确认后 ApplyUpdate。
/// </summary>
public class DouYinUpdateService : IUpdateService
{
    private TTUpdateManager m_manager;
    private Action<UpdateCheckResult> m_onComplete;
    private bool m_autoApply;
    private bool m_handlersBound;
    private UpdateCheckResult m_lastResult;

    public bool IsUpdateReady { get; private set; }

    public void CheckUpdate(Action<UpdateCheckResult> onComplete = null, bool autoApply = false)
    {
        // 已有结论：直接回放，避免重复注册监听
        if (m_lastResult != null)
        {
            onComplete?.Invoke(m_lastResult);
            return;
        }

        m_onComplete = onComplete;
        m_autoApply = autoApply;

        if (m_handlersBound)
        {
            return;
        }

        try
        {
            m_manager ??= TT.GetUpdateManager();
            m_manager.OnCheckForUpdate(res =>
            {
                if (res == null || !res.HasUpdate)
                {
                    Finish(new UpdateCheckResult { success = true, hasUpdate = false, isReady = false });
                    return;
                }
                // 有新版本：平台继续下载，等 OnUpdateReady / OnUpdateFailed 结束
                Debug.Log("[DouYinUpdate] 发现新版本，等待下载完成");
            });
            m_manager.OnUpdateReady(() =>
            {
                IsUpdateReady = true;
                Finish(new UpdateCheckResult { success = true, hasUpdate = true, isReady = true });
                if (m_autoApply)
                {
                    ApplyUpdate();
                }
            });
            m_manager.OnUpdateFailed(res =>
            {
                Finish(new UpdateCheckResult
                {
                    success = false,
                    hasUpdate = true,
                    isReady = false,
                    errMsg = string.IsNullOrEmpty(res?.Err) ? "新版本下载失败" : res.Err,
                });
            });
            m_handlersBound = true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[DouYinUpdate] 获取版本更新管理器失败（请确认 TTSDK 版本 >= 6.0.8）: " + e.Message);
            Finish(new UpdateCheckResult { success = false, errMsg = e.Message });
        }
    }

    public void ApplyUpdate()
    {
        if (!IsUpdateReady || m_manager == null)
        {
            Debug.LogWarning("[DouYinUpdate] 新版本尚未就绪，无法应用更新（等 CheckUpdate 回调 isReady=true 后再调用）");
            return;
        }
        m_manager.ApplyUpdate(new ApplyUpdateParams
        {
            Success = res => Debug.Log("[DouYinUpdate] 已应用新版本，游戏即将重启"),
            Fail = res => Debug.LogWarning("[DouYinUpdate] 应用新版本失败: " + res?.ErrMsg),
            Complete = () => { },
        });
    }

    private void Finish(UpdateCheckResult result)
    {
        m_lastResult = result;
        var cb = m_onComplete;
        m_onComplete = null;
        cb?.Invoke(result);
    }
}


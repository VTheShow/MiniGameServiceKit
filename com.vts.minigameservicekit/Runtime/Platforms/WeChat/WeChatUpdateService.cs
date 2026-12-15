using System;
using UnityEngine;
using WeChatWASM;

/// <summary>
/// 微信版本更新服务：WX.GetUpdateManager（基础库 1.9.90+）。
/// 微信每次启动（含热启动）自动向后台检查更新并下载新包，本服务把
/// onCheckForUpdate / onUpdateReady / onUpdateFailed 收敛成一次 CheckUpdate 回调。
/// 注意：检查事件只在启动时触发一次，CheckUpdate 应尽早调用；太晚注册可能收不到本次事件的回调。
/// </summary>
public class WeChatUpdateService : IUpdateService
{
    private WXUpdateManager m_manager;
    private Action<UpdateCheckResult> m_onComplete;
    private bool m_autoApply;
    private bool m_handlersBound;
    private UpdateCheckResult m_lastResult;

    public bool IsUpdateReady { get; private set; }

    public void CheckUpdate(Action<UpdateCheckResult> onComplete = null, bool autoApply = false)
    {
        // 已有结论（无更新/已就绪/失败）：直接回放，避免重复注册监听
        if (m_lastResult != null)
        {
            onComplete?.Invoke(m_lastResult);
            return;
        }

        m_onComplete = onComplete;
        m_autoApply = autoApply;

        // 监听只注册一次；重复调用只替换回调，等事件到达时用最新回调通知
        if (m_handlersBound)
        {
            return;
        }

        try
        {
            m_manager ??= WX.GetUpdateManager();
            m_manager.OnCheckForUpdate(OnCheckForUpdate);
            m_manager.OnUpdateReady(OnUpdateReady);
            m_manager.OnUpdateFailed(OnUpdateFailed);
            m_handlersBound = true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[WeChatUpdate] 获取版本更新管理器失败: " + e.Message);
            Finish(new UpdateCheckResult { success = false, errMsg = e.Message });
        }
    }

    public void ApplyUpdate()
    {
        if (!IsUpdateReady || m_manager == null)
        {
            Debug.LogWarning("[WeChatUpdate] 新版本尚未就绪，无法应用更新（等 CheckUpdate 回调 isReady=true 后再调用）");
            return;
        }
        m_manager.ApplyUpdate();
    }

    private void OnCheckForUpdate(OnCheckForUpdateListenerResult res)
    {
        if (res == null || !res.hasUpdate)
        {
            Finish(new UpdateCheckResult { success = true, hasUpdate = false, isReady = false });
            return;
        }
        // 有新版本：微信会自动下载，等 OnUpdateReady / OnUpdateFailed 结束
        Debug.Log("[WeChatUpdate] 发现新版本，等待微信下载完成");
    }

    private void OnUpdateReady(GeneralCallbackResult res)
    {
        IsUpdateReady = true;
        Finish(new UpdateCheckResult { success = true, hasUpdate = true, isReady = true });
        if (m_autoApply)
        {
            ApplyUpdate();
        }
    }

    private void OnUpdateFailed(GeneralCallbackResult res)
    {
        Finish(new UpdateCheckResult
        {
            success = false,
            hasUpdate = true,
            isReady = false,
            errMsg = string.IsNullOrEmpty(res?.errMsg) ? "新版本下载失败" : res.errMsg,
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


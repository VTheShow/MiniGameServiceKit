using System;
using UnityEngine;

/// <summary> 编辑器/非小游戏平台模拟更新服务：编辑器无平台更新机制，视为已是最新版本 </summary>
public class MockUpdateService : IUpdateService
{
    public bool IsUpdateReady => false;

    public void CheckUpdate(Action<UpdateCheckResult> onComplete = null, bool autoApply = false)
    {
        Debug.Log("[Mock] 模拟检查更新：当前已是最新版本（编辑器内无平台更新机制）");
        onComplete?.Invoke(new UpdateCheckResult { success = true, hasUpdate = false, isReady = false });
    }

    public void ApplyUpdate()
    {
        Debug.Log("[Mock] 模拟应用新版本并重启（编辑器内不执行）");
    }
}

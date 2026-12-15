using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using WeChatWASM;

/// <summary>
/// 微信排行榜服务：
/// - 成绩上报：WX.SetUserCloudStorage（基础库 1.9.92+），value 为微信排行榜标准 JSON：
///   {"wxgame":{"score":123,"update_time":1700000000},"extra":"..."}。
///   限制：key ≤ 128 字节，key+value ≤ 1024 字节，每个用户最多 128 个 KV。
/// - 好友榜：开放数据域 + 共享 Canvas（WX.GetOpenDataContext + WX.ShowOpenData + PostMessage）。
///   需配合独立 open-data 子工程（Samples~/WeChatOpenData），并在游戏内提供透明占位 RawImage（rotationX=180）。
///   通用 ShowRankList 因缺少占位区域，微信恒不支持。
/// </summary>
public class WeChatLeaderboardService : ILeaderboardService
{
    private const string RankMessageShow = "showFriendRank";
    private const string RankMessageRefresh = "refreshFriendRank";

    private WXOpenDataContext m_openDataContext;
    private bool m_friendRankShowing;

    public bool IsFriendRankSupported => true;

    #region 成绩上报

    public void SubmitScore(string key, long score, string extra = null, string zoneId = "default",
                            Action<LeaderboardResult> callback = null)
    {
        if (string.IsNullOrEmpty(key))
        {
            Debug.LogWarning("[WeChatLeaderboard] 上报成绩失败：key 不能为空（微信后台排行榜唯一标识）");
            callback?.Invoke(new LeaderboardResult { success = false, errMsg = "key 不能为空" });
            return;
        }
        if (!LeaderboardRules.IsValidScore(score))
        {
            Debug.LogWarning($"[WeChatLeaderboard] 上报成绩失败：score={score} 超出平台范围 [0, {LeaderboardRules.MaxScore}]");
            callback?.Invoke(new LeaderboardResult { success = false, errMsg = "score 超出平台范围 [0, int32_MAX]" });
            return;
        }

        var value = WeChatRankPayloadBuilder.Build((int)score, extra, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        if (!LeaderboardRules.IsValidWeChatKey(key) || !LeaderboardRules.IsValidWeChatValue(value))
        {
            var msg = $"排行榜上报内容超过微信限制（key ≤{LeaderboardRules.WeChatMaxKeyBytes} 字节、key+value ≤{LeaderboardRules.WeChatMaxValueBytes} 字节；当前 key={Encoding.UTF8.GetByteCount(key)} 字节, value={Encoding.UTF8.GetByteCount(value)} 字节），请缩短 key 或 extra";
            Debug.LogWarning("[WeChatLeaderboard] " + msg);
            callback?.Invoke(new LeaderboardResult { success = false, errMsg = msg });
            return;
        }

        var op = new SetUserCloudStorageOption
        {
            KVDataList = new[]
            {
                new KVData { key = key, value = value },
            },
            success = (res) =>
            {
                Debug.Log($"[WeChatLeaderboard] 上报成绩成功: key={key}, score={score}");
                callback?.Invoke(new LeaderboardResult { success = true });
            },
            fail = (res) =>
            {
                Debug.LogWarning("[WeChatLeaderboard] 上报成绩失败: " + res?.errMsg);
                callback?.Invoke(new LeaderboardResult { success = false, errMsg = res?.errMsg });
            },
        };
        WX.SetUserCloudStorage(op);
    }

    #endregion

    #region 排行榜 UI（开放数据域 + 共享 Canvas）

    public void ShowRankList(LeaderboardQuery query = null, Action<LeaderboardResult> callback = null)
    {
        const string msg = "微信小游戏不支持无占位的 ShowRankList：好友榜请调用 ShowFriendRank(query, placeholderRawImage)；其他榜单需在开放数据域自行扩展绘制";
        Debug.LogWarning("[WeChatLeaderboard] " + msg);
        callback?.Invoke(new LeaderboardResult { success = false, errMsg = msg });
    }

    public void ShowFriendRank(LeaderboardQuery query = null, RawImage placeholder = null,
                               Action<LeaderboardResult> callback = null)
    {
        query ??= new LeaderboardQuery();

        if (placeholder == null)
        {
            Reject("占位 RawImage 不能为空：请传入显示好友榜的 RawImage（透明占位图，rotationX=180）", callback);
            return;
        }
        if (placeholder.texture == null)
        {
            Reject("占位 RawImage 的 texture 不能为空（需放一张透明占位图，展示时会被动态替换）", callback);
            return;
        }
        if (!TryGetPlaceholderScreenRect(placeholder.rectTransform, out var x, out var y, out var width, out var height))
        {
            Reject("占位 RawImage 的屏幕区域无效（宽高需大于 0，且需处于可见的 UI Canvas 下）", callback);
            return;
        }

        // 官方要求：Unity 纹理与 Web 绘制存在倒立差异，占位 RawImage 需 rotationX=180
        var eulerX = placeholder.rectTransform.eulerAngles.x;
        if (Mathf.Abs(Mathf.DeltaAngle(eulerX, 180f)) > 1f)
        {
            Debug.LogWarning($"[WeChatLeaderboard] 占位 RawImage 的 rotationX 当前为 {eulerX:0.##}，官方建议设为 180，否则共享 Canvas 画面可能上下颠倒或点击区域错位");
        }

        try
        {
            // sharedCanvas 为全局单例：模式初始化后不可更改，只初始化一次并保存；
            // ScreenCanvas 需基础库 3.6.6+，低版本由转换 SDK 自动降级 OffScreenCanvas
            m_openDataContext ??= WX.GetOpenDataContext(new OpenDataContextOption
            {
                sharedCanvasMode = CanvasType.ScreenCanvas,
            });

            var message = new FriendRankMessage
            {
                type = RankMessageShow,
                key = string.IsNullOrEmpty(query.key) ? "score" : query.key,
                title = query.rankTitle ?? string.Empty,
                suffix = query.suffix ?? string.Empty,
                maxCount = Mathf.Clamp(query.maxCount, 1, 100),
            };

            // 先 ShowOpenData（内部设置 sharedCanvas 宽高并发送 WXRender），再发送业务消息触发拉取绘制
            WX.ShowOpenData(placeholder.texture, x, y, width, height);
            m_openDataContext.PostMessage(JsonUtility.ToJson(message));

            m_friendRankShowing = true;
            callback?.Invoke(new LeaderboardResult { success = true });
            Debug.Log($"[WeChatLeaderboard] 已请求展示好友榜: key={message.key}, rect=({x},{y},{width}x{height})，等待开放数据域绘制");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[WeChatLeaderboard] 展示好友榜失败（请确认转换时已勾选「使用好友关系链」并部署 open-data 子工程）: " + e.Message);
            callback?.Invoke(new LeaderboardResult { success = false, errMsg = e.Message });
        }
    }

    public void HideFriendRank()
    {
        if (!m_friendRankShowing)
        {
            Debug.Log("[WeChatLeaderboard] 当前未展示好友榜，忽略 HideFriendRank");
            return;
        }
        try
        {
            // OffScreenCanvas 模式下不调用 HideOpenData 会导致纹理错乱；ScreenCanvas 模式会把 sharedCanvas 移出屏幕
            WX.HideOpenData();
            Debug.Log("[WeChatLeaderboard] 已关闭好友榜开放数据域展示");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[WeChatLeaderboard] HideOpenData 失败: " + e.Message);
        }
        finally
        {
            m_friendRankShowing = false;
        }
    }

    public void RefreshFriendRank()
    {
        if (!m_friendRankShowing || m_openDataContext == null)
        {
            Debug.Log("[WeChatLeaderboard] 当前未展示好友榜，无法刷新");
            return;
        }
        try
        {
            m_openDataContext.PostMessage(JsonUtility.ToJson(new FriendRankMessage { type = RankMessageRefresh }));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[WeChatLeaderboard] 刷新好友榜失败: " + e.Message);
        }
    }

    private static void Reject(string errMsg, Action<LeaderboardResult> callback)
    {
        Debug.LogWarning("[WeChatLeaderboard] " + errMsg);
        callback?.Invoke(new LeaderboardResult { success = false, errMsg = errMsg });
    }

    /// <summary>
    /// 计算占位 RectTransform 在屏幕上的区域并换算为 WX.ShowOpenData 约定的坐标：
    /// x/y 相对屏幕左上角（0,0），width/height 为物理像素，y = Screen.height - maxY。
    /// 通过世界四角换算，兼容 CanvasScaler 任意缩放模式；Canvas 为 Screen Space - Overlay 时相机传 null，
    /// Screen Space - Camera / World Space 取根 Canvas 的 worldCamera。
    /// </summary>
    private static bool TryGetPlaceholderScreenRect(RectTransform rectTransform, out int x, out int y, out int width, out int height)
    {
        x = y = width = height = 0;
        if (rectTransform == null)
        {
            return false;
        }

        var corners = new Vector3[4];
        rectTransform.GetWorldCorners(corners);

        Camera cam = null;
        var canvas = rectTransform.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            var root = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
            if (root.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                cam = root.worldCamera;
            }
        }

        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        for (var i = 0; i < 4; i++)
        {
            var screenPoint = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
            min = Vector2.Min(min, screenPoint);
            max = Vector2.Max(max, screenPoint);
        }

        width = Mathf.RoundToInt(max.x - min.x);
        height = Mathf.RoundToInt(max.y - min.y);
        if (width <= 0 || height <= 0)
        {
            return false;
        }

        // Unity 屏幕坐标原点在左下角；WeChat ShowOpenData 的 x/y 以屏幕左上角为原点，y 需翻转
        x = Mathf.RoundToInt(min.x);
        y = Mathf.RoundToInt(Screen.height - max.y);
        return true;
    }

    [Serializable]
    private class FriendRankMessage
    {
        public string type;
        public string key;
        public string title;
        public string suffix;
        public int maxCount;
    }

    #endregion
}


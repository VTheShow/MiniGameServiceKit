using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary> 编辑器模拟排行榜服务：成绩上报与拉起榜单均模拟成功并打日志，便于联调界面流程 </summary>
public class MockLeaderboardService : ILeaderboardService
{
    /// <summary> 最近一次模拟上报的成绩（编辑器联调用） </summary>
    public long LastSubmittedScore { get; private set; }
    /// <summary> 最近一次模拟上报的排行榜标识 </summary>
    public string LastSubmittedKey { get; private set; }
    /// <summary> 模拟的好友榜是否处于展示状态（编辑器联调断言用） </summary>
    public bool IsFriendRankShowing { get; private set; }
    /// <summary> 最近一次模拟展示好友榜的查询参数 </summary>
    public LeaderboardQuery LastFriendRankQuery { get; private set; }

    public bool IsFriendRankSupported => true;

    public void SubmitScore(string key, long score, string extra = null, string zoneId = "default",
                            Action<LeaderboardResult> callback = null)
    {
        if (string.IsNullOrEmpty(key))
        {
            Debug.LogWarning("[MockLeaderboard] 上报成绩失败：key 不能为空");
            callback?.Invoke(new LeaderboardResult { success = false, errMsg = "key 不能为空" });
            return;
        }
        if (score < 0 || score > int.MaxValue)
        {
            Debug.LogWarning($"[MockLeaderboard] 上报成绩失败：score={score} 超出平台范围 [0, {int.MaxValue}]");
            callback?.Invoke(new LeaderboardResult { success = false, errMsg = "score 超出平台范围 [0, int32_MAX]" });
            return;
        }

        LastSubmittedKey = key;
        LastSubmittedScore = score;
        Debug.Log($"[Mock] 模拟上报排行榜成绩: key={key}, score={score}, extra={extra}, zoneId={zoneId}");
        callback?.Invoke(new LeaderboardResult { success = true });
    }

    public void ShowRankList(LeaderboardQuery query = null, Action<LeaderboardResult> callback = null)
    {
        query ??= new LeaderboardQuery();
        Debug.Log($"[Mock] 模拟拉起排行榜 UI: rankType={query.rankType}, relationType={query.relationType}, " +
                  $"zoneId={query.zoneId}, title={query.rankTitle}, suffix={query.suffix}");
        callback?.Invoke(new LeaderboardResult { success = true });
    }

    public void ShowFriendRank(LeaderboardQuery query = null, RawImage placeholder = null,
                               Action<LeaderboardResult> callback = null)
    {
        query ??= new LeaderboardQuery();
        LastFriendRankQuery = query;
        IsFriendRankShowing = true;
        Debug.Log($"[Mock] 模拟展示好友榜: key={query.key}, title={query.rankTitle}, suffix={query.suffix}, " +
                  $"maxCount={query.maxCount}, placeholder={(placeholder != null ? placeholder.name : "<null>")}");
        callback?.Invoke(new LeaderboardResult { success = true });
    }

    public void HideFriendRank()
    {
        if (!IsFriendRankShowing)
        {
            Debug.Log("[Mock] 当前未展示好友榜，忽略 HideFriendRank");
            return;
        }
        IsFriendRankShowing = false;
        Debug.Log("[Mock] 模拟关闭好友榜");
    }

    public void RefreshFriendRank()
    {
        Debug.Log(IsFriendRankShowing ? "[Mock] 模拟刷新好友榜" : "[Mock] 当前未展示好友榜，无法刷新");
    }
}

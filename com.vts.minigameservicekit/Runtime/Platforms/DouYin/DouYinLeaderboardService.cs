using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TTSDK;
using TTSDK.UNBridgeLib.LitJson;

/// <summary>
/// 抖音排行榜服务（TTSDK 6.0.0+）：
/// - 成绩上报：TT.SetImRankData（数值型 dataType=0，value 必须为 [0, int32_MAX) 的正数字符串）
/// - 拉起榜单：TT.GetImRankList 平台原生好友/总榜 UI（需先完成 TT.Login 登录；
///   shareTitle/shareImageUrl 需 TTSDK 6.6.2+）
/// 枚举型（段位）榜单与开放数据域自绘数据源（TT.GetImRankData）不在轻量版范围。
/// </summary>
public class DouYinLeaderboardService : ILeaderboardService
{
    public bool IsFriendRankSupported => true;

    public void SubmitScore(string key, long score, string extra = null, string zoneId = "default",
                            Action<LeaderboardResult> callback = null)
    {
        if (string.IsNullOrEmpty(key))
        {
            Debug.LogWarning("[DouYinLeaderboard] 上报成绩失败：key 不能为空");
            callback?.Invoke(new LeaderboardResult { success = false, errMsg = "key 不能为空" });
            return;
        }
        if (!LeaderboardRules.IsValidScore(score))
        {
            Debug.LogWarning($"[DouYinLeaderboard] 上报成绩失败：score={score} 超出平台范围 [0, {LeaderboardRules.MaxScore}]");
            callback?.Invoke(new LeaderboardResult { success = false, errMsg = "score 超出平台范围 [0, int32_MAX]" });
            return;
        }
        if (!LeaderboardRules.IsValidDouYinExtra(extra))
        {
            const string msg = "extra 超过抖音 128 字节限制";
            Debug.LogWarning("[DouYinLeaderboard] " + msg);
            callback?.Invoke(new LeaderboardResult { success = false, errMsg = msg });
            return;
        }

        try
        {
            var param = new JsonData
            {
                ["dataType"] = 0, // 数值型榜单
                ["value"] = score.ToString(CultureInfo.InvariantCulture),
                ["priority"] = 0, // 数值型不需要权重
                ["zoneId"] = string.IsNullOrEmpty(zoneId) ? "default" : zoneId,
            };
            if (!string.IsNullOrEmpty(extra))
            {
                param["extra"] = extra;
            }

            TT.SetImRankData(param, (isSuccess, errMsg) =>
            {
                if (isSuccess)
                {
                    Debug.Log($"[DouYinLeaderboard] 上报成绩成功: score={score}, zoneId={zoneId}");
                    callback?.Invoke(new LeaderboardResult { success = true });
                }
                else
                {
                    Debug.LogWarning("[DouYinLeaderboard] 上报成绩失败: " + errMsg);
                    callback?.Invoke(new LeaderboardResult { success = false, errMsg = errMsg });
                }
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning("[DouYinLeaderboard] 上报成绩异常（请确认 TTSDK 版本 >= 6.0.0）: " + e.Message);
            callback?.Invoke(new LeaderboardResult { success = false, errMsg = e.Message });
        }
    }

    public void ShowRankList(LeaderboardQuery query = null, Action<LeaderboardResult> callback = null)
    {
        query ??= new LeaderboardQuery();
        try
        {
            var param = new JsonData
            {
                ["dataType"] = 0, // 当前仅支持数值型榜单
                ["rankType"] = ToRankTypeString(query.rankType),
                ["relationType"] = ToRelationTypeString(query.relationType),
                ["zoneId"] = string.IsNullOrEmpty(query.zoneId) ? "default" : query.zoneId,
            };
            if (!string.IsNullOrEmpty(query.rankTitle))
            {
                param["rankTitle"] = query.rankTitle;
            }
            if (!string.IsNullOrEmpty(query.suffix))
            {
                param["suffix"] = query.suffix;
            }
            if (!string.IsNullOrEmpty(query.shareTitle))
            {
                param["shareTitle"] = query.shareTitle;
            }
            if (!string.IsNullOrEmpty(query.shareImageUrl))
            {
                param["shareImageUrl"] = query.shareImageUrl;
            }

            TT.GetImRankList(param, (isSuccess, errMsg) =>
            {
                if (isSuccess)
                {
                    Debug.Log("[DouYinLeaderboard] 排行榜拉起成功");
                    callback?.Invoke(new LeaderboardResult { success = true });
                }
                else
                {
                    Debug.LogWarning("[DouYinLeaderboard] 排行榜拉起失败（请确认已调用 AuthService.Login 登录）: " + errMsg);
                    callback?.Invoke(new LeaderboardResult { success = false, errMsg = errMsg });
                }
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning("[DouYinLeaderboard] 拉起排行榜异常（请确认 TTSDK 版本 >= 6.0.0）: " + e.Message);
            callback?.Invoke(new LeaderboardResult { success = false, errMsg = e.Message });
        }
    }

    public void ShowFriendRank(LeaderboardQuery query = null, RawImage placeholder = null,
                               Action<LeaderboardResult> callback = null)
    {
        // 抖音为平台原生好友榜 UI，不需要占位 RawImage，placeholder 忽略
        ShowRankList(AsFriendQuery(query), callback);
    }

    public void HideFriendRank()
    {
        Debug.Log("[DouYinLeaderboard] 抖音原生排行榜由平台 UI 自行关闭，无需调用 HideFriendRank");
    }

    public void RefreshFriendRank()
    {
        Debug.Log("[DouYinLeaderboard] 抖音原生排行榜由平台维护，刷新请重新调用 ShowFriendRank");
    }

    /// <summary> 复制查询参数并把关系类型固定为好友（不修改调用方传入的对象） </summary>
    private static LeaderboardQuery AsFriendQuery(LeaderboardQuery query)
    {
        query ??= new LeaderboardQuery();
        return new LeaderboardQuery
        {
            rankType = query.rankType,
            relationType = ELeaderboardRelationType.Friend,
            zoneId = query.zoneId,
            rankTitle = query.rankTitle,
            suffix = query.suffix,
            shareTitle = query.shareTitle,
            shareImageUrl = query.shareImageUrl,
            key = query.key,
            maxCount = query.maxCount,
        };
    }

    private static string ToRankTypeString(ELeaderboardRankType rankType)
    {
        switch (rankType)
        {
            case ELeaderboardRankType.Day:   return "day";
            case ELeaderboardRankType.Month: return "month";
            case ELeaderboardRankType.All:   return "all";
            default:                         return "week";
        }
    }

    private static string ToRelationTypeString(ELeaderboardRelationType relationType)
    {
        switch (relationType)
        {
            case ELeaderboardRelationType.All:    return "all";
            case ELeaderboardRelationType.Friend: return "friend";
            default:                              return "default";
        }
    }
}


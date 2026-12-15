using System;
using UnityEngine.UI;

/// <summary>
/// 排行榜服务：成绩上报 + 排行榜 UI。
/// - 微信：成绩上报（WX.SetUserCloudStorage，按微信排行榜标准格式写入 wxgame.score / update_time），
///   上报后可在微信公众平台配置「排行榜」，数据会在搜索 / 社交组件等场景展示（需审核）；
///   好友榜通过开放数据域 + 共享 Canvas 绘制（ShowFriendRank，需传入占位 RawImage，配套 Samples~/WeChatOpenData 子工程）；
///   通用 ShowRankList（无占位区域）在微信恒返回不支持。
/// - 抖音：成绩上报（TT.SetImRankData）+ 平台原生好友/总榜 UI（TT.GetImRankList，需先调用 AuthService.Login）。
/// </summary>
public interface ILeaderboardService
{
    /// <summary>
    /// 上报数值成绩（同一 key 重复上报覆盖旧值；日榜/周榜周期由平台按 update_time 过滤）。
    /// 微信：key 为微信后台「排行榜唯一标识」（KV key，如 "score"），以微信排行榜标准 JSON 格式写入；
    /// 抖音：平台榜不区分 key（传任意固定标识即可，仅用于日志），数据写入 TT.SetImRankData。
    /// 平台成绩范围均为 [0, int32_MAX)，超出或参数非法直接回调 success=false，不会发假成功。
    /// </summary>
    /// <param name="key">排行榜标识（微信必填，如 "score"；抖音忽略）</param>
    /// <param name="score">成绩（0 ~ 2147483647）</param>
    /// <param name="extra">附加信息：微信写入 value 顶层 extra 字段；抖音写入 extra（≤128 字节），可空</param>
    /// <param name="zoneId">排行榜分区：抖音 "default"/"test" 或自定义（微信忽略），默认 "default"</param>
    /// <param name="callback">上报结果回调（平台失败时 success=false 并带 errMsg）</param>
    void SubmitScore(string key, long score, string extra = null, string zoneId = "default",
                     Action<LeaderboardResult> callback = null);

    /// <summary>
    /// 拉起平台通用排行榜 UI（当前仅数值型榜单）。
    /// 抖音：TT.GetImRankList 平台原生 UI（需先完成登录，否则可能拉起失败）；
    /// 微信：不支持（没有占位区域无法绑定共享 Canvas），恒回调 success=false，好友榜请用 ShowFriendRank。
    /// </summary>
    void ShowRankList(LeaderboardQuery query = null, Action<LeaderboardResult> callback = null);

    /// <summary> 当前平台是否支持好友榜 UI（微信：开放数据域；抖音：原生好友榜；编辑器 Mock 视为支持） </summary>
    bool IsFriendRankSupported { get; }

    /// <summary>
    /// 展示好友排行榜。
    /// 微信：开放数据域 + 共享 Canvas（ScreenCanvas 模式，基础库 &lt; 3.6.6 时由转换 SDK 自动降级 OffScreenCanvas）。
    ///   需传入游戏内占位 UI：RawImage（texture 用任意透明占位图，rotationX 设为 180），
    ///   服务会按占位区域在屏幕上的实际位置与物理像素自动调用 WX.ShowOpenData 并通知开放数据域拉取绘制；
    ///   开放数据域代码需部署 Samples~/WeChatOpenData/open-data（替换导出目录 open-data）。
    ///   主域 → 开放数据域为单向通信：回调 success=true 仅表示请求已发出，加载失败/无数据由开放数据域自行绘制提示。
    /// 抖音：忽略 placeholder，等价于 ShowRankList（relationType=Friend 的原生好友榜，需先登录）。
    /// </summary>
    /// <param name="query">查询参数（微信使用 key / rankTitle / suffix / maxCount；抖音使用 rankType / zoneId 等，关系固定为好友）</param>
    /// <param name="placeholder">占位 RawImage（仅微信需要；放在 Screen Space Overlay 等相机可正确换算的 UI 上）</param>
    void ShowFriendRank(LeaderboardQuery query = null, RawImage placeholder = null, Action<LeaderboardResult> callback = null);

    /// <summary>
    /// 关闭好友排行榜。
    /// 微信：调用 WX.HideOpenData（必须在关闭弹窗时调用，OffScreenCanvas 模式下不调用会导致纹理错乱）；
    /// 抖音：原生排行榜由平台 UI 自行关闭，此处仅记录日志不做操作。
    /// </summary>
    void HideFriendRank();

    /// <summary>
    /// 刷新当前展示中的好友榜。
    /// 微信：通知开放数据域重新拉取好友数据并重绘；抖音：原生榜由平台维护，忽略并记录日志（可重新 ShowFriendRank）；Mock：记录日志。
    /// </summary>
    void RefreshFriendRank();
}

/// <summary> 排行榜操作结果 </summary>
[Serializable]
public class LeaderboardResult
{
    public bool success;
    /// <summary> 失败原因（success=false 时有值） </summary>
    public string errMsg;
}

/// <summary> 排行榜 UI 查询参数（当前仅抖音使用，微信 ShowRankList 不支持） </summary>
[Serializable]
public class LeaderboardQuery
{
    /// <summary> 榜单周期：日榜 / 周榜 / 月榜 / 总榜 </summary>
    public ELeaderboardRankType rankType = ELeaderboardRankType.Week;

    /// <summary> 关系类型：Default=好友榜+总榜；All=总榜；Friend=好友榜 </summary>
    public ELeaderboardRelationType relationType = ELeaderboardRelationType.Default;

    /// <summary> 排行榜分区标识（"default" 线上 / "test" 测试 / 自定义），默认 default；微信忽略 </summary>
    public string zoneId = "default";

    /// <summary> 微信好友榜读取的 KV key，需与 SubmitScore 的 key 一致（= 微信后台排行榜唯一标识），默认 "score"；抖音忽略 </summary>
    public string key = "score";

    /// <summary> 微信好友榜最多展示的好友条数（1~100，开放数据域再截断），默认 50；抖音忽略 </summary>
    public int maxCount = 50;

    /// <summary> 排行榜标题（可空） </summary>
    public string rankTitle = "排行榜";

    /// <summary> 分数后缀文案，如 "分"（可空） </summary>
    public string suffix = "分";

    /// <summary> 排行榜分享卡片标题（可空；抖音需 TTSDK 6.6.2+） </summary>
    public string shareTitle;

    /// <summary> 排行榜分享卡片封面图 URL（可空；抖音需 TTSDK 6.6.2+） </summary>
    public string shareImageUrl;
}

/// <summary> 榜单周期（对应抖音 GetImRankList 的 rankType：day / week / month / all） </summary>
public enum ELeaderboardRankType
{
    Day = 0,
    Week = 1,
    Month = 2,
    All = 3,
}

/// <summary> 关系类型（对应抖音 GetImRankList 的 relationType：default / all / friend） </summary>
public enum ELeaderboardRelationType
{
    Default = 0,
    All = 1,
    Friend = 2,
}

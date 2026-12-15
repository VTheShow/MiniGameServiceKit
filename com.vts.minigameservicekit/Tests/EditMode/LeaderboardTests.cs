using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

/// <summary> 排行榜纯逻辑：成绩范围、字节限制、微信标准 JSON 载荷 </summary>
public class LeaderboardRulesTests
{
    [Test]
    public void Score_Range_IsZeroToInt32Max()
    {
        Assert.IsFalse(LeaderboardRules.IsValidScore(-1));
        Assert.IsTrue(LeaderboardRules.IsValidScore(0));
        Assert.IsTrue(LeaderboardRules.IsValidScore(12345));
        Assert.IsTrue(LeaderboardRules.IsValidScore(int.MaxValue));
        Assert.IsFalse(LeaderboardRules.IsValidScore((long)int.MaxValue + 1));
    }

    [Test]
    public void WeChatKey_IsLimitedTo128Utf8Bytes()
    {
        Assert.IsFalse(LeaderboardRules.IsValidWeChatKey(null));
        Assert.IsFalse(LeaderboardRules.IsValidWeChatKey(""));
        Assert.IsTrue(LeaderboardRules.IsValidWeChatKey(new string('k', 128)));
        Assert.IsFalse(LeaderboardRules.IsValidWeChatKey(new string('k', 129)));

        // 中文 UTF-8 每字 3 字节：42 字 = 126 字节（合法），43 字 = 129 字节（超限）
        Assert.IsTrue(LeaderboardRules.IsValidWeChatKey(new string('榜', 42)));
        Assert.IsFalse(LeaderboardRules.IsValidWeChatKey(new string('榜', 43)));
    }

    [Test]
    public void WeChatValue_IsLimitedTo1024Utf8Bytes()
    {
        Assert.IsTrue(LeaderboardRules.IsValidWeChatValue(new string('v', 1024)));
        Assert.IsFalse(LeaderboardRules.IsValidWeChatValue(new string('v', 1025)));
        Assert.IsFalse(LeaderboardRules.IsValidWeChatValue(null));
        Assert.IsFalse(LeaderboardRules.IsValidWeChatValue(""));
    }

    [Test]
    public void DouYinExtra_IsOptional_AndLimitedTo128Utf8Bytes()
    {
        Assert.IsTrue(LeaderboardRules.IsValidDouYinExtra(null));
        Assert.IsTrue(LeaderboardRules.IsValidDouYinExtra(""));
        Assert.IsTrue(LeaderboardRules.IsValidDouYinExtra(new string('e', 128)));
        Assert.IsFalse(LeaderboardRules.IsValidDouYinExtra(new string('e', 129)));
        Assert.IsFalse(LeaderboardRules.IsValidDouYinExtra(new string('榜', 43)));
    }
}

/// <summary> 微信排行榜 value 载荷（对齐官方 KVData 规范示例格式） </summary>
public class WeChatRankPayloadBuilderTests
{
    [Test]
    public void Build_WithoutExtra_OutputsOnlyWxGameObject()
    {
        var json = WeChatRankPayloadBuilder.Build(16, null, 1513080573);

        Assert.AreEqual("{\"wxgame\":{\"score\":16,\"update_time\":1513080573}}", json);
    }

    [Test]
    public void Build_EmptyExtra_TreatedAsAbsent()
    {
        var json = WeChatRankPayloadBuilder.Build(0, "", 1700000000);

        Assert.AreEqual("{\"wxgame\":{\"score\":0,\"update_time\":1700000000}}", json);
    }

    [Test]
    public void Build_WithExtra_AddsTopLevelExtraField()
    {
        var json = WeChatRankPayloadBuilder.Build(16, "cost_ms=36500", 1513080573);

        Assert.AreEqual("{\"wxgame\":{\"score\":16,\"update_time\":1513080573},\"extra\":\"cost_ms=36500\"}", json);
    }

    [Test]
    public void Build_UsesSecondsTimestamp_NotMilliseconds()
    {
        const long seconds = 1700000000; // 10 位秒级时间戳
        var json = WeChatRankPayloadBuilder.Build(1, null, seconds);

        StringAssert.Contains("\"update_time\":" + seconds + "}", json);
    }
}

/// <summary> 编辑器 Mock 排行榜服务：参数校验、状态记录、开关语义 </summary>
public class MockLeaderboardServiceTests
{
    private GameObject m_placeholderGo;
    private RawImage m_placeholder;

    [SetUp]
    public void SetUp()
    {
        m_placeholderGo = new GameObject("RankPlaceholder");
        m_placeholder = m_placeholderGo.AddComponent<RawImage>();
    }

    [TearDown]
    public void TearDown()
    {
        if (m_placeholderGo != null)
        {
            Object.DestroyImmediate(m_placeholderGo);
        }
    }

    [Test]
    public void SubmitScore_Valid_RecordsAndSucceedsOnce()
    {
        var service = new MockLeaderboardService();
        var count = 0;
        LeaderboardResult result = null;

        service.SubmitScore("score", 12345, extra: "lv=8", callback: r =>
        {
            count++;
            result = r;
        });

        Assert.AreEqual(1, count);
        Assert.IsTrue(result.success);
        Assert.AreEqual("score", service.LastSubmittedKey);
        Assert.AreEqual(12345L, service.LastSubmittedScore);
    }

    [Test]
    public void SubmitScore_InvalidKeyOrScore_FailsWithoutRecording()
    {
        var service = new MockLeaderboardService();

        LeaderboardResult r1 = null;
        service.SubmitScore(null, 10, callback: r => r1 = r);
        Assert.IsFalse(r1.success);
        Assert.IsNull(service.LastSubmittedKey);

        LeaderboardResult r2 = null;
        service.SubmitScore("score", -1, callback: r => r2 = r);
        Assert.IsFalse(r2.success);
        Assert.IsNull(service.LastSubmittedKey);

        LeaderboardResult r3 = null;
        service.SubmitScore("score", (long)int.MaxValue + 1, callback: r => r3 = r);
        Assert.IsFalse(r3.success);
        Assert.IsNull(service.LastSubmittedKey);

        // 边界值合法
        service.SubmitScore("score", 0);
        Assert.AreEqual(0L, service.LastSubmittedScore);
        service.SubmitScore("score", int.MaxValue);
        Assert.AreEqual((long)int.MaxValue, service.LastSubmittedScore);
    }

    [Test]
    public void ShowFriendRank_RecordsQueryAndState_UntilHidden()
    {
        var service = new MockLeaderboardService();
        var query = new LeaderboardQuery { key = "my_rank", rankTitle = "好友周榜", suffix = "分", maxCount = 20 };

        LeaderboardResult result = null;
        service.ShowFriendRank(query, m_placeholder, r => result = r);

        Assert.IsTrue(result.success);
        Assert.IsTrue(service.IsFriendRankShowing);
        Assert.AreSame(query, service.LastFriendRankQuery);
        Assert.AreEqual("my_rank", service.LastFriendRankQuery.key);

        service.HideFriendRank();
        Assert.IsFalse(service.IsFriendRankShowing);

        // 重复隐藏安全
        service.HideFriendRank();
        Assert.IsFalse(service.IsFriendRankShowing);
    }

    [Test]
    public void ShowFriendRank_NullQuery_UsesDefaultQuery()
    {
        var service = new MockLeaderboardService();

        service.ShowFriendRank(null, null);

        Assert.IsTrue(service.IsFriendRankShowing);
        Assert.IsNotNull(service.LastFriendRankQuery);
        Assert.AreEqual("score", service.LastFriendRankQuery.key);
        Assert.AreEqual(50, service.LastFriendRankQuery.maxCount);
    }

    [Test]
    public void RefreshFriendRank_IsSafeWhetherShowingOrNot()
    {
        var service = new MockLeaderboardService();

        Assert.DoesNotThrow(() => service.RefreshFriendRank());

        service.ShowFriendRank();
        Assert.DoesNotThrow(() => service.RefreshFriendRank());
    }

    [Test]
    public void DefaultQuery_MatchesWeChatStandardDefaults()
    {
        var query = new LeaderboardQuery();

        Assert.AreEqual("score", query.key);
        Assert.AreEqual(50, query.maxCount);
        Assert.AreEqual("default", query.zoneId);
        Assert.AreEqual(ELeaderboardRankType.Week, query.rankType);
        Assert.AreEqual(ELeaderboardRelationType.Default, query.relationType);
    }
}

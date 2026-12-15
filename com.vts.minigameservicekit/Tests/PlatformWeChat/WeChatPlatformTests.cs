using NUnit.Framework;

/// <summary>
/// 微信平台专属测试：仅当团结激活 WeChat 子平台（MINIGAME_SUBPLATFORM_WEIXIN）且启用 testables 时编译运行。
/// 覆盖 Provider 装配与不触达 JS 桥的客户端校验分支。
/// </summary>
public class WeChatPlatformTests
{
    [Test]
    public void Provider_CreatesExpectedServices()
    {
        var provider = new WeChatPlatformProvider();

        Assert.IsInstanceOf<WeChatInitializer>(provider.CreateSdkInitializer());
        Assert.IsInstanceOf<WeChatSaveService>(provider.CreateSaveService());
        Assert.IsInstanceOf<WeChatLeaderboardService>(provider.CreateLeaderboardService());
    }

    [Test]
    public void Leaderboard_SubmitScore_InvalidArguments_FailBeforeSdkCall()
    {
        var service = new WeChatLeaderboardService();

        LeaderboardResult r1 = null;
        service.SubmitScore(null, 10, callback: r => r1 = r);
        Assert.IsNotNull(r1);
        Assert.IsFalse(r1.success);
        Assert.IsFalse(string.IsNullOrEmpty(r1.errMsg));

        LeaderboardResult r2 = null;
        service.SubmitScore("score", -1, callback: r => r2 = r);
        Assert.IsNotNull(r2);
        Assert.IsFalse(r2.success);

        LeaderboardResult r3 = null;
        service.SubmitScore("score", (long)int.MaxValue + 1, callback: r => r3 = r);
        Assert.IsNotNull(r3);
        Assert.IsFalse(r3.success);
    }

    [Test]
    public void Leaderboard_ShowFriendRank_NullPlaceholder_FailsWithMessage()
    {
        var service = new WeChatLeaderboardService();

        LeaderboardResult result = null;
        service.ShowFriendRank(null, null, r => result = r);

        Assert.IsNotNull(result);
        Assert.IsFalse(result.success);
        Assert.IsFalse(string.IsNullOrEmpty(result.errMsg));

        // 未展示时 Hide / Refresh 应安全忽略
        Assert.DoesNotThrow(() => service.HideFriendRank());
        Assert.DoesNotThrow(() => service.RefreshFriendRank());
    }

    [Test]
    public void Subscribe_EmptyTemplateIds_FailsBeforeSdkCall()
    {
        var service = new WeChatSubscribeService();

        SubscribeResult r1 = null;
        service.RequestSubscribe(new string[0], r => r1 = r);
        Assert.IsNotNull(r1);
        Assert.IsFalse(r1.success);
        Assert.IsFalse(string.IsNullOrEmpty(r1.errMsg));

        SubscribeResult r2 = null;
        service.RequestSubscribeSystemMessage(null, r => r2 = r);
        Assert.IsNotNull(r2);
        Assert.IsFalse(r2.success);
    }
}

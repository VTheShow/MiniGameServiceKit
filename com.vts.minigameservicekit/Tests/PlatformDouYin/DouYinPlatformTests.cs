using NUnit.Framework;

/// <summary>
/// 抖音平台专属测试：仅当团结激活 DouYin 子平台（MINIGAME_SUBPLATFORM_DOUYIN）且启用 testables 时编译运行。
/// 覆盖 Provider 装配与不触达平台桥的客户端校验分支。
/// </summary>
public class DouYinPlatformTests
{
    [Test]
    public void Provider_CreatesExpectedServices()
    {
        var provider = new DouYinPlatformProvider();

        Assert.IsInstanceOf<DouYinInitializer>(provider.CreateSdkInitializer());
        Assert.IsInstanceOf<DouYinSaveService>(provider.CreateSaveService());
        Assert.IsInstanceOf<DouYinLeaderboardService>(provider.CreateLeaderboardService());
    }

    [Test]
    public void Leaderboard_SubmitScore_InvalidArguments_FailBeforeSdkCall()
    {
        var service = new DouYinLeaderboardService();

        LeaderboardResult r1 = null;
        service.SubmitScore(null, 10, callback: r => r1 = r);
        Assert.IsNotNull(r1);
        Assert.IsFalse(r1.success);

        LeaderboardResult r2 = null;
        service.SubmitScore("score", -1, callback: r => r2 = r);
        Assert.IsNotNull(r2);
        Assert.IsFalse(r2.success);

        LeaderboardResult r3 = null;
        service.SubmitScore("score", 10, extra: new string('x', 129), callback: r => r3 = r);
        Assert.IsNotNull(r3);
        Assert.IsFalse(r3.success);
        StringAssert.Contains("128", r3.errMsg);
    }

    [Test]
    public void Subscribe_SystemMessage_IsUnsupported()
    {
        var service = new DouYinSubscribeService();

        SubscribeResult result = null;
        service.RequestSubscribeSystemMessage(new[] { "SYS_MSG_TYPE_RANK" }, r => result = r);

        Assert.IsNotNull(result);
        Assert.IsFalse(result.success);
        Assert.IsFalse(string.IsNullOrEmpty(result.errMsg));
    }

    [Test]
    public void Update_ApplyUpdate_BeforeReady_IsSafeNoOp()
    {
        var service = new DouYinUpdateService();

        Assert.IsFalse(service.IsUpdateReady);
        Assert.DoesNotThrow(() => service.ApplyUpdate());
    }
}

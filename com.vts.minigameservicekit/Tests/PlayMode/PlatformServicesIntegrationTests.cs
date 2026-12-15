using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using VTS.MiniGameService;

/// <summary>
/// PlayMode 集成：PlatformServices.Initialize 一步式初始化（编辑器走 Mock）→ 所有服务可用；
/// FallbackToMock 后仍全部非空且状态正确。
/// </summary>
public class PlatformServicesIntegrationTests
{
    [UnityTest]
    public IEnumerator Initialize_EditorMock_AllServicesAvailable_AndFallbackKeepsNonNull()
    {
        var ready = false;
        var fallbackCode = 0;
        var fallbackCalled = false;

        PlatformServices.Initialize(
            onReady: () => ready = true,
            onFallback: code =>
            {
                fallbackCalled = true;
                fallbackCode = code;
            });

        yield return null;

        Assert.IsTrue(ready, "MockInitializer 应同步成功并回调 onReady");
        Assert.IsFalse(fallbackCalled);
        Assert.AreEqual(0, fallbackCode);
        Assert.AreEqual(EPlatformInitState.Success, PlatformServices.InitState);
        Assert.IsTrue(PlatformServices.IsInitSuccess);
        Assert.IsFalse(PlatformServices.IsFallbackMode);

        AssertAllServicesAvailable();

        Assert.IsInstanceOf<MockAdService>(PlatformServices.AdService);
        Assert.IsInstanceOf<MockSaveService>(PlatformServices.SaveService);
        Assert.IsInstanceOf<MockLeaderboardService>(PlatformServices.LeaderboardService);
        Assert.IsInstanceOf<MockSubscribeService>(PlatformServices.SubscribeService);
        Assert.IsInstanceOf<MockUpdateService>(PlatformServices.UpdateService);
        Assert.IsInstanceOf<MockLifecycleService>(PlatformServices.LifecycleService);

        PlatformServices.FallbackToMock();

        Assert.AreEqual(EPlatformInitState.FallbackMock, PlatformServices.InitState);
        Assert.IsTrue(PlatformServices.IsFallbackMode);
        Assert.IsFalse(PlatformServices.IsInitSuccess);
        AssertAllServicesAvailable();
        Assert.IsInstanceOf<MockLeaderboardService>(PlatformServices.LeaderboardService);
        Assert.IsInstanceOf<MockLifecycleService>(PlatformServices.LifecycleService);
    }

    private static void AssertAllServicesAvailable()
    {
        Assert.IsNotNull(PlatformServices.SdkInitializer);
        Assert.IsNotNull(PlatformServices.AdService);
        Assert.IsNotNull(PlatformServices.SaveService);
        Assert.IsNotNull(PlatformServices.AuthService);
        Assert.IsNotNull(PlatformServices.SocialService);
        Assert.IsNotNull(PlatformServices.PaymentService);
        Assert.IsNotNull(PlatformServices.UtilityService);
        Assert.IsNotNull(PlatformServices.LifecycleService);
        Assert.IsNotNull(PlatformServices.ComplianceService);
        Assert.IsNotNull(PlatformServices.InterstitialAdService);
        Assert.IsNotNull(PlatformServices.UpdateService);
        Assert.IsNotNull(PlatformServices.SubscribeService);
        Assert.IsNotNull(PlatformServices.LeaderboardService);
    }
}

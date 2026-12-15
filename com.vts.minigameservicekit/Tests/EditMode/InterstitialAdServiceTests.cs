using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VTS.MiniGameService;

/// <summary>
/// 插屏频控：免打扰关卡 / 关卡间隔 / 时间间隔 / 免广告谓词 / ResetState / 状态持久化。
/// 通过 InterstitialPresenter 测试注入替代真实平台插屏调用，不依赖 AdService。
/// </summary>
public class InterstitialAdServiceTests
{
    private const string SaveKey = "__kit_interstitial_policy_state";
    private InterstitialPolicySO m_config;

    [SetUp]
    public void SetUp()
    {
        PlatformServices.SaveService.Delete(SaveKey);
        m_config = ScriptableObject.CreateInstance<InterstitialPolicySO>();
    }

    [TearDown]
    public void TearDown()
    {
        PlatformServices.SaveService.Delete(SaveKey);
        if (m_config != null)
        {
            Object.DestroyImmediate(m_config);
        }
    }

    private InterstitialAdService CreateService(out List<int> shown)
    {
        var list = new List<int>();
        shown = list;
        var service = new InterstitialAdService();
        service.Configure(m_config);
        service.InterstitialPresenter = () => list.Add(1);
        return service;
    }

    [Test]
    public void NoConfigOrDisabled_NeverShows()
    {
        var service = new InterstitialAdService();
        var shown = 0;
        service.InterstitialPresenter = () => shown++;
        // 未 Configure：相当于配置为 null
        Assert.IsFalse(service.NotifyLevelSettled(99));

        m_config.enable = false;
        m_config.firstNoAdLevels = 0;
        m_config.intervalLevels = 0;
        m_config.intervalSeconds = 0f;
        service.Configure(m_config);
        Assert.IsFalse(service.NotifyLevelSettled(99));
        Assert.AreEqual(0, shown);
    }

    [Test]
    public void FirstNoAdLevels_BlocksLevelsUpToThreshold()
    {
        m_config.firstNoAdLevels = 3;
        m_config.intervalLevels = 0;
        m_config.intervalSeconds = 0f;
        var service = CreateService(out var shown);

        Assert.IsFalse(service.NotifyLevelSettled(1));
        Assert.IsFalse(service.NotifyLevelSettled(3));
        Assert.AreEqual(0, shown.Count);

        Assert.IsTrue(service.NotifyLevelSettled(4));
        Assert.AreEqual(1, shown.Count);
    }

    [Test]
    public void IntervalLevels_RequiresEnoughLevelsBetweenShows()
    {
        m_config.firstNoAdLevels = 0;
        m_config.intervalLevels = 2;
        m_config.intervalSeconds = 0f;
        var service = CreateService(out var shown);

        Assert.IsTrue(service.NotifyLevelSettled(4));
        Assert.IsFalse(service.NotifyLevelSettled(5), "间隔 1 关 < 2，不弹");
        Assert.IsTrue(service.NotifyLevelSettled(6), "间隔 2 关满足，可弹");
        Assert.AreEqual(2, shown.Count);
    }

    [Test]
    public void IntervalSeconds_BlocksUntilEnoughTimePassed()
    {
        m_config.firstNoAdLevels = 0;
        m_config.intervalLevels = 0;
        m_config.intervalSeconds = 3600f;
        var service = CreateService(out var shown);

        Assert.IsTrue(service.NotifyLevelSettled(1));
        Assert.IsFalse(service.NotifyLevelSettled(2), "刚展示过，时间间隔未到");
        Assert.AreEqual(1, shown.Count);
    }

    [Test]
    public void AdFreePredicate_DisablesAutoInterstitial()
    {
        m_config.firstNoAdLevels = 0;
        m_config.intervalLevels = 0;
        m_config.intervalSeconds = 0f;
        var service = CreateService(out var shown);

        var adFree = true;
        service.SetAdFreePredicate(() => adFree);

        Assert.IsFalse(service.AdsAllowed);
        Assert.IsFalse(service.NotifyLevelSettled(10));
        Assert.AreEqual(0, shown.Count);

        adFree = false;
        Assert.IsTrue(service.AdsAllowed);
        Assert.IsTrue(service.NotifyLevelSettled(10));
        Assert.AreEqual(1, shown.Count);
    }

    [Test]
    public void ResetState_ClearsFrequencyState()
    {
        m_config.firstNoAdLevels = 0;
        m_config.intervalLevels = 5;
        m_config.intervalSeconds = 0f;
        var service = CreateService(out var shown);

        Assert.IsTrue(service.NotifyLevelSettled(4));
        Assert.IsFalse(service.NotifyLevelSettled(5));

        service.ResetState();

        Assert.IsTrue(service.NotifyLevelSettled(5), "ResetState 后不再受上次关卡间隔限制");
        Assert.AreEqual(2, shown.Count);
    }

    [Test]
    public void State_PersistsAcrossServiceInstances()
    {
        m_config.firstNoAdLevels = 0;
        m_config.intervalLevels = 5;
        m_config.intervalSeconds = 0f;

        var first = CreateService(out var firstShown);
        Assert.IsTrue(first.NotifyLevelSettled(10));
        Assert.AreEqual(1, firstShown.Count);

        // 模拟重启：新实例从 SaveService 读取上次关卡与时间
        var second = new InterstitialAdService();
        second.Configure(m_config);
        var secondShown = 0;
        second.InterstitialPresenter = () => secondShown++;

        Assert.IsFalse(second.NotifyLevelSettled(12), "距上次第 10 关仅 2 关，未到 5 关间隔");
        Assert.IsTrue(second.NotifyLevelSettled(15), "间隔 5 关满足");
        Assert.AreEqual(1, secondShown);
    }
}

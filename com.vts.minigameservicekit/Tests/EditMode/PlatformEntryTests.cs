using NUnit.Framework;
using UnityEngine;

/// <summary> 平台入口开关解析：未配置不拦截、配置关闭、默认值、GameClubStyle 副本语义 </summary>
public class PlatformEntryTests
{
    private PlatformEntryConfigSO m_config;

    [SetUp]
    public void SetUp()
    {
        m_config = ScriptableObject.CreateInstance<PlatformEntryConfigSO>();
        PlatformEntry.Configure(null);
    }

    [TearDown]
    public void TearDown()
    {
        PlatformEntry.Configure(null);
        if (m_config != null)
        {
            Object.DestroyImmediate(m_config);
        }
    }

    [Test]
    public void NotConfigured_KeepsAllEntriesVisible()
    {
        Assert.IsFalse(PlatformEntry.IsConfigured);
        Assert.IsTrue(PlatformEntry.ShowGameClub);
        Assert.IsTrue(PlatformEntry.ShowCustomerService);
        Assert.IsTrue(PlatformEntry.ShowFollowAccount);
        Assert.IsTrue(PlatformEntry.ShouldGuideShortcut);
    }

    [Test]
    public void DefaultConfig_ClosesOnlyCustomerServiceByDefault()
    {
        PlatformEntry.Configure(m_config);

        Assert.IsTrue(PlatformEntry.IsConfigured);
        Assert.IsTrue(PlatformEntry.ShowGameClub);
        Assert.IsFalse(PlatformEntry.ShowCustomerService, "showCustomerService 默认 false");
        Assert.IsTrue(PlatformEntry.ShowFollowAccount);
        Assert.IsTrue(PlatformEntry.ShouldGuideShortcut);
    }

    [Test]
    public void ConfigSwitchesOff_CloseEveryEntry()
    {
        m_config.showGameClub = false;
        m_config.showCustomerService = true;
        m_config.showFollowAccount = false;
        m_config.shortcutGuideEnabled = false;
        PlatformEntry.Configure(m_config);

        Assert.IsFalse(PlatformEntry.ShowGameClub);
        Assert.IsTrue(PlatformEntry.ShowCustomerService);
        Assert.IsFalse(PlatformEntry.ShowFollowAccount);
        Assert.IsFalse(PlatformEntry.ShouldGuideShortcut);
    }

    [Test]
    public void GameClubStyle_AppliesOffsets_AndReturnsIndependentClone()
    {
        m_config.showGameClub = true;
        m_config.gameClubTopOffset = 170;
        m_config.gameClubRightOffset = 100;
        m_config.gameClubStyle.width = 40;
        m_config.gameClubStyle.text = "游戏圈";
        PlatformEntry.Configure(m_config);

        var style = PlatformEntry.GameClubStyle;

        Assert.AreNotSame(m_config.gameClubStyle, style, "返回副本，修改不会污染配置资产");
        Assert.AreEqual(170, style.top);
        Assert.GreaterOrEqual(style.left, 0);

        style.text = "改过的文字";
        Assert.AreEqual("游戏圈", m_config.gameClubStyle.text);
    }

    [Test]
    public void GameClubStyle_WithoutConfig_ReturnsDefaults()
    {
        var style = PlatformEntry.GameClubStyle;

        Assert.IsNotNull(style);
        Assert.AreEqual(20, style.top);
        Assert.AreEqual(20, style.left);
    }
}

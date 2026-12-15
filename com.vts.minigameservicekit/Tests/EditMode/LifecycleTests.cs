using System.Collections.Generic;
using NUnit.Framework;

/// <summary> Mock 生命周期服务：启动参数、事件触发顺序与系统事件模拟 </summary>
public class MockLifecycleServiceTests
{
    [Test]
    public void Constructor_ProvidesMockLaunchInfo()
    {
        var service = new MockLifecycleService();

        Assert.IsNotNull(service.LaunchInfo);
        Assert.AreEqual("mock", service.LaunchInfo.scene);
        Assert.IsNotNull(service.LaunchInfo.query);
        Assert.IsNull(service.GetLaunchQuery("from"));
    }

    [Test]
    public void SimulateShow_UpdatesLaunchInfoBeforeOnShow_AndFiresLaunchInfoEvent()
    {
        var service = new MockLifecycleService();
        var order = new List<string>();
        string fromInOnShow = null;
        string fromInLaunchInfoEvent = null;

        service.OnShow += () =>
        {
            order.Add("OnShow");
            fromInOnShow = service.LaunchInfo.GetQuery("from");
        };
        service.OnShowWithLaunchInfo += info =>
        {
            order.Add("OnShowWithLaunchInfo");
            fromInLaunchInfoEvent = info.GetQuery("from");
            Assert.AreEqual("1007", info.scene);
        };

        service.SimulateShow(new LaunchInfo
        {
            scene = "1007",
            query = new Dictionary<string, string> { ["from"] = "friend", ["inviter"] = "u1" },
        });

        CollectionAssert.AreEqual(new[] { "OnShowWithLaunchInfo", "OnShow" }, order);
        Assert.AreEqual("friend", fromInOnShow, "OnShow 回调里应已能读到本次启动参数");
        Assert.AreEqual("friend", fromInLaunchInfoEvent);
        Assert.AreEqual("u1", service.LaunchInfo.GetQuery("inviter"));

        // 通过 GetLaunchQuery 读取同一来源
        Assert.AreEqual("friend", service.GetLaunchQuery("from"));
        Assert.AreEqual("fallback", service.GetLaunchQuery("missing", "fallback"));
    }

    [Test]
    public void SimulateHide_FiresOnHide()
    {
        var service = new MockLifecycleService();
        var hidden = 0;
        service.OnHide += () => hidden++;

        service.SimulateHide();

        Assert.AreEqual(1, hidden);
    }

    [Test]
    public void SimulateSystemEvents_DeliverPayloadsToSubscribers()
    {
        var service = new MockLifecycleService();
        var networkEvents = new List<(bool connected, string type)>();
        var errors = new List<string>();
        var memoryLevels = new List<int>();
        var audioBegin = 0;
        var audioEnd = 0;

        service.OnNetworkStatusChange += (connected, type) => networkEvents.Add((connected, type));
        service.OnError += msg => errors.Add(msg);
        service.OnMemoryWarning += level => memoryLevels.Add(level);
        service.OnAudioInterruptionBegin += () => audioBegin++;
        service.OnAudioInterruptionEnd += () => audioEnd++;

        service.SimulateNetworkStatusChange(false, "none");
        service.SimulateNetworkStatusChange(true, "wifi");
        service.SimulateError("boom");
        service.SimulateMemoryWarning(10);
        service.SimulateAudioInterruptionBegin();
        service.SimulateAudioInterruptionEnd();

        Assert.AreEqual(2, networkEvents.Count);
        Assert.AreEqual((false, "none"), networkEvents[0]);
        Assert.AreEqual((true, "wifi"), networkEvents[1]);
        CollectionAssert.AreEqual(new[] { "boom" }, errors);
        CollectionAssert.AreEqual(new[] { 10 }, memoryLevels);
        Assert.AreEqual(1, audioBegin);
        Assert.AreEqual(1, audioEnd);
    }
}

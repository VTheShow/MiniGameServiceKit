using NUnit.Framework;

/// <summary> Mock 版本更新服务：编辑器视为最新版本，接口安全可调用 </summary>
public class MockUpdateServiceTests
{
    [Test]
    public void CheckUpdate_ReportsNoUpdate_AndCallsBackOnce()
    {
        var service = new MockUpdateService();
        var calls = 0;
        UpdateCheckResult received = null;

        service.CheckUpdate(r =>
        {
            calls++;
            received = r;
        }, autoApply: true);

        Assert.AreEqual(1, calls);
        Assert.IsNotNull(received);
        Assert.IsTrue(received.success);
        Assert.IsFalse(received.hasUpdate);
        Assert.IsFalse(received.isReady);
        Assert.IsNull(received.errMsg);
    }

    [Test]
    public void CheckUpdate_WithoutCallback_DoesNotThrow()
    {
        var service = new MockUpdateService();

        Assert.DoesNotThrow(() => service.CheckUpdate());
        Assert.IsFalse(service.IsUpdateReady);
    }

    [Test]
    public void ApplyUpdate_IsSafeNoOp()
    {
        var service = new MockUpdateService();

        Assert.IsFalse(service.IsUpdateReady);
        Assert.DoesNotThrow(() => service.ApplyUpdate());
    }
}

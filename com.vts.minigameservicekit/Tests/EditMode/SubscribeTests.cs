using System.Collections.Generic;
using NUnit.Framework;

/// <summary> 订阅消息：结果对象、模板数量截断规则、Mock 订阅服务行为 </summary>
public class SubscribeTests
{
    [Test]
    public void SubscribeResult_IsAccepted_OnlyTrueForAccept()
    {
        var result = new SubscribeResult
        {
            results = new Dictionary<string, string>
            {
                ["T1"] = "accept",
                ["T2"] = "reject",
                ["T3"] = "ban",
                ["T4"] = "filter",
            },
        };

        Assert.IsTrue(result.IsAccepted("T1"));
        Assert.IsFalse(result.IsAccepted("T2"));
        Assert.IsFalse(result.IsAccepted("T3"));
        Assert.IsFalse(result.IsAccepted("T4"));
        Assert.IsFalse(result.IsAccepted("missing"));
        Assert.IsFalse(result.IsAccepted(null));
        Assert.IsFalse(result.IsAccepted(""));
        Assert.IsTrue(result.AnyAccepted);
    }

    [Test]
    public void SubscribeResult_AnyAccepted_FalseWhenNoneAcceptedOrResultsNull()
    {
        var rejected = new SubscribeResult { results = new Dictionary<string, string> { ["T1"] = "reject" } };
        Assert.IsFalse(rejected.AnyAccepted);

        var nullResults = new SubscribeResult { results = null };
        Assert.IsFalse(nullResults.AnyAccepted);
        Assert.IsFalse(nullResults.IsAccepted("T1"));
    }

    [Test]
    public void Normalize_EmptyOrNull_ReturnsNull()
    {
        Assert.IsNull(SubscribeIdUtil.Normalize(null, "Test"));
        Assert.IsNull(SubscribeIdUtil.Normalize(new string[0], "Test"));
    }

    [Test]
    public void Normalize_UpToThree_ReturnsSameIds()
    {
        var two = new[] { "A", "B" };
        CollectionAssert.AreEqual(two, SubscribeIdUtil.Normalize(two, "Test"));

        var three = new[] { "A", "B", "C" };
        CollectionAssert.AreEqual(three, SubscribeIdUtil.Normalize(three, "Test"));
    }

    [Test]
    public void Normalize_MoreThanThree_TrimsToFirstThree()
    {
        var four = new[] { "A", "B", "C", "D" };
        var normalized = SubscribeIdUtil.Normalize(four, "Test");

        Assert.AreEqual(3, normalized.Length);
        CollectionAssert.AreEqual(new[] { "A", "B", "C" }, normalized);
    }

    [Test]
    public void MockSubscribe_AcceptsEveryTemplate_AndCallsBackOnce()
    {
        var service = new MockSubscribeService();
        var callbackCount = 0;
        SubscribeResult received = null;

        service.RequestSubscribe(new[] { "T1", "T2" }, r =>
        {
            callbackCount++;
            received = r;
        });

        Assert.AreEqual(1, callbackCount);
        Assert.IsNotNull(received);
        Assert.IsTrue(received.success);
        Assert.IsTrue(received.IsAccepted("T1"));
        Assert.IsTrue(received.IsAccepted("T2"));
        Assert.IsTrue(received.AnyAccepted);
        Assert.AreEqual(2, received.results.Count);
    }

    [Test]
    public void MockSubscribe_EmptyOrNull_FailsWithoutTouchingResults()
    {
        var service = new MockSubscribeService();

        SubscribeResult received = null;
        service.RequestSubscribe(new string[0], r => received = r);
        Assert.IsNotNull(received);
        Assert.IsFalse(received.success);
        Assert.IsFalse(string.IsNullOrEmpty(received.errMsg));

        received = null;
        service.RequestSubscribe(null, r => received = r);
        Assert.IsNotNull(received);
        Assert.IsFalse(received.success);
    }

    [Test]
    public void MockSubscribe_MoreThanThree_TrimsAndReportsOnlyThree()
    {
        var service = new MockSubscribeService();
        SubscribeResult received = null;

        service.RequestSubscribe(new[] { "A", "B", "C", "D" }, r => received = r);

        Assert.IsNotNull(received);
        Assert.IsTrue(received.success);
        Assert.AreEqual(3, received.results.Count);
        Assert.IsTrue(received.IsAccepted("A"));
        Assert.IsFalse(received.results.ContainsKey("D"));
    }

    [Test]
    public void MockSubscribeSystemMessage_AcceptsEveryType()
    {
        var service = new MockSubscribeService();
        SubscribeResult received = null;

        service.RequestSubscribeSystemMessage(
            new[] { WeChatSubscribeMsgType.Interactive, WeChatSubscribeMsgType.Rank, WeChatSubscribeMsgType.WhatsNew },
            r => received = r);

        Assert.IsNotNull(received);
        Assert.IsTrue(received.success);
        Assert.IsTrue(received.IsAccepted(WeChatSubscribeMsgType.Interactive));
        Assert.IsTrue(received.IsAccepted(WeChatSubscribeMsgType.Rank));
        Assert.IsTrue(received.IsAccepted(WeChatSubscribeMsgType.WhatsNew));

        received = null;
        service.RequestSubscribeSystemMessage(null, r => received = r);
        Assert.IsNotNull(received);
        Assert.IsFalse(received.success);
    }
}

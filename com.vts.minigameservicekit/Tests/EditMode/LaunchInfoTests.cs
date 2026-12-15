using System.Collections.Generic;
using NUnit.Framework;

/// <summary> 启动参数对象（纯数据类）的 query 读取与空值容错 </summary>
public class LaunchInfoTests
{
    [Test]
    public void NewInstance_HasEmptyQuery_AndSafeDefaults()
    {
        var info = new LaunchInfo();

        Assert.IsNotNull(info.query);
        Assert.AreEqual(string.Empty, info.scene);
        Assert.IsFalse(info.HasQuery("from"));
        Assert.IsNull(info.GetQuery("from"));
        Assert.AreEqual("fallback", info.GetQuery("from", "fallback"));
    }

    [Test]
    public void GetQuery_And_HasQuery_HandlePresentEmptyAndNullKeys()
    {
        var info = new LaunchInfo
        {
            query = new Dictionary<string, string>
            {
                ["from"] = "friend",
                ["empty"] = "",
                ["inviter"] = "张三",
            },
        };

        Assert.IsTrue(info.HasQuery("from"));
        Assert.AreEqual("friend", info.GetQuery("from"));
        Assert.IsTrue(info.HasQuery("empty"), "key 存在即视为携带（即使值为空串）");
        Assert.IsNull(info.GetQuery("empty"));
        Assert.AreEqual("fallback", info.GetQuery("empty", "fallback"));
        Assert.AreEqual("张三", info.GetQuery("inviter"));

        Assert.IsFalse(info.HasQuery(null));
        Assert.IsFalse(info.HasQuery(""));
        Assert.IsNull(info.GetQuery(null));
        Assert.IsNull(info.GetQuery(""));
    }

    [Test]
    public void NullQuery_IsTolerated()
    {
        var info = new LaunchInfo { query = null };

        Assert.IsFalse(info.HasQuery("from"));
        Assert.IsNull(info.GetQuery("from"));
        Assert.AreEqual("d", info.GetQuery("from", "d"));
    }
}

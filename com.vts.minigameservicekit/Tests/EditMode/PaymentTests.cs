using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

/// <summary> 支付纯逻辑：金额换算为分、订单字段映射、订单号格式与唯一性、商品查找 </summary>
public class PaymentTests
{
    private PaymentConfigSO m_config;

    [SetUp]
    public void SetUp()
    {
        m_config = ScriptableObject.CreateInstance<PaymentConfigSO>();
    }

    [TearDown]
    public void TearDown()
    {
        if (m_config != null)
        {
            Object.DestroyImmediate(m_config);
        }
    }

    private static PayProduct MakeProduct(string id = "star_pack_small", float priceYuan = 6f)
    {
        return new PayProduct
        {
            productId = id,
            displayName = "小星星礼包",
            priceYuan = priceYuan,
            type = EPayProductType.StarPack,
            starAmount = 60,
            wechatProductId = "wx_goods_1",
            douyinGoodsId = "dy_goods_1",
        };
    }

    [Test]
    public void AmountInCents_RoundsYuanToCents()
    {
        Assert.AreEqual(600, MakeProduct(priceYuan: 6f).AmountInCents);
        Assert.AreEqual(1234, MakeProduct(priceYuan: 12.34f).AmountInCents);
        Assert.AreEqual(1999, MakeProduct(priceYuan: 19.99f).AmountInCents);
        Assert.AreEqual(1, MakeProduct(priceYuan: 0.01f).AmountInCents);
        Assert.AreEqual(0, MakeProduct(priceYuan: 0f).AmountInCents);
    }

    [Test]
    public void PayOrderCreate_MapsProductFieldsAndEnvironment()
    {
        var product = MakeProduct("star_pack_small", 12.34f);

        var order = PayOrder.Create(product, env: 1);

        Assert.AreEqual("star_pack_small", order.productId);
        Assert.AreEqual("小星星礼包", order.productName);
        Assert.AreEqual(1234, order.amount);
        Assert.AreEqual(1, order.buyQuantity);
        Assert.AreEqual("1", order.zoneId);
        Assert.AreEqual(1, order.env);
        Assert.IsNull(order.attach);
        Assert.IsFalse(string.IsNullOrEmpty(order.orderId));
    }

    [Test]
    public void NewOrderId_MatchesPlatformFormat_AndIsUnique()
    {
        // 32 字符内、数字/大小写字母/_-|*、不以下划线开头；当前实现：O + 14 位时间 + 12 位大写十六进制
        var pattern = new Regex("^O[0-9]{14}[0-9A-F]{12}$");
        var ids = new HashSet<string>();

        for (var i = 0; i < 500; i++)
        {
            var id = PayOrder.NewOrderId();
            Assert.LessOrEqual(id.Length, 32);
            Assert.IsTrue(pattern.IsMatch(id), $"订单号格式不符: {id}");
            Assert.IsTrue(ids.Add(id), $"订单号重复: {id}");
        }
    }

    [Test]
    public void PayResult_Factories_SetExpectedFields()
    {
        var ok = PayResult.Ok("O123");
        Assert.IsTrue(ok.success);
        Assert.AreEqual("O123", ok.orderId);

        var fail = PayResult.Fail("O456", -1, "商品未配置");
        Assert.IsFalse(fail.success);
        Assert.AreEqual("O456", fail.orderId);
        Assert.AreEqual(-1, fail.errCode);
        Assert.AreEqual("商品未配置", fail.errMsg);
    }

    [Test]
    public void PaymentConfig_GetProduct_ReturnsMatchOrNull()
    {
        m_config.products.Add(MakeProduct("a"));
        m_config.products.Add(MakeProduct("b"));

        Assert.AreEqual("a", m_config.GetProduct("a").productId);
        Assert.AreEqual("b", m_config.GetProduct("b").productId);
        Assert.IsNull(m_config.GetProduct("missing"));
        Assert.IsNull(m_config.GetProduct(null));
    }
}

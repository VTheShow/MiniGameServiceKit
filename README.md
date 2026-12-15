# MiniGame Service Kit (多平台小游戏SDK接入工具)


统一接口 + 条件编译工厂 + Mock 兜底。覆盖微信小游戏 / 抖音小游戏两平台的广告、内购支付、登录、存档、合规、分享社交、版本更新、订阅消息、排行榜与系统事件能力。

平台 SDK 未安装或初始化失败时自动降级 Mock：getter 永不返回 null；编辑器有模拟面板可完整联调，真机上广告/支付静默···失败（不产生假成功），游戏照常可玩。

---

## 一、安装

### 1.1 装包

Package Manager → Add package from git URL 粘贴：

```
https://github.com/VTheShow/MiniGameServiceKit.git?path=/com.vts.minigameservicekit#v0.2.0
```

固定 v0.2.0 版本，推荐生产工程使用。要跟随最新开发版可把末尾的 `#v0.2.0` 换成 `#main`，但后续提交可能影响兼容性，不推荐用于已上线工程。

包在仓库子目录 `com.vts.minigameservicekit/` 下，`?path=/com.vts.minigameservicekit` 不能省——省略后 UPM 会到仓库根目录找 `package.json` 并报错。

### 1.2 平台 SDK

按要发布的平台安装对应 SDK，不捆绑：

| 目标平台 | 需安装的 SDK | 平台宏 | 平台程序集（asmdef `defineConstraints`） |
|---|---|---|---|
| 微信小游戏 | [微信转换SDK](https://gitee.com/wechat-minigame/minigame-tuanjie-transform-sdk) | `MINIGAME_SUBPLATFORM_WEIXIN` | `com.vts.minigameservicekit.wechat`（`Runtime/Platforms/WeChat`） |
| 抖音小游戏 | StarkSDK | `MINIGAME_SUBPLATFORM_DOUYIN` | `com.vts.minigameservicekit.douyin`（`Runtime/Platforms/DouYin`） |
| Unity 编辑器 | — | — | Core 内置 Mock（`Runtime/MultiPlatformService/Implementations/Mock`） |

平台宏由团结引擎在激活对应子平台时自动注入（需团结引擎 1.5 及以上）。微信 / 抖音实现各自是带 `defineConstraints` 的独立程序集：宏未定义时整个平台程序集不参与编译（Core 不再引用任何平台 SDK；平台 SDK 引用只存在于各自程序集内），所以只安装需要发布的那个平台的 SDK 即可。

---

## 二、接入流程与时序

三步：

1. 建 5 个配置 SO 并填内容（见第四节）
2. 启动时调一次 `PlatformServices.Initialize(...)`——包内自动完成「拉起平台 SDK → 创建服务 → 失败降级」
3. 业务代码通过 `PlatformServices.XxxService` 调能力（见第五节）

包内做的事（接入方不用手写）：

```
PlatformServices.Initialize(ad, pay, share, entry, policy, maxAttempts: 3)
 ├─ SdkInitializer.Initialize()：拉起平台 SDK（微信 WX.InitSDK / 字节 TT.InitSDK）
 ├─ 成功：CreateServices(...) 创建 12 个服务并注入各配置，然后回调 onReady
 └─ 失败：立即重试至 maxAttempts；仍失败则 FallbackToMock() 并回调 onFallback(code)
```

降级的含义：存档、生命周期、平台工具照常可用；广告/支付只在编辑器有模拟面板，真机上安静失败——不会白给奖励或商品。

完整启动示例：

```csharp
using VTS.MiniGameService;
using UnityEngine;

public class GameLauncher : MonoBehaviour
{
    [SerializeField] AdConfigSO            adConfig;
    [SerializeField] PaymentConfigSO       paymentConfig;
    [SerializeField] ShareConfigSO         shareConfig;
    [SerializeField] PlatformEntryConfigSO entryConfig;
    [SerializeField] InterstitialPolicySO  interstitialPolicy;

    void Start()
    {
        // 传入各服务配置项，无需配置可传 null
        PlatformServices.Initialize(
            adConfig, paymentConfig, shareConfig, entryConfig, interstitialPolicy,
            maxAttempts: 3,
            onReady: () =>
            {
                PlatformServices.AdService.Preload();   // 预拉激励视频/插屏素材
                // 平台服务就绪，继续游戏自己的启动流程
            },
            onFallback: errCode =>
            {
                // 已降级 Mock：存档与主流程照常；广告/支付仅编辑器有模拟面板，真机静默失败（不产生假成功）
                Debug.LogWarning($"平台 SDK 初始化失败 code={errCode}，已降级 Mock");
            });
    }
}
```

需要「间隔重试」「先做别的再初始化」这类自定义流程时，改用两步：`PlatformServices.SdkInitializer.Initialize(onSuccess, onFailed)` → 成功后自己调 `CreateServices(...)`。

会话编排（隐私授权 → 实名 → 静默登录 → 分享素材）、场景加载、入口 UI 都属游戏侧，包不提供，按各游戏自己的启动流程实现（参考写法见 5.6 与 5.5）。

---

## 三、服务清单

全部服务从 `PlatformServices` 取，未初始化时自动返回 Mock 实例，不会为 null。

| 服务 | 接口 / 类型 | 获取方式 | 主要能力 |
|---|---|---|---|
| 平台 SDK 初始化 | `ISdkInitializer` | `PlatformServices.SdkInitializer` | `Initialize(onSuccess, onFailed)`——一般用 `PlatformServices.Initialize(...)` 一步完成 |
| 广告 | `AdServiceBase` | `PlatformServices.AdService` | `ShowRewardedVideoAd` / `ShowBannerAd` / `HideBannerAd` / `ShowInterstitialAd` / `Preload` / `IsRewardedVideoReady` |
| 登录与用户信息 | `IAuthService` | `PlatformServices.AuthService` | `Login` / `GetUserInfo` |
| 存档 | `ISaveService` | `PlatformServices.SaveService` | `Save<T>` / `Load<T>` / `Delete` / `DeleteAll` 及对应 Async 版本 |
| 支付 | `IPaymentService` | `PlatformServices.PaymentService` | `IsPaymentSupported` / `QueryPaymentSupport` / `Pay` |
| 分享社交 | `ISocialService` | `PlatformServices.SocialService` | 分享 / 收藏 / 桌面快捷方式 / 游戏圈 / 客服 / 关注官方号 |
| 合规 | `IComplianceService` | `PlatformServices.ComplianceService` | `CheckPrivacyAuthorization` / `RequestPrivacyAuthorization` / `AuthenticateRealName` |
| 平台工具 | `IPlatformUtilityService` | `PlatformServices.UtilityService` | 安全区 / 屏幕尺寸 / 帧率 / 屏幕方向 / 键盘 / 系统字体 / 触摸 / 震动 / 剪贴板 |
| 生命周期与系统事件 | `LifecycleServiceBase` | `PlatformServices.LifecycleService` | `OnShow` / `OnHide` / `OnBeforeQuit` / `OnShowWithLaunchInfo` 事件；`LaunchInfo` 启动参数（scene / query / shareTicket / referrerAppId）；`OnError` / `OnNetworkStatusChange` / `OnAudioInterruptionBegin` / `OnAudioInterruptionEnd` / `OnMemoryWarning`；`QuitGame` |
| 版本更新 | `IUpdateService` | `PlatformServices.UpdateService` | `CheckUpdate`（含 autoApply）/ `ApplyUpdate` / `IsUpdateReady` |
| 订阅消息 | `ISubscribeService` | `PlatformServices.SubscribeService` | `RequestSubscribe`（一次性订阅，双平台）/ `RequestSubscribeSystemMessage`（系统订阅，仅微信） |
| 排行榜 | `ILeaderboardService` | `PlatformServices.LeaderboardService` | `SubmitScore`（成绩上报，双平台）/ `ShowRankList`（平台原生榜单 UI，仅抖音）/ `ShowFriendRank`（好友榜：微信开放数据域共享 Canvas + 抖音原生好友榜）/ `HideFriendRank` / `RefreshFriendRank` |
| 插屏频控 | `InterstitialAdService` | `PlatformServices.InterstitialAdService` | `SetAdFreePredicate` / `NotifyLevelSettled` / `AdsAllowed` / `ResetState` |

初始化状态：

```csharp
PlatformServices.InitState      // NotInit / Success / FallbackMock
PlatformServices.IsInitSuccess  // 真实平台实现初始化成功
PlatformServices.IsFallbackMode // 已降级 Mock
```

各平台能力支持情况：

| 能力 | 微信 | 抖音 |
|---|---|---|
| 广告 | ✅ | ✅ |
| 存档 | ✅ | ✅ |
| 登录 | ✅ | ✅ |
| 分享社交 | ✅ | ✅ |
| 内购支付 | ✅ 需云函数 | ✅ |
| 隐私授权 | ✅ | — |
| 实名认证 | 平台托管 | ✅ |
| 版本更新 | ✅ | ✅（TTSDK 6.0.8+） |
| 订阅消息 | ✅ 含系统订阅消息 | ✅（系统订阅消息不支持） |
| 启动参数 query / 来源 | ✅ | ✅ |
| 网络变化 / 内存告警事件 | ✅ | ✅（TTSDK 6.1.3 / 6.5.4+） |
| 错误 / 音频中断事件 | ✅ | —（StarkSDK 无对应 C# 接口） |
| 排行榜成绩上报 | ✅ 标准格式，可在微信后台配置排行榜 | ✅ `TT.SetImRankData` |
| 好友榜 UI | ✅ 开放数据域 + 共享 Canvas（`ShowFriendRank`，配套 Samples~/WeChatOpenData） | ✅ 平台原生好友榜 `TT.GetImRankList`（需先登录） |
| 通用平台排行榜 UI | — 无占位区域不支持 `ShowRankList` | ✅ `TT.GetImRankList`（需先登录） |

---

## 四、配置资产

包里**不含任何配置资产**，每个工程自己建。菜单 `Create → Scriptable Object →` 选类型，**存放目录自定**（如 `Assets/Configs/`）

| 资产 | 用途 |
|---|---|
| `AdConfigSO` | 各平台激励视频/横幅/插屏广告位 ID |
| `PaymentConfigSO` | 商品列表、下单签名云函数地址、支付环境 |
| `ShareConfigSO` | 转发标题/图片/query、朋友圈素材、微信客服参数 |
| `PlatformEntryConfigSO` | 游戏圈/客服/关注抖音号/快捷方式入口的显隐与位置 |
| `InterstitialPolicySO` | 自动插屏的频控参数 |

资产通过 `PlatformServices.Initialize` 一次注入交给包

```csharp
PlatformServices.Initialize(adConfig, paymentConfig, shareConfig, entryConfig, interstitialPolicy);
```

| 传入的资产 | 包内自动做的事 |
|---|---|
| `AdConfigSO` | 取当前平台的三个广告位 ID，注入 `AdService` |
| `PaymentConfigSO` | 注入商品列表、云函数地址、支付环境到 `PaymentService` |
| `ShareConfigSO` | 自动调 `SetupDefaultShare` 设默认转发素材、`ShareToTimeline` 设朋友圈素材；微信还会注入客服 corpId/url |
| `PlatformEntryConfigSO` | 注入 `PlatformEntry`，游戏圈/客服/关注/快捷方式入口按开关生效（详见 4.4） |
| `InterstitialPolicySO` | 注入 `InterstitialAdService`，关卡结算时按频控自动弹插屏（详见 4.5） |

参数都可传 null，传了哪个就配哪个。

### 4.1 AdConfigSO（广告位）

`adConfigList` 每个平台一条，`adPlatform` 选平台后填三个 ID：

| 字段 | 对应广告 |
|---|---|
| 激励视频广告ID | 激励视频 |
| 横幅广告ID | Banner / 原生模板 |
| 插屏广告ID | 插屏 |

只填要上线的平台即可。未填的平台对应广告不可用，Console 打「广告位ID未配置」警告；编辑器里始终走 Mock 广告面板。

### 4.2 PaymentConfigSO（商品）

`products` 每行一个商品：

| 字段 | 说明 |
|---|---|
| 商品ID(游戏内部) | 订单与发货用的内部 ID，如 `coin_pack_1` |
| 商品名 | 展示在平台支付面板 |
| 价格(元) | 下单金额自动换算为分（×100 取整） |
| 商品类型 | 例：星星礼包 / 去广告特权 / 自定义 |
| 到账星星数 | 仅「星星礼包」类型使用 |
| 微信道具ID | 微信后台「虚拟支付-道具直购」建的道具 ID |
| 抖音道具ID | 抖音后台「支付-道具/礼包」建的道具 ID |

其他字段：

- **下单签名云函数地址**：编辑器阶段留空（走本地调试签名，Mock 支付可完整走通）；部署云函数后填 URL。
- **支付环境**：0 = 线上，1 = 沙箱。

### 4.3 ShareConfigSO（分享）

| 字段 | 说明 |
|---|---|
| 转发标题 / 转发图片URL | 建议必填，否则右上角菜单转发是裸链接。图片放 CDN，https，5:4 比例效果最佳 |
| 转发携带query | 如 `from=friend`，用于分享回流统计；游戏侧用 `PlatformServices.LifecycleService.GetLaunchQuery("from")` 或 `LifecycleService.LaunchInfo.query` 读取（见 5.8） |
| 朋友圈标题 / 图片 | 仅微信，且仅 Android 支持被动分享 |
| 微信客服企业ID / 客服链接 | 开通微信客服后填；留空则客服入口不可用 |

传给 `PlatformServices.Initialize` 后包会自动设置，不需要手动调 `SetupDefaultShare`。标题和图片都非空才会设置；朋友圈素材同理。

### 4.4 PlatformEntryConfigSO（入口显隐）

这是一块**策划开关面板**：勾掉哪项，对应入口就不出现，不用改代码。

| 字段 | 关掉后的效果 |
|---|---|
| 显示游戏圈(微信) | `ShowGameClubButton` 直接跳过，不创建按钮 |
| 显示客服入口 | `OpenCustomerService` 直接跳过（微信/抖音均生效） |
| 显示关注抖音号入口 | `FollowOfficialAccount` 直接回调 `false`，不拉起面板 |
| 新用户引导添加桌面快捷方式(抖音) | `PlatformEntry.ShouldGuideShortcut` 变 false，游戏侧据此决定要不要弹引导 |
| 游戏圈按钮样式 / 右边距 / 顶部边距 | 只影响样式与位置，不影响显隐 |

开关同时受平台能力约束：游戏圈只在微信生效，关注号只在抖音生效，客服双平台可用（微信需填客服 corpId/url，抖音需在后台绑定官方抖音号）；编辑器下视为全平台可用，方便调试。

游戏 UI 摆按钮时直接读解析结果，不用自己判断平台：

```csharp
using VTS.MiniGameService;

bool showClub    = PlatformEntry.ShowGameClub;          // 配置开 && 当前平台支持
bool showService = PlatformEntry.ShowCustomerService;
bool showFollow  = PlatformEntry.ShowFollowAccount;
bool guideShortcut = PlatformEntry.ShouldGuideShortcut;

// 已把配置里的「右边距/顶部边距」换算成屏幕左上角原点的 left/top
social.ShowGameClubButton(PlatformEntry.GameClubStyle);
```

> 未把 `PlatformEntryConfigSO` 传给 `PlatformServices.Initialize` 时，`PlatformEntry` 不做任何拦截，服务保持旧行为。

### 4.5 InterstitialPolicySO（插屏频控）

| 字段 | 默认 | 说明 |
|---|---|---|
| 启用自动插屏 | 开 | 关闭后只能手动调 `ShowInterstitialAd` |
| 免打扰关卡数 | 3 | 前 N 关结算不弹 |
| 间隔关卡数 | 2 | 两次插屏之间至少间隔的通关数 |
| 间隔秒数 | 180 | 两次插屏之间至少间隔的秒数 |

传给 `PlatformServices.Initialize` 后，`InterstitialAdService` 会在你调用 `NotifyLevelSettled(levelId)` 时按上面四条判定要不要弹插屏；频控状态用包内 `SaveService` 持久化，跨会话有效。

「已买去广告」这类游戏侧状态通过谓词注入，包不碰你的存档结构：

```csharp
PlatformServices.InterstitialAdService.SetAdFreePredicate(
    () => saveData.removeAdPurchased);
```

---

## 五、能力接入示例

示例中的 `Toast.Show` / `GrantReward` / `ApplySave` / `StartGame` / `SendCodeToServer` 等为游戏侧自建方法，`rewardButton` / `nicknameText` / `avatarUrl` 等为游戏侧自有 UI 与变量，替换成真实项目实现即可；`paymentConfig` 指初始化时注入的那个 `PaymentConfigSO`。

### 5.1 广告

```csharp
var ads = PlatformServices.AdService;

// 激励视频：onClose(isEnded, viewedCount) —— 是否完整看完、本次流程已看完数量
ads.ShowRewardedVideoAd(
    onClose: (isEnded, viewedCount) =>
    {
        if (isEnded) GrantReward(viewedCount);
    },
    onError: err => Debug.LogWarning("激励视频失败: " + err));

// 按钮置灰用：激励视频是否已就绪（编辑器 Mock 恒为 true；真机降级时为 false）
rewardButton.interactable = ads.IsRewardedVideoReady;

// 横幅（原生模板），宽度 360 逻辑像素，底部居中
ads.ShowBannerAd(AdServiceBase.EBannerAdPosition.BottomCenter, 360);
ads.HideBannerAd();

// 插屏
ads.ShowInterstitialAd(err => Debug.LogWarning("插屏失败: " + err));
```

广告错误可全局订阅一次，统一做 Toast，业务调用点不必逐个处理：

```csharp
AdServiceBase.AdErrorOccurred += msg => Toast.Show(msg);
```

需要「按关卡自动弹插屏」时用频控服务，不用自己写判定：

```csharp
var interstitial = PlatformServices.InterstitialAdService;

// 关卡结算回主页时调用：按免打扰关卡 / 间隔关卡 / 间隔秒数判定，满足才真正展示
interstitial.NotifyLevelSettled(levelId);

// 商店里判断是否已拥有去广告特权
bool removeAdOwned = !interstitial.AdsAllowed;
```

### 5.2 登录与用户信息

```csharp
var auth = PlatformServices.AuthService;

auth.Login(result =>
{
    if (!result.success)
    {
        Debug.LogError("登录失败: " + result.errMsg);
        return;
    }
    // code 有效期约 5 分钟，发往服务端换 openid / session_key
    SendCodeToServer(result.code);
});

auth.GetUserInfo(profile =>
{
    if (!profile.success) return;
    nicknameText.text = profile.nickname;
    avatarUrl = profile.avatarUrl;
});
```

### 5.3 存档

```csharp
[System.Serializable]
public class PlayerSave
{
    public int level;
    public int coins;
}

var save = PlatformServices.SaveService;

// 同步：内部用 JsonUtility 序列化，T 必须是 [Serializable] 类
save.Save("player", new PlayerSave { level = 3, coins = 120 });
PlayerSave data = save.Load<PlayerSave>("player");   // 不存在时返回 null

// 异步
save.SaveAsync("player", data, r =>
{
    if (!r.isSuccess) Debug.LogError("存档失败: " + r.message);
});
save.LoadAsync<PlayerSave>("player", (d, r) =>
{
    if (r.isSuccess) ApplySave(d);
});

// 删除
save.Delete("player");
save.DeleteAll();
```

### 5.4 支付

```csharp
var pay = PlatformServices.PaymentService;

// 先确认当前环境可支付（微信需查询虚拟支付开通情况）
pay.QueryPaymentSupport(supported =>
{
    if (!supported)
    {
        Toast.Show("当前环境不支持支付");
        return;
    }

    // 按 PaymentConfigSO 中的商品生成订单，金额取配置价，orderId 自动生成
    PayProduct product = paymentConfig.GetProduct("star_pack_small");
    PayOrder   order   = PayOrder.Create(product, paymentConfig.payEnv);

    pay.Pay(order, result =>
    {
        if (result.success)
            Debug.Log("支付完成，等待服务端发货: " + result.orderId);
        else
            Debug.LogWarning($"支付失败 {result.errCode}: {result.errMsg}");
    });
});
```

支付成功只代表玩家完成支付动作，**发货与订单校验以服务端回调为准**。

### 5.5 分享与社交

```csharp
var social = PlatformServices.SocialService;

// 被动分享素材：把 ShareConfigSO 传给 `PlatformServices.Initialize` 时会自动设置；这里演示手动调用
social.SetupDefaultShare("一起来玩！", "https://cdn.example.com/share.png", "from=menu");

// 主动拉起分享面板
social.Share("我通关了第 10 关！", "https://cdn.example.com/share.png", ok =>
{
    Debug.Log("分享结果: " + ok);
});

// 微信游戏圈悬浮按钮（需后台开通，仅真机生效）
social.ShowGameClubButton(new GameClubButtonOptions { text = "游戏圈", left = 20, top = 170 });
social.HideGameClubButton();
social.DestroyGameClubButton();

// 微信客服（需在 ShareConfigSO 配置 corpId 与链接）
social.OpenCustomerService();

// 抖音关注官方号
social.FollowOfficialAccount(ok => Debug.Log("关注: " + ok));

// 桌面快捷方式（抖音）
social.CheckShortcut(has => { if (!has) social.AddShortcut("游戏名", "https://cdn.example.com/icon.png", ok => { }); });
```

### 5.6 合规

```csharp
var compliance = PlatformServices.ComplianceService;

// 微信：隐私协议授权为上线必接
compliance.CheckPrivacyAuthorization(needAuth =>
{
    if (!needAuth)
    {
        StartGame();
        return;
    }

    compliance.RequestPrivacyAuthorization(agreed =>
    {
        if (agreed) StartGame();
        else ShowPrivacyRejectTip();
    });
});

// 抖音：需主动拉起实名认证，未实名用户支付等功能受限
compliance.AuthenticateRealName((ok, msg) =>
{
    Debug.Log($"实名认证: {ok} {msg}");
});
```

### 5.7 平台工具

```csharp
var util = PlatformServices.UtilityService;

Rect    safeArea = util.GetLogicSafeArea();     // 逻辑像素安全区，适配刘海/Home Indicator
Vector2 screen   = util.GetLogicScreenSize();
util.SetPreferredFrames(60);
util.VibrateShort();
util.SetClipboardText("邀请码 1234");
util.GetClipboardText(text => Debug.Log("剪贴板: " + text));
```

### 5.8 生命周期、启动参数与系统事件

```csharp
var life = PlatformServices.LifecycleService;

life.OnHide       += SaveGame;      // 切到后台
life.OnShow       += RefreshUI;     // 回到前台
life.OnBeforeQuit += SaveGame;      // 退出前

// 启动参数（分享回流 / 邀请码 / 来源场景）：冷启动构造后即可读
string from = life.GetLaunchQuery("from");          // 如 "friend"
string scene = life.LaunchInfo.scene;               // 场景值字符串
string inviter = life.LaunchInfo.GetQuery("inviter");

// 每次回到前台都会刷新 LaunchInfo（热启动 query 可能变化）
life.OnShowWithLaunchInfo += info =>
{
    string from2 = info.GetQuery("from");
    Debug.Log($"本次进入 scene={info.scene}, from={from2}");
};

// 系统事件
life.OnError += msg => Debug.LogWarning("运行错误: " + msg);                      // 微信；抖音不触发
life.OnNetworkStatusChange += (connected, type) =>
{
    if (!connected) Toast.Show("网络已断开，请检查网络");
};                                                                                // 双平台
life.OnAudioInterruptionBegin += () => AudioListener.pause = true;                // 微信；抖音不触发
life.OnAudioInterruptionEnd   += () => AudioListener.pause = false;
life.OnMemoryWarning += level => Resources.UnloadUnusedAssets();                  // 双平台（level: 5/10/15）

life.QuitGame();
```

> 编辑器里用 `(life as MockLifecycleService)?.SimulateShow(new LaunchInfo { query = { ["from"] = "friend" } })` 等方法可模拟启动参数与系统事件回调。

### 5.9 版本更新

```csharp
// 建议在启动流程最早阶段调用一次（微信只在启动时自动检查一次，太晚注册可能收不到结果）
PlatformServices.UpdateService.CheckUpdate((r) =>
{
    if (!r.success) { Debug.LogWarning("更新检查失败: " + r.errMsg); return; }
    if (r.hasUpdate && r.isReady)
    {
        // 新包已下载完成：由游戏决定何时重启（直接 ApplyUpdate 会立即重启小游戏）
        // 也可以一开始就 CheckUpdate(autoApply: true) 自动重启
        PlatformServices.UpdateService.ApplyUpdate();
    }
});
```

### 5.10 订阅消息

```csharp
var subscribe = PlatformServices.SubscribeService;

// 必须在按钮点击回调里同步调用（平台要求用户手势触发），一次最多 3 个模板
subscribe.RequestSubscribe(
    new[] { "TEMPLATE_ID_A", "TEMPLATE_ID_B" },
    result =>
    {
        if (!result.success) { Debug.LogWarning("订阅失败: " + result.errMsg); return; }
        if (result.IsAccepted("TEMPLATE_ID_A"))
        {
            // 用户同意订阅：把结果上报给自己的服务端，由服务端在合适时机下发消息
        }
    });

// 微信系统订阅消息（好友互动 / 排行榜超越 / 游戏更新提醒，订阅一次永久有效；抖音恒返回 success=false）
subscribe.RequestSubscribeSystemMessage(
    new[] { WeChatSubscribeMsgType.Interactive, WeChatSubscribeMsgType.Rank },
    result => Debug.Log($"系统订阅: rank={result.IsAccepted(WeChatSubscribeMsgType.Rank)}"));
```


### 5.11 排行榜

```csharp
var rank = PlatformServices.LeaderboardService;

// 成绩上报：微信 key 对应微信后台「排行榜唯一标识」；抖音忽略 key（传固定标识即可）
// 平台成绩范围 [0, int32_MAX)；微信 value 需满足 key ≤128 字节、key+value ≤1024 字节
rank.SubmitScore("score", 12345, extra: "level=8", callback: r =>
{
    if (!r.success) Debug.LogWarning("成绩上报失败: " + r.errMsg);
});

// 抖音：拉起平台原生排行榜 UI（TT.GetImRankList），需先完成平台登录；relationType 可选 default / all / friend
PlatformServices.AuthService.Login(login =>
{
    if (!login.success) return;
    rank.ShowRankList(new LeaderboardQuery
    {
        rankType = ELeaderboardRankType.Week,
        relationType = ELeaderboardRelationType.Default,
        rankTitle = "好友周榜",
        suffix = "分",
    }, r => { if (!r.success) Debug.LogWarning("排行榜拉起失败: " + r.errMsg); });
});

// 好友榜（跨平台）：微信走开放数据域 + 共享 Canvas（需传占位 RawImage，见下方说明）；抖音走原生好友榜（忽略 placeholder）
rank.ShowFriendRank(new LeaderboardQuery
{
    key = "score",            // 微信：与 SubmitScore 的 key 一致；抖音忽略
    rankTitle = "好友周榜",
    suffix = "分",
    maxCount = 50,            // 微信最多展示条数 1~100；抖音忽略
    rankType = ELeaderboardRankType.Week, // 抖音：week/day/month/all
}, rankBodyRawImage, r =>
{
    // 微信：success=true 仅表示 ShowOpenData + 消息已发出（开放数据域单向通信，加载/失败由子工程在 Canvas 内绘制）
    // 抖音：原生 UI 拉起结果
    if (!r.success) Debug.LogWarning("展示好友榜失败: " + r.errMsg);
});

rank.RefreshFriendRank();  // 微信：通知开放数据域重新拉取重绘；抖音：原生榜由平台维护
rank.HideFriendRank();     // 关闭弹窗时必须调用：微信内部 WX.HideOpenData；抖音为空操作
```

**微信好友榜（开放数据域）接入要点**
- 占位 UI：弹窗内放 `RawImage`（Texture 用任意透明图，`rotation.x = 180`，旋转不是 180 时服务会打 Console 警告）；服务通过世界四角自动换算 `WX.ShowOpenData` 的 `x/y/width/height`（y 已按屏幕左上角原点翻转），CanvasScaler 任意适配方式都适用。
- 开放数据域代码：使用 `Samples~/WeChatOpenData/open-data`（Package Manager → Samples 导入），**替换微信转换导出目录 `minigame/open-data`**；转换时勾选「使用好友关系链」，`game.json` 保留 `"openDataContext": "open-data"`（示例不依赖 Layout 插件，可从 `plugins` 去掉 `Layout`）。详细步骤与消息协议见该示例的 `README.md`。
- 默认 `ScreenCanvas` 模式（基础库 3.6.6+，低版本转换 SDK 自动降级 `OffScreenCanvas`，此时 `HideFriendRank` 必须调用，否则纹理错乱）。
- 微信仅能看到用 `SubmitScore` 上报且带 `wxgame.score / update_time` 标准格式的数据；好友榜展示字段（key / rankTitle / suffix / maxCount）通过 `LeaderboardQuery` 传给子工程。
- 编辑器下 `MockLeaderboardService` 会记录 `LastFriendRankQuery` / `IsFriendRankShowing` 并模拟成功，便于联调弹窗流程。

> `ShowRankList` 在微信恒回调 `success=false`（没有占位区域无法绑定共享 Canvas），好友榜请用 `ShowFriendRank`；其他榜单（群榜/总榜自绘）可在开放数据域子工程上按消息协议自行扩展。

---

## 六、平台后台配置


### 6.1 微信小游戏

**广告**（公众平台 → 流量主）
- 开通流量主（需累计独立访客达标）
- 建三个广告位：激励视频 / 原生模板（横幅）/ 插屏，抄下 ID
- 填到 `AdConfigSO` 的「微信小游戏」一行

**内购**（虚拟支付）
- 公众平台 → 功能 → 虚拟支付：完成开户（需资质）
- 道具管理：按 `PaymentConfigSO` 里的商品逐个建道具，道具 ID 与配置一致
- 部署下单云函数（见第七节）
- `PaymentConfigSO` 填云函数地址、微信道具 ID；正式环境 `payEnv` 改 0
- 配置消息推送（发货/退款回调）

**合规**
- 公众平台 → 设置 → 服务内容声明 → 用户隐私保护指引：声明收集项（需与实际调用匹配）
- 游戏侧调 `CheckPrivacyAuthorization` / `RequestPrivacyAuthorization`（上线必接）
- 实名/防沉迷由平台托管，无需接入

**增长**
- 游戏圈：公众平台 → 功能 → 游戏圈开通，游戏侧调 `ShowGameClubButton`
- 微信客服：开通并绑定，corpId/url 填 `ShareConfigSO`，`PlatformEntryConfigSO` 勾选客服入口
- 订阅消息：公众平台 → 功能 → 订阅消息 建模板拿模板 ID；服务端用模板 ID 下发（`RequestSubscribe` 只负责拿用户授权）
- 系统订阅消息：好友互动/排行榜超越/游戏更新提醒，无需模板 ID，直接传 `WeChatSubscribeMsgType` 常量
- 排行榜：先发版并通过 `SubmitScore` 上报真实数据后，公众平台 → 设置 → 游戏设置 → 排行榜配置 填写「排行榜唯一标识」（= key）并提交审核；生效后在搜索/社交组件展示
- 好友榜（开放数据域）：转换面板勾选「使用好友关系链」→ 用 `Samples~/WeChatOpenData/open-data` 替换导出目录的 `open-data` → 游戏内占位 RawImage（透明图、rotationX=180）→ 调 `ShowFriendRank`；详见示例 README
- 分享图建议 5:4、放 CDN（https）

**构建**
- MiniGameConfig（WX-WASM-SDK-V2/Editor）：填 AppID、CDN 地址

### 6.2 抖音小游戏

**广告**（抖音开发者平台 → 流量变现）
- 开通巨量引擎变现，建激励视频 / Banner / 插屏广告位
- 填到 `AdConfigSO` 的「抖音小游戏」一行

**内购**
- 开发者平台 → 变现 → 支付能力：申请开通（需资质与版号，以平台当前政策为准）
- 配置道具/礼包，道具 ID 填 `PaymentConfigSO.douyinGoodsId`，价格一致
- 服务端配支付回调地址（下单无需签名，但发货回调要自己接）

**合规**
- 游戏侧调 `AuthenticateRealName` 拉起实名认证（未实名仅限支付等功能）
- 防沉迷由平台托管

**增长**
- 绑定官方抖音号（关注入口由 `PlatformEntryConfigSO.showFollowAccount` 控制；绑定后也可拉起抖音 IM 客服）
- 客服：游戏内调 `OpenCustomerService`（`TT.OpenCustomerServiceConversation`，type=2 抖音 IM 客服；需用户已登录、点击触发）
- 订阅消息：开发者平台 → 运营 → 运营能力 → 订阅消息 取模板 ID（`MSG` 开头）；仅抖音/抖音极速版宿主支持
- 排行榜：开发者平台 → 运营 → 运营能力 → 游戏排行榜 配置榜单；游戏侧 `SubmitScore`（`TT.SetImRankData`）+ `ShowRankList`（`TT.GetImRankList` 原生 UI，需先登录；分享卡片参数需 TTSDK 6.6.2+）
- 桌面快捷方式引导（`shortcutGuideEnabled`，默认开）

**构建**
- 确认 `project.config.json` 里的 appid 
- 在 Build Settings → MiniGame → Sub Platforms 激活「抖音小游戏」：引擎会自动注入 `MINIGAME_SUBPLATFORM_DOUYIN` 并重新编译，无需手动加宏（见 1.2）

---

## 七、云函数（微信虚拟支付下单签名）

微信虚拟支付要求 `signData` / `paySig` / `signature` 由服务端生成，客户端支付前请求。

- 示例代码与部署教程：Package Manager → 本包详情页 → **Samples** → Import（导入到 `Assets/Samples/`）；或直接看仓库里的 [`com.vts.minigameservicekit/Samples~/Docs/cloudfunctions/`](com.vts.minigameservicekit/Samples~/Docs/cloudfunctions)
- 部署完把 HTTP 触发地址填进 `PaymentConfigSO.cloudFunctionUrl`，包会自动从本地调试签名切到云函数签名

`cloudFunctionUrl` 留空时走本地调试签名：编辑器/沙箱能走通流程，**真机正式支付会被微信拒绝**。

---

## 八、常见问题

**没装平台 SDK 能跑吗？**
能。编辑器下 `MockInitializer` 直接回调成功，12 个服务全是 Mock 实现，广告/支付有模拟面板可完整联调；真机上 SDK 初始化失败会降级 Mock，存档与主流程照常，但**广告和支付安静失败**——不弹任何模拟 UI、不产生假成功（不会白给奖励或商品）。

**广告位 ID 没填会怎样？**
对应广告不可用，Console 打「广告位ID未配置」警告；编辑器里 Mock 广告面板仍可点，不影响调试。

**改了 ShareConfigSO 没反应？**
确认它传给了 `PlatformServices.Initialize`。传了才会自动设置；没传或标题/图片有空值时会跳过，Console 有对应提示。

**关掉 PlatformEntryConfigSO 的开关，按钮还在？**
同样确认它传给了 `PlatformServices.Initialize`。未传时 `PlatformEntry` 不拦截，服务保持旧行为。

**支付一直失败或签名报错？**
先看 `PaymentConfigSO.cloudFunctionUrl` 是否为空——留空时用本地调试签名，真机必失败。再确认云函数里的 AppID / AppSecret / offerId / AppKey 是否填对。

**服务会不会为 null？**
不会。`PlatformServices` 所有服务 getter 都有 Mock 兜底，未初始化也能安全调用。

---

## 九、许可证

本项目基于 MIT License 开源，详见 [LICENSE](LICENSE)；包目录内同样附带 `LICENSE.md`。使用时请保留版权与许可声明。

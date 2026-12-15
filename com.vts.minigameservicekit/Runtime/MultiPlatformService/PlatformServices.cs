using System;
using UnityEngine;

namespace VTS.MiniGameService
{
    /// <summary> SDK 初始化状态 </summary>
    public enum EPlatformInitState
    {
        /// <summary> 尚未初始化（或初始化中） </summary>
        NotInit = 0,
        /// <summary> 平台 SDK 初始化成功，服务为真实平台实现 </summary>
        Success,
        /// <summary> 初始化失败重试耗尽后降级为 Mock（游戏可玩，平台功能不可用） </summary>
        FallbackMock,
    }

    /// <summary>
    /// 平台服务入口（静态服务定位器 + 组装根）。
    /// 程序集划分（defineConstraints 绑定团结子平台宏，未激活的子平台程序集完全不参与编译）：
    /// - Core（本程序集）：接口、Mock、配置、PlatformServices 与纯逻辑；
    /// - 微信实现：com.vts.minigameservicekit.wechat（MINIGAME_SUBPLATFORM_WEIXIN，内藏 Wx 引用）；
    /// - 抖音实现：com.vts.minigameservicekit.douyin（MINIGAME_SUBPLATFORM_DOUYIN，内藏 StarkSDK 引用）。
    /// Core 不静态引用平台程序集：按宏用反射创建平台 Provider（WeChatPlatformProvider / DouYinPlatformProvider），
    /// 编辑器始终走 Mock；平台程序集缺失时记录错误并降级 Mock。
    ///
    /// 健壮性约定（商业底线：SDK 失败不阻塞游戏）：
    /// - 初始化由游戏启动流程驱动：成功调 CreateServices()，重试耗尽调 FallbackToMock() 降级；
    /// - 服务属性 getter 兜底：未初始化时返回 Mock 实例，杜绝 NullReference 卡死启动流程。
    /// </summary>
    public static class PlatformServices
    {
        public static EPlatformInitState InitState { get; private set; } = EPlatformInitState.NotInit;

        /// <summary> 平台 SDK 是否以真实实现初始化成功（只读；降级状态为 false） </summary>
        public static bool IsInitSuccess => InitState == EPlatformInitState.Success;

        /// <summary> 当前是否处于降级模式（真实 SDK 不可用，平台功能走 Mock） </summary>
        public static bool IsFallbackMode => InitState == EPlatformInitState.FallbackMock;

        // 平台 SDK 初始化器：只负责拉起第三方 SDK，一般用 Initialize() 一步完成即可
        public static ISdkInitializer SdkInitializer { get; }

        // 业务服务：在SDK初始化成功后使用（getter 对未初始化情况兜底 Mock）
        public static AdServiceBase AdService         => m_adService         ??= new MockAdService();
        public static ISaveService SaveService        => m_saveService       ??= new MockSaveService();
        public static IAuthService AuthService        => m_authService       ??= new MockAuthService();
        public static ISocialService SocialService    => m_socialService     ??= new MockSocialService();
        public static IPaymentService PaymentService  => m_paymentService    ??= new MockPaymentService();
        public static IPlatformUtilityService UtilityService => m_utilityService ??= new MockUtilityService();
        public static LifecycleServiceBase LifecycleService => m_lifecycleService ??= new MockLifecycleService();
        public static IComplianceService ComplianceService => m_complianceService ??= new MockComplianceService();
        public static InterstitialAdService InterstitialAdService => m_interstitialAdService ??= new InterstitialAdService();
        public static IUpdateService UpdateService => m_updateService ??= new MockUpdateService();
        public static ISubscribeService SubscribeService => m_subscribeService ??= new MockSubscribeService();
        public static ILeaderboardService LeaderboardService => m_leaderboardService ??= new MockLeaderboardService();

        private static AdServiceBase m_adService;
        private static ISaveService m_saveService;
        private static IAuthService m_authService;
        private static ISocialService m_socialService;
        private static IPaymentService m_paymentService;
        private static IPlatformUtilityService m_utilityService;
        private static LifecycleServiceBase m_lifecycleService;
        private static IComplianceService m_complianceService;
        private static InterstitialAdService m_interstitialAdService;
        private static IUpdateService m_updateService;
        private static ISubscribeService m_subscribeService;
        private static ILeaderboardService m_leaderboardService;

        private static readonly IPlatformProvider s_provider;

        static PlatformServices()
        {
            s_provider = ResolveProvider();
            SdkInitializer = s_provider.CreateSdkInitializer();
        }

        /// <summary>
        /// 选择当前平台提供者：
        /// 编辑器/普通构建优先 Mock（保持历史行为）；团结子平台激活时对应宏已定义，按宏反射加载平台程序集里的 Provider。
        /// </summary>
        private static IPlatformProvider ResolveProvider()
        {
#if UNITY_EDITOR
            Debug.Log("编辑器/模拟器平台初始化");
            return new MockPlatformProvider();
#elif MINIGAME_SUBPLATFORM_WEIXIN
            Debug.Log("微信小游戏平台初始化");
            return LoadPlatformProvider("WeChatPlatformProvider", "com.vts.minigameservicekit.wechat");
#elif MINIGAME_SUBPLATFORM_DOUYIN
            Debug.Log("抖音小游戏平台初始化");
            return LoadPlatformProvider("DouYinPlatformProvider", "com.vts.minigameservicekit.douyin");
#else
            Debug.Log("非小游戏平台，使用模拟初始化");
            return new MockPlatformProvider();
#endif
        }

        private static IPlatformProvider LoadPlatformProvider(string typeName, string assemblyName)
        {
            try
            {
                // 程序集限定名查找：平台程序集由 defineConstraints 决定是否存在，Core 不在编译期引用它；
                // IL2CPP 裁剪由平台目录下的 link.xml 保护
                var type = Type.GetType(typeName + ", " + assemblyName, throwOnError: false);
                if (type != null && Activator.CreateInstance(type, nonPublic: true) is IPlatformProvider provider)
                {
                    return provider;
                }
                Debug.LogError($"[PlatformServices] 未找到平台实现 {typeName}（程序集 {assemblyName}），降级为 Mock 服务");
            }
            catch (Exception e)
            {
                Debug.LogError($"[PlatformServices] 加载平台实现 {assemblyName} 失败，降级为 Mock 服务: {e.Message}");
            }
            return new MockPlatformProvider();
        }

        /// <summary>
        /// 一步完成平台接入：拉起平台 SDK → 创建并配置服务 → 失败按 maxAttempts 立即重试 → 耗尽则降级 Mock。
        /// 推荐用这个入口。需要「间隔重试」等自定义流程时，改用 SdkInitializer.Initialize + CreateServices 两步自行编排。
        /// </summary>
        /// <param name="maxAttempts">SDK 初始化总尝试次数（含首次），≤1 表示不重试</param>
        /// <param name="onReady">真实平台服务就绪（服务已创建、配置已注入）</param>
        /// <param name="onFallback">重试耗尽、已降级 Mock（存档与主流程可用，平台功能不可用）</param>
        public static void Initialize(AdConfigSO adConfig = null,
                                      PaymentConfigSO paymentConfig = null,
                                      ShareConfigSO shareConfig = null,
                                      PlatformEntryConfigSO entryConfig = null,
                                      InterstitialPolicySO interstitialPolicy = null,
                                      int maxAttempts = 1,
                                      Action onReady = null,
                                      Action<int> onFallback = null)
        {
            if (maxAttempts < 1)
            {
                maxAttempts = 1;
            }
            TryInitialize(1, maxAttempts, adConfig, paymentConfig, shareConfig, entryConfig, interstitialPolicy, onReady, onFallback);
        }

        private static void TryInitialize(int attempt, int maxAttempts,
                                          AdConfigSO adConfig, PaymentConfigSO paymentConfig,
                                          ShareConfigSO shareConfig, PlatformEntryConfigSO entryConfig,
                                          InterstitialPolicySO interstitialPolicy,
                                          Action onReady, Action<int> onFallback)
        {
            SdkInitializer.Initialize(
                onSuccess: () =>
                {
                    CreateServices(adConfig, paymentConfig, shareConfig, entryConfig, interstitialPolicy);
                    onReady?.Invoke();
                },
                onFailed: errCode =>
                {
                    if (attempt < maxAttempts)
                    {
                        Debug.LogWarning($"[PlatformServices] 平台 SDK 初始化失败（第 {attempt}/{maxAttempts} 次，code={errCode}），立即重试");
                        TryInitialize(attempt + 1, maxAttempts, adConfig, paymentConfig, shareConfig, entryConfig, interstitialPolicy, onReady, onFallback);
                        return;
                    }

                    Debug.LogError($"[PlatformServices] 平台 SDK 初始化失败（已尝试 {attempt} 次，code={errCode}），降级为 Mock");
                    FallbackToMock();
                    onFallback?.Invoke(errCode);
                });
        }

        /// <summary>
        /// 按当前平台创建全套业务服务并注入配置（SDK 初始化成功后由游戏启动流程调用一次）。
        /// 创建（new）与配置注入（Configure）在此一步完成；配置传 null 时跳过对应注入（广告/支付不可用，其余服务正常）。
        /// </summary>
        /// <param name="adConfig">广告位配置（来自游戏侧 AdConfigSO 资产）</param>
        /// <param name="paymentConfig">支付商品配置（来自游戏侧 PaymentConfigSO 资产）</param>
        /// <param name="shareConfig">分享素材配置（来自游戏侧 ShareConfigSO 资产），注入后自动设默认转发/朋友圈/微信客服参数</param>
        /// <param name="entryConfig">平台入口开关配置（来自游戏侧 PlatformEntryConfigSO 资产），注入后游戏圈/客服/关注等入口按开关生效</param>
        /// <param name="interstitialPolicy">插屏频控配置（来自游戏侧 InterstitialPolicySO 资产），注入后可用 InterstitialAdService.NotifyLevelSettled 自动弹插屏</param>
        public static void CreateServices(AdConfigSO adConfig = null,
                                       PaymentConfigSO paymentConfig = null,
                                       ShareConfigSO shareConfig = null,
                                       PlatformEntryConfigSO entryConfig = null,
                                       InterstitialPolicySO interstitialPolicy = null)
        {
            var provider = s_provider ?? new MockPlatformProvider();
            m_adService          = provider.CreateAdService();
            m_saveService        = provider.CreateSaveService();
            m_authService        = provider.CreateAuthService();
            m_socialService      = provider.CreateSocialService();
            m_paymentService     = provider.CreatePaymentService();
            m_utilityService     = provider.CreateUtilityService();
            m_lifecycleService   = provider.CreateLifecycleService();
            m_complianceService  = provider.CreateComplianceService();
            m_updateService      = provider.CreateUpdateService();
            m_subscribeService   = provider.CreateSubscribeService();
            m_leaderboardService = provider.CreateLeaderboardService();

            // 配置注入（创建之后、对外可用之前）：由工厂统一完成，调用方无需逐服务 Configure
            if (adConfig != null)
            {
                AdService.Configure(adConfig);
            }
            if (paymentConfig != null && m_paymentService is PaymentServiceBase payService)
            {
                payService.Configure(paymentConfig);
            }
            if (shareConfig != null)
            {
                SocialService.Configure(shareConfig);
            }
            // 入口开关：传 null 表示不启用开关控制（服务照常响应，保持旧行为）
            PlatformEntry.Configure(entryConfig);
            if (interstitialPolicy != null)
            {
                InterstitialAdService.Configure(interstitialPolicy);
            }

            InitState = EPlatformInitState.Success;
        }

        /// <summary>
        /// 降级为 Mock 服务（SDK 初始化重试耗尽后由游戏启动流程调用）：
        /// 保证存档（PlayerPrefs）与游戏流程可用；广告/支付仅编辑器弹模拟面板，
        /// 真机上安静失败（不产生假成功），登录等其余服务走 Mock 行为
        /// </summary>
        public static void FallbackToMock()
        {
            var mock = new MockPlatformProvider();
            m_adService          = mock.CreateAdService();
            m_saveService        = mock.CreateSaveService();
            m_authService        = mock.CreateAuthService();
            m_socialService      = mock.CreateSocialService();
            m_paymentService     = mock.CreatePaymentService();
            m_utilityService     = mock.CreateUtilityService();
            m_lifecycleService   = mock.CreateLifecycleService();
            m_complianceService  = mock.CreateComplianceService();
            m_updateService      = mock.CreateUpdateService();
            m_subscribeService   = mock.CreateSubscribeService();
            m_leaderboardService = mock.CreateLeaderboardService();
            InitState = EPlatformInitState.FallbackMock;
            Debug.LogWarning("[PlatformService] 已降级为 Mock 平台服务（SDK 初始化失败），平台功能不可用但游戏可玩");
        }
    }
}

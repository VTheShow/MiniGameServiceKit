/// <summary>
/// 微信平台实现提供者：仅由 com.vts.minigameservicekit.wechat 程序集编译
/// （defineConstraints: MINIGAME_SUBPLATFORM_WEIXIN）；Core 通过反射按
/// "WeChatPlatformProvider, com.vts.minigameservicekit.wechat" 创建。
/// </summary>
internal sealed class WeChatPlatformProvider : IPlatformProvider
{
    public ISdkInitializer CreateSdkInitializer() => new WeChatInitializer();
    public AdServiceBase CreateAdService() => new WeChatAdService();
    public ISaveService CreateSaveService() => new WeChatSaveService();
    public IAuthService CreateAuthService() => new WeChatAuthService();
    public ISocialService CreateSocialService() => new WeChatSocialService();
    public IPaymentService CreatePaymentService() => new WeChatPaymentService();
    public IPlatformUtilityService CreateUtilityService() => new WeChatUtilityService();
    public LifecycleServiceBase CreateLifecycleService() => new WeChatLifecycleService();
    public IComplianceService CreateComplianceService() => new WeChatComplianceService();
    public IUpdateService CreateUpdateService() => new WeChatUpdateService();
    public ISubscribeService CreateSubscribeService() => new WeChatSubscribeService();
    public ILeaderboardService CreateLeaderboardService() => new WeChatLeaderboardService();
}

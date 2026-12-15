/// <summary>
/// 抖音平台实现提供者：仅由 com.vts.minigameservicekit.douyin 程序集编译
/// （defineConstraints: MINIGAME_SUBPLATFORM_DOUYIN）；Core 通过反射按
/// "DouYinPlatformProvider, com.vts.minigameservicekit.douyin" 创建。
/// </summary>
internal sealed class DouYinPlatformProvider : IPlatformProvider
{
    public ISdkInitializer CreateSdkInitializer() => new DouYinInitializer();
    public AdServiceBase CreateAdService() => new DouYinAdService();
    public ISaveService CreateSaveService() => new DouYinSaveService();
    public IAuthService CreateAuthService() => new DouYinAuthService();
    public ISocialService CreateSocialService() => new DouYinSocialService();
    public IPaymentService CreatePaymentService() => new DouYinPaymentService();
    public IPlatformUtilityService CreateUtilityService() => new DouYinUtilityService();
    public LifecycleServiceBase CreateLifecycleService() => new DouYinLifecycleService();
    public IComplianceService CreateComplianceService() => new DouYinComplianceService();
    public IUpdateService CreateUpdateService() => new DouYinUpdateService();
    public ISubscribeService CreateSubscribeService() => new DouYinSubscribeService();
    public ILeaderboardService CreateLeaderboardService() => new DouYinLeaderboardService();
}

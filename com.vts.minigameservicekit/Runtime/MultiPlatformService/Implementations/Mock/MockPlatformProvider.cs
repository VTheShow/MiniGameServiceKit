/// <summary>
/// Mock 平台提供者（Core 内置）：编辑器 / 非小游戏平台 / 平台初始化失败降级时使用。
/// </summary>
internal sealed class MockPlatformProvider : IPlatformProvider
{
    public ISdkInitializer CreateSdkInitializer() => new MockInitializer();
    public AdServiceBase CreateAdService() => new MockAdService();
    public ISaveService CreateSaveService() => new MockSaveService();
    public IAuthService CreateAuthService() => new MockAuthService();
    public ISocialService CreateSocialService() => new MockSocialService();
    public IPaymentService CreatePaymentService() => new MockPaymentService();
    public IPlatformUtilityService CreateUtilityService() => new MockUtilityService();
    public LifecycleServiceBase CreateLifecycleService() => new MockLifecycleService();
    public IComplianceService CreateComplianceService() => new MockComplianceService();
    public IUpdateService CreateUpdateService() => new MockUpdateService();
    public ISubscribeService CreateSubscribeService() => new MockSubscribeService();
    public ILeaderboardService CreateLeaderboardService() => new MockLeaderboardService();
}

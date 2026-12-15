using System;

/// <summary>
/// 平台实现提供者（内部接口）：每个平台程序集（com.vts.minigameservicekit.wechat / .douyin）
/// 提供一个 internal 实现类，Core 通过反射按「类型名, 程序集名」创建，
/// 从而在 Core 不编译期引用平台程序集/平台 SDK 的前提下完成服务装配。
/// 由 asmdef 的 defineConstraints 控制平台程序集是否参与编译。
/// </summary>
internal interface IPlatformProvider
{
    ISdkInitializer CreateSdkInitializer();
    AdServiceBase CreateAdService();
    ISaveService CreateSaveService();
    IAuthService CreateAuthService();
    ISocialService CreateSocialService();
    IPaymentService CreatePaymentService();
    IPlatformUtilityService CreateUtilityService();
    LifecycleServiceBase CreateLifecycleService();
    IComplianceService CreateComplianceService();
    IUpdateService CreateUpdateService();
    ISubscribeService CreateSubscribeService();
    ILeaderboardService CreateLeaderboardService();
}

using System.Runtime.CompilerServices;

// 包内测试程序集可访问 internal 成员用于验证纯逻辑与测试注入点
[assembly: InternalsVisibleTo("com.vts.minigameservicekit.Tests.EditMode")]
[assembly: InternalsVisibleTo("com.vts.minigameservicekit.Tests.PlayMode")]
[assembly: InternalsVisibleTo("com.vts.minigameservicekit.Tests.PlatformWeChat")]
[assembly: InternalsVisibleTo("com.vts.minigameservicekit.Tests.PlatformDouYin")]

// 平台程序集实现 internal IPlatformProvider（Core 通过反射创建；平台 asmdef 用 defineConstraints 控制编译）
[assembly: InternalsVisibleTo("com.vts.minigameservicekit.wechat")]
[assembly: InternalsVisibleTo("com.vts.minigameservicekit.douyin")]

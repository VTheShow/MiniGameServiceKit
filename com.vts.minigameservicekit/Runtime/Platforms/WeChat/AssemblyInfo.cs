using System.Runtime.CompilerServices;
using UnityEngine.Scripting;

// 微信平台专属测试程序集可访问 internal 的 WeChatPlatformProvider（仅激活 WeChat 子平台时编译）
[assembly: InternalsVisibleTo("com.vts.minigameservicekit.Tests.PlatformWeChat")]

// Core 只通过反射按程序集名加载本程序集，没有任何静态引用；
// 标记 AlwaysLinkAssembly 确保托管代码裁剪时始终保留本程序集（link.xml 在工程外 file: 包中不一定被 UnityLinker 收集）
[assembly: AlwaysLinkAssembly]

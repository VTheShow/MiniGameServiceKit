# Changelog

## 0.2.1 (2026-12-17)

- 修复 v0.2.0 小游戏构建（IL2CPP 托管代码裁剪）下平台实现被裁掉、运行时降级 Mock 的问题：`com.vts.minigameservicekit.wechat` 与 `com.vts.minigameservicekit.douyin` 的 `AssemblyInfo.cs` 增加 `[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]`，确保 Core 通过反射加载的 `WeChatPlatformProvider` / `DouYinPlatformProvider` 所在程序集始终参与裁剪并保留（否则真机/开发者工具运行时会输出 `[PlatformServices] 未找到平台实现 ... 降级为 Mock 服务`，广告/支付/登录等全部退化为 Mock）

## 0.2.0 (2026-12-16)

- 新增版本更新服务 `IUpdateService`（`PlatformServices.UpdateService`）：`CheckUpdate(onComplete, autoApply)` / `ApplyUpdate` / `IsUpdateReady`；微信 `WX.GetUpdateManager`，抖音 `TT.GetUpdateManager`（TTSDK 6.0.8+）
- 新增订阅消息服务 `ISubscribeService`（`PlatformServices.SubscribeService`）：`RequestSubscribe`（双平台一次性订阅）/ `RequestSubscribeSystemMessage`（微信系统订阅消息：好友互动 / 排行超越 / 更新提醒）
- 生命周期服务补齐启动参数：`LaunchInfo`（scene / query / shareTicket / referrerAppId）、`GetLaunchQuery(key)`、`OnShowWithLaunchInfo` 事件（修复 `ShareConfigSO.query` 注释里的分享回流统计无法读取启动参数的问题）
- 生命周期服务补齐系统事件：`OnError`、`OnNetworkStatusChange`、`OnAudioInterruptionBegin/End`、`OnMemoryWarning`（微信全支持；抖音支持网络变化 / 内存告警，错误与音频中断暂无 C# 接口不会触发）
- 抖音 `OpenCustomerService` 接入 `TT.OpenCustomerServiceConversation`（抖音 IM 客服）；`PlatformEntry.ShowCustomerService` 与 `PlatformEntryConfigSO` 文案同步放宽到双平台
- `MockLifecycleService` 增加 `SimulateShow / SimulateHide / SimulateNetworkStatusChange / SimulateError / SimulateAudioInterruption* / SimulateMemoryWarning` 便于编辑器联调
- 新增排行榜服务 `ILeaderboardService`（`PlatformServices.LeaderboardService`，轻量版）：
  - `SubmitScore(key, score, extra, zoneId, callback)`：微信 `WX.SetUserCloudStorage` 按排行榜标准格式写入 `wxgame.score/update_time`；抖音 `TT.SetImRankData`（数值型）
  - `ShowRankList(query, callback)`：抖音 `TT.GetImRankList` 平台原生好友/总榜 UI（需先登录）；微信不支持直接拉起，恒回调 `success=false`（好友榜需开放数据域自绘，不在本版范围）
  - 参数校验（key 非空、score ∈ [0, int32_MAX]、微信 1KB / 抖音 extra 128 字节限制）不满足直接失败，不发假成功
- 微信开放数据域好友榜（立独立项）：
  - `ILeaderboardService` 新增 `IsFriendRankSupported` / `ShowFriendRank(query, placeholderRawImage, cb)` / `HideFriendRank()` / `RefreshFriendRank()`；`LeaderboardQuery` 新增 `key`、`maxCount`
  - 微信实现走 `WX.GetOpenDataContext(ScreenCanvas)` + `WX.ShowOpenData`（按占位 `RawImage` 世界四角换算屏幕区域并翻转 Y）+ `PostMessage({"type":"showFriendRank",...})`；关闭时 `WX.HideOpenData`；`rotationX` 非 180 时打警告
  - 抖音 `ShowFriendRank` 等价于原生好友榜 `TT.GetImRankList`（relationType=friend，忽略 placeholder）；`ShowRankList` 微信侧恒返回不支持并提示改用 `ShowFriendRank`
  - 新增独立子工程示例 `Samples~/WeChatOpenData/open-data/index.js`：零第三方依赖的 Canvas 2D 好友排行榜（微信标准 `wxgame.score` 解析、排序、自己高亮、头像缓存与首字兜底、触摸滑动、加载/失败/空态提示、WXRender/WXShow/WXDestroy 协议处理）及接入文档
- 服务总数由 9 个增至 12 个（新增 UpdateService / SubscribeService / LeaderboardService），`CreateServices` 与 `FallbackToMock` 均已接入
- 程序集按平台拆分（defineConstraints 绑定团结子平台宏）：
  - Core（`com.vts.minigameservicekit`，名称不变）只保留接口/Mock/配置/门面/纯逻辑，asmdef 移除 `Wx`、`com.bytedance.ttsdk.ref`、`TTLitJson`，并开启 `overrideReferences` 仅保留 `Newtonsoft.Json.dll`
  - 新增 `com.vts.minigameservicekit.wechat`（`MINIGAME_SUBPLATFORM_WEIXIN`，WeChat 实现 + `WeChatPlatformProvider` + `link.xml`）与 `com.vts.minigameservicekit.douyin`（`MINIGAME_SUBPLATFORM_DOUYIN`，DouYin + StarkSdk 实现 + `DouYinPlatformProvider` + `link.xml`），平台文件移除文件级 `#if`
  - `PlatformServices` 按宏反射加载平台 Provider（编辑器仍优先 Mock；失败记录错误并降级 Mock）
  - 新增平台专属测试程序集：`Tests/PlatformWeChat`（`com.vts.minigameservicekit.Tests.PlatformWeChat`）与 `Tests/PlatformDouYin`（`com.vts.minigameservicekit.Tests.PlatformDouYin`），各自带 `UNITY_INCLUDE_TESTS` + `MINIGAME_SUBPLATFORM_*` 约束，覆盖 Provider 装配与客户端校验分支（各 4 个用例）
  - 真实团结 2022.3.62t16 验证：WeChat / DouYin 激活下各自编译 0 error；Core EditMode 50/50；对应平台专属测试 4/4（另一平台测试程序集不参与编译）；PlayMode 装配验证通过
- 测试与工程结构（流派 ①：包内惰性 Tests + 同仓库维护者目录）：
  - 新增 `Tests/EditMode`（8 个测试文件）与 `Tests/PlayMode`（初始化/降级集成测试）测试程序集；按 `UNITY_INCLUDE_TESTS` + `testables` 机制，普通使用者不编译、不进玩家构建
  - 抽离纯逻辑便于测试：`Runtime/Internal/LeaderboardInternal.cs`（成绩范围、微信 128/1024 字节、抖音 128 字节规则与微信 `wxgame` JSON 载荷构造，微信/抖音排行榜实现改为复用）
  - `InterstitialAdService` 增加 `internal InterstitialPresenter` 测试注入点，可在不创建 Mock 广告 UI 的情况下验证频控状态机；`Runtime/Internal/AssemblyInfo.cs` 仅向包内测试程序集开放 internal
  - 测试与验证：包内 `Tests/EditMode` 50 用例、`Tests/PlayMode` 集成测试、`Tests/PlatformWeChat` 与 `Tests/PlatformDouYin` 各 4 用例（由 `UNITY_INCLUDE_TESTS` + 对应子平台宏条件编译）；使用团结引擎 2022.3.62t16 实测编译与测试通过；修复 `MockSaveService` 缺失 `using UnityEngine;`（团结引擎首次编译包时暴露）
  
## 0.1.0

- 一步式接入：`PlatformServices.Initialize(...)`——包内完成 SDK 初始化、创建服务、失败自动降级 Mock
- 8 个平台服务：广告（激励视频 / 横幅 / 插屏）、登录与用户信息、存档、内购支付、分享社交、合规（隐私 / 实名）、平台工具、生命周期
- 插屏频控服务 `InterstitialAdService`（免打扰关卡 / 关卡间隔 / 时间间隔，状态自动持久化）
- 平台入口开关 `PlatformEntry`（游戏圈 / 客服 / 关注抖音号 / 桌面快捷方式，配置驱动）
- 5 个配置 SO（AdConfig / PaymentConfig / ShareConfig / PlatformEntryConfig / InterstitialPolicy）全部由包消费
- Mock 双行为：编辑器弹模拟面板便于联调；真机降级时安静失败，不产生假成功（不白给奖励 / 商品）
- 微信虚拟支付下单签名云函数示例（Package Manager → Samples 导入）
- 支持平台：微信小游戏、抖音小游戏

# 微信开放数据域好友榜（open-data 子工程）

配合 `PlatformServices.LeaderboardService.ShowFriendRank(...)` 使用的**独立开放数据域子工程**：不依赖任何第三方渲染插件（不用 Layout 插件），直接用原生 Canvas 2D 在 `sharedCanvas` 上绘制好友排行榜（头像 / 昵称 / 分数 / 名次 / 「我」高亮 / 触摸上下滑动 / 加载与失败提示）。

```
WeChatOpenData/
├── README.md                 本说明
└── open-data/
    └── index.js              开放数据域入口（替换小游戏导出目录里的 open-data 文件夹）
```

---

## 一、接入步骤

1. **导入示例**：Package Manager → MiniGame Service Kit → Samples → 「微信开放数据域好友榜」Import；或直接取本包 `Samples~/WeChatOpenData/open-data` 文件夹。
2. **转换时勾选「使用好友关系链」**：微信小游戏转换面板里勾选 `UseFriendRelation`（否则导出的 `game.json` 不会声明 `openDataContext`，开放数据域不会运行）。
3. **替换导出的 open-data**：完成一次转换/构建后，在导出的小游戏目录（`minigame/`）中找到 SDK 自带的 `open-data/`（基于 Layout 插件的默认示例），**备份后删除**，把本示例的 `open-data/` 整个复制过去（入口仍为 `open-data/index.js`）。
   > 转换 SDK 每次构建都会用自带模板覆盖 `open-data/`，建议在项目里保留一份本文件夹，构建后同步一次。
4. **检查 game.json**（导出目录 `minigame/game.json`）：
   - 必须保留 `"openDataContext": "open-data"`；
   - 本示例不使用 Layout 插件，可从 `plugins` 中删除 `"Layout"` 项（推荐，减少插件依赖；`UnityPlugin` 必须保留）。
5. **游戏内准备占位 UI**：在排行榜弹窗里放一个 `RawImage`：
   - Texture 选一张任意透明占位图（展示时会被动态替换）；
   - `RectTransform` 的 **Rotation X 设为 180**（Unity 纹理与 Web 绘制上下倒立）；
   - 弹窗 Canvas 推荐 `Screen Space - Overlay`（服务通过世界四角换算占位区域，CanvasScaler 任意适配模式均可）；
   - 整个页面只放**一个**好友榜占位区域（`sharedCanvas` 是全局单例）。
6. **主域调用**（无需额外初始化）：

```csharp
var rank = PlatformServices.LeaderboardService;

// 1) 上报成绩（key 与微信后台「排行榜唯一标识」一致）
rank.SubmitScore("score", 12345);

// 2) 打开好友榜弹窗时展示（rankBody 为占位 RawImage）
rank.ShowFriendRank(new LeaderboardQuery
{
    key = "score",          // 与 SubmitScore 的 key 一致
    rankTitle = "好友周榜",
    suffix = "分",
    maxCount = 50,          // 最多展示的好友数（1~100）
}, rankBody, r =>
{
    if (!r.success) Debug.LogWarning("展示好友榜失败: " + r.errMsg);
});

// 3) 分数变化后可要求开放数据域重新拉取重绘
rank.RefreshFriendRank();

// 4) 关闭弹窗时必须调用（OffScreenCanvas 模式不调用会导致纹理错乱）
rank.HideFriendRank();
```

> 抖音侧同一套调用会走平台原生好友榜（`TT.GetImRankList`），`placeholder` 会被忽略；可用 `rank.IsFriendRankSupported` 判断平台能力。

---

## 二、主域 ↔ 开放数据域消息协议

通信是**单向**的（主域 → 开放数据域），主域无法获取开放数据域的执行结果；失败 / 无数据提示由开放数据域直接绘制在 sharedCanvas 上。

| 消息 `type` | 发送方 | 字段 | 说明 |
|---|---|---|---|
| `WXRender` | 转换 SDK（`WX.ShowOpenData` 自动发送） | `x,y,width,height,devicePixelRatio` | 占位区域屏幕坐标与设备像素比；`sharedCanvas.width/height` 已被设为物理像素 |
| `WXShow` | 转换 SDK（回到前台） | — | 触发重绘 |
| `WXDestroy` | 转换 SDK（`WX.HideOpenData` 自动发送） | — | 清空状态与画布 |
| `showFriendRank` | 本包 `ShowFriendRank` | `key,title,suffix,maxCount` | 拉取 `wx.getFriendCloudStorage({ keyList:[key] })` 并绘制 |
| `refreshFriendRank` | 本包 `RefreshFriendRank` | — | 用上一次 `key` 重新拉取并绘制 |
| `hideFriendRank` | 预留（`HideFriendRank` 已由 SDK 自动发 `WXDestroy`，可不发） | — | 清空状态与画布 |

数据结构：读取每个好友 `KVDataList` 中 `key` 对应的 `value`，解析 `{"wxgame":{"score":123,"update_time":1700000000}}`；非标准格式（value 直接为数字字符串）会兜底按数字处理；排序为分数降序、同分先达成的在前。自己通过 `wx.getUserInfo({ openIdList: ['selfOpenId'] })` 的 `openId`（或头像 URL）匹配后高亮并显示「我」徽标。

---

## 三、自定义样式

修改 `open-data/index.js` 顶部的 `THEME`（配色、前三名颜色、自己行高亮色等）与 `scaleFactor`（以 360 逻辑像素宽为基准的缩放系数）即可；新增消息类型在 `handleMessage` 的 `switch` 中扩展。

> 好友头像通过 `wx.createImage()` 加载并缓存，加载中/失败时用昵称首字圆形占位；可视化区域尺寸自适应占位 RawImage 大小。

---

## 四、常见问题

| 现象 | 排查 |
|---|---|
| 打开后占位区域空白 | ① 转换时是否勾选「使用好友关系链」；② 导出目录 `open-data/index.js` 是否已替换为本示例；③ `game.json` 是否有 `"openDataContext": "open-data"` |
| 画面上下颠倒 | 占位 RawImage 的 `rotation.x` 改为 180；服务检测到非 180 也会在 Console 打警告 |
| 排行榜区域点击/滑动无效 | 占位 RawImage 需在最上层且位于可见 Canvas 内；`WX.ShowOpenData` 的坐标由服务按占位四角自动换算，请确认弹窗已激活（active）后再调用 `ShowFriendRank` |
| 关闭弹窗后其他界面纹理错乱 | 关闭时必须调用 `HideFriendRank()`（内部 `WX.HideOpenData`），不能只隐藏 RawImage |
| 提示「好友数据加载失败」 | 真机测试；确认小游戏已获得朋友信息授权（设置页允许），开发者工具对开放数据域支持有限 |
| 看不到「我」的徽标 | 开放数据域 `wx.getUserInfo` 被拒绝或好友列表未包含自己时会自动不高亮，不影响榜单绘制 |
| 画面黑一下 | `ScreenCanvas` 模式需基础库 3.6.6+（低版本由转换 SDK 自动降级 `OffScreenCanvas`，此时依赖 SDK 每帧刷新，关闭时 `HideOpenData` 尤其重要） |

官方参考：
- Unity 中展示关系链数据（`WX.ShowOpenData` / `WX.GetOpenDataContext`）：https://developers.weixin.qq.com/minigame/dev/guide/game-engine/unity-webgl-transform/Design/OpenData.html
- 开放数据域基础：https://developers.weixin.qq.com/minigame/dev/guide/open-ability/opendata/basic
- 排行榜配置（后台）：微信公众平台 → 设置 → 游戏设置 → 排行榜设置 / 游戏能力地图 → 社交能力 → 微信排行榜配置

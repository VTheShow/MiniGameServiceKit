/**
 * MiniGame Service Kit —— 微信开放数据域好友排行榜（独立 open-data 子工程）
 *
 * 说明：
 * - 本文件是微信小游戏「开放数据域」入口（export/minigame/open-data/index.js 的位置），
 *   不依赖任何第三方渲染引擎/插件（不使用 Layout 插件），直接用 Canvas 2D 绘制到 sharedCanvas。
 * - 主域（Unity）通过 PlatformServices.LeaderboardService.ShowFriendRank(...) 调用：
 *     WX.ShowOpenData(rawImage.texture, x, y, width, height) → SDK 自动发送 WXRender / WXShow / WXDestroy
 *     openDataContext.PostMessage({"type":"showFriendRank","key":"score","title":"好友排行","suffix":"分","maxCount":50})
 * - 通信是单向的（主域 → 开放数据域）：加载失败/无好友数据等提示直接绘制在 sharedCanvas 上，主域无法感知。
 *
 * 样式调整：修改下方 THEME 与尺寸计算即可；需要新增消息类型时在 handleMessage 的 switch 中扩展。
 */

var sharedCanvas = wx.getSharedCanvas();
var ctx = sharedCanvas.getContext('2d');

// ============ 可调样式 ============
var THEME = {
  panelBg: '#FFFDF7',          // 卡片底色
  panelBorder: 'rgba(0, 0, 0, 0.06)',
  titleColor: '#3A2E22',       // 标题颜色
  titleSubColor: '#A0968A',    // 标题右侧小字
  divider: 'rgba(0, 0, 0, 0.06)',
  accent: '#FF9F1C',           // 主色（「我」徽标、滚动条）
  rankColors: ['#F5A623', '#9AA5B1', '#C98352'], // 前三名颜色，其余用 rankColor
  rankColor: '#A39A90',
  nicknameColor: '#2F2A24',
  scoreColor: '#E8590C',
  suffixColor: '#B0866A',
  selfRowBg: '#FFF1D6',        // 自己那一行的高亮底色
  selfBadgeBg: '#FF9F1C',
  selfBadgeText: '#FFFFFF',
  avatarBg: '#FFE3BF',         // 头像占位圆底色
  avatarText: '#B26A00',
  tipsColor: '#9A8F82',
  scrollBar: 'rgba(0, 0, 0, 0.18)',
};

// 单次最多展示的好友条数上限（主域 maxCount 超过会被截到该值）
var MAX_COUNT_LIMIT = 100;

// ============ 运行状态 ============
var viewport = { x: 0, y: 0, width: 0, height: 0, dpr: 1 };
var state = {
  active: false,     // 主域是否正处于展示好友榜状态
  loading: false,
  error: '',
  config: null,      // { key, title, suffix, maxCount }
  items: [],         // 排序后的好友数据
  scrollTop: 0,
};
var selfInfo = null;     // 开放数据域 wx.getUserInfo 返回的自己（用于高亮）
var requestSeq = 0;      // 防止过期异步回调覆盖新请求
var imageCache = {};     // avatarUrl -> { img, loaded, failed }
var rafPending = false;
var touch = { tracking: false, startY: 0, startScrollTop: 0 };

var raf = (typeof requestAnimationFrame === 'function')
  ? function (fn) { return requestAnimationFrame(fn); }
  : function (fn) { return setTimeout(fn, 16); };

// ============ 工具函数 ============
function clamp(v, min, max) {
  return v < min ? min : (v > max ? max : v);
}

function toNumber(v) {
  var n = Number(v);
  return isFinite(n) ? n : 0;
}

function formatScore(n) {
  var rounded = Math.round(n);
  return String(rounded).replace(/\B(?=(\d{3})+(?!\d))/g, ',');
}

function roundRectPath(c, x, y, w, h, r) {
  var radius = Math.min(r, w / 2, h / 2);
  c.beginPath();
  c.moveTo(x + radius, y);
  c.arcTo(x + w, y, x + w, y + h, radius);
  c.arcTo(x + w, y + h, x, y + h, radius);
  c.arcTo(x, y + h, x, y, radius);
  c.arcTo(x, y, x + w, y, radius);
  c.closePath();
}

function ellipsisText(c, text, maxWidth) {
  if (!text) return '';
  if (c.measureText(text).width <= maxWidth) return text;
  var ellipsis = '…';
  var end = text.length;
  while (end > 1 && c.measureText(text.substring(0, end) + ellipsis).width > maxWidth) {
    end--;
  }
  return text.substring(0, end) + ellipsis;
}

function initialOf(name) {
  var t = (name || '友').trim();
  return t ? t.substring(0, 1).toUpperCase() : '友';
}

function logicalSize() {
  var dpr = viewport.dpr > 0 ? viewport.dpr : 1;
  return { w: viewport.width / dpr, h: viewport.height / dpr, dpr: dpr };
}

// 根据宽度自适应缩放系数（以 360 逻辑像素宽为基准）
function scaleFactor(w) {
  return clamp(w / 360, 0.85, 1.35);
}

function headerHeight(w) {
  return 54 * scaleFactor(w);
}

function rowHeight(w) {
  return 66 * scaleFactor(w);
}

function listViewportHeight(w, h) {
  return Math.max(0, h - headerHeight(w));
}

function maxScrollTop(w, h) {
  var total = state.items.length * rowHeight(w);
  return Math.max(0, total - listViewportHeight(w, h));
}

// ============ 请求调度（合并同一帧内的多次重绘） ============
function scheduleDraw() {
  if (rafPending) return;
  rafPending = true;
  raf(function () {
    rafPending = false;
    try {
      draw();
    } catch (e) {
      console.error('[OpenData] draw error', e);
    }
  });
}

// ============ 数据处理 ============
function parseScore(kv, key) {
  var score = 0;
  var updateTime = 0;
  if (!kv || typeof kv.value !== 'string') return { score: score, updateTime: updateTime };
  try {
    var parsed = JSON.parse(kv.value);
    if (parsed && parsed.wxgame) {
      score = toNumber(parsed.wxgame.score);
      updateTime = toNumber(parsed.wxgame.update_time);
      return { score: score, updateTime: updateTime };
    }
    // 非标准格式兜底：value 直接是数字字符串
    return { score: toNumber(kv.value), updateTime: 0 };
  } catch (e) {
    return { score: toNumber(kv.value), updateTime: 0 };
  }
}

function normalizeList(rawList, key) {
  var out = [];
  (rawList || []).forEach(function (raw) {
    if (!raw || !raw.KVDataList || !raw.KVDataList.length) return;
    var kv = null;
    for (var i = 0; i < raw.KVDataList.length; i++) {
      if (raw.KVDataList[i] && raw.KVDataList[i].key === key) {
        kv = raw.KVDataList[i];
        break;
      }
    }
    if (!kv) kv = raw.KVDataList[0];
    var parsed = parseScore(kv, key);
    out.push({
      nickname: raw.nickname || '微信好友',
      avatarUrl: raw.avatarUrl || '',
      openid: raw.openid || raw.openId || '',
      score: parsed.score,
      updateTime: parsed.updateTime,
      isSelf: false,
    });
  });
  // 按成绩从高到低；同分按先达成者在前
  out.sort(function (a, b) {
    if (b.score !== a.score) return b.score - a.score;
    return a.updateTime - b.updateTime;
  });
  return out;
}

function ensureSelfInfo(done) {
  if (selfInfo !== null) {
    done();
    return;
  }
  if (typeof wx.getUserInfo !== 'function') {
    selfInfo = {};
    done();
    return;
  }
  try {
    wx.getUserInfo({
      openIdList: ['selfOpenId'],
      success: function (res) {
        selfInfo = (res && res.data && res.data[0]) || {};
        done();
      },
      fail: function () {
        selfInfo = {};
        done();
      },
    });
  } catch (e) {
    selfInfo = {};
    done();
  }
}

function markSelf() {
  var selfOpenId = selfInfo && (selfInfo.openId || selfInfo.openid);
  var selfAvatar = selfInfo && selfInfo.avatarUrl;
  for (var i = 0; i < state.items.length; i++) {
    var item = state.items[i];
    var matched = false;
    if (selfOpenId && item.openid && selfOpenId === item.openid) matched = true;
    else if (selfAvatar && item.avatarUrl && selfAvatar === item.avatarUrl) matched = true;
    item.isSelf = matched;
  }
}

function requestFriendRank() {
  if (!state.config) return;
  var seq = ++requestSeq;
  var key = state.config.key;
  state.loading = true;
  state.error = '';
  state.items = [];
  state.scrollTop = 0;
  scheduleDraw();

  if (typeof wx.getFriendCloudStorage !== 'function') {
    state.loading = false;
    state.error = '当前环境不支持好友排行榜';
    scheduleDraw();
    return;
  }

  wx.getFriendCloudStorage({
    keyList: [key],
    success: function (res) {
      if (seq !== requestSeq) return;
      var items = normalizeList(res && res.data, key);
      ensureSelfInfo(function () {
        if (seq !== requestSeq) return;
        state.loading = false;
        state.items = items.slice(0, state.config.maxCount);
        markSelf();
        scheduleDraw();
      });
    },
    fail: function (err) {
      if (seq !== requestSeq) return;
      state.loading = false;
      state.error = '好友数据加载失败，请确认已允许获取朋友信息';
      console.warn('[OpenData] getFriendCloudStorage fail', err);
      scheduleDraw();
    },
  });
}

// ============ 头像加载（带缓存） ============
function getAvatarImage(url) {
  if (!url) return null;
  var entry = imageCache[url];
  if (entry) return entry.loaded ? entry.img : null;
  entry = { img: null, loaded: false, failed: false };
  imageCache[url] = entry;
  if (typeof wx.createImage !== 'function') {
    entry.failed = true;
    return null;
  }
  try {
    var img = wx.createImage();
    img.onload = function () {
      entry.img = img;
      entry.loaded = true;
      scheduleDraw();
    };
    img.onerror = function () {
      entry.failed = true;
    };
    img.src = url;
  } catch (e) {
    entry.failed = true;
  }
  return null;
}

// ============ 绘制 ============
function draw() {
  var size = logicalSize();
  var W = size.w;
  var H = size.h;
  if (W <= 0 || H <= 0) return;

  // SDK 调用 ShowOpenData 时会重设 sharedCanvas.width/height（物理像素），每次绘制都要重设变换
  ctx.setTransform(size.dpr, 0, 0, size.dpr, 0, 0);
  ctx.clearRect(0, 0, W, H);

  if (!state.active) return;

  // 卡片背景 + 标题栏
  roundRectPath(ctx, 0, 0, W, H, 16 * scaleFactor(W));
  ctx.fillStyle = THEME.panelBg;
  ctx.fill();

  drawHeader(W);

  if (state.loading) {
    drawCenterTips(W, H, '加载中…');
    return;
  }
  if (state.error) {
    drawWrappedTips(W, H, state.error);
    return;
  }
  if (!state.items.length) {
    drawWrappedTips(W, H, '还没有好友上榜\n快邀请好友一起来挑战吧');
    return;
  }
  drawList(W, H);
}

function drawHeader(W) {
  var s = scaleFactor(W);
  var hh = headerHeight(W);
  var padX = 20 * s;

  // 标题
  ctx.fillStyle = THEME.titleColor;
  ctx.font = 'bold ' + Math.round(19 * s) + 'px sans-serif';
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  var title = state.config && state.config.title ? state.config.title : '好友排行';
  ctx.fillText(ellipsisText(ctx, title, W - padX * 2 - 56 * s), W / 2, hh / 2);

  // 右侧人数
  if (state.items.length > 0) {
    ctx.fillStyle = THEME.titleSubColor;
    ctx.font = Math.round(12 * s) + 'px sans-serif';
    ctx.textAlign = 'right';
    ctx.fillText('共 ' + state.items.length + ' 人', W - padX, hh / 2 + 1);
  }

  // 分隔线
  ctx.strokeStyle = THEME.divider;
  ctx.lineWidth = 1;
  ctx.beginPath();
  ctx.moveTo(padX, hh);
  ctx.lineTo(W - padX, hh);
  ctx.stroke();
}

function drawCenterTips(W, H, text) {
  var hh = headerHeight(W);
  ctx.fillStyle = THEME.tipsColor;
  ctx.font = Math.round(14 * scaleFactor(W)) + 'px sans-serif';
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  ctx.fillText(text, W / 2, hh + (H - hh) / 2);
}

function drawWrappedTips(W, H, text) {
  var hh = headerHeight(W);
  var s = scaleFactor(W);
  var lines = String(text).split('\n');
  ctx.fillStyle = THEME.tipsColor;
  ctx.font = Math.round(14 * s) + 'px sans-serif';
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  var lineH = 22 * s;
  var startY = hh + (H - hh) / 2 - ((lines.length - 1) * lineH) / 2;
  for (var i = 0; i < lines.length; i++) {
    var line = ellipsisText(ctx, lines[i], W - 40 * s);
    ctx.fillText(line, W / 2, startY + i * lineH);
  }
}

function drawList(W, H) {
  var s = scaleFactor(W);
  var hh = headerHeight(W);
  var rh = rowHeight(W);
  var padX = 16 * s;
  var listTop = hh + 4 * s;
  var listH = Math.max(0, H - listTop - 6 * s);
  var rowW = W - 12 * s;
  var rowX = 6 * s;

  state.scrollTop = clamp(state.scrollTop, 0, maxScrollTop(W, H));

  ctx.save();
  ctx.beginPath();
  ctx.rect(rowX, listTop, rowW, listH);
  ctx.clip();

  var firstIndex = Math.max(0, Math.floor(state.scrollTop / rh));
  var visibleCount = Math.ceil(listH / rh) + 1;

  for (var i = firstIndex; i < state.items.length && i < firstIndex + visibleCount; i++) {
    var item = state.items[i];
    var rowTop = listTop + i * rh - state.scrollTop;
    var centerY = rowTop + rh / 2;

    // 自己那一行高亮
    if (item.isSelf) {
      roundRectPath(ctx, rowX + 2 * s, rowTop + 4 * s, rowW - 4 * s, rh - 8 * s, 10 * s);
      ctx.fillStyle = THEME.selfRowBg;
      ctx.fill();
    }

    // 名次
    var rank = i + 1;
    var rankX = padX + 12 * s;
    ctx.fillStyle = rank <= 3 ? THEME.rankColors[rank - 1] : THEME.rankColor;
    ctx.font = 'bold ' + Math.round((rank <= 3 ? 18 : 16) * s) + 'px sans-serif';
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.fillText(String(rank), rankX, centerY + 1);

    // 头像
    var avatarR = 21 * s;
    var avatarX = padX + 54 * s;
    drawAvatar(avatarX, centerY, avatarR, item);

    // 分数区域（右侧）
    var suffix = state.config && state.config.suffix ? state.config.suffix : '';
    ctx.textBaseline = 'middle';
    ctx.font = 'bold ' + Math.round(17 * s) + 'px sans-serif';
    var scoreText = formatScore(item.score);
    var scoreW = ctx.measureText(scoreText).width;
    var suffixW = 0;
    if (suffix) {
      ctx.font = Math.round(11 * s) + 'px sans-serif';
      suffixW = ctx.measureText(suffix).width + 3 * s;
    }
    var scoreRight = W - padX;
    var scoreX = scoreRight - suffixW;

    ctx.fillStyle = THEME.scoreColor;
    ctx.font = 'bold ' + Math.round(17 * s) + 'px sans-serif';
    ctx.textAlign = 'right';
    ctx.fillText(scoreText, scoreX, centerY + 1);

    if (suffix) {
      ctx.fillStyle = THEME.suffixColor;
      ctx.font = Math.round(11 * s) + 'px sans-serif';
      ctx.textAlign = 'right';
      ctx.fillText(suffix, scoreRight, centerY + 3 * s);
    }

    // 昵称（中间剩余空间，超出省略）
    var nickX = avatarX + avatarR + 10 * s;
    var nickMaxW = Math.max(30 * s, scoreX - scoreW - 10 * s - nickX - (item.isSelf ? 28 * s : 0));
    ctx.fillStyle = THEME.nicknameColor;
    ctx.font = Math.round(15 * s) + 'px sans-serif';
    ctx.textAlign = 'left';
    var nickText = ellipsisText(ctx, item.nickname, nickMaxW);
    ctx.fillText(nickText, nickX, centerY + 1);
    var nickW = ctx.measureText(nickText).width;

    // 「我」徽标
    if (item.isSelf) {
      var badgeX = nickX + nickW + 6 * s;
      var badgeW = 24 * s;
      var badgeH = 16 * s;
      roundRectPath(ctx, badgeX, centerY - badgeH / 2, badgeW, badgeH, badgeH / 2);
      ctx.fillStyle = THEME.selfBadgeBg;
      ctx.fill();
      ctx.fillStyle = THEME.selfBadgeText;
      ctx.font = 'bold ' + Math.round(10 * s) + 'px sans-serif';
      ctx.textAlign = 'center';
      ctx.fillText('我', badgeX + badgeW / 2, centerY + 0.5);
    }
  }
  ctx.restore();

  // 滚动条
  var maxScroll = maxScrollTop(W, H);
  if (maxScroll > 0) {
    var trackX = W - 5 * s;
    var trackW = 3 * s;
    var trackTop = listTop;
    var trackH = listH;
    var thumbH = Math.max(24 * s, trackH * (listH / (listH + maxScroll)));
    var thumbTop = trackTop + (trackH - thumbH) * (state.scrollTop / maxScroll);
    roundRectPath(ctx, trackX, thumbTop, trackW, thumbH, trackW / 2);
    ctx.fillStyle = THEME.scrollBar;
    ctx.fill();
  }
}

function drawAvatar(cx, cy, r, item) {
  ctx.save();
  ctx.beginPath();
  ctx.arc(cx, cy, r, 0, Math.PI * 2);
  ctx.closePath();
  ctx.fillStyle = THEME.avatarBg;
  ctx.fill();
  ctx.clip();

  var img = getAvatarImage(item.avatarUrl);
  if (img) {
    try {
      ctx.drawImage(img, cx - r, cy - r, r * 2, r * 2);
    } catch (e) {
      // 图片对象异常时退回文字头像
      img = null;
    }
  }
  if (!img) {
    ctx.fillStyle = THEME.avatarText;
    ctx.font = 'bold ' + Math.round(r * 0.9) + 'px sans-serif';
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.fillText(initialOf(item.nickname), cx, cy + 1);
  }
  ctx.restore();
}

// ============ 触摸滚动（只作用于排行榜区域） ============
function isTouchInsideViewport(clientX, clientY) {
  var dpr = viewport.dpr > 0 ? viewport.dpr : 1;
  var left = viewport.x / dpr;
  var top = viewport.y / dpr;
  var width = viewport.width / dpr;
  var height = viewport.height / dpr;
  return clientX >= left && clientX <= left + width && clientY >= top && clientY <= top + height;
}

function onTouchStart(e) {
  if (!state.active || state.loading || state.error) return;
  var t = e && e.touches && e.touches[0];
  if (!t) return;
  if (!isTouchInsideViewport(t.clientX, t.clientY)) return;
  touch.tracking = true;
  touch.startY = t.clientY;
  touch.startScrollTop = state.scrollTop;
}

function onTouchMove(e) {
  if (!touch.tracking) return;
  var t = e && e.touches && e.touches[0];
  if (!t) return;
  var size = logicalSize();
  var delta = t.clientY - touch.startY;
  state.scrollTop = clamp(touch.startScrollTop - delta, 0, maxScrollTop(size.w, size.h));
  scheduleDraw();
}

function onTouchEnd() {
  touch.tracking = false;
}

function bindTouchListeners() {
  try {
    if (typeof wx.onTouchStart === 'function') {
      wx.onTouchStart(onTouchStart);
      wx.onTouchMove(onTouchMove);
      wx.onTouchEnd(onTouchEnd);
      if (typeof wx.onTouchCancel === 'function') wx.onTouchCancel(onTouchEnd);
    } else if (sharedCanvas && typeof sharedCanvas.addEventListener === 'function') {
      sharedCanvas.addEventListener('touchstart', onTouchStart);
      sharedCanvas.addEventListener('touchmove', onTouchMove);
      sharedCanvas.addEventListener('touchend', onTouchEnd);
      sharedCanvas.addEventListener('touchcancel', onTouchEnd);
    }
  } catch (e) {
    console.warn('[OpenData] 绑定触摸事件失败（不影响展示，仅无法滚动）', e);
  }
}

// ============ 消息处理 ============
function clearCanvas() {
  try {
    var size = logicalSize();
    ctx.setTransform(1, 0, 0, 1, 0, 0);
    ctx.clearRect(0, 0, sharedCanvas.width || size.w, sharedCanvas.height || size.h);
  } catch (e) {
    // ignore
  }
}

function resetRankState() {
  requestSeq++;
  state.active = false;
  state.loading = false;
  state.error = '';
  state.items = [];
  state.scrollTop = 0;
  selfInfo = null;
  touch.tracking = false;
}

function handleRender(data) {
  viewport = {
    x: toNumber(data.x),
    y: toNumber(data.y),
    width: toNumber(data.width) || sharedCanvas.width || 0,
    height: toNumber(data.height) || sharedCanvas.height || 0,
    dpr: toNumber(data.devicePixelRatio) || 1,
  };
  scheduleDraw();
}

function handleShowFriendRank(data) {
  state.config = {
    key: typeof data.key === 'string' && data.key ? data.key : 'score',
    title: typeof data.title === 'string' && data.title ? data.title : '好友排行',
    suffix: typeof data.suffix === 'string' ? data.suffix : '分',
    maxCount: clamp(Math.floor(toNumber(data.maxCount) || 50), 1, MAX_COUNT_LIMIT),
  };
  state.active = true;
  requestFriendRank();
}

function handleMessage(raw) {
  var data = raw;
  if (typeof data === 'string') {
    try {
      data = JSON.parse(data);
    } catch (e) {
      console.warn('[OpenData] onMessage 消息不是合法 JSON', raw);
      return;
    }
  }
  if (!data || typeof data !== 'object') return;

  switch (data.type) {
    // ---- Unity 转换 SDK 自动发送的消息（见 unity-sdk/open-data.js） ----
    case 'WXRender':
      handleRender(data);
      break;
    case 'WXShow':
      scheduleDraw();
      break;
    case 'WXDestroy':
      resetRankState();
      clearCanvas();
      break;
    // ---- 本包自定义消息 ----
    case 'showFriendRank':
      handleShowFriendRank(data);
      break;
    case 'refreshFriendRank':
      if (state.active && state.config) requestFriendRank();
      break;
    case 'hideFriendRank':
      resetRankState();
      clearCanvas();
      break;
    default:
      console.warn('[OpenData] 未知消息类型: ' + data.type);
      break;
  }
}

// ============ 入口 ============
if (sharedCanvas && ctx && typeof wx.onMessage === 'function') {
  bindTouchListeners();
  wx.onMessage(handleMessage);
  console.log('[OpenData] 好友排行榜开放数据域已启动');
} else {
  console.error('[OpenData] 初始化失败：sharedCanvas / 2d context / wx.onMessage 不可用');
}

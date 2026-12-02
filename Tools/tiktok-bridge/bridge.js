// Bridge TikTok Live -> Unity (ws://127.0.0.1:8787)
//   node bridge.js <tiktok_username>   ket noi live that
//   node bridge.js --demo              ban su kien gia de test Unity
const http = require('http');
const fs = require('fs');
const path = require('path');
const { WebSocketServer } = require('ws');

const PORT = Number(process.env.PORT || 8787);
const arg = process.argv[2];
const demo = arg === '--demo';

if (!arg) {
  console.error('Cach dung: node bridge.js <tiktok_username>  |  node bridge.js --demo');
  process.exit(1);
}

// HTTP: phuc vu game web (WebGame/index.html) de dung lam Browser Source trong OBS / LIVE Studio
const GAME = path.join(__dirname, '..', '..', 'WebGame', 'index.html');
const server = http.createServer((req, res) => {
  if (req.url === '/' || req.url.startsWith('/?') || req.url.startsWith('/index.html')) {
    fs.readFile(GAME, (err, buf) => {
      if (err) { res.writeHead(404); res.end('Khong tim thay WebGame/index.html'); return; }
      res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' });
      res.end('<!doctype html><html lang="vi"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"></head><body>' + buf + '</body></html>');
    });
  } else { res.writeHead(404); res.end(); }
});
const wss = new WebSocketServer({ server });
wss.on('connection', () => console.log(`[bridge] Game da ket noi (${wss.clients.size} client)`));
server.listen(PORT, '127.0.0.1', () => {
  console.log(`[bridge] Game:      http://127.0.0.1:${PORT}/?obs=1`);
  console.log(`[bridge] WebSocket: ws://127.0.0.1:${PORT}`);
});

function send(evt) {
  const s = JSON.stringify(evt);
  for (const c of wss.clients) if (c.readyState === 1) c.send(s);
  console.log('->', s);
}

const nameOf = (d) => d?.user?.nickname || d?.user?.uniqueId || d?.nickname || d?.uniqueId || 'Phat tu';
const pic = (u) => u?.avatarThumb?.urlList?.[0] || u?.avatarMedium?.urlList?.[0] || u?.avatarLarge?.urlList?.[0] || u?.profilePictureUrl || '';
const base = (d) => ({ user: nameOf(d), uid: d?.user?.uniqueId || nameOf(d), avatar: pic(d?.user) });

if (demo) {
  const names = ['Minh An', 'Thu Hien', 'Bao Ngoc', 'Quang Huy', 'Lan Anh'];
  const pick = (a) => a[Math.floor(Math.random() * a.length)];
  setInterval(() => {
    const r = Math.random();
    const user = pick(names);
    if (r < 0.35) send({ type: 'like', user, count: 1 + Math.floor(Math.random() * 10) });
    else if (r < 0.6) send({ type: 'gift', user, giftName: 'Rose', count: 1 + Math.floor(Math.random() * 3), diamonds: 1 });
    else if (r < 0.66) send({ type: 'gift', user, giftName: 'Lotus', count: 1, diamonds: 10 });
    else if (r < 0.7) send({ type: 'gift', user, giftName: 'Crown', count: 1, diamonds: 99 });
    else if (r < 0.8) send({ type: 'follow', user });
    else if (r < 0.9) send({ type: 'share', user });
    else if (r < 0.95) send({ type: 'comment', user, text: 'Nam mô A Di Đà Phật' });
    else send({ type: 'join', user });
  }, 1500);
} else {
  const { TikTokLiveConnection, WebcastEvent } = require('tiktok-live-connector');
  const conn = new TikTokLiveConnection(arg);

  conn.on(WebcastEvent.GIFT, (d) => {
    const giftType = d.giftDetails?.giftType;
    if (giftType === 1 && !d.repeatEnd) return; // dang combo, doi ket thuc moi tinh
    send({
      type: 'gift',
      ...base(d),
      giftName: d.giftDetails?.giftName || 'Qua',
      count: d.repeatCount || 1,
      diamonds: d.giftDetails?.diamondCount || 1,
    });
  });
  conn.on(WebcastEvent.LIKE, (d) => send({ type: 'like', ...base(d), count: d.likeCount || 1 }));
  conn.on(WebcastEvent.FOLLOW, (d) => send({ type: 'follow', ...base(d) }));
  conn.on(WebcastEvent.MEMBER, (d) => send({ type: 'join', ...base(d) }));
  conn.on(WebcastEvent.SHARE, (d) => send({ type: 'share', ...base(d) }));
  conn.on(WebcastEvent.CHAT, (d) => send({ type: 'comment', ...base(d), text: d.comment || '' }));

  let retry = null;
  const connect = async () => {
    retry = null;
    try {
      const state = await conn.connect();
      console.log(`[tiktok] Da vao phong live, roomId=${state.roomId}`);
    } catch (e) {
      console.error('[tiktok] Ket noi that bai:', e?.message || e, '- thu lai sau 10s');
      retry = setTimeout(connect, 10000);
    }
  };
  conn.on(WebcastEvent.STREAM_END, () => console.log('[tiktok] Live da ket thuc'));
  conn.on('disconnected', () => { if (!retry) retry = setTimeout(connect, 5000); });
  connect();
}

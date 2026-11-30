// Bridge TikTok Live -> Unity (ws://127.0.0.1:8787)
//   node bridge.js <tiktok_username>   ket noi live that
//   node bridge.js --demo              ban su kien gia de test Unity
const { WebSocketServer } = require('ws');

const PORT = Number(process.env.PORT || 8787);
const arg = process.argv[2];
const demo = arg === '--demo';

if (!arg) {
  console.error('Cach dung: node bridge.js <tiktok_username>  |  node bridge.js --demo');
  process.exit(1);
}

const wss = new WebSocketServer({ port: PORT, host: '127.0.0.1' });
wss.on('connection', () => console.log(`[bridge] Unity da ket noi (${wss.clients.size} client)`));
console.log(`[bridge] WebSocket dang chay tai ws://127.0.0.1:${PORT}`);

function send(evt) {
  const s = JSON.stringify(evt);
  for (const c of wss.clients) if (c.readyState === 1) c.send(s);
  console.log('->', s);
}

const nameOf = (d) => d?.user?.nickname || d?.user?.uniqueId || d?.nickname || d?.uniqueId || 'Phat tu';

if (demo) {
  const names = ['Minh An', 'Thu Hien', 'Bao Ngoc', 'Quang Huy', 'Lan Anh'];
  const pick = (a) => a[Math.floor(Math.random() * a.length)];
  setInterval(() => {
    const r = Math.random();
    const user = pick(names);
    if (r < 0.35) send({ type: 'like', user, count: 1 + Math.floor(Math.random() * 10) });
    else if (r < 0.6) send({ type: 'gift', user, giftName: 'Rose', count: 1 + Math.floor(Math.random() * 3), diamonds: 1 });
    else if (r < 0.7) send({ type: 'gift', user, giftName: 'Lotus', count: 1, diamonds: 199 });
    else if (r < 0.8) send({ type: 'follow', user });
    else if (r < 0.9) send({ type: 'share', user });
    else send({ type: 'comment', user, text: 'Nam mô A Di Đà Phật' });
  }, 1500);
} else {
  const { TikTokLiveConnection, WebcastEvent } = require('tiktok-live-connector');
  const conn = new TikTokLiveConnection(arg);

  conn.on(WebcastEvent.GIFT, (d) => {
    const giftType = d.giftDetails?.giftType;
    if (giftType === 1 && !d.repeatEnd) return; // dang combo, doi ket thuc moi tinh
    send({
      type: 'gift',
      user: nameOf(d),
      giftName: d.giftDetails?.giftName || 'Qua',
      count: d.repeatCount || 1,
      diamonds: d.giftDetails?.diamondCount || 1,
    });
  });
  conn.on(WebcastEvent.LIKE, (d) => send({ type: 'like', user: nameOf(d), count: d.likeCount || 1 }));
  conn.on(WebcastEvent.FOLLOW, (d) => send({ type: 'follow', user: nameOf(d) }));
  conn.on(WebcastEvent.SHARE, (d) => send({ type: 'share', user: nameOf(d) }));
  conn.on(WebcastEvent.CHAT, (d) => send({ type: 'comment', user: nameOf(d), text: d.comment || '' }));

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

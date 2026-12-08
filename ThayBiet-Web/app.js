(function () {
  "use strict";

  const C = window.CONTENT;
  const app = document.getElementById("app");
  const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)");

  // ---------- Biểu tượng SVG (một bộ, nét 2px, kiểu outline) ----------
  const ICONS = {
    home: '<path d="M3 10.5 12 3l9 7.5"/><path d="M5 9.5V20a1 1 0 0 0 1 1h4v-6h4v6h4a1 1 0 0 0 1-1V9.5"/>',
    book: '<path d="M2 4.5h6a4 4 0 0 1 4 4V21a3 3 0 0 0-3-3H2z"/><path d="M22 4.5h-6a4 4 0 0 0-4 4V21a3 3 0 0 1 3-3h7z"/>',
    cloud: '<path d="M17.5 19H8a5.5 5.5 0 1 1 5.2-7.3A4 4 0 1 1 17.5 19z"/>',
    journal: '<rect x="4" y="3" width="15" height="18" rx="2"/><path d="M8 8h7M8 12h7M8 16h4"/>',
    lifebuoy: '<circle cx="12" cy="12" r="9.5"/><circle cx="12" cy="12" r="4"/><path d="m5.3 5.3 3.9 3.9M14.8 14.8l3.9 3.9M14.8 9.2l3.9-3.9M5.3 18.7l3.9-3.9"/>',
    phone: '<path d="M5 3.5h3.5l2 5-2.5 1.5a11 11 0 0 0 6 6l1.5-2.5 5 2V19a2 2 0 0 1-2 2A17 17 0 0 1 3 5.5a2 2 0 0 1 2-2z"/>',
    message: '<path d="M21 12a8 8 0 0 1-11.6 7.1L4 20.5l1.4-4.8A8 8 0 1 1 21 12z"/>',
    heart: '<path d="M12 20s-7.5-4.6-9.2-9.3C1.7 7.3 4 4 7.3 4c2 0 3.6 1.1 4.7 2.8C13.1 5.1 14.7 4 16.7 4 20 4 22.3 7.3 21.2 10.7 19.5 15.4 12 20 12 20z"/>',
    sun: '<circle cx="12" cy="12" r="4"/><path d="M12 2.5v2M12 19.5v2M4.6 4.6l1.4 1.4M18 18l1.4 1.4M2.5 12h2M19.5 12h2M4.6 19.4 6 18M18 6l1.4-1.4"/>',
    rain: '<path d="M16.5 14H8a4.5 4.5 0 1 1 4.3-5.9A3.5 3.5 0 1 1 16.5 14z"/><path d="M8 17.5 7 20M12 17.5 11 20M16 17.5 15 20"/>',
    anchor: '<circle cx="12" cy="5" r="2.5"/><path d="M12 7.5V21M5 13a7 7 0 0 0 14 0M8.5 11h7"/>',
    doors: '<rect x="3" y="3" width="7.5" height="7.5" rx="2"/><rect x="13.5" y="3" width="7.5" height="7.5" rx="2"/><rect x="3" y="13.5" width="7.5" height="7.5" rx="2"/><rect x="13.5" y="13.5" width="7.5" height="7.5" rx="2"/>',
    leaf: '<path d="M5 19c0-9 6-14 15-14 0 9-5 15-14 15"/><path d="M5 19c3-4 6-7 10-9"/>',
    check: '<path d="m5 12.5 4.5 4.5L19 7.5"/>',
    x: '<path d="M6 6l12 12M18 6 6 18"/>',
    arrowRight: '<path d="M5 12h14M13 6l6 6-6 6"/>',
    arrowLeft: '<path d="M19 12H5M11 6l-6 6 6 6"/>',
    chevron: '<path d="m9 6 6 6-6 6"/>',
    clock: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    pause: '<path d="M8 5v14M16 5v14"/>',
    play: '<path d="M7 4.5v15l12-7.5z"/>',
    trash: '<path d="M4 7h16M9 7V4.5h6V7M6.5 7l1 13h9l1-13"/>',
    train: '<rect x="5" y="3" width="14" height="14" rx="3"/><path d="M5 10.5h14M9.5 6.5h5"/><circle cx="9" cy="13.5" r=".6"/><circle cx="15" cy="13.5" r=".6"/><path d="m8 21 1.5-4M16 21l-1.5-4"/>',
    ticket: '<path d="M3 7h18v3a2 2 0 0 0 0 4v3H3v-3a2 2 0 0 0 0-4z"/><path d="M15 7v2M15 11v2M15 15v2"/>',
    loop: '<path d="M17 2.5 20 5.5l-3 3"/><path d="M4 11V9.5a4 4 0 0 1 4-4h12"/><path d="M7 21.5 4 18.5l3-3"/><path d="M20 13v1.5a4 4 0 0 1-4 4H4"/>',
    box: '<path d="M3 8 12 3l9 5v8l-9 5-9-5z"/><path d="m3 8 9 5 9-5M12 13v8"/>',
    sparkle: '<path d="M12 3v4M12 17v4M3 12h4M17 12h4M6 6l2.5 2.5M15.5 15.5 18 18M6 18l2.5-2.5M15.5 8.5 18 6"/>'
  };
  const icon = (name, cls = "") =>
    `<svg class="icon ${cls}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">${ICONS[name]}</svg>`;

  // ---------- Lưu trữ trên máy ----------
  const store = {
    get(key, fallback) {
      try { return JSON.parse(localStorage.getItem("thaybiet." + key)) ?? fallback; }
      catch { return fallback; }
    },
    set(key, value) {
      try { localStorage.setItem("thaybiet." + key, JSON.stringify(value)); } catch { /* bộ nhớ đầy hoặc bị chặn */ }
    }
  };

  // ---------- Tiện ích ----------
  const esc = (s) => String(s).replace(/[&<>"']/g, (c) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
  const $ = (sel, root = document) => root.querySelector(sel);
  const $$ = (sel, root = document) => Array.from(root.querySelectorAll(sel));

  const fmtTime = (ts) => new Date(ts).toLocaleString("vi-VN", {
    hour: "2-digit", minute: "2-digit", day: "2-digit", month: "2-digit"
  });
  const fmtDuration = (ms) => {
    const m = Math.round(ms / 60000);
    if (m < 1) return "chưa tới 1 phút";
    if (m < 60) return m + " phút";
    const h = Math.floor(m / 60);
    if (h < 24) return h + " giờ" + (m % 60 ? " " + (m % 60) + " phút" : "");
    const d = Math.floor(h / 24);
    return d + " ngày" + (h % 24 ? " " + (h % 24) + " giờ" : "");
  };
  const readMinutes = (l) => {
    const extra = (l.examples || []).map((e) => e.title + " " + e.text).join(" ")
      + " " + (l.reframes || []).flat().join(" ");
    const words = (l.body.join(" ") + " " + extra + " " + l.tryNow).replace(/<[^>]+>/g, "").split(/\s+/).length;
    return Math.max(2, Math.round(words / 180) + 1);
  };

  // Việc dọn dẹp khi rời trang (hẹn giờ, sự kiện cuộn)
  let cleanups = [];
  const onLeave = (fn) => cleanups.push(fn);

  let animateNext = false;
  function render(html, { reading = false } = {}) {
    app.className = reading ? "reading" : "";
    app.innerHTML = `<div class="${animateNext ? "page-enter" : ""}">${html}</div>`;
    animateNext = false;
    $$("[data-icon]").forEach((el) => { if (!el.firstChild) el.innerHTML = icon(el.dataset.icon); });
  }

  // ---------- Điều hướng ----------
  const NAV = [
    { key: "", href: "#", label: "Trang chủ", icon: "home" },
    { key: "doc", href: "#doc", label: "Đọc hiểu", icon: "book" },
    { key: "thuc-hanh", href: "#thuc-hanh", label: "Thực hành", icon: "cloud" },
    { key: "nhat-ky", href: "#nhat-ky", label: "Nhật ký", icon: "journal" }
  ];
  const navHtml = NAV.map((n) =>
    `<a href="${n.href}" data-nav="${n.key}">${icon(n.icon)}<span>${n.label}</span></a>`).join("");
  $("#navDesktop").innerHTML = navHtml;
  $("#navMobile").innerHTML = navHtml;

  // ---------- Trợ giúp ----------
  const helpDialog = $("#helpDialog");
  $("#helpContent").innerHTML = `
    <div class="icon-tile red">${icon("lifebuoy", "icon-lg")}</div>
    <h2 id="helpTitle">${C.help.title}</h2>
    <p class="muted" style="margin-top:8px">Bạn không phải một mình. Hãy liên lạc ngay với một trong những nơi dưới đây.</p>
    <div class="call-row">
      <a class="btn btn-danger" href="tel:115">${icon("phone")} Gọi 115 (cấp cứu)</a>
      <a class="btn btn-secondary" href="tel:0963061414">${icon("phone")} Đường dây Ngày Mai: 096 306 1414</a>
    </div>
    <ul class="help-list">
      ${C.help.lines.map((l, i) => `<li>${icon(["sparkle", "heart", "message", "leaf"][i % 4])}<span>${l}</span></li>`).join("")}
    </ul>
    <p class="muted" style="font-size:.88rem;margin:0">${C.help.note}</p>`;
  const helpBtn = $("#helpBtn");
  helpBtn.querySelector("[data-icon]").innerHTML = icon("lifebuoy");
  const openHelp = () => { if (!helpDialog.open) helpDialog.showModal(); };
  helpBtn.addEventListener("click", openHelp);
  helpDialog.addEventListener("click", (e) => { if (e.target === helpDialog) helpDialog.close(); });
  helpDialog.addEventListener("close", () => helpBtn.focus());

  // ---------- Danh sách hành trình ----------
  const JOURNEYS = [
    { id: "hanh-trinh", key: "journey", icon: "sparkle", art: "rings", minutes: 10, ...C.journey },
    { id: "tram-tau", key: "journey-tram-tau", icon: "train", art: "train", minutes: 12, ...C.trainJourney,
      links: [
        { href: "#tram-1-phut", icon: "train", label: "Trạm 1 phút", primary: true },
        { href: "#hen-gio-lo", icon: "box", label: "Hẹn giờ cho nỗi lo" },
        { href: "#doc-7", icon: "book", label: "Đọc: Sống ở thực tại" }
      ] }
  ];

  const ART = {
    rings: `
      <circle cx="100" cy="100" r="92" fill="none" stroke="currentColor" stroke-opacity=".18" stroke-width="1.5"/>
      <circle cx="100" cy="100" r="66" fill="none" stroke="currentColor" stroke-opacity=".28" stroke-width="1.5"/>
      <circle cx="100" cy="100" r="40" fill="none" stroke="currentColor" stroke-opacity=".45" stroke-width="1.5"/>
      <circle class="jb-dot" cx="100" cy="100" r="9" fill="currentColor"/>`,
    train: `
      <rect x="70" y="58" width="60" height="10" rx="3" fill="currentColor" fill-opacity=".5"/>
      <path d="M78 68v38M122 68v38" stroke="currentColor" stroke-opacity=".5" stroke-width="3"/>
      <rect x="64" y="128" width="72" height="8" rx="2" fill="currentColor" fill-opacity=".35"/>
      <g class="jb-train">
        <rect x="-30" y="96" width="46" height="28" rx="8" fill="currentColor"/>
        <rect x="20" y="98" width="58" height="26" rx="5" fill="none" stroke="currentColor" stroke-width="2.5"/>
        <rect x="-22" y="102" width="12" height="9" rx="2" fill="var(--jb-bg)"/>
      </g>
      <path d="M8 124h184" stroke="currentColor" stroke-opacity=".7" stroke-width="2.5"/>
      <path d="M8 130h184" stroke="currentColor" stroke-opacity=".3" stroke-width="2" stroke-dasharray="3 9"/>`
  };

  const journeyBand = (J) => {
    const done = store.get(J.key, { done: 0 }).done;
    return `
      <section class="journey-band" aria-labelledby="jb-${J.id}">
        <svg class="jb-art" viewBox="0 0 200 200" aria-hidden="true" focusable="false">${ART[J.art]}</svg>
        <div class="jb-body">
          <div class="jb-eyebrow">Hành trình đọc chậm</div>
          <h2 id="jb-${J.id}">${esc(J.title)}</h2>
          <p>${esc(J.intro)}</p>
          <div class="jb-meta">
            <span>${J.steps.length} chặng</span><span aria-hidden="true">·</span><span>khoảng ${J.minutes} phút</span>
            ${done ? `<span aria-hidden="true">·</span><span>đã đi ${done} lần</span>` : ""}
          </div>
          <a class="btn jb-btn" href="#${J.id}">${done ? "Đi lại hành trình" : "Bắt đầu hành trình"} ${icon("arrowRight")}</a>
        </div>
      </section>`;
  };

  // ---------- Trang chủ ----------
  function viewHome() {
    const read = store.get("read", []);
    const total = C.lessons.length;
    const next = C.lessons.find((l) => !read.includes(l.id));
    const journal = store.get("journal", []);
    const goneCount = journal.filter((e) => e.goneAt).length + store.get("sky", { came: 0 }).came;
    const daily = C.lessons[new Date().getDate() % total].summary;

    render(`
      <section class="hero" aria-labelledby="heroTitle">
        <div class="hero-cloud" aria-hidden="true" style="top:18%;width:160px;height:36px;animation-delay:-12s"></div>
        <div class="hero-cloud" aria-hidden="true" style="top:62%;width:220px;height:44px;animation-duration:85s;animation-delay:-50s"></div>
        <div class="hero-cloud" aria-hidden="true" style="top:38%;width:120px;height:28px;animation-duration:70s;animation-delay:-30s"></div>
        <div class="eyebrow">${icon("leaf", "icon-sm")} Đọc, hiểu, và thấy</div>
        <h1 id="heroTitle">Cảm xúc đến rồi đi. Suy nghĩ đến rồi đi. Cái biết chúng vẫn ở đây.</h1>
        <p class="lead">Một nơi nhỏ, yên tĩnh để tập nhìn lại: đâu là tâm mình, và đâu chỉ là những thứ đi ngang qua tâm.</p>
        <div class="btn-row">
          <a class="btn" href="${next ? "#doc-" + next.id : "#thuc-hanh"}">
            ${next ? (read.length ? "Đọc tiếp bài " + next.id : "Bắt đầu bài đầu tiên") : "Sang phần thực hành"} ${icon("arrowRight")}
          </a>
          <a class="btn btn-secondary" href="#bau-troi">${icon("cloud")} Thử “Bầu trời”</a>
        </div>
      </section>

      <div class="journeys">${JOURNEYS.map(journeyBand).join("")}</div>

      <section class="checkin" aria-labelledby="checkinTitle">
        <h2 id="checkinTitle">Lúc này bạn thấy thế nào?</h2>
        <div class="grid grid-3">
          <button class="card" data-mood="ok">
            <div class="icon-tile green">${icon("sun")}</div>
            <div><div class="card-title">Tạm ổn</div><p class="muted">Muốn đọc và hiểu thêm.</p></div>
          </button>
          <button class="card" data-mood="heavy">
            <div class="icon-tile">${icon("rain")}</div>
            <div><div class="card-title">Nặng nề</div><p class="muted">Cần một bài ngắn để trở về thân.</p></div>
          </button>
          <button class="card" data-mood="danger">
            <div class="icon-tile red">${icon("lifebuoy")}</div>
            <div><div class="card-title">Rất tệ</div><p class="muted">Thấy không an toàn, cần người giúp.</p></div>
          </button>
        </div>
      </section>

      <section class="section" aria-labelledby="journeyTitle">
        <div class="section-head">
          <h2 id="journeyTitle">Hành trình của bạn</h2>
          <a href="#doc">Xem tất cả bài</a>
        </div>
        <div class="grid grid-2">
          <div class="card">
            <div class="card-title">Đọc hiểu</div>
            <p class="muted">${read.length}/${total} bài đã hiểu</p>
            <div class="progress" role="progressbar" aria-label="Tiến độ đọc" aria-valuemin="0" aria-valuemax="${total}" aria-valuenow="${read.length}">
              <span style="width:${(read.length / total) * 100}%"></span>
            </div>
          </div>
          <div class="card">
            <div class="card-title">Đã thấy đến và đi</div>
            <p class="muted" style="margin:0"><span class="stat-num" style="display:inline;font-size:1.6rem;color:var(--color-accent)">${goneCount}</span>
            &nbsp;cảm xúc, suy nghĩ, cảm giác đã đến rồi đi.</p>
          </div>
        </div>
      </section>

      <section class="section" aria-label="Lời nhắc hôm nay">
        <div class="eyebrow">Lời nhắc hôm nay</div>
        <blockquote class="quote">${esc(daily)}</blockquote>
      </section>
    `);

    $$("[data-mood]").forEach((b) => b.addEventListener("click", () => {
      const m = b.dataset.mood;
      if (m === "ok") location.hash = next ? "#doc-" + next.id : "#doc";
      else if (m === "heavy") location.hash = "#neo";
      else openHelp();
    }));
  }

  // ---------- Đọc hiểu ----------
  function viewLessons() {
    const read = store.get("read", []);
    const total = C.lessons.length;
    render(`
      <div class="eyebrow">${icon("book", "icon-sm")} Đọc hiểu</div>
      <h1>${C.lessons.length} bài, đọc chậm theo thứ tự</h1>
      <p class="lead" style="margin-top:12px">Mỗi bài có một việc nhỏ để thử, và vài câu hỏi để tự kiểm tra xem mình đã hiểu chưa.</p>
      <div class="progress" style="margin-top:24px" role="progressbar" aria-label="Tiến độ đọc" aria-valuemin="0" aria-valuemax="${total}" aria-valuenow="${read.length}">
        <span style="width:${(read.length / total) * 100}%"></span>
      </div>
      <p class="muted" style="margin-top:8px;font-size:.9rem">Đã hiểu ${read.length}/${total} bài</p>
      <ol class="lesson-list">
        ${C.lessons.map((l) => {
          const done = read.includes(l.id);
          return `<li><a class="card lesson-item" href="#doc-${l.id}">
            <span class="lesson-num ${done ? "done" : ""}" aria-hidden="true">${done ? icon("check") : l.id}</span>
            <span>
              <span class="card-title" style="display:block">${esc(l.title)}</span>
              <span class="muted">${esc(l.summary)}</span>
              <span class="card-meta">
                <span class="pill">${icon("clock", "icon-sm")} ${readMinutes(l)} phút</span>
                ${done ? `<span class="pill done">${icon("check", "icon-sm")} Đã hiểu</span>` : ""}
              </span>
            </span>
            <span class="chev">${icon("chevron")}</span>
          </a></li>`;
        }).join("")}
      </ol>`);
  }

  function viewLesson(id) {
    const idx = C.lessons.findIndex((l) => l.id === id);
    if (idx < 0) return viewLessons();
    const l = C.lessons[idx];
    const prev = C.lessons[idx - 1], next = C.lessons[idx + 1];
    const alreadyRead = store.get("read", []).includes(l.id);

    render(`
      <div class="reading-progress" aria-hidden="true"><span id="readBar"></span></div>
      <a class="back-link" href="#doc">${icon("arrowLeft", "icon-sm")} Tất cả bài</a>
      <article class="article">
        <div class="eyebrow">Bài ${l.id}/${C.lessons.length} · ${readMinutes(l)} phút đọc</div>
        <h1>${esc(l.title)}</h1>
        <p class="summary">${esc(l.summary)}</p>
        ${l.body.map((p) => `<p>${p}</p>`).join("")}
        ${l.examples ? `
          <h2 class="article-sub">Vài ví dụ trong đời thường</h2>
          <ol class="examples">
            ${l.examples.map((e, i) => `
              <li class="example">
                <span class="example-num" aria-hidden="true">${i + 1}</span>
                <div><h3>${esc(e.title)}</h3><p>${e.text}</p></div>
              </li>`).join("")}
          </ol>` : ""}
        ${l.reframes ? `
          <h2 class="article-sub">Thử đổi cách nói</h2>
          <p>Cách ta nói với chính mình định hình cách ta thấy. Mỗi câu bên trái gộp mình với cảm xúc; câu bên phải để cảm xúc là thứ được biết.</p>
          <div class="reframes" role="list">
            ${l.reframes.map(([a, b]) => `
              <div class="reframe" role="listitem">
                <span class="reframe-from"><span class="visually-hidden">Thay vì: </span>${esc(a)}</span>
                <span class="reframe-arrow" aria-hidden="true">${icon("arrowRight", "icon-sm")}</span>
                <span class="reframe-to"><span class="visually-hidden">thử nói: </span>${esc(b)}</span>
              </div>`).join("")}
          </div>` : ""}
        <aside class="callout" aria-label="Thử ngay">
          ${icon("leaf")}
          <div><div class="callout-title">Thử ngay</div><p>${esc(l.tryNow)}</p></div>
        </aside>
      </article>

      <section aria-labelledby="quizTitle">
        <h2 id="quizTitle">Kiểm tra hiểu bài</h2>
        <p class="muted" style="margin-top:6px">Không có điểm số. Chọn sai thì đọc lại một chút rồi thử tiếp.</p>
        <div class="quiz">
          ${l.quiz.map((q, qi) => `
            <fieldset data-q="${qi}">
              <legend>${qi + 1}. ${esc(q.q)}</legend>
              ${q.options.map((o, oi) => `
                <button type="button" class="opt" data-o="${oi}">
                  <span class="mark" aria-hidden="true"></span><span>${esc(o)}</span>
                </button>`).join("")}
              <p class="feedback" role="status" aria-live="polite"></p>
            </fieldset>`).join("")}
        </div>
        <div id="doneBanner" class="done-banner" ${alreadyRead ? "" : "hidden"}>
          ${icon("check")} Bạn đã hiểu bài này.
        </div>
      </section>

      <nav class="pager" aria-label="Chuyển bài">
        ${prev ? `<a class="btn btn-secondary" href="#doc-${prev.id}">${icon("arrowLeft")} Bài trước</a>` : "<span></span>"}
        ${next ? `<a class="btn" href="#doc-${next.id}">Bài tiếp ${icon("arrowRight")}</a>`
               : `<a class="btn" href="#thuc-hanh">Sang thực hành ${icon("arrowRight")}</a>`}
      </nav>`, { reading: true });

    // Thanh tiến độ đọc
    const bar = $("#readBar");
    const onScroll = () => {
      const max = document.documentElement.scrollHeight - innerHeight;
      bar.style.width = (max > 0 ? Math.min(1, scrollY / max) * 100 : 100) + "%";
    };
    addEventListener("scroll", onScroll, { passive: true });
    onLeave(() => removeEventListener("scroll", onScroll));
    onScroll();

    const solved = new Set();
    $$("[data-q]").forEach((box) => {
      const q = l.quiz[+box.dataset.q];
      const fb = $(".feedback", box);
      $$(".opt", box).forEach((btn) => btn.addEventListener("click", () => {
        const chosen = +btn.dataset.o;
        if (chosen === q.answer) {
          btn.classList.add("right");
          $(".mark", btn).innerHTML = icon("check", "icon-sm");
          $$(".opt", box).forEach((b) => (b.disabled = true));
          fb.className = "feedback ok";
          fb.textContent = "Đúng rồi. " + q.explain;
          solved.add(box.dataset.q);
          if (solved.size === l.quiz.length) markRead(l.id);
        } else {
          btn.classList.add("wrong");
          $(".mark", btn).innerHTML = icon("x", "icon-sm");
          btn.disabled = true;
          fb.className = "feedback no";
          fb.textContent = "Chưa đúng. Đọc lại đoạn trên một chút rồi chọn lại nhé.";
        }
      }));
    });
  }

  function markRead(id) {
    const read = store.get("read", []);
    if (!read.includes(id)) { read.push(id); store.set("read", read); }
    $("#doneBanner").hidden = false;
  }

  // ---------- Thực hành ----------
  function viewPracticeHub() {
    const items = [
      { href: "#bau-troi", icon: "cloud", tone: "", title: "Bầu trời", time: "Tùy ý",
        text: "Bấm vào thứ đang xuất hiện. Nhìn nó trôi qua như mây. Bầu trời vẫn còn đó." },
      { href: "#sau-cua", icon: "doors", tone: "", title: "Sáu cửa", time: "Khoảng 5 phút",
        text: "Đi lần lượt qua mắt, tai, mũi, lưỡi, thân, ý. Thấy mọi thứ đến rồi đi." },
      { href: "#neo", icon: "anchor", tone: "green", title: "Neo vào thân", time: "2–3 phút",
        text: "Dành cho lúc quá nặng nề. Đưa sự chú ý về với thân và xung quanh." },
      { href: "#tram-1-phut", icon: "train", tone: "", title: "Trạm 1 phút", time: "1 phút",
        text: "Khi đầu óc chạy không ngừng, kể cả nửa đêm. Thấy tàu, không lên tàu, trở về trạm." },
      { href: "#hen-gio-lo", icon: "box", tone: "green", title: "Hẹn giờ cho nỗi lo", time: "Mỗi ngày",
        text: "Cất nỗi lo vào hộp, hẹn 15 phút trong ngày để lo. Nhiều nỗi lo sẽ tự đi trước giờ hẹn." }
    ];
    render(`
      <div class="eyebrow">${icon("cloud", "icon-sm")} Thực hành</div>
      <h1>Ngắn mà nhiều lần</h1>
      <p class="lead" style="margin-top:12px">Mỗi lần nhớ ra “à, đang biết” là một lần thực hành. Không cần làm lâu, chỉ cần làm thật.</p>
      <div class="grid grid-3" style="margin-top:32px">
        ${items.map((it) => `
          <a class="card" href="${it.href}">
            <div class="icon-tile ${it.tone}">${icon(it.icon)}</div>
            <div class="card-title">${it.title}</div>
            <p class="muted" style="margin:0">${it.text}</p>
            <div class="card-meta"><span class="pill">${icon("clock", "icon-sm")} ${it.time}</span></div>
          </a>`).join("")}
      </div>`);
  }

  function viewSky() {
    const totals = store.get("sky", { came: 0 });
    let came = 0, gone = 0;

    render(`
      <a class="back-link" href="#thuc-hanh">${icon("arrowLeft", "icon-sm")} Thực hành</a>
      <h1>Bầu trời</h1>
      <p class="lead" style="margin-top:12px">Ngồi yên. Khi để ý thấy điều gì xuất hiện, bấm vào tên của nó, rồi nhìn nó trôi đi. Không cần giữ, không cần đẩy.</p>

      <div class="sky" id="sky" style="margin-top:24px">
        <p class="sky-hint" id="skyHint">Mây đến rồi đi.<br>Bầu trời không đi đâu cả.</p>
      </div>

      <div class="stats" aria-live="polite">
        <div class="card stat"><span class="stat-num" id="cCame">0</span><span class="stat-label">đã đến</span></div>
        <div class="card stat green"><span class="stat-num" id="cGone">0</span><span class="stat-label">đã đi</span></div>
        <div class="card stat"><span class="stat-num">1</span><span class="stat-label">cái biết, vẫn ở đây</span></div>
      </div>

      ${C.skyLabels.map((g) => `
        <div class="chip-group" role="group" aria-label="${esc(g.group)}">
          <div class="chip-group-label">${esc(g.group)}</div>
          <div class="chips">${g.items.map((i) => `<button type="button" class="chip" data-label="${esc(i)}">${esc(i)}</button>`).join("")}</div>
        </div>`).join("")}

      <form id="skyForm" class="inline-form">
        <label for="skyCustom" class="visually-hidden">Tự gõ điều đang xuất hiện</label>
        <input id="skyCustom" type="text" placeholder="Hoặc tự gõ, vd: ý nghĩ “mình vô dụng”" maxlength="60" autocomplete="off">
        <button class="btn" type="submit">Để nó trôi</button>
      </form>
      <p class="muted" style="margin-top:24px">Từ trước tới nay, bạn đã thấy <b id="cTotal">${totals.came}</b> thứ đến và đi.</p>`);

    const sky = $("#sky");
    const hint = $("#skyHint");

    function release(label) {
      came++; totals.came++; store.set("sky", totals);
      $("#cCame").textContent = came;
      $("#cTotal").textContent = totals.came;
      hint.style.opacity = "0.25";

      const cloud = document.createElement("div");
      cloud.className = "cloud";
      cloud.setAttribute("aria-hidden", "true");
      cloud.textContent = label;
      const h = sky.clientHeight;
      cloud.style.top = (16 + Math.random() * Math.max(40, h - 90)) + "px";
      cloud.style.setProperty("--dur", (8 + Math.random() * 4).toFixed(1) + "s");
      cloud.style.setProperty("--dist", (sky.clientWidth + 40) + "px");
      cloud.addEventListener("animationend", () => {
        cloud.remove();
        gone++;
        const el = $("#cGone");
        if (el) el.textContent = gone;
        if (gone === came) hint.style.opacity = "1";
      });
      sky.appendChild(cloud);
    }

    $$("[data-label]").forEach((b) => b.addEventListener("click", () => release(b.dataset.label)));
    $("#skyForm").addEventListener("submit", (e) => {
      e.preventDefault();
      const input = $("#skyCustom");
      const v = input.value.trim();
      if (v) { release(v); input.value = ""; }
    });
  }

  function timedSession(cfg) {
    const steps = cfg.steps;
    const STEP_SECONDS = cfg.seconds;
    let i = -1, left = 0, timer = null, paused = false;

    render(`
      <a class="back-link" href="#thuc-hanh">${icon("arrowLeft", "icon-sm")} Thực hành</a>
      <div class="card session" id="door" aria-live="polite"></div>`);
    const box = $("#door");

    function intro() {
      box.innerHTML = `
        <div class="breath" aria-hidden="true">${icon(cfg.icon, "icon-lg")}</div>
        <h1 class="session-title">${esc(cfg.title)}</h1>
        <p class="session-text">${esc(cfg.intro)}</p>
        <div class="btn-row"><button class="btn" id="start">${icon("play")} Bắt đầu</button></div>`;
      $("#start").addEventListener("click", () => go(0));
    }

    function tick() {
      if (paused) return;
      left--;
      const bar = $("#bar"), t = $("#timeLeft");
      if (bar) bar.style.width = ((STEP_SECONDS - left) / STEP_SECONDS * 100) + "%";
      if (t) t.textContent = `còn ${left} giây`;
      if (left <= 0) go(i + 1);
    }

    function go(n) {
      clearInterval(timer);
      i = n; paused = false;
      if (i >= steps.length) {
        box.innerHTML = `
          <div class="breath" aria-hidden="true">${icon("check", "icon-lg")}</div>
          <h2 class="session-title">Xong rồi</h2>
          <p class="session-text">${esc(cfg.finishText)}</p>
          <div class="btn-row">
            <button class="btn btn-secondary" id="again">Làm lại</button>
            ${cfg.finishLinks.map((l) => `<a class="btn" href="${l.href}">${esc(l.label)} ${icon("arrowRight")}</a>`).join("")}
          </div>`;
        $("#again").addEventListener("click", () => go(0));
        $("#again").focus();
        return;
      }
      const st = steps[i];
      left = STEP_SECONDS;
      box.innerHTML = `
        <div class="dots" aria-hidden="true">${steps.map((_, k) => `<span class="${k === i ? "on" : k < i ? "past" : ""}"></span>`).join("")}</div>
        <div class="breath" id="breath" aria-hidden="true"></div>
        <div class="session-step">${esc(cfg.unit)} ${i + 1}/${steps.length}</div>
        <h2 class="session-title">${esc(st.door)}</h2>
        <p class="session-text">${esc(st.text)}</p>
        <div class="progress" role="progressbar" aria-label="Thời gian ở bước này" aria-valuemin="0" aria-valuemax="100"><span id="bar" style="width:0"></span></div>
        <div class="time-left" id="timeLeft">còn ${left} giây</div>
        <div class="btn-row">
          <button class="btn btn-ghost" id="pause">${icon("pause")} Tạm dừng</button>
          <button class="btn btn-secondary" id="skip">${esc(cfg.nextLabel)} ${icon("arrowRight")}</button>
        </div>`;
      $("#skip").addEventListener("click", () => go(i + 1));
      $("#pause").addEventListener("click", (e) => {
        paused = !paused;
        $("#breath").classList.toggle("paused", paused);
        e.currentTarget.innerHTML = paused ? `${icon("play")} Tiếp tục` : `${icon("pause")} Tạm dừng`;
      });
      timer = setInterval(tick, 1000);
    }

    intro();
    onLeave(() => clearInterval(timer));
  }

  function viewSixDoors() {
    timedSession({
      title: "Sáu cửa", icon: "doors", unit: "Cửa", nextLabel: "Sang cửa tiếp",
      steps: C.sixDoors, seconds: 40,
      intro: "Ngồi hoặc nằm thoải mái. Bạn sẽ đi qua từng cửa giác quan, mỗi cửa khoảng 40 giây. Không có đúng hay sai. Chỉ cần biết.",
      finishText: "Mọi thứ qua sáu cửa đều đã đến và đi. Việc biết thì vẫn ở đây, ngay lúc này.",
      finishLinks: [{ href: "#nhat-ky", label: "Ghi vào nhật ký" }]
    });
  }

  function viewOneMinute() {
    timedSession({
      title: "Trạm 1 phút", icon: "train", unit: "Bước", nextLabel: "Bước tiếp",
      steps: C.oneMinute, seconds: 15,
      intro: "Dùng ngay lúc đầu óc đang chạy, kể cả khi nằm không ngủ được. Bốn bước, mỗi bước 15 giây. Bạn không cần dừng suy nghĩ, chỉ cần trở về trạm.",
      finishText: "Bạn vừa trở về trạm. Tàu có thể còn chạy, nhưng bạn không còn ở trên tàu. Làm lại bất cứ khi nào cần, bao nhiêu lần cũng được.",
      finishLinks: [{ href: "#hen-gio-lo", label: "Cất nỗi lo vào hộp" }]
    });
  }

  // ---------- Hẹn giờ cho nỗi lo ----------
  function viewWorry() {
    const W = C.worry;
    const settings = store.get("worrySettings", { time: "17:00", minutes: 15 });
    const items = store.get("worries", []);
    let reviewEarly = false;

    const windowInfo = () => {
      const now = new Date();
      const [hh, mm] = settings.time.split(":").map(Number);
      const start = new Date(now); start.setHours(hh, mm, 0, 0);
      const end = new Date(start.getTime() + settings.minutes * 60000);
      if (now >= start && now < end) return { inWindow: true, minsLeft: Math.ceil((end - now) / 60000) };
      const next = now < start ? start : new Date(start.getTime() + 86400000);
      return { inWindow: false, next, untilMs: next - now };
    };

    const save = () => store.set("worries", items);

    function draw() {
      const w = windowInfo();
      const review = w.inWindow || reviewEarly;
      const waiting = items.filter((x) => x.status === "waiting");
      const done = items.filter((x) => x.status !== "waiting");
      const goneCount = done.filter((x) => x.status === "gone").length;

      const waitingHtml = (x) => `
        <li class="card entry" data-id="${x.id}">
          <span class="entry-dot" aria-hidden="true"></span>
          <div class="entry-body">
            <div class="entry-text">${esc(x.text)}</div>
            <div class="entry-when">Cất vào lúc ${fmtTime(x.at)}</div>
            ${review ? `
              <div class="btn-row" style="margin-top:12px">
                <button class="btn btn-secondary" data-gone="${x.id}">${icon("check")} Đã tự đi</button>
                <button class="btn btn-ghost" data-still="${x.id}">Vẫn còn quan trọng</button>
              </div>
              <form class="inline-form w-action" data-actform="${x.id}" hidden style="margin-top:12px">
                <label class="visually-hidden" for="act-${x.id}">Một việc làm được</label>
                <input id="act-${x.id}" type="text" maxlength="120" placeholder="Một việc nhỏ làm được, vd: tối nay gọi cho chị" autocomplete="off">
                <button class="btn" type="submit">Lưu việc này</button>
              </form>` : ""}
          </div>
        </li>`;

      const doneHtml = (x) => `
        <li class="card entry gone">
          <span class="entry-dot" aria-hidden="true"></span>
          <div class="entry-body">
            <div class="entry-text">${esc(x.text)}</div>
            ${x.status === "action"
              ? `<div class="w-act">${icon("ticket", "icon-sm")} Việc làm được: ${esc(x.action)}</div>`
              : `<div class="entry-when">Đã tự đi trước giờ hẹn</div>`}
          </div>
          <button class="icon-btn" data-del="${x.id}" aria-label="Xóa mục này">${icon("trash")}</button>
        </li>`;

      render(`
        <a class="back-link" href="#thuc-hanh">${icon("arrowLeft", "icon-sm")} Thực hành</a>
        <div class="eyebrow">${icon("box", "icon-sm")} Hẹn giờ cho nỗi lo</div>
        <h1>Cất nỗi lo vào hộp, hẹn giờ để lo</h1>
        <p class="lead" style="margin-top:12px">${esc(W.intro)}</p>

        <div class="card w-status ${w.inWindow ? "open" : ""}" style="margin-top:24px">
          <div class="w-status-main" id="wStatus">
            ${w.inWindow
              ? `<b>Đang là giờ lo của bạn.</b> Còn ${w.minsLeft} phút. Mở hộp ra, xem từng nỗi lo một.`
              : `Giờ lo tiếp theo: <b>${settings.time}</b>, còn ${fmtDuration(w.untilMs)}.`}
          </div>
          <div class="w-settings">
            <label for="wTime">Giờ hẹn mỗi ngày</label>
            <input id="wTime" type="time" value="${settings.time}">
            <label for="wMin">Kéo dài</label>
            <select id="wMin">${[10, 15, 20, 30].map((m) => `<option value="${m}" ${m === settings.minutes ? "selected" : ""}>${m} phút</option>`).join("")}</select>
          </div>
          <p class="muted" style="margin:8px 0 0;font-size:.88rem">Ứng dụng chưa tự nhắc được. Hãy đặt báo thức trên điện thoại cho giờ hẹn này.</p>
        </div>

        <form class="card" id="wForm" style="margin-top:16px">
          <label class="field-label" for="wText">Nỗi lo vừa đến</label>
          <div class="inline-form">
            <input id="wText" type="text" maxlength="140" placeholder="vd: lỡ mai sếp không hài lòng" autocomplete="off">
            <button class="btn" type="submit">${icon("box")} Cất vào hộp</button>
          </div>
          <p class="field-help" id="wSaved" role="status"></p>
        </form>

        <section class="section">
          <div class="section-head">
            <h2>Trong hộp (${waiting.length})</h2>
            ${!review && waiting.length ? `<button class="btn btn-ghost" id="wEarly">Mở hộp sớm</button>` : ""}
          </div>
          ${review && !w.inWindow ? `<p class="muted">Bạn đang mở hộp sớm. Tốt nhất là chờ tới giờ hẹn, nhưng bạn tự quyết.</p>` : ""}
          ${waiting.length ? `<ul class="entries">${waiting.slice().reverse().map(waitingHtml).join("")}</ul>`
            : `<p class="muted">Hộp đang trống.</p>`}
        </section>

        ${done.length ? `
          <section class="section">
            <h2>Đã xem lại</h2>
            <p class="muted" style="margin:6px 0 16px">${goneCount} nỗi lo đã tự đi trước giờ hẹn. ${done.length - goneCount} nỗi lo đã thành một việc làm được.</p>
            <ul class="entries">${done.slice().reverse().map(doneHtml).join("")}</ul>
          </section>` : ""}

        <details class="card w-how" style="margin-top:32px">
          <summary>Cách dùng</summary>
          <ol>${W.how.map((h) => `<li>${esc(h)}</li>`).join("")}</ol>
        </details>`);

      $("#wTime").addEventListener("change", (e) => { if (e.target.value) { settings.time = e.target.value; store.set("worrySettings", settings); draw(); } });
      $("#wMin").addEventListener("change", (e) => { settings.minutes = +e.target.value; store.set("worrySettings", settings); draw(); });
      $("#wForm").addEventListener("submit", (e) => {
        e.preventDefault();
        const v = $("#wText").value.trim();
        if (!v) { $("#wText").focus(); return; }
        items.push({ id: Date.now().toString(36), text: v, at: Date.now(), status: "waiting" });
        save();
        draw();
        const info = windowInfo();
        $("#wSaved").textContent = info.inWindow
          ? "Đã cất vào hộp. Đang là giờ lo, bạn có thể xem nó ngay bên dưới."
          : `Đã cất vào hộp. Hẹn gặp lại lúc ${settings.time}. Giờ quay về việc đang làm nhé.`;
        $("#wText").focus();
      });
      if ($("#wEarly")) $("#wEarly").addEventListener("click", () => { reviewEarly = true; draw(); });
      $$("[data-gone]").forEach((b) => b.addEventListener("click", () => {
        const x = items.find((y) => y.id === b.dataset.gone);
        if (x) { x.status = "gone"; x.closedAt = Date.now(); save(); draw(); }
      }));
      $$("[data-still]").forEach((b) => b.addEventListener("click", () => {
        const f = $(`[data-actform="${b.dataset.still}"]`);
        f.hidden = false; f.querySelector("input").focus();
      }));
      $$("[data-actform]").forEach((f) => f.addEventListener("submit", (e) => {
        e.preventDefault();
        const v = f.querySelector("input").value.trim();
        if (!v) { f.querySelector("input").focus(); return; }
        const x = items.find((y) => y.id === f.dataset.actform);
        if (x) { x.status = "action"; x.action = v; x.closedAt = Date.now(); save(); draw(); }
      }));
      $$("[data-del]").forEach((b) => b.addEventListener("click", () => {
        if (b.dataset.armed !== "1") {
          b.dataset.armed = "1"; b.classList.add("armed");
          b.setAttribute("aria-label", "Bấm lần nữa để xóa");
          b.innerHTML = `<span style="font-size:.8rem;font-weight:700">Xóa?</span>`;
          return;
        }
        const k = items.findIndex((y) => y.id === b.dataset.del);
        if (k >= 0) { items.splice(k, 1); save(); draw(); }
      }));
    }

    let lastIn = windowInfo().inWindow;
    const t = setInterval(() => {
      const w = windowInfo();
      if (w.inWindow !== lastIn) { lastIn = w.inWindow; if (!document.activeElement || document.activeElement.tagName !== "INPUT") draw(); return; }
      const el = $("#wStatus");
      if (el) el.innerHTML = w.inWindow
        ? `<b>Đang là giờ lo của bạn.</b> Còn ${w.minsLeft} phút. Mở hộp ra, xem từng nỗi lo một.`
        : `Giờ lo tiếp theo: <b>${settings.time}</b>, còn ${fmtDuration(w.untilMs)}.`;
    }, 30000);
    onLeave(() => clearInterval(t));
    draw();
  }

  function viewGrounding() {
    const steps = C.grounding;
    let i = 0;
    render(`
      <a class="back-link" href="#thuc-hanh">${icon("arrowLeft", "icon-sm")} Thực hành</a>
      <div class="card session" aria-live="polite">
        <div class="dots" id="gDots" aria-hidden="true"></div>
        <div class="breath" aria-hidden="true">${icon("anchor", "icon-lg")}</div>
        <div class="session-step" id="gCount"></div>
        <h1 class="session-title" style="font-size:1.6rem">Neo vào thân</h1>
        <p class="session-text" id="gText"></p>
        <div class="btn-row">
          <button class="btn btn-ghost" id="gBack">${icon("arrowLeft")} Bước trước</button>
          <button class="btn" id="gNext"></button>
        </div>
      </div>
      <p class="muted" style="text-align:center;margin-top:24px">Đi từng bước, chậm thôi. Nếu bạn thấy không an toàn, bấm <b>Cần giúp ngay</b> ở trên cùng.</p>`);

    const draw = () => {
      $("#gDots").innerHTML = steps.map((_, k) => `<span class="${k === i ? "on" : k < i ? "past" : ""}"></span>`).join("");
      $("#gCount").textContent = `Bước ${i + 1}/${steps.length}`;
      $("#gText").textContent = steps[i];
      $("#gBack").disabled = i === 0;
      $("#gNext").innerHTML = i < steps.length - 1 ? `Xong, bước tiếp ${icon("arrowRight")}` : `Làm lại từ đầu`;
    };
    $("#gNext").addEventListener("click", () => { i = (i + 1) % steps.length; draw(); });
    $("#gBack").addEventListener("click", () => { if (i > 0) { i--; draw(); } });
    draw();
  }

  // ---------- Nhật ký ----------
  const KINDS = [
    { group: "Cảm xúc", items: ["Buồn", "Lo âu", "Giận", "Sợ", "Trống rỗng", "Mệt mỏi", "Tự trách", "Dễ chịu"] },
    { group: "Suy nghĩ, giác quan", items: ["Một suy nghĩ", "Một ký ức", "Cảm giác trong thân", "Âm thanh, hình ảnh"] }
  ];

  function viewJournal() {
    const entries = store.get("journal", []);
    const open = entries.filter((e) => !e.goneAt);
    const closed = entries.filter((e) => e.goneAt);
    const avgStay = closed.length
      ? closed.reduce((s, e) => s + (e.goneAt - e.at), 0) / closed.length : 0;
    let kind = KINDS[0].items[0];

    const entryHtml = (e) => `
      <li class="card entry ${e.goneAt ? "gone" : ""}">
        <span class="entry-dot" aria-hidden="true"></span>
        <div class="entry-body">
          <div class="entry-title">${esc(e.kind)} <span class="pill">mức ${e.level}/10</span></div>
          ${e.text ? `<div class="entry-text">${esc(e.text)}</div>` : ""}
          <div class="entry-when">Đến lúc ${fmtTime(e.at)}${e.goneAt ? ` · đi lúc ${fmtTime(e.goneAt)} · ở lại ${fmtDuration(e.goneAt - e.at)}` : ""}</div>
        </div>
        ${e.goneAt
          ? `<button class="icon-btn" data-del="${e.id}" aria-label="Xóa ghi chép ${esc(e.kind)}">${icon("trash")}</button>`
          : `<button class="btn btn-secondary" data-gone="${e.id}">${icon("check")} Nó đã đi</button>`}
      </li>`;

    render(`
      <div class="eyebrow">${icon("journal", "icon-sm")} Nhật ký quan sát</div>
      <h1>Ghi lại cái đến, rồi thấy nó đi</h1>
      <p class="lead" style="margin-top:12px">Khi một cảm xúc hay suy nghĩ đến, ghi nó lại. Lúc thấy nó đã đi, quay lại bấm <b>“Nó đã đi”</b>. Dần dần bạn sẽ có bằng chứng của riêng mình.</p>

      ${closed.length ? `
      <div class="stats" style="margin-top:24px">
        <div class="card stat green"><span class="stat-num">${closed.length}</span><span class="stat-label">đã đến và đã đi</span></div>
        <div class="card stat"><span class="stat-num">${open.length}</span><span class="stat-label">đang có mặt</span></div>
        <div class="card stat"><span class="stat-num" style="font-size:1.2rem;padding:8px 0">${fmtDuration(avgStay)}</span><span class="stat-label">ở lại trung bình</span></div>
      </div>` : ""}

      <form class="card" id="jForm" style="margin-top:24px" novalidate>
        <div class="field">
          <span class="field-label" id="kindLabel">Cái gì vừa đến?</span>
          ${KINDS.map((g) => `
            <div class="chip-group" role="group" aria-label="${esc(g.group)}">
              <div class="chip-group-label">${esc(g.group)}</div>
              <div class="chips">${g.items.map((k) => `<button type="button" class="chip" data-kind="${esc(k)}" aria-pressed="${k === kind}">${esc(k)}</button>`).join("")}</div>
            </div>`).join("")}
        </div>
        <div class="field">
          <label class="field-label" for="jText">Mô tả ngắn <span class="muted" style="font-weight:500">(không bắt buộc)</span></label>
          <input id="jText" type="text" maxlength="140" placeholder="vd: ý nghĩ “mình chẳng làm được gì”" autocomplete="off">
        </div>
        <div class="field">
          <label class="field-label" for="jLevel">Mạnh cỡ nào?</label>
          <div class="range-row">
            <input id="jLevel" type="range" min="1" max="10" value="5" aria-describedby="jLevelVal">
            <output class="range-value" id="jLevelVal" for="jLevel">5/10</output>
          </div>
          <div class="range-scale" aria-hidden="true"><span>nhẹ</span><span>rất mạnh</span></div>
        </div>
        <button class="btn" type="submit">${icon("check")} Ghi nhận: nó đang ở đây</button>
      </form>

      ${open.length ? `<section class="section"><h2 style="margin-bottom:16px">Đang có mặt</h2><ul class="entries">${open.slice().reverse().map(entryHtml).join("")}</ul></section>` : ""}
      ${closed.length ? `
        <section class="section">
          <h2>Đã đến và đã đi</h2>
          <p class="muted" style="margin:6px 0 16px">Có lúc tưởng như chúng sẽ ở mãi. Nhưng tất cả đều đã đi.</p>
          <ul class="entries">${closed.slice().reverse().map(entryHtml).join("")}</ul>
        </section>` : ""}
      ${!entries.length ? `<div class="empty">${icon("leaf", "icon-lg")}<p style="margin-top:12px">Chưa có ghi chép nào. Bắt đầu với điều đang có mặt ngay lúc này.</p></div>` : ""}`);

    $$("[data-kind]").forEach((b) => b.addEventListener("click", () => {
      kind = b.dataset.kind;
      $$("[data-kind]").forEach((x) => x.setAttribute("aria-pressed", String(x === b)));
    }));

    const level = $("#jLevel");
    level.addEventListener("input", () => ($("#jLevelVal").textContent = level.value + "/10"));

    $("#jForm").addEventListener("submit", (e) => {
      e.preventDefault();
      entries.push({
        id: Date.now().toString(36),
        kind,
        text: $("#jText").value.trim(),
        level: +level.value,
        at: Date.now(),
        goneAt: null
      });
      store.set("journal", entries);
      viewJournal();
      if (+level.value >= 9) openHelp();
    });

    $$("[data-gone]").forEach((b) => b.addEventListener("click", () => {
      const e = entries.find((x) => x.id === b.dataset.gone);
      if (e) { e.goneAt = Date.now(); store.set("journal", entries); viewJournal(); }
    }));
    $$("[data-del]").forEach((b) => b.addEventListener("click", () => {
      if (b.dataset.armed !== "1") {
        b.dataset.armed = "1";
        b.classList.add("armed");
        b.setAttribute("aria-label", "Bấm lần nữa để xóa");
        b.innerHTML = `<span style="font-size:.8rem;font-weight:700">Xóa?</span>`;
        setTimeout(() => { if (b.isConnected && b.dataset.armed === "1") viewJournal(); }, 4000);
        return;
      }
      store.set("journal", entries.filter((x) => x.id !== b.dataset.del));
      viewJournal();
    }));
  }

  // ---------- Hành trình: chỉ thẳng cái biết ----------
  const SPEEDS = [
    { key: "slow", label: "Rất chậm", ms: 480 },
    { key: "mid", label: "Chậm", ms: 340 },
    { key: "fast", label: "Vừa", ms: 210 }
  ];

  const rateHtml = (R, id, value) => `
    <div class="j-rate">
      <label class="field-label" for="${id}">${esc(R.question)}</label>
      <div class="range-row">
        <input id="${id}" type="range" min="1" max="10" value="${value}">
        <output class="range-value" id="${id}Val" for="${id}">${value}/10</output>
      </div>
      <div class="range-scale" aria-hidden="true"><span>${esc(R.low)}</span><span>${esc(R.high)}</span></div>
    </div>`;
  const wireRate = (id) => {
    const el = $("#" + id);
    el.addEventListener("input", () => ($("#" + id + "Val").textContent = el.value + "/10"));
    return el;
  };

  function playTrains(rail, labels, rush) {
    if (!rail) return;
    labels.forEach((item, k) => {
      const t = typeof item === "string" ? item : item.text;
      const kind = typeof item === "string" ? "" : item.kind || "";
      const tr = document.createElement("div");
      tr.className = "train" + (rush ? " rush" : "") + (kind ? " " + kind : "");
      const tag = kind === "ticket" ? `<span class="car-tag">${icon("ticket", "icon-sm")} có vé</span>`
        : kind === "loop" ? `<span class="car-tag">${icon("loop", "icon-sm")} chạy vòng</span>` : "";
      tr.innerHTML = `<span class="loco">${icon("train", "icon-sm")}</span><span class="car">${tag}${esc(t)}</span>`;
      tr.style.animationDelay = (k * (rush ? 1.7 : kind ? 4.2 : 0)) + "s";
      tr.addEventListener("animationend", () => tr.remove());
      rail.appendChild(tr);
    });
  }

  function viewJourney(J) {
    const N = J.steps.length;
    let speedKey = store.get("journeySpeed", "mid");
    let i = -1;
    let timers = [];
    let revealed = false;
    let revealAll = () => {};
    let beforeScore = null;

    const clearTimers = () => { timers.forEach(clearTimeout); timers.forEach(clearInterval); timers = []; };
    onLeave(clearTimers);
    document.body.classList.add("immersive");

    render(`<div class="journey" id="journey"></div>`);
    const root = $("#journey");

    const wordsHtml = (text) => text.split("\n").map((line) =>
      `<span class="j-line">${line.split(/\s+/).filter(Boolean).map((w) => `<span class="w">${esc(w)}</span>`).join(" ")}</span>`
    ).join("");

    function intro() {
      i = -1;
      clearTimers();
      root.innerHTML = `
        <div class="j-top">
          <a class="back-link" href="#">${icon("arrowLeft", "icon-sm")} Trang chủ</a>
        </div>
        <div class="j-stage j-intro">
          <div>
            <div class="breath" aria-hidden="true">${icon(J.icon, "icon-lg")}</div>
            <h1 class="j-title">${esc(J.title)}</h1>
            <p class="j-lead">${esc(J.intro)}</p>
            <div class="j-speed" role="group" aria-label="Tốc độ hiện chữ">
              <span class="muted">Tốc độ chữ:</span>
              ${SPEEDS.map((sp) => `<button type="button" class="chip" data-speed="${sp.key}" aria-pressed="${sp.key === speedKey}">${sp.label}</button>`).join("")}
            </div>
            ${J.rate ? rateHtml(J.rate, "jBefore", 5) : ""}
            <ul class="j-tips">
              <li>Bấm vào chữ, hoặc nhấn phím cách, để hiện ngay cả đoạn.</li>
              <li>Mũi tên phải hoặc Enter để đi tiếp, mũi tên trái để quay lại.</li>
            </ul>
            <div class="btn-row" style="justify-content:center">
              <button class="btn" id="jStart">${icon("play")} Bắt đầu</button>
            </div>
          </div>
        </div>`;
      $$("[data-speed]", root).forEach((b) => b.addEventListener("click", () => {
        speedKey = b.dataset.speed;
        store.set("journeySpeed", speedKey);
        $$("[data-speed]", root).forEach((x) => x.setAttribute("aria-pressed", String(x === b)));
      }));
      const before = J.rate ? wireRate("jBefore") : null;
      $("#jStart").addEventListener("click", () => {
        if (before) beforeScore = +before.value;
        go(0);
      });
      $("#jStart").focus({ preventScroll: true });
    }

    function go(n) {
      clearTimers();
      if (n < 0) return intro();
      if (n >= N) return finish();
      i = n;
      revealed = false;
      const st = J.steps[i];
      const mode = st.mode || "read";

      root.innerHTML = `
        <div class="j-top">
          <a class="back-link" href="#">${icon("x", "icon-sm")} Thoát</a>
          <span class="j-count">Chặng ${i + 1}/${N}</span>
        </div>
        <div class="progress j-progress" role="progressbar" aria-label="Tiến độ hành trình" aria-valuemin="0" aria-valuemax="${N}" aria-valuenow="${i + 1}">
          <span style="width:${((i + 1) / N) * 100}%"></span>
        </div>
        <div class="j-stage" id="jStage">
          <div class="j-inner">
            <p class="visually-hidden" aria-live="polite">${esc(st.text.replace(/\n/g, " "))}${st.trains ? " Đoàn tàu đi qua: " + esc(st.trains.map((t) => typeof t === "string" ? t : t.text + (t.kind === "ticket" ? " (tàu có vé)" : t.kind === "loop" ? " (tàu chạy vòng)" : "")).join("; ")) : ""}</p>
            <div class="j-text j-${mode}" id="jText" aria-hidden="true">${wordsHtml(st.text)}</div>
            ${st.trains || st.input ? `<div class="rail" id="jRail" aria-hidden="true"><span class="rail-station">${icon("train", "icon-sm")} Trạm của bạn</span></div>` : ""}
            ${st.input ? `
              <form class="j-form" id="jForm" hidden>
                <label class="visually-hidden" for="jThought">Suy nghĩ đang chạy trong đầu bạn</label>
                <input id="jThought" type="text" maxlength="50" autocomplete="off" placeholder="${esc(st.input.placeholder)}">
                <button class="btn" type="submit">${icon("train")} ${esc(st.input.button)}</button>
              </form>
              <p class="j-sent muted" id="jSent" hidden role="status"></p>` : ""}
            ${st.pause ? `
              <div class="j-pause" id="jPause" hidden>
                <span class="breath breath-sm" aria-hidden="true"></span>
                <span>
                  <span class="j-prompt">${esc(st.pause.prompt)}</span>
                  <span class="j-left" id="jLeft" aria-live="off">Dừng lại ${st.pause.seconds} giây</span>
                </span>
              </div>` : ""}
          </div>
        </div>
        <div class="j-controls">
          <button class="btn btn-ghost" id="jPrev" aria-label="Chặng trước">${icon("arrowLeft")} <span class="j-hide-sm">Chặng trước</span></button>
          <button class="btn" id="jNext">Hiện hết chữ</button>
        </div>`;

      const words = $$(".w", root);
      const nextBtn = $("#jNext");
      const base = reduceMotion.matches ? 0 : SPEEDS.find((sp) => sp.key === speedKey).ms * (mode === "point" ? 1.35 : mode === "still" ? 2.5 : 1);

      const done = () => {
        if (revealed) return;
        revealed = true;
        clearTimers();
        words.forEach((w, k) => {
          w.classList.add("on");
          if (mode === "fade" && k < words.length - 3) w.classList.add("past");
        });
        nextBtn.innerHTML = i === N - 1 ? `Kết thúc ${icon("check")}` : `Tiếp ${icon("arrowRight")}`;
        if (st.trains) playTrains($("#jRail"), st.trains, st.rush);
        const form = $("#jForm");
        if (form) {
          form.hidden = false;
          $("#jThought").focus({ preventScroll: true });
          form.addEventListener("submit", (e) => {
            e.preventDefault();
            const v = $("#jThought").value.trim();
            if (!v) { $("#jThought").focus(); return; }
            playTrains($("#jRail"), [v], false);
            form.hidden = true;
            const sent = $("#jSent");
            sent.hidden = false;
            sent.textContent = "Đoàn tàu của bạn đang rời trạm. Bạn chỉ đứng nhìn.";
            nextBtn.focus({ preventScroll: true });
          });
        }
        const pause = $("#jPause");
        if (pause) {
          pause.hidden = false;
          let left = st.pause.seconds;
          const out = $("#jLeft");
          const t = setInterval(() => {
            left--;
            if (left > 0) out.textContent = `Dừng lại ${left} giây`;
            else { out.textContent = "Khi sẵn sàng, đi tiếp."; clearInterval(t); }
          }, 1000);
          timers.push(t);
        }
      };
      revealAll = done;

      if (!base) done();
      else {
        let at = 400;
        words.forEach((w, k) => {
          timers.push(setTimeout(() => {
            w.classList.add("on");
            if (mode === "fade" && k >= 3) words[k - 3].classList.add("past");
          }, at));
          const word = w.textContent;
          let d = base;
          if (/…$/.test(word)) d *= 3.2;
          else if (/[.?!”]$/.test(word)) d *= 2.4;
          else if (/[,:]$/.test(word)) d *= 1.6;
          if (!w.nextElementSibling) d *= 1.8;
          at += d;
        });
        timers.push(setTimeout(done, at + 500));
      }

      $("#jStage").addEventListener("click", () => { if (!revealed) done(); });
      nextBtn.addEventListener("click", () => (revealed ? go(i + 1) : done()));
      $("#jPrev").addEventListener("click", () => go(i - 1));
      nextBtn.focus({ preventScroll: true });
    }

    function finish() {
      clearTimers();
      const rec = store.get(J.key, { done: 0 });
      rec.done++; rec.last = Date.now();
      store.set(J.key, rec);
      i = N;
      root.innerHTML = `
        <div class="j-top">
          <a class="back-link" href="#">${icon("arrowLeft", "icon-sm")} Trang chủ</a>
        </div>
        <div class="j-stage">
          <div class="j-inner" style="text-align:center">
            <div class="breath" aria-hidden="true">${icon("check", "icon-lg")}</div>
            <h1 class="j-title">Bạn đã đi hết hành trình</h1>
            ${J.rate && beforeScore !== null ? `
              <div class="card j-after" id="jAfterBox">
                ${rateHtml(J.rate, "jAfter", beforeScore)}
                <button class="btn" id="jSaveRate">${icon("check")} Xem thay đổi</button>
              </div>` : ""}
            <p class="j-lead">${esc(J.outro)}</p>
            <div class="btn-row" style="justify-content:center">
              ${(J.links || [
                { href: "#nhat-ky", icon: "journal", label: "Ghi lại điều vừa thấy", primary: true },
                { href: "#neo", icon: "anchor", label: "Neo vào thân" }
              ]).map((l) => `<a class="btn ${l.primary ? "" : "btn-secondary"}" href="${l.href}">${icon(l.icon)} ${esc(l.label)}</a>`).join("")}
              <button class="btn btn-ghost" id="jAgain">Đi lại</button>
            </div>
          </div>
        </div>`;
      $("#jAgain").addEventListener("click", () => intro());
      if ($("#jSaveRate")) {
        const after = wireRate("jAfter");
        $("#jSaveRate").addEventListener("click", () => {
          const a = +after.value, b = beforeScore, d = b - a;
          const r = store.get(J.key, { done: 0 });
          r.ratings = (r.ratings || []).concat([{ before: b, after: a, at: Date.now() }]).slice(-60);
          store.set(J.key, r);
          const avg = r.ratings.length > 1
            ? (r.ratings.reduce((sum, x) => sum + (x.before - x.after), 0) / r.ratings.length).toFixed(1) : null;
          $("#jAfterBox").innerHTML = `
            <div class="j-compare" role="status">
              <div><span class="stat-num">${b}</span><span class="stat-label">trước</span></div>
              <span aria-hidden="true">${icon("arrowRight")}</span>
              <div><span class="stat-num" style="color:var(--color-accent)">${a}</span><span class="stat-label">sau</span></div>
            </div>
            <p style="margin:12px 0 0">${d > 0
              ? `Đầu óc đã lắng xuống ${d} bậc. Bạn vừa tự thấy: đứng ở trạm thì tàu tự đi.`
              : d === 0
                ? "Tàu vẫn đông như lúc đầu. Không sao cả. Việc bạn đã đứng ở trạm suốt hành trình mới là điều quan trọng."
                : "Hôm nay tàu đông hơn. Không sao cả. Hãy thử bài Neo vào thân, hoặc nói chuyện với một người bạn tin."}</p>
            ${avg !== null ? `<p class="muted" style="margin:8px 0 0;font-size:.92rem">Qua ${r.ratings.length} lần đi, trung bình đầu óc lắng xuống ${avg} bậc mỗi lần.</p>` : ""}
            ${a >= 9 ? `<p style="margin:8px 0 0"><button class="btn btn-secondary" id="jHelp">${icon("lifebuoy")} Mở Cần giúp ngay</button></p>` : ""}`;
          if ($("#jHelp")) $("#jHelp").addEventListener("click", openHelp);
        });
      }
    }

    const onKey = (e) => {
      if (e.target.closest && e.target.closest("input, textarea, dialog")) return;
      if (i < 0 || i >= N) return;
      if (e.key === " " && !revealed) { e.preventDefault(); revealAll(); }
      else if (e.key === "ArrowRight" || (e.key === "Enter" && e.target === document.body)) {
        e.preventDefault(); revealed ? go(i + 1) : revealAll();
      }
      else if (e.key === "ArrowLeft") { e.preventDefault(); go(i - 1); }
    };
    document.addEventListener("keydown", onKey);
    onLeave(() => document.removeEventListener("keydown", onKey));

    intro();
  }

  // ---------- Định tuyến ----------
  function route() {
    cleanups.forEach((fn) => fn());
    cleanups = [];
    animateNext = true;
    document.body.classList.remove("immersive");

    const h = decodeURIComponent(location.hash.replace(/^#\/?/, "")).replace(/\//g, "-");
    const practice = ["bau-troi", "sau-cua", "neo", "tram-1-phut", "hen-gio-lo"];
    const section = h.startsWith("doc") ? "doc" : practice.includes(h) ? "thuc-hanh" : JOURNEYS.some((j) => j.id === h) ? "" : h;

    $$("[data-nav]").forEach((a) => {
      if (a.dataset.nav === section) a.setAttribute("aria-current", "page");
      else a.removeAttribute("aria-current");
    });

    if (h === "doc") viewLessons();
    else if (h.startsWith("doc-")) viewLesson(h.slice(4));
    else if (h === "thuc-hanh") viewPracticeHub();
    else if (h === "bau-troi") viewSky();
    else if (h === "sau-cua") viewSixDoors();
    else if (h === "neo") viewGrounding();
    else if (h === "tram-1-phut") viewOneMinute();
    else if (h === "hen-gio-lo") viewWorry();
    else if (h === "nhat-ky") viewJournal();
    else if (JOURNEYS.some((j) => j.id === h)) viewJourney(JOURNEYS.find((j) => j.id === h));
    else viewHome();

    window.scrollTo(0, 0);
    app.focus({ preventScroll: true });
  }

  window.addEventListener("hashchange", route);
  $(".skip-link").addEventListener("click", (e) => { e.preventDefault(); app.focus(); });
  route();
})();

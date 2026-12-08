(function () {
  "use strict";

  const C = window.CONTENT;
  const app = document.getElementById("app");

  // ---------- Lưu trữ trên máy ----------
  const store = {
    get(key, fallback) {
      try { return JSON.parse(localStorage.getItem("thaybiet." + key)) ?? fallback; }
      catch { return fallback; }
    },
    set(key, value) { localStorage.setItem("thaybiet." + key, JSON.stringify(value)); }
  };

  // ---------- Tiện ích ----------
  const esc = (s) => String(s).replace(/[&<>"']/g, (c) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));

  const fmtTime = (ts) => new Date(ts).toLocaleString("vi-VN", {
    hour: "2-digit", minute: "2-digit", day: "2-digit", month: "2-digit"
  });

  const fmtDuration = (ms) => {
    const m = Math.round(ms / 60000);
    if (m < 1) return "chưa tới 1 phút";
    if (m < 60) return m + " phút";
    const h = Math.floor(m / 60);
    if (h < 24) return h + " giờ " + (m % 60 ? (m % 60) + " phút" : "");
    return Math.floor(h / 24) + " ngày " + (h % 24 ? (h % 24) + " giờ" : "");
  };

  // Hẹn giờ của trang hiện tại, dọn sạch khi chuyển trang
  let cleanups = [];
  const onLeave = (fn) => cleanups.push(fn);

  // ---------- Trợ giúp ----------
  const helpDialog = document.getElementById("helpDialog");
  document.getElementById("helpContent").innerHTML =
    `<h2 style="margin-top:0">${C.help.title}</h2>
     <ul>${C.help.lines.map((l) => `<li>${l}</li>`).join("")}</ul>
     <p class="muted">${C.help.note}</p>`;
  const openHelp = () => helpDialog.showModal();
  document.getElementById("helpBtn").addEventListener("click", openHelp);

  // ---------- Trang chủ ----------
  function viewHome() {
    const read = store.get("read", []);
    app.innerHTML = `
      <h1>Cảm xúc đến rồi đi.<br>Suy nghĩ đến rồi đi.<br>Cái biết chúng thì vẫn ở đây.</h1>
      <p class="lead">Thấy Biết là một nơi nhỏ để đọc, hiểu và tập nhìn lại: đâu là tâm mình,
      và đâu chỉ là những thứ đi ngang qua tâm.</p>

      <div class="card">
        <h3>Hôm nay bạn thấy thế nào?</h3>
        <div class="row">
          <button class="btn ghost" data-mood="ok">Tạm ổn, muốn đọc</button>
          <button class="btn ghost" data-mood="heavy">Nặng nề</button>
          <button class="btn ghost" data-mood="danger">Rất tệ, thấy không an toàn</button>
        </div>
      </div>

      <div class="grid">
        <a class="card" href="#/doc">
          <h3>Đọc hiểu</h3>
          <p class="muted">6 bài ngắn. Đã đọc ${read.length}/${C.lessons.length}.</p>
        </a>
        <a class="card" href="#/thuc-hanh">
          <h3>Thực hành</h3>
          <p class="muted">Bầu trời, Sáu cửa, Neo vào thân.</p>
        </a>
        <a class="card" href="#/nhat-ky">
          <h3>Nhật ký quan sát</h3>
          <p class="muted">Ghi lại cái gì đến, và thấy nó đi.</p>
        </a>
      </div>`;

    app.querySelectorAll("[data-mood]").forEach((b) => b.addEventListener("click", () => {
      const m = b.dataset.mood;
      if (m === "ok") location.hash = nextLessonHash();
      else if (m === "heavy") location.hash = "#/thuc-hanh/neo";
      else openHelp();
    }));
  }

  function nextLessonHash() {
    const read = store.get("read", []);
    const next = C.lessons.find((l) => !read.includes(l.id)) || C.lessons[0];
    return "#/doc/" + next.id;
  }

  // ---------- Đọc hiểu ----------
  function viewLessons() {
    const read = store.get("read", []);
    app.innerHTML = `
      <h1>Đọc hiểu</h1>
      <p class="lead">Đọc chậm, theo thứ tự. Mỗi bài có một việc nhỏ để thử, và vài câu hỏi để tự kiểm tra mình đã hiểu chưa.</p>
      ${C.lessons.map((l) => `
        <a class="card" href="#/doc/${l.id}">
          <h3>Bài ${l.id}. ${esc(l.title)} ${read.includes(l.id) ? '<span class="badge">đã đọc</span>' : ""}</h3>
          <p class="muted">${esc(l.summary)}</p>
        </a>`).join("")}`;
  }

  function viewLesson(id) {
    const idx = C.lessons.findIndex((l) => l.id === id);
    if (idx < 0) return viewLessons();
    const l = C.lessons[idx];
    const prev = C.lessons[idx - 1], next = C.lessons[idx + 1];

    app.innerHTML = `
      <p><a href="#/doc">← Tất cả bài</a></p>
      <p class="muted">Bài ${l.id}/${C.lessons.length}</p>
      <h1>${esc(l.title)}</h1>
      ${l.body.map((p) => `<p>${p}</p>`).join("")}
      <div class="try"><b>Thử ngay:</b> ${esc(l.tryNow)}</div>

      <h2>Kiểm tra hiểu bài</h2>
      <div id="quiz">
        ${l.quiz.map((q, qi) => `
          <div class="card" data-q="${qi}">
            <div class="quiz-q">${qi + 1}. ${esc(q.q)}</div>
            ${q.options.map((o, oi) => `<button class="quiz-opt" data-o="${oi}">${esc(o)}</button>`).join("")}
            <div class="quiz-explain" hidden></div>
          </div>`).join("")}
      </div>
      <p id="quizDone" class="muted" hidden>Bạn đã hiểu bài này. Bài được đánh dấu là đã đọc.</p>

      <div class="row">
        ${prev ? `<a class="btn ghost" href="#/doc/${prev.id}">← Bài trước</a>` : ""}
        ${next ? `<a class="btn" href="#/doc/${next.id}">Bài tiếp →</a>`
               : `<a class="btn" href="#/thuc-hanh">Sang phần thực hành →</a>`}
      </div>`;

    const solved = new Set();
    app.querySelectorAll("[data-q]").forEach((box) => {
      const q = l.quiz[+box.dataset.q];
      const explain = box.querySelector(".quiz-explain");
      box.querySelectorAll(".quiz-opt").forEach((btn) => btn.addEventListener("click", () => {
        const chosen = +btn.dataset.o;
        explain.hidden = false;
        if (chosen === q.answer) {
          btn.classList.add("right");
          box.querySelectorAll(".quiz-opt").forEach((b) => (b.disabled = true));
          explain.textContent = "Đúng rồi. " + q.explain;
          solved.add(box.dataset.q);
          if (solved.size === l.quiz.length) markRead(l.id);
        } else {
          btn.classList.add("wrong");
          btn.disabled = true;
          explain.textContent = "Chưa đúng. Đọc lại đoạn trên một chút rồi thử lựa chọn khác nhé.";
        }
      }));
    });
  }

  function markRead(id) {
    const read = store.get("read", []);
    if (!read.includes(id)) { read.push(id); store.set("read", read); }
    document.getElementById("quizDone").hidden = false;
  }

  // ---------- Thực hành ----------
  function viewPracticeHub() {
    app.innerHTML = `
      <h1>Thực hành</h1>
      <p class="lead">Ngắn mà nhiều lần. Mỗi lần nhớ ra “à, đang biết” là một lần thực hành.</p>
      <a class="card" href="#/thuc-hanh/bau-troi">
        <h3>Bầu trời</h3>
        <p class="muted">Bấm vào thứ đang xuất hiện. Nhìn nó trôi qua như mây. Bầu trời vẫn còn đó.</p>
      </a>
      <a class="card" href="#/thuc-hanh/sau-cua">
        <h3>Sáu cửa (khoảng 5 phút)</h3>
        <p class="muted">Đi lần lượt qua mắt, tai, mũi, lưỡi, thân, ý. Thấy mọi thứ đến rồi đi.</p>
      </a>
      <a class="card" href="#/thuc-hanh/neo">
        <h3>Neo vào thân (5-4-3-2-1)</h3>
        <p class="muted">Dành cho lúc quá nặng nề. Đưa sự chú ý về với thân và xung quanh.</p>
      </a>`;
  }

  function viewSky() {
    const totals = store.get("sky", { came: 0 });
    let came = 0, gone = 0;

    app.innerHTML = `
      <p><a href="#/thuc-hanh">← Thực hành</a></p>
      <h1>Bầu trời</h1>
      <p>Ngồi yên. Mỗi khi để ý thấy một điều gì đó xuất hiện, bấm vào tên của nó.
      Rồi nhìn nó trôi đi. Không cần giữ, không cần đẩy.</p>
      <div class="sky" id="sky">
        <div class="sky-hint" id="skyHint">Mây đến rồi đi.<br>Bầu trời không đi đâu cả.</div>
      </div>
      <div class="counters">
        <div class="card counter"><b id="cCame">0</b>đã đến</div>
        <div class="card counter"><b id="cGone">0</b>đã đi</div>
        <div class="card counter"><b>1</b>cái biết, vẫn ở đây</div>
      </div>
      ${C.skyLabels.map((g) => `
        <div class="muted">${esc(g.group)}</div>
        <div class="chips">${g.items.map((i) => `<button class="chip" data-label="${esc(i)}">${esc(i)}</button>`).join("")}</div>
      `).join("")}
      <form id="skyForm" class="row">
        <input id="skyCustom" placeholder="Hoặc tự gõ: “ý nghĩ: mình vô dụng”…" style="flex:1;min-width:200px" maxlength="60">
        <button class="btn" type="submit">Để nó trôi</button>
      </form>
      <p class="muted" style="margin-top:18px">Tổng cộng từ trước tới nay, bạn đã thấy <b id="cTotal">${totals.came}</b> thứ đến và đi.</p>`;

    const sky = document.getElementById("sky");
    const hint = document.getElementById("skyHint");

    function release(label) {
      came++; totals.came++; store.set("sky", totals);
      document.getElementById("cCame").textContent = came;
      document.getElementById("cTotal").textContent = totals.came;
      hint.style.opacity = "0.35";

      const cloud = document.createElement("div");
      cloud.className = "cloud";
      cloud.textContent = label;
      cloud.style.top = (12 + Math.random() * 230) + "px";
      cloud.style.setProperty("--dur", (7 + Math.random() * 4) + "s");
      cloud.style.setProperty("--dist", (sky.clientWidth + 320) + "px");
      cloud.addEventListener("animationend", () => {
        cloud.remove();
        gone++;
        const el = document.getElementById("cGone");
        if (el) el.textContent = gone;
        if (gone === came) hint.style.opacity = "1";
      });
      sky.appendChild(cloud);
    }

    app.querySelectorAll("[data-label]").forEach((b) =>
      b.addEventListener("click", () => release(b.dataset.label)));
    document.getElementById("skyForm").addEventListener("submit", (e) => {
      e.preventDefault();
      const input = document.getElementById("skyCustom");
      const v = input.value.trim();
      if (v) { release(v); input.value = ""; }
    });
  }

  function viewSixDoors() {
    const steps = C.sixDoors;
    const STEP_SECONDS = 40;
    let i = -1, left = 0, timer = null;

    app.innerHTML = `
      <p><a href="#/thuc-hanh">← Thực hành</a></p>
      <h1>Sáu cửa</h1>
      <div class="card door-step" id="door">
        <p class="door-text">Ngồi hoặc nằm thoải mái. Bạn sẽ đi qua từng cửa giác quan, mỗi cửa khoảng ${STEP_SECONDS} giây.
        Không có cách làm đúng hay sai. Chỉ cần biết.</p>
        <button class="btn" id="doorStart">Bắt đầu</button>
      </div>`;

    const box = document.getElementById("door");
    document.getElementById("doorStart").addEventListener("click", () => go(0));

    function go(n) {
      clearInterval(timer);
      i = n;
      if (i >= steps.length) {
        box.innerHTML = `
          <div class="door-name">Xong</div>
          <p class="door-text">Mọi thứ qua sáu cửa đều đã đến và đi. Việc biết thì vẫn ở đây, ngay lúc này.</p>
          <div class="row" style="justify-content:center">
            <button class="btn ghost" id="again">Làm lại</button>
            <a class="btn" href="#/nhat-ky">Ghi vào nhật ký</a>
          </div>`;
        document.getElementById("again").addEventListener("click", () => go(0));
        return;
      }
      const s = steps[i];
      left = STEP_SECONDS;
      box.innerHTML = `
        <div class="muted">${i + 1}/${steps.length}</div>
        <div class="door-name">${esc(s.door)}</div>
        <p class="door-text">${esc(s.text)}</p>
        <div class="progress"><div id="bar"></div></div>
        <div class="row" style="justify-content:center">
          <button class="btn ghost" id="skip">Sang cửa tiếp</button>
        </div>`;
      document.getElementById("skip").addEventListener("click", () => go(i + 1));
      timer = setInterval(() => {
        left--;
        const bar = document.getElementById("bar");
        if (bar) bar.style.width = ((STEP_SECONDS - left) / STEP_SECONDS * 100) + "%";
        if (left <= 0) go(i + 1);
      }, 1000);
    }
    onLeave(() => clearInterval(timer));
  }

  function viewGrounding() {
    const steps = C.grounding;
    let i = 0;
    app.innerHTML = `
      <p><a href="#/thuc-hanh">← Thực hành</a></p>
      <h1>Neo vào thân</h1>
      <p class="muted">Không cần làm gì giỏi. Đi từng bước, chậm thôi.</p>
      <div class="card door-step">
        <div class="muted" id="gCount"></div>
        <p class="door-text" id="gText"></p>
        <div class="row" style="justify-content:center">
          <button class="btn" id="gNext"></button>
        </div>
      </div>
      <p class="muted">Nếu bạn thấy không an toàn, hãy bấm nút <b>Cần giúp ngay</b> ở góc dưới màn hình.</p>`;

    const render = () => {
      document.getElementById("gCount").textContent = `Bước ${i + 1}/${steps.length}`;
      document.getElementById("gText").textContent = steps[i];
      document.getElementById("gNext").textContent = i < steps.length - 1 ? "Xong, bước tiếp" : "Làm lại từ đầu";
    };
    document.getElementById("gNext").addEventListener("click", () => {
      i = (i + 1) % steps.length;
      render();
    });
    render();
  }

  // ---------- Nhật ký ----------
  function viewJournal() {
    const entries = store.get("journal", []);
    const open = entries.filter((e) => !e.goneAt);
    const closed = entries.filter((e) => e.goneAt);

    const entryHtml = (e) => `
      <div class="card entry ${e.goneAt ? "gone" : ""}">
        <div>
          <b>${esc(e.kind)}</b>${e.text ? ": " + esc(e.text) : ""}
          <span class="badge">cường độ ${e.level}/10</span>
          <div class="when">
            Đến lúc ${fmtTime(e.at)}
            ${e.goneAt ? ` · đi lúc ${fmtTime(e.goneAt)} · ở lại ${fmtDuration(e.goneAt - e.at)}` : ""}
          </div>
        </div>
        <div>
          ${e.goneAt
            ? `<button class="chip" data-del="${e.id}" title="Xóa">Xóa</button>`
            : `<button class="btn" data-gone="${e.id}">Nó đã đi</button>`}
        </div>
      </div>`;

    app.innerHTML = `
      <h1>Nhật ký quan sát</h1>
      <p class="lead">Ghi lại một cảm xúc hay suy nghĩ khi nó đến. Lúc thấy nó đã đi, quay lại bấm <b>“Nó đã đi”</b>.
      Dần dần bạn sẽ có bằng chứng của riêng mình: mọi thứ đều đến rồi đi.</p>

      <form class="card" id="jForm">
        <label for="jKind">Cái gì vừa đến?</label>
        <select id="jKind">
          <optgroup label="Cảm xúc">
            <option>Buồn</option><option>Lo âu</option><option>Giận</option><option>Sợ</option>
            <option>Trống rỗng</option><option>Mệt mỏi</option><option>Tự trách</option><option>Dễ chịu</option>
          </optgroup>
          <optgroup label="Suy nghĩ / giác quan">
            <option>Một suy nghĩ</option><option>Một ký ức</option><option>Cảm giác trong thân</option><option>Âm thanh / hình ảnh</option>
          </optgroup>
        </select>
        <label for="jText">Mô tả ngắn (không bắt buộc)</label>
        <input id="jText" maxlength="140" placeholder="vd: ý nghĩ “mình chẳng làm được gì”">
        <label for="jLevel">Mạnh cỡ nào? <span id="jLevelVal">5</span>/10</label>
        <input id="jLevel" type="range" min="1" max="10" value="5">
        <div class="row"><button class="btn" type="submit">Ghi nhận: nó đang ở đây</button></div>
      </form>

      ${open.length ? `<h2>Đang có mặt</h2>${open.map(entryHtml).join("")}` : ""}
      ${closed.length ? `
        <h2>Đã đến và đã đi (${closed.length})</h2>
        <p class="muted">Tất cả những thứ này, có lúc tưởng như sẽ ở mãi. Nhưng chúng đều đã đi.</p>
        ${closed.slice().reverse().map(entryHtml).join("")}` : ""}
      ${!entries.length ? `<p class="muted">Chưa có ghi chép nào. Bắt đầu với điều đang có mặt ngay lúc này.</p>` : ""}`;

    const level = document.getElementById("jLevel");
    level.addEventListener("input", () => (document.getElementById("jLevelVal").textContent = level.value));

    document.getElementById("jForm").addEventListener("submit", (e) => {
      e.preventDefault();
      entries.push({
        id: Date.now().toString(36),
        kind: document.getElementById("jKind").value,
        text: document.getElementById("jText").value.trim(),
        level: +level.value,
        at: Date.now(),
        goneAt: null
      });
      store.set("journal", entries);
      if (+level.value >= 9) openHelp();
      viewJournal();
    });

    app.querySelectorAll("[data-gone]").forEach((b) => b.addEventListener("click", () => {
      const e = entries.find((x) => x.id === b.dataset.gone);
      if (e) { e.goneAt = Date.now(); store.set("journal", entries); viewJournal(); }
    }));
    app.querySelectorAll("[data-del]").forEach((b) => b.addEventListener("click", () => {
      store.set("journal", entries.filter((x) => x.id !== b.dataset.del));
      viewJournal();
    }));
  }

  // ---------- Định tuyến ----------
  function route() {
    cleanups.forEach((fn) => fn());
    cleanups = [];

    const parts = location.hash.replace(/^#\/?/, "").split("/").filter(Boolean);
    const [section, sub] = parts;

    document.querySelectorAll("[data-nav]").forEach((a) =>
      a.classList.toggle("active", a.dataset.nav === section));

    if (section === "doc") sub ? viewLesson(sub) : viewLessons();
    else if (section === "thuc-hanh") {
      if (sub === "bau-troi") viewSky();
      else if (sub === "sau-cua") viewSixDoors();
      else if (sub === "neo") viewGrounding();
      else viewPracticeHub();
    }
    else if (section === "nhat-ky") viewJournal();
    else viewHome();

    window.scrollTo(0, 0);
    app.focus({ preventScroll: true });
  }

  window.addEventListener("hashchange", route);
  route();
})();

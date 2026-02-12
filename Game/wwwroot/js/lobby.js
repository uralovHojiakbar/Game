async function apiGet(url) {
    const res = await fetch(url, { headers: { "Accept": "application/json" } });
    if (!res.ok) throw new Error(await res.text());
    return res.json();
}

async function apiPost(url, body) {
    const res = await fetch(url, {
        method: "POST",
        headers: { "Content-Type": "application/json", "Accept": "application/json" },
        body: body ? JSON.stringify(body) : null
    });

    const data = await res.json().catch(() => null);
    if (!res.ok) throw new Error((data && data.error) ? data.error : (await res.text().catch(() => "Request failed")));
    return data;
}

const list = document.getElementById("sessions");
const empty = document.getElementById("empty");

let lastSignature = "";
let inFlight = false;
let joinLock = false;

const rendered = new Map(); // code -> { el, signature }

function makeCardElement() {
    const el = document.createElement("div");
    el.className = "card p-3 shadow-sm session-card";
    el.innerHTML = `
    <div class="d-flex justify-content-between align-items-center">
      <div>
        <div class="fw-bold" data-host></div>
        <div class="small text-secondary">Code: <span class="mono" data-code></span></div>
        <div class="small text-secondary">Created: <span data-created></span></div>
      </div>
      <button class="btn btn-primary" data-join>Join</button>
    </div>
  `;
    return el;
}

function updateCardElement(el, s) {
    el.dataset.code = s.code;
    el.querySelector("[data-host]").textContent = s.hostName;
    el.querySelector("[data-code]").textContent = s.code;

    // UI uchun chiroyli ko‘rsatish mumkin, lekin signaturega qo‘shmaymiz
    const dt = new Date(s.createdAtUtc);
    el.querySelector("[data-created]").textContent = isNaN(dt.getTime())
        ? (s.createdAtUtc ?? "")
        : dt.toLocaleString();
}

// 🔧 IMPORTANT: createdAtUtc ni signaturega qo‘shmaymiz!
// Aks holda format/millisec sababli har poll’da o‘zgarib ketishi mumkin.
function sessionSig(s) {
    return `${s.code}|${s.hostName}|${s.status}`;
}

function fullListSignature(items) {
    // Tartib o‘zgarishi ham renderga ta’sir qiladi
    return items.map(sessionSig).join("||");
}

async function loadMe() {
    const stats = document.getElementById("stats");
    try {
        const me = await apiGet("/api/me");
        stats.innerHTML = `
      <div class="d-flex gap-2">
        <span class="badge text-bg-success">W ${me.wins}</span>
        <span class="badge text-bg-danger">L ${me.losses}</span>
        <span class="badge text-bg-secondary">D ${me.draws}</span>
      </div>
    `;
    } catch (e) {
        console.error("GET /api/me failed:", e);
        stats.innerHTML = `<div class="text-danger small">Can't load stats</div>`;
    }
}

async function loadSessions() {
    if (inFlight) return;
    inFlight = true;

    try {
        const sessions = await apiGet("/api/sessions");

        if (!sessions.length) {
            empty.classList.remove("d-none");
            list.innerHTML = "";
            rendered.clear();
            lastSignature = "";
            return;
        } else {
            empty.classList.add("d-none");
        }

        const sig = fullListSignature(sessions);
        if (sig === lastSignature) return;
        lastSignature = sig;

        const incomingCodes = new Set(sessions.map(s => s.code));

        // remove deleted
        for (const [code, info] of rendered.entries()) {
            if (!incomingCodes.has(code)) {
                info.el.remove();
                rendered.delete(code);
            }
        }

        const frag = document.createDocumentFragment();

        for (const s of sessions) {
            const code = s.code;
            const sigItem = sessionSig(s);

            let info = rendered.get(code);

            if (!info) {
                const el = makeCardElement();
                updateCardElement(el, s);

                const joinBtn = el.querySelector("[data-join]");
                joinBtn.addEventListener("click", async () => {
                    // double click / spamdan himoya
                    if (joinLock) return;
                    joinLock = true;
                    joinBtn.disabled = true;
                    try {
                        await join(code);
                    } finally {
                        joinBtn.disabled = false;
                        joinLock = false;
                    }
                });

                info = { el, signature: sigItem };
                rendered.set(code, info);
            } else {
                if (info.signature !== sigItem) {
                    updateCardElement(info.el, s);
                    info.signature = sigItem;
                }
            }

            frag.appendChild(info.el);
        }

        const prevScroll = list.scrollTop;
        list.replaceChildren(frag);
        list.scrollTop = prevScroll;

    } catch (e) {
        console.error("GET /api/sessions failed:", e);
    } finally {
        inFlight = false;
    }
}

async function create() {
    const data = await apiPost("/api/sessions/create");
    window.location.href = `/Game/Play?code=${encodeURIComponent(data.code)}`;
}

async function join(code) {
    code = (code || "").trim().toUpperCase();
    if (code.length !== 6) {
        alert("Code must be 6 characters.");
        return;
    }
    await apiPost("/api/sessions/join", { code });
    window.location.href = `/Game/Play?code=${encodeURIComponent(code)}`;
}

document.getElementById("createBtn")
    .addEventListener("click", () => create().catch(e => alert(e.message)));

document.getElementById("refreshBtn")
    .addEventListener("click", () => loadSessions());

document.getElementById("joinBtn")
    .addEventListener("click", () =>
        join(document.getElementById("joinCode").value).catch(e => alert(e.message))
    );

loadMe();
loadSessions();

// 2 sekund poll OK, glitch bo‘lmaydi
setInterval(loadSessions, 2000);

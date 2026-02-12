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
    if (!res.ok) throw new Error((data && data.error) ? data.error : "Request failed");
    return data;
}

function sessionCard(s) {
    return `
    <div class="card p-3 shadow-sm session-card">
      <div class="d-flex justify-content-between align-items-center">
        <div>
          <div class="fw-bold">${s.hostName}</div>
          <div class="small text-secondary">Code: <span class="mono">${s.code}</span></div>
          <div class="small text-secondary">Created: ${new Date(s.createdAtUtc).toLocaleString()}</div>
        </div>
        <button class="btn btn-primary" data-join="${s.code}">Join</button>
      </div>
    </div>
  `;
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
    } catch {
        stats.innerHTML = `<div class="text-danger small">Can't load stats</div>`;
    }
}

async function loadSessions() {
    const list = document.getElementById("sessions");
    const empty = document.getElementById("empty");
    list.innerHTML = "";

    const sessions = await apiGet("/api/sessions");
    if (!sessions.length) {
        empty.classList.remove("d-none");
        return;
    }
    empty.classList.add("d-none");

    list.innerHTML = sessions.map(sessionCard).join("");

    list.querySelectorAll("[data-join]").forEach(btn => {
        btn.addEventListener("click", async () => {
            const code = btn.getAttribute("data-join");
            await join(code);
        });
    });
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

document.getElementById("createBtn").addEventListener("click", () => create().catch(e => alert(e.message)));
document.getElementById("refreshBtn").addEventListener("click", () => loadSessions().catch(e => alert(e.message)));
document.getElementById("joinBtn").addEventListener("click", () => join(document.getElementById("joinCode").value).catch(e => alert(e.message)));

loadMe();
loadSessions();
setInterval(loadSessions, 4000); // lobby auto refresh

const playerName = window.__PLAYER_NAME__;
const code = window.__GAME_CODE__;

const boardEl = document.getElementById("board");
const cells = Array.from(boardEl.querySelectorAll(".cell"));
const statusEl = document.getElementById("status");
const playersEl = document.getElementById("players");
const badgeEl = document.getElementById("badge");

function setBadge(text, cls) {
    badgeEl.className = "badge " + cls;
    badgeEl.textContent = text;
}

function render(state) {
    // players
    const host = state.hostName || "Host";
    const guest = state.guestName || "Waiting…";
    playersEl.innerHTML = `<span class="mono">${host}</span> (X) vs <span class="mono">${guest}</span> (O)`;

    // board
    const b = state.board.split("");
    for (let i = 0; i < 9; i++) {
        cells[i].textContent = b[i] === "-" ? "" : b[i];
        cells[i].disabled = true;
        cells[i].classList.toggle("is-x", b[i] === "X");
        cells[i].classList.toggle("is-o", b[i] === "O");
    }

    if (state.status === "Waiting") {
        setBadge("Waiting for opponent…", "text-bg-secondary");
        statusEl.textContent = "Share the code with a friend or wait for someone to join.";
        return;
    }

    if (state.status === "InProgress") {
        const mySymbol = (playerName.toLowerCase() === (state.hostName || "").toLowerCase()) ? "X" : "O";
        const myTurn = state.turn === mySymbol;

        setBadge(myTurn ? "Your turn" : "Opponent's turn", myTurn ? "text-bg-success" : "text-bg-warning");
        statusEl.textContent = myTurn ? "Pick a cell." : "Waiting for opponent move…";

        // enable empty cells if myTurn
        if (myTurn) {
            for (let i = 0; i < 9; i++) {
                if (b[i] === "-") cells[i].disabled = false;
            }
        }
        return;
    }

    // Finished
    setBadge("Finished", "text-bg-dark");
    let msg = "";
    if (state.result === "Draw") msg = "Draw 🤝";
    else if (state.result === "X_Wins") msg = "X wins 🎉";
    else if (state.result === "O_Wins") msg = "O wins 🎉";
    else msg = "Game ended.";
    statusEl.textContent = msg;
}

async function start() {
    setBadge("Connecting…", "text-bg-secondary");

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/game")
        .withAutomaticReconnect()
        .build();

    connection.on("Error", (message) => {
        alert(message);
    });

    connection.on("GameUpdated", (state) => {
        render(state);
    });

    await connection.start();
    await connection.invoke("JoinRoom", code, playerName);
    setBadge("Connected", "text-bg-primary");

    // click handlers
    cells.forEach(btn => {
        btn.addEventListener("click", async () => {
            const cell = parseInt(btn.getAttribute("data-cell"), 10);
            try {
                await connection.invoke("MakeMove", code, playerName, cell);
            } catch (e) {
                alert(e.message || "Move failed");
            }
        });
    });

    document.getElementById("copyBtn").addEventListener("click", async () => {
        await navigator.clipboard.writeText(code);
        setBadge("Code copied!", "text-bg-success");
        setTimeout(() => setBadge("Connected", "text-bg-primary"), 1200);
    });

    document.getElementById("leaveBtn").addEventListener("click", async () => {
        try { await connection.invoke("LeaveRoom", code); } catch { }
        window.location.href = "/Lobby";
    });
}

start().catch(err => {
    console.error(err);
    alert("Can't connect to game.");
});

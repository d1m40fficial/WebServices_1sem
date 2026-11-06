// Клиентская логика игры «Крестики-нолики» (SignalR).
(function () {
    "use strict";

    const config = window.APP_CONFIG || {};
    const hubUrl = config.hubUrl || "http://localhost:5210/hubs/game";

    const els = {
        playerName: document.getElementById("playerName"),
        boardSize: document.getElementById("boardSize"),
        createGame: document.getElementById("createGame"),
        mySymbol: document.getElementById("mySymbol"),
        gamesList: document.getElementById("gamesList"),
        gamesCount: document.getElementById("gamesCount"),
        messages: document.getElementById("messages"),
        gamePanel: document.getElementById("gamePanel"),
        gameId: document.getElementById("gameId"),
        gameStatus: document.getElementById("gameStatus"),
        playerX: document.getElementById("playerX"),
        playerO: document.getElementById("playerO"),
        turnInfo: document.getElementById("turnInfo"),
        board: document.getElementById("board"),
        chatPanel: document.getElementById("chatPanel"),
        chatMessages: document.getElementById("chatMessages"),
        chatForm: document.getElementById("chatForm"),
        chatInput: document.getElementById("chatInput"),
        connectionStatus: document.getElementById("connection-status")
    };

    let connection = null;
    let currentGameId = null;
    let currentState = null;
    let mySymbol = null;

    // --- имя игрока запоминается в браузере ---
    const savedName = localStorage.getItem("ttt.playerName");
    if (savedName) {
        els.playerName.value = savedName;
    }

    els.playerName.addEventListener("change", () => {
        localStorage.setItem("ttt.playerName", els.playerName.value.trim());
    });

    function playerName() {
        const value = els.playerName.value.trim();
        if (value) {
            localStorage.setItem("ttt.playerName", value);
        }
        return value || "Игрок";
    }

    function escapeHtml(value) {
        return String(value).replace(/[&<>"']/g, ch => ({
            "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
        }[ch]));
    }

    function showMessage(text, type) {
        const alert = document.createElement("div");
        alert.className = "alert alert-" + type + " alert-dismissible fade show";
        alert.innerHTML = escapeHtml(text) +
            '<button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Закрыть"></button>';

        els.messages.appendChild(alert);
        setTimeout(() => alert.remove(), 7000);
    }

    function setStatus(text, kind) {
        els.connectionStatus.textContent = text;
        els.connectionStatus.className = "navbar-text text-" + kind;
    }

    // ------------------------------------------------------------------
    // Подключение к хабу
    // ------------------------------------------------------------------
    async function start() {
        connection = new signalR.HubConnectionBuilder()
            .withUrl(hubUrl)
            .withAutomaticReconnect()
            .configureLogging(signalR.LogLevel.Warning)
            .build();

        // Методы сервера -> клиента
        connection.on("ReceiveGames", renderGames);
        connection.on("GameJoined", onGameJoined);
        connection.on("GameUpdated", onGameUpdated);
        connection.on("YouAre", symbol => {
            mySymbol = symbol;
            updateSymbolBadge();
            if (currentState) {
                renderBoard(currentState);
                renderMeta(currentState);
            }
        });
        connection.on("ReceiveChatMessage", addChatMessage);
        connection.on("ReceiveChatHistory", messages => {
            els.chatMessages.innerHTML = "";
            messages.forEach(addChatMessage);
        });
        connection.on("ReceiveError", message => showMessage(message, "danger"));

        connection.onreconnecting(() => setStatus("Переподключение…", "warning"));
        connection.onreconnected(() => setStatus("Соединение установлено", "success"));
        connection.onclose(() => setStatus("Соединение потеряно", "danger"));

        try {
            await connection.start();
            setStatus("Соединение установлено", "success");
        } catch (error) {
            setStatus("Нет соединения", "danger");
            showMessage("Не удалось подключиться к серверу игры. Проверьте, что запущен проект Server.", "danger");
        }
    }

    async function invoke(method, ...args) {
        if (!connection || connection.state !== signalR.HubConnectionState.Connected) {
            showMessage("Нет соединения с сервером.", "warning");
            return;
        }

        try {
            await connection.invoke(method, ...args);
        } catch (error) {
            showMessage("Ошибка вызова: " + error.message, "danger");
        }
    }

    // ------------------------------------------------------------------
    // Список партий (ReceiveGames)
    // ------------------------------------------------------------------
    function renderGames(games) {
        els.gamesCount.textContent = games.length;
        els.gamesList.innerHTML = "";

        if (!games.length) {
            els.gamesList.innerHTML = '<li class="list-group-item text-muted">Пока нет партий</li>';
            return;
        }

        games.forEach(game => {
            const item = document.createElement("li");
            item.className = "list-group-item d-flex justify-content-between align-items-center";
            if (game.id === currentGameId) {
                item.classList.add("active");
            }

            const info = document.createElement("div");
            info.innerHTML =
                "<div><strong>#" + game.id + "</strong> · " + game.boardSize + "×" + game.boardSize +
                " · " + statusLabel(game.status) + "</div>" +
                '<small class="text-muted">' + escapeHtml(game.playerXName || "—") +
                " vs " + escapeHtml(game.playerOName || "ожидание") + "</small>";

            const button = document.createElement("button");
            button.type = "button";
            button.className = "btn btn-sm " + (game.id === currentGameId ? "btn-secondary" : "btn-outline-primary");
            button.textContent = game.id === currentGameId ? "Открыта" : "Играть";
            button.disabled = game.id === currentGameId;
            button.addEventListener("click", () => invoke("JoinGame", game.id, playerName()));

            item.appendChild(info);
            item.appendChild(button);
            els.gamesList.appendChild(item);
        });
    }

    function statusLabel(status) {
        return { Waiting: "ожидание", InProgress: "идёт", Finished: "завершена" }[status] || status;
    }

    // ------------------------------------------------------------------
    // Создание партии и присоединение
    // ------------------------------------------------------------------
    els.createGame.addEventListener("click", () => {
        const size = parseInt(els.boardSize.value, 10) || 3;
        invoke("CreateGame", size, playerName());
    });

    function onGameJoined(state) {
        currentGameId = state.id;
        currentState = state;

        els.gamePanel.classList.remove("d-none");
        els.chatPanel.classList.remove("d-none");
        els.gameId.textContent = "#" + state.id;
        els.chatMessages.innerHTML = "";

        renderBoard(state);
        renderMeta(state);
    }

    function onGameUpdated(state) {
        if (state.id !== currentGameId) {
            return;
        }

        currentState = state;
        renderBoard(state);
        renderMeta(state);
    }

    // ------------------------------------------------------------------
    // Поле
    // ------------------------------------------------------------------
    function renderBoard(state) {
        const size = state.boardSize;
        const total = size * size;

        els.board.style.setProperty("--board-size", size);

        if (els.board.childElementCount !== total) {
            els.board.innerHTML = "";

            for (let index = 0; index < total; index++) {
                const cell = document.createElement("button");
                cell.type = "button";
                cell.className = "cell";
                cell.dataset.index = index;
                cell.addEventListener("click", onCellClick);
                els.board.appendChild(cell);
            }
        }

        const myTurn = state.status === "InProgress" && mySymbol && state.currentTurn === mySymbol;

        for (let index = 0; index < total; index++) {
            const cell = els.board.children[index];
            const mark = state.board[index];

            cell.textContent = mark === "." ? "" : mark;
            cell.className = "cell" + (mark === "X" ? " x" : mark === "O" ? " o" : "");
            cell.disabled = mark !== "." || !myTurn;
        }
    }

    function onCellClick(event) {
        if (!currentState) {
            return;
        }

        const index = parseInt(event.currentTarget.dataset.index, 10);
        const size = currentState.boardSize;

        invoke("MakeMove", currentGameId, Math.floor(index / size), index % size);
    }

    function renderMeta(state) {
        els.playerX.textContent = state.playerXName || "—";
        els.playerO.textContent = state.playerOName || "—";

        els.gameStatus.textContent = statusLabel(state.status);
        els.gameStatus.className = "badge " +
            (state.status === "Finished" ? "bg-secondary" : state.status === "InProgress" ? "bg-success" : "bg-info");

        if (state.status === "Finished") {
            els.turnInfo.className = "alert alert-success py-2";
            els.turnInfo.textContent =
                state.winner === "Draw" ? "Ничья!" :
                state.winner === "Abandoned" ? "Игра прервана: игрок вышел." :
                "Победил игрок " + state.winner + " (" +
                    (state.winner === "X" ? state.playerXName : state.playerOName) + ").";
            return;
        }

        if (state.status === "Waiting") {
            els.turnInfo.className = "alert alert-warning py-2";
            els.turnInfo.textContent = "Ожидание второго игрока…";
            return;
        }

        const myTurn = mySymbol && state.currentTurn === mySymbol;
        els.turnInfo.className = "alert py-2 " + (myTurn ? "alert-success" : "alert-info");
        els.turnInfo.textContent = myTurn ? "Ваш ход!" : "Ход игрока " + state.currentTurn + ".";
    }

    function updateSymbolBadge() {
        if (!mySymbol) {
            els.mySymbol.classList.add("d-none");
            return;
        }

        els.mySymbol.classList.remove("d-none");
        els.mySymbol.textContent = "Вы играете за " + mySymbol;
        els.mySymbol.className = "badge " + (mySymbol === "X" ? "bg-primary" : "bg-danger");
    }

    // ------------------------------------------------------------------
    // Чат (SendChatMessage / ReceiveChatMessage / ReceiveChatHistory)
    // ------------------------------------------------------------------
    els.chatForm.addEventListener("submit", event => {
        event.preventDefault();

        const text = els.chatInput.value.trim();
        if (!text) {
            return;
        }

        invoke("SendChatMessage", currentGameId, text);
        els.chatInput.value = "";
    });

    function addChatMessage(message) {
        const row = document.createElement("div");
        row.className = "chat-message";

        const time = new Date(message.createdAt).toLocaleTimeString();
        row.innerHTML = '<span class="author">' + escapeHtml(message.playerName) + ":</span> " +
            escapeHtml(message.text) + '<span class="time">' + time + "</span>";

        els.chatMessages.appendChild(row);
        els.chatMessages.scrollTop = els.chatMessages.scrollHeight;
    }

    start();
})();

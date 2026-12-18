(() => {
  const pendingRequests = new Map();
  let requestCounter = 0;

  let appState = {
    games: [],
    powerPlans: [],
    activePowerPlanGuid: null,
    recommendedPowerPlanGuid: null,
    session: { state: "Idle", warnings: [] },
  };
  let selectedGameId = null;
  let acknowledgeFinished = false;

  const el = {
    systemPlanDot: document.getElementById("system-plan-dot"),
    systemPlanLabel: document.getElementById("system-plan-label"),
    btnRefreshPlans: document.getElementById("btn-refresh-plans"),
    feedbackBanner: document.getElementById("feedback-banner"),
    feedbackText: document.getElementById("feedback-text"),
    btnCloseFeedback: document.getElementById("btn-close-feedback"),
    libraryView: document.getElementById("library-view"),
    focusView: document.getElementById("focus-view"),
    gamesCount: document.getElementById("games-count"),
    gameList: document.getElementById("game-list"),
    emptyList: document.getElementById("empty-list"),
    addGameForm: document.getElementById("add-game-form"),
    inputExePath: document.getElementById("input-exe-path"),
    inputGameName: document.getElementById("input-game-name"),
    btnBrowse: document.getElementById("btn-browse"),
    btnAddGame: document.getElementById("btn-add-game"),
    stageEmpty: document.getElementById("stage-empty"),
    gameDetail: document.getElementById("game-detail"),
    detailName: document.getElementById("detail-name"),
    detailPath: document.getElementById("detail-path"),
    btnRemoveGame: document.getElementById("btn-remove-game"),
    selectGamePlan: document.getElementById("select-game-plan"),
    planRecommendationHint: document.getElementById("plan-recommendation-hint"),
    btnStartBoost: document.getElementById("btn-start-boost"),
    focusBadge: document.getElementById("focus-badge"),
    focusGameName: document.getElementById("focus-game-name"),
    focusGamePath: document.getElementById("focus-game-path"),
    focusPid: document.getElementById("focus-pid"),
    focusPriority: document.getElementById("focus-priority"),
    focusAppliedPlan: document.getElementById("focus-applied-plan"),
    focusOriginalPlan: document.getElementById("focus-original-plan"),
    focusWarnings: document.getElementById("focus-warnings"),
    focusWarningsList: document.getElementById("focus-warnings-list"),
    btnStopBoost: document.getElementById("btn-stop-boost"),
    btnBackLibrary: document.getElementById("btn-back-library"),
  };

  function sendCommand(action, payload = {}) {
    if (!window.chrome?.webview) {
      return Promise.reject(new Error("WebView2 no está disponible."));
    }

    const requestId = `req_${++requestCounter}`;
    return new Promise((resolve, reject) => {
      pendingRequests.set(requestId, { resolve, reject });
      window.chrome.webview.postMessage({ requestId, action, payload });
    });
  }

  function showFeedback(message, tone = "info") {
    if (!message) {
      el.feedbackBanner.hidden = true;
      return;
    }

    el.feedbackText.textContent = message;
    el.feedbackBanner.className = "feedback-banner";
    if (tone === "error") el.feedbackBanner.classList.add("is-error");
    if (tone === "success") el.feedbackBanner.classList.add("is-success");
    el.feedbackBanner.hidden = false;
  }

  function findPlanName(guid) {
    if (!guid) return "—";
    const found = appState.powerPlans.find(
      (p) => p.guid.toLowerCase() === guid.toLowerCase()
    );
    return found ? found.name : guid;
  }

  function applySnapshot(snapshot) {
    if (!snapshot) return;
    appState = snapshot;

    if (
      selectedGameId &&
      !appState.games.some((g) => g.id === selectedGameId)
    ) {
      selectedGameId = null;
    }

    if (!selectedGameId && appState.games.length > 0) {
      selectedGameId = appState.games[0].id;
    }

    render();
  }

  function renderTopBar() {
    const activePlan = appState.powerPlans.find((p) => p.isActive);
    const label = activePlan
      ? activePlan.name
      : findPlanName(appState.activePowerPlanGuid);
    el.systemPlanLabel.textContent = `Plan activo: ${label}`;

    const isBoostActive =
      appState.session.state === "Active" ||
      appState.session.state === "PermissionWarning";
    el.systemPlanDot.classList.toggle("is-boosted", isBoostActive);
  }

  function renderGameList() {
    const games = appState.games || [];
    el.gamesCount.textContent = String(games.length);
    el.emptyList.hidden = games.length > 0;
    el.gameList.hidden = games.length === 0;
    el.gameList.innerHTML = "";

    for (const game of games) {
      const li = document.createElement("li");
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "game-item-btn";
      if (game.id === selectedGameId) {
        btn.classList.add("is-selected");
      }

      const fileName = game.executablePath.split(/[\\/]/).pop() || game.executablePath;

      const nameSpan = document.createElement("span");
      nameSpan.className = "game-item-name";
      nameSpan.textContent = game.name;

      const exeSpan = document.createElement("span");
      exeSpan.className = "game-item-exe";
      exeSpan.textContent = fileName;

      btn.appendChild(nameSpan);
      btn.appendChild(exeSpan);
      btn.addEventListener("click", () => {
        selectedGameId = game.id;
        render();
      });

      li.appendChild(btn);
      el.gameList.appendChild(li);
    }
  }

  function renderSelectedGame() {
    const game = appState.games.find((g) => g.id === selectedGameId);
    if (!game) {
      el.stageEmpty.hidden = false;
      el.gameDetail.hidden = true;
      return;
    }

    el.stageEmpty.hidden = true;
    el.gameDetail.hidden = false;
    el.detailName.textContent = game.name;
    el.detailPath.textContent = game.executablePath;

    el.selectGamePlan.innerHTML = "";
    const autoOption = document.createElement("option");
    autoOption.value = "";
    const recommendedName = appState.recommendedPowerPlanGuid
      ? findPlanName(appState.recommendedPowerPlanGuid)
      : "sin plan de rendimiento detectado";
    autoOption.textContent = `Automático (${recommendedName})`;
    el.selectGamePlan.appendChild(autoOption);

    for (const plan of appState.powerPlans) {
      const opt = document.createElement("option");
      opt.value = plan.guid;
      opt.textContent = plan.isActive ? `${plan.name} (actual)` : plan.name;
      el.selectGamePlan.appendChild(opt);
    }

    el.selectGamePlan.value = game.preferredPowerPlanGuid || "";
    el.planRecommendationHint.textContent = appState.recommendedPowerPlanGuid
      ? `Plan recomendado detectado en tu PC: ${findPlanName(appState.recommendedPowerPlanGuid)}.`
      : "No se detectó un plan de rendimiento; se mantendrá el plan actual con prioridad Alta.";
  }

  function renderFocusView() {
    const session = appState.session;
    const isSessionVisible =
      session.state === "Active" ||
      session.state === "PermissionWarning" ||
      (session.state === "Finished" && !acknowledgeFinished);

    el.libraryView.hidden = isSessionVisible;
    el.focusView.hidden = !isSessionVisible;
    if (!isSessionVisible) return;

    const game = session.activeGame;
    el.focusGameName.textContent = game ? game.name : "Sesión";
    el.focusGamePath.textContent = game ? game.executablePath : "";
    el.focusPid.textContent = session.processId ? String(session.processId) : "Finalizado";

    if (session.state === "Active") {
      el.focusBadge.textContent = "Boost activo";
      el.focusBadge.className = "state-badge";
      el.focusPriority.textContent = session.appliedPriority === "High" ? "Alta" : session.appliedPriority || "—";
    } else if (session.state === "PermissionWarning") {
      el.focusBadge.textContent = "Permisos limitados";
      el.focusBadge.className = "state-badge is-warning";
      el.focusPriority.textContent = "No elevada (protegida)";
    } else {
      el.focusBadge.textContent = "Partida finalizada";
      el.focusBadge.className = "state-badge is-finished";
      el.focusPriority.textContent = "Restaurada";
    }

    el.focusAppliedPlan.textContent = session.appliedPowerPlanGuid
      ? findPlanName(session.appliedPowerPlanGuid)
      : "Sin cambio (plan actual)";
    el.focusOriginalPlan.textContent = findPlanName(session.originalPowerPlanGuid);

    const warnings = session.warnings || [];
    el.focusWarnings.hidden = warnings.length === 0;
    el.focusWarningsList.innerHTML = "";
    for (const warning of warnings) {
      const li = document.createElement("li");
      li.textContent = warning;
      el.focusWarningsList.appendChild(li);
    }

    const isRunning =
      session.state === "Active" || session.state === "PermissionWarning";
    el.btnStopBoost.hidden = !isRunning;
    el.btnBackLibrary.hidden = isRunning;
  }

  function render() {
    renderTopBar();
    renderGameList();
    renderSelectedGame();
    renderFocusView();
  }

  window.chrome?.webview?.addEventListener("message", (event) => {
    const msg = event.data;
    if (!msg) return;

    if (msg.type === "session_changed") {
      if (msg.data?.session?.state === "Finished") {
        acknowledgeFinished = false;
      }
      applySnapshot(msg.data);
      return;
    }

    if (msg.requestId && pendingRequests.has(msg.requestId)) {
      const { resolve } = pendingRequests.get(msg.requestId);
      pendingRequests.delete(msg.requestId);
      resolve(msg);
    }
  });

  el.btnCloseFeedback.addEventListener("click", () => showFeedback(""));

  el.btnRefreshPlans.addEventListener("click", async () => {
    const res = await sendCommand("refresh_state");
    applySnapshot(res.data);
    showFeedback("Planes de energía actualizados.", "success");
  });

  el.btnBrowse.addEventListener("click", async () => {
    const res = await sendCommand("browse_exe");
    if (res.data && !res.data.cancelled) {
      el.inputExePath.value = res.data.path;
      if (!el.inputGameName.value.trim()) {
        el.inputGameName.value = res.data.suggestedName || "";
      }
    }
  });

  el.addGameForm.addEventListener("submit", async (e) => {
    e.preventDefault();
    el.btnAddGame.disabled = true;
    try {
      const res = await sendCommand("add_game", {
        path: el.inputExePath.value,
        name: el.inputGameName.value,
      });

      if (res.ok) {
        const added = res.data?.games?.[res.data.games.length - 1];
        if (added) selectedGameId = added.id;
        el.inputExePath.value = "";
        el.inputGameName.value = "";
        showFeedback(res.message, "success");
      } else {
        showFeedback(res.message, "error");
      }
      applySnapshot(res.data);
    } finally {
      el.btnAddGame.disabled = false;
    }
  });

  el.selectGamePlan.addEventListener("change", async () => {
    if (!selectedGameId) return;
    const res = await sendCommand("update_game_plan", {
      id: selectedGameId,
      preferredPowerPlanGuid: el.selectGamePlan.value || null,
    });
    applySnapshot(res.data);
    showFeedback(res.message, res.ok ? "success" : "error");
  });

  el.btnRemoveGame.addEventListener("click", async () => {
    if (!selectedGameId) return;
    const res = await sendCommand("remove_game", { id: selectedGameId });
    applySnapshot(res.data);
    showFeedback(res.message, res.ok ? "success" : "error");
  });

  el.btnStartBoost.addEventListener("click", async () => {
    if (!selectedGameId) return;
    el.btnStartBoost.disabled = true;
    acknowledgeFinished = false;
    try {
      const res = await sendCommand("start_boost", { gameId: selectedGameId });
      applySnapshot(res.data);
      showFeedback(res.message, res.ok ? "success" : "error");
    } finally {
      el.btnStartBoost.disabled = false;
    }
  });

  el.btnStopBoost.addEventListener("click", async () => {
    el.btnStopBoost.disabled = true;
    try {
      const res = await sendCommand("stop_boost");
      acknowledgeFinished = true;
      applySnapshot(res.data);
      showFeedback(res.message, res.ok ? "success" : "error");
    } finally {
      el.btnStopBoost.disabled = false;
    }
  });

  el.btnBackLibrary.addEventListener("click", () => {
    acknowledgeFinished = true;
    render();
  });

  sendCommand("init")
    .then((res) => applySnapshot(res.data))
    .catch((err) => showFeedback(err.message, "error"));
})();

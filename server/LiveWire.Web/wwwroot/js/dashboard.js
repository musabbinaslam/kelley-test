(function () {
  "use strict";

  var titleEl = document.getElementById("dash-title");
  var statusList = document.getElementById("status-list");
  var latestList = document.getElementById("latest-list");
  var historyBody = document.getElementById("history-body");
  var historyPanel = document.getElementById("history-panel");
  var connDot = document.getElementById("conn-dot");
  var connLabel = document.getElementById("conn-label");

  var showEma = true;
  var showHistory = true;
  var pollTimer = null;
  var connection = null;

  function setText(el, text) {
    el.textContent = text == null ? "" : String(text);
  }

  function applyConfig(config) {
    if (!config) return;
    if (config.title) setText(titleEl, config.title);
    if (config.bullishColor) {
      document.documentElement.style.setProperty("--bullish", config.bullishColor);
    }
    if (config.bearishColor) {
      document.documentElement.style.setProperty("--bearish", config.bearishColor);
    }
    showEma = config.showEma !== false;
    showHistory = config.showHistory !== false;
    historyPanel.style.display = showHistory ? "" : "none";
  }

  function directionPill(direction) {
    var span = document.createElement("span");
    span.className = "pill " + (direction === "bearish" ? "bearish" : "bullish");
    setText(span, direction);
    return span;
  }

  function renderStatuses(statuses) {
    statusList.replaceChildren();
    if (!statuses || !statuses.length) {
      setText(statusList, "No indicator heartbeats yet.");
      return;
    }
    statuses.forEach(function (s) {
      var div = document.createElement("div");
      div.style.marginBottom = "0.65rem";
      var head = document.createElement("div");
      setText(head, s.platform + " · " + s.symbol + " · " + s.timeframe);
      div.appendChild(head);
      if (showEma) {
        var ema = document.createElement("div");
        ema.className = "meta";
        setText(ema, "EMA20 " + s.ema20 + "  ·  EMA50 " + s.ema50);
        div.appendChild(ema);
      }
      statusList.appendChild(div);
    });
  }

  function renderLatest(items) {
    latestList.replaceChildren();
    if (!items || !items.length) {
      setText(latestList, "No crossovers yet.");
      return;
    }
    items.forEach(function (s) {
      var div = document.createElement("div");
      div.style.marginBottom = "0.75rem";
      var head = document.createElement("div");
      head.appendChild(document.createTextNode(s.platform + " · " + s.symbol + " · "));
      head.appendChild(directionPill(s.direction));
      div.appendChild(head);
      var meta = document.createElement("div");
      meta.className = "meta";
      setText(meta, "Price " + s.price + " @ " + s.barTimeUtc);
      div.appendChild(meta);
      latestList.appendChild(div);
    });
  }

  function renderHistory(items) {
    historyBody.replaceChildren();
    if (!items) return;
    items.forEach(function (s) {
      var tr = document.createElement("tr");
      [s.platform, s.symbol, s.timeframe, s.direction, s.price, s.barTimeUtc].forEach(function (val, idx) {
        var td = document.createElement("td");
        if (idx === 3) {
          td.appendChild(directionPill(s.direction));
        } else {
          setText(td, val);
        }
        tr.appendChild(td);
      });
      historyBody.appendChild(tr);
    });
  }

  function renderDashboard(data) {
    window.__lastDashboard = data;
    applyConfig(data.config);
    renderStatuses(data.statuses);
    renderLatest(data.latestByPlatform);
    if (showHistory) {
      renderHistory(data.recent);
    }
  }

  function upsertStatus(status) {
    var data = window.__lastDashboard || { statuses: [], latestByPlatform: [], recent: [], config: {} };
    data.statuses = data.statuses || [];
    var found = false;
    for (var i = 0; i < data.statuses.length; i++) {
      var s = data.statuses[i];
      if (s.platform === status.platform && s.symbol === status.symbol && s.timeframe === status.timeframe) {
        data.statuses[i] = status;
        found = true;
        break;
      }
    }
    if (!found) data.statuses.push(status);
    renderDashboard(data);
  }

  function prependSignal(signal) {
    var data = window.__lastDashboard || { statuses: [], latestByPlatform: [], recent: [], config: {} };
    data.recent = data.recent || [];
    data.latestByPlatform = data.latestByPlatform || [];
    data.recent.unshift(signal);
    if (data.recent.length > 50) data.recent.length = 50;

    var replaced = false;
    for (var i = 0; i < data.latestByPlatform.length; i++) {
      if (data.latestByPlatform[i].platform === signal.platform) {
        data.latestByPlatform[i] = signal;
        replaced = true;
        break;
      }
    }
    if (!replaced) data.latestByPlatform.push(signal);
    renderDashboard(data);
  }

  function setConnectionState(mode) {
    connDot.className = "status-dot " + (mode === "live" ? "live" : mode === "poll" ? "poll" : "");
    setText(connLabel, mode === "live" ? "Live (SignalR)" : mode === "poll" ? "Polling every 5s" : "Offline");
  }

  function startPolling() {
    if (pollTimer) return;
    setConnectionState("poll");
    pollTimer = setInterval(loadDashboard, 5000);
  }

  function stopPolling() {
    if (!pollTimer) return;
    clearInterval(pollTimer);
    pollTimer = null;
  }

  function loadDashboard() {
    return fetch("/api/v1/dashboard")
      .then(function (r) { return r.json(); })
      .then(renderDashboard)
      .catch(function () { /* keep last good */ });
  }

  function connectSignalR() {
    if (!window.signalR) {
      startPolling();
      return;
    }
    connection = new signalR.HubConnectionBuilder()
      .withUrl("/hubs/signals")
      .withAutomaticReconnect()
      .build();

    connection.on("signalReceived", prependSignal);
    connection.on("statusUpdated", upsertStatus);
    connection.on("dashboardConfigChanged", function (msg) {
      if (!msg || !msg.config) return;
      applyConfig(msg.config);
      // Re-render status/history visibility without calling renderDashboard→applyConfig (that looped).
      if (window.__lastDashboard) {
        window.__lastDashboard.config = msg.config;
        renderStatuses(window.__lastDashboard.statuses);
        renderLatest(window.__lastDashboard.latestByPlatform);
        if (showHistory) {
          renderHistory(window.__lastDashboard.recent);
        }
      }
    });

    connection.onreconnecting(function () {
      setConnectionState("poll");
      startPolling();
    });
    connection.onreconnected(function () {
      stopPolling();
      setConnectionState("live");
      loadDashboard();
    });
    connection.onclose(function () {
      setConnectionState("poll");
      startPolling();
    });

    connection.start()
      .then(function () {
        stopPolling();
        setConnectionState("live");
      })
      .catch(function () {
        setConnectionState("poll");
        startPolling();
      });
  }

  loadDashboard().then(connectSignalR);
})();

(function () {
  "use strict";

  const STORAGE_KEY = "lightbringer.homepage.shortcuts.v1";

  const DEFAULT_SHORTCUTS = [
    { id: "youtube", name: "YouTube", url: "https://www.youtube.com", custom: false },
    { id: "gmail", name: "Gmail", url: "https://mail.google.com", custom: false },
    { id: "drive", name: "Drive", url: "https://drive.google.com", custom: false },
    { id: "maps", name: "Maps", url: "https://maps.google.com", custom: false },
    { id: "play", name: "Play Store", url: "https://play.google.com", custom: false },
    { id: "chatgpt", name: "ChatGPT", url: "https://chatgpt.com", custom: false },
    { id: "linkedin", name: "LinkedIn", url: "https://www.linkedin.com", custom: false }
  ];

  const BRAND_SVGS = {
    youtube: `<svg viewBox="0 0 24 24" width="20" height="20"><rect x="2" y="5" width="20" height="14" rx="4" fill="#ef4444"/><polygon points="10,9 16,12 10,15" fill="#fff"/></svg>`,
    gmail: `<svg viewBox="0 0 24 24" width="20" height="20"><rect x="3" y="5" width="18" height="14" rx="2" fill="none" stroke="#f87171" stroke-width="1.8"/><path d="M3 7l9 6 9-6" fill="none" stroke="#f87171" stroke-width="1.8"/></svg>`,
    drive: `<svg viewBox="0 0 24 24" width="20" height="20"><polygon points="8,4 16,4 21,13 17,20 7,20 3,13" fill="none" stroke="#38bdf8" stroke-width="1.8"/><line x1="8" y1="4" x2="17" y2="20" stroke="#4ade80" stroke-width="1.5"/></svg>`,
    maps: `<svg viewBox="0 0 24 24" width="20" height="20"><path d="M12 21s6-5.7 6-10.5A6 6 0 1 0 6 10.5C6 15.3 12 21 12 21z" fill="none" stroke="#34d399" stroke-width="1.8"/><circle cx="12" cy="10.5" r="2" fill="#34d399"/></svg>`,
    play: `<svg viewBox="0 0 24 24" width="20" height="20"><polygon points="6,4 20,12 6,20" fill="none" stroke="#38bdf8" stroke-width="1.8"/></svg>`,
    chatgpt: `<svg viewBox="0 0 24 24" width="20" height="20"><circle cx="12" cy="12" r="7.5" fill="none" stroke="#2dd4bf" stroke-width="1.8"/><circle cx="12" cy="12" r="2.5" fill="#2dd4bf"/></svg>`,
    linkedin: `<svg viewBox="0 0 24 24" width="20" height="20"><rect x="3" y="3" width="18" height="18" rx="3" fill="#0284c7"/><text x="7" y="16.5" fill="#fff" font-size="11" font-weight="bold" font-family="Segoe UI">in</text></svg>`,
    custom: `<svg viewBox="0 0 24 24" width="20" height="20"><circle cx="12" cy="12" r="8" fill="none" stroke="#38bdf8" stroke-width="1.8"/><path d="M4 12h16M12 4a12 12 0 0 1 0 16M12 4a12 12 0 0 0 0 16" fill="none" stroke="#38bdf8" stroke-width="1.2"/></svg>`,
    add: `<svg viewBox="0 0 24 24" width="20" height="20"><line x1="12" y1="5" x2="12" y2="19" stroke="#38bdf8" stroke-width="2"/><line x1="5" y1="12" x2="19" y2="12" stroke="#38bdf8" stroke-width="2"/></svg>`
  };

  const ECO_INFO = {
    social: {
      title: "Social World",
      body: "Lightbringer Global's Social World connects creators, open-source contributors, and communities worldwide with privacy-first profiles and zero algorithmic tracking."
    },
    communication: {
      title: "Communication",
      body: "Real-time collaboration and messaging hubs designed to work seamlessly across workspaces and split-screen panes."
    },
    opportunities: {
      title: "Opportunities — Planned Future Ecosystem",
      html: `
        <p>Discover open-source bounties, engineering collaborations, grants, and future opt-in participation:</p>
        <ul class="vision-list">
          <li><strong>Passive Income Rewards &amp; 1,000-Member Teams:</strong> A planned opt-in passive income rewards program where up to 1,000 people can connect in a team, receive different daily tasks (curated from the Lightbringer Control Center Admin Panel), and get rewarded with <strong>LBG points</strong> for participation.</li>
          <li><strong>Flexible Withdrawal Options (Planned):</strong> Future goal to let eligible users redeem or withdraw earned value via UPI, bank transfer, vouchers, coupon codes, and other supported methods.</li>
        </ul>
        <div class="vision-disclaimer"><em>These rewards, daily tasks, LBG network, and withdrawal features are part of our planned future roadmap and are not active in Lightbringer Browser v1.0.0. All ad/reward participation will be strictly opt-in, and no income or token value is promised or guaranteed.</em></div>
      `
    },
    digital: {
      title: "Digital World",
      body: "An open ecosystem of local-first tools, developer hubs, and community-driven web platforms."
    },
    vision: {
      title: "Our Vision — LIGHTBRINGER GLOBAL",
      html: `
        <p>Built by Roshan Kumar Sah under Apache-2.0, Lightbringer Browser is the foundation of the <strong>LIGHTBRINGER GLOBAL</strong> digital ecosystem:</p>
        <ul class="vision-list">
          <li><strong>Global Connection:</strong> Bringing people together worldwide through Lightbringer Browser to learn, collaborate, and discover opportunities.</li>
          <li><strong>Passive Income Rewards &amp; 1,000-Member Teams:</strong> A planned opt-in passive income rewards program where up to 1,000 people will be connected in a team, receive different daily tasks (curated and published from the Lightbringer Control Center Admin Panel) alongside optional sponsored ads, and get paid in <strong>LBG points</strong> / rewards for participation.</li>
          <li><strong>Future LBG Network:</strong> Long-term vision to build and connect an <strong>LBG (Lightbringer Global) digital/crypto network</strong> for points and ecosystem utility.</li>
          <li><strong>Flexible Withdrawal Options (Planned):</strong> Future goal to let eligible users redeem or withdraw earned value via UPI, bank transfer, vouchers, coupon codes, and other supported methods.</li>
          <li><strong>Admin-Managed Tasks:</strong> Tasks and reward rules will be managed transparently from the Lightbringer Control Center (Admin Panel) in a future phase.</li>
        </ul>
        <div class="vision-disclaimer"><em>These rewards, daily tasks, LBG network, and withdrawal features are part of our planned future roadmap and are not active in Lightbringer Browser v1.0.0. All ad/reward participation will be strictly opt-in, and no income or token value is promised or guaranteed.</em></div>
      `
    },
    prefs: {
      title: "Homepage Preferences",
      body: "Customize your quick shortcuts directly on this page using '+ Add Shortcut' or hover any custom shortcut to remove it. Browser themes, workspaces, and search engines are available via the Settings (Ctrl+,) panel."
    }
  };

  function isSafeHttpUrl(raw) {
    try {
      const parsed = new URL(raw);
      return parsed.protocol === "https:" || parsed.protocol === "http:";
    } catch {
      return false;
    }
  }

  function loadShortcuts() {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      if (saved) {
        const parsed = JSON.parse(saved);
        if (Array.isArray(parsed)) {
          return parsed.filter(item => item && item.name && isSafeHttpUrl(item.url));
        }
      }
    } catch {
      // Fallback to defaults
    }
    return DEFAULT_SHORTCUTS.slice();
  }

  function saveShortcuts(list) {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(list));
    } catch {
      // Ignore storage quota errors
    }
  }

  function normalizeInputToUrl(raw) {
    const trimmed = raw.trim();
    if (!trimmed) return null;

    if (/^https?:\/\//i.test(trimmed) && isSafeHttpUrl(trimmed)) {
      return trimmed;
    }

    if (!trimmed.includes(" ") && trimmed.includes(".")) {
      const candidate = "https://" + trimmed;
      if (isSafeHttpUrl(candidate)) return candidate;
    }

    return "https://www.google.com/search?q=" + encodeURIComponent(trimmed);
  }

  function renderShortcuts() {
    const grid = document.getElementById("shortcutsGrid");
    const items = loadShortcuts();
    grid.innerHTML = "";

    items.forEach((item, index) => {
      const tile = document.createElement("a");
      tile.className = "shortcut-tile";
      tile.href = item.url;
      tile.title = item.url;

      const icon = document.createElement("div");
      icon.className = "shortcut-icon";
      icon.innerHTML = BRAND_SVGS[item.id] || BRAND_SVGS.custom;

      const label = document.createElement("span");
      label.className = "shortcut-label";
      label.textContent = item.name;

      tile.appendChild(icon);
      tile.appendChild(label);

      if (item.custom) {
        const del = document.createElement("button");
        del.type = "button";
        del.className = "shortcut-remove";
        del.textContent = "×";
        del.title = "Remove shortcut";
        del.addEventListener("click", (e) => {
          e.preventDefault();
          e.stopPropagation();
          const updated = loadShortcuts().filter((_, idx) => idx !== index);
          saveShortcuts(updated);
          renderShortcuts();
        });
        tile.appendChild(del);
      }

      grid.appendChild(tile);
    });

    const addBtn = document.createElement("button");
    addBtn.type = "button";
    addBtn.className = "shortcut-tile";
    addBtn.innerHTML = `<div class="shortcut-icon">${BRAND_SVGS.add}</div><span class="shortcut-label">Add Shortcut</span>`;
    addBtn.addEventListener("click", openShortcutModal);
    grid.appendChild(addBtn);
  }

  function openShortcutModal() {
    document.getElementById("shortcutError").textContent = "";
    document.getElementById("shortcutName").value = "";
    document.getElementById("shortcutUrl").value = "";
    document.getElementById("shortcutModal").classList.remove("hidden");
    document.getElementById("shortcutName").focus();
  }

  function closeShortcutModal() {
    document.getElementById("shortcutModal").classList.add("hidden");
  }

  function openInfoModal(key) {
    const info = ECO_INFO[key] || ECO_INFO.vision;
    document.getElementById("infoModalTitle").textContent = info.title;
    const bodyEl = document.getElementById("infoModalBody");
    if (info.html) {
      bodyEl.innerHTML = info.html;
    } else {
      bodyEl.textContent = info.body || "";
    }
    document.getElementById("infoModal").classList.remove("hidden");
  }

  function closeInfoModal() {
    document.getElementById("infoModal").classList.add("hidden");
  }

  document.getElementById("searchForm").addEventListener("submit", (e) => {
    e.preventDefault();
    const input = document.getElementById("searchInput").value;
    const target = normalizeInputToUrl(input);
    if (target) {
      window.location.assign(target);
    }
  });

  document.getElementById("voiceBtn").addEventListener("click", () => {
    const SpeechRec = window.SpeechRecognition || window.webkitSpeechRecognition;
    if (!SpeechRec) {
      openInfoModal("prefs");
      document.getElementById("infoModalTitle").textContent = "Voice Search";
      document.getElementById("infoModalBody").textContent = "Microphone voice recognition is unavailable in this environment. Type your search query directly into the search bar.";
      return;
    }

    const rec = new SpeechRec();
    rec.lang = "en-US";
    rec.onresult = (event) => {
      const transcript = event.results[0]?.[0]?.transcript || "";
      document.getElementById("searchInput").value = transcript;
      const target = normalizeInputToUrl(transcript);
      if (target) window.location.assign(target);
    };
    rec.start();
  });

  document.getElementById("shortcutForm").addEventListener("submit", (e) => {
    e.preventDefault();
    const name = document.getElementById("shortcutName").value.trim();
    const url = document.getElementById("shortcutUrl").value.trim();
    const err = document.getElementById("shortcutError");

    if (!name) {
      err.textContent = "Please enter a shortcut name.";
      return;
    }

    if (!isSafeHttpUrl(url)) {
      err.textContent = "Only http:// and https:// URLs are allowed.";
      return;
    }

    const list = loadShortcuts();
    list.push({ id: "custom", name, url, custom: true });
    saveShortcuts(list);
    closeShortcutModal();
    renderShortcuts();
  });

  document.getElementById("cancelShortcutBtn").addEventListener("click", closeShortcutModal);
  document.getElementById("closeInfoBtn").addEventListener("click", closeInfoModal);
  document.getElementById("visionBtn").addEventListener("click", () => openInfoModal("vision"));
  document.getElementById("homepagePrefsBtn").addEventListener("click", () => openInfoModal("prefs"));

  document.querySelectorAll(".eco-arrow").forEach((btn) => {
    btn.addEventListener("click", () => openInfoModal(btn.getAttribute("data-eco")));
  });

  document.querySelectorAll(".nav-pill").forEach((pill) => {
    pill.addEventListener("click", () => {
      document.querySelectorAll(".nav-pill").forEach(p => p.classList.remove("active"));
      pill.classList.add("active");
      const sec = pill.getAttribute("data-section");
      if (sec === "ecosystem") {
        document.getElementById("ecosystemSection").scrollIntoView({ behavior: "smooth" });
      } else if (sec === "opportunities") {
        openInfoModal("opportunities");
      } else if (sec === "explore") {
        openInfoModal("digital");
      }
    });
  });

  renderShortcuts();
})();

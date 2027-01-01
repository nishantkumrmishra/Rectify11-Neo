(function () {
  // 1. Interactive 5-Step Setup Walkthrough
  var stepData = [
    {
      img: "assets/images/setup-welcome.png",
      title: "1. Choose Install or Uninstall",
      desc: "Start a fresh offline installation or cleanly restore stock Windows 11 from the exact same executable.",
      points: [
        "100% self-contained — no internet or external files required.",
        "Runs non-destructively without patching core OS binaries on disk.",
        "Uninstall option removes every file, theme, and portable tool."
      ]
    },
    {
      img: "assets/images/setup-theme.png",
      title: "2. Pick your Visual Style",
      desc: "Pick from Neo Dark, Neo Light, Neo Black OLED, Dark Colorized, or keep your current theme — switch anytime later in Control Center or Windows Settings.",
      points: [
        "Unified dark-only visual style under Windows\\Resources\\Themes\\Rectified.",
        "Applies smooth #202020 dark Win32 system colors automatically.",
        "Zero space-in-path bugs and unblocked automatically."
      ]
    },
    {
      img: "assets/images/setup-typography.png",
      title: "3. Select System Typography",
      desc: "Switch cleanly to bundled Manrope or Inter, or built-in Segoe UI, Segoe UI Variable, and Bahnschrift.",
      points: [
        "Both Manrope and Inter are bundled offline and switchable anytime in Control Center.",
        "Preserves Segoe Fluent Icons so taskbar and shell glyphs stay sharp.",
        "Instant revert back to stock Segoe UI on uninstall."
      ]
    },
    {
      img: "assets/images/setup-components.png",
      title: "4. Toggle Individual Components",
      desc: "Every single module is transparent and toggleable — install everything or enable only what you need.",
      points: [
        "Includes System Restore Point, SecureUxTheme 4.0, and Dark Themes.",
        "Pre-configured Portable Windhawk, Portable Nilesoft Shell & Control Center.",
        "Offline MicaForEveryone 2.0 + Elevated Dark Titlebar & companion fixes included."
      ]
    },
    {
      img: "assets/images/setup-review.png",
      title: "5. Review & Install",
      desc: "Confirm your theme, font, and enabled components at a glance before clicking Install.",
      points: [
        "Minimal animated circular progress ring shows live step-by-step progress.",
        "Auto-cleans leftover official Rectify11 v4/v3 files and legacy SecureUxTheme v3.",
        "After first Restart, wait up to 2–5 min max while your theme finishes applying."
      ]
    }
  ];

  var tabs = document.querySelectorAll(".step-tab");
  var stageImg = document.getElementById("stage-img");
  var stageTitle = document.getElementById("stage-title");
  var stageDesc = document.getElementById("stage-desc");
  var stagePoints = document.getElementById("stage-points");

  if (tabs.length && stageImg) {
    tabs.forEach(function (tab, idx) {
      tab.addEventListener("click", function () {
        tabs.forEach(function (t) { t.classList.remove("active"); });
        tab.classList.add("active");
        var d = stepData[idx];
        stageImg.src = d.img;
        stageImg.alt = d.title;
        stageTitle.textContent = d.title;
        stageDesc.textContent = d.desc;
        stagePoints.innerHTML = d.points.map(function (p) { return "<li>" + p + "</li>"; }).join("");
      });
    });
  }

  // 2. Clean Lightbox for any zoomed screenshot
  var lb = document.createElement("div");
  lb.className = "lightbox";
  lb.innerHTML = '<button class="lightbox-close" aria-label="Close">&times;</button><img alt="Preview">';
  document.body.appendChild(lb);
  var lbImg = lb.querySelector("img");

  document.querySelectorAll("[data-zoom]").forEach(function (el) {
    el.addEventListener("click", function () {
      lbImg.src = el.src;
      lbImg.alt = el.alt || "Screenshot";
      lb.classList.add("open");
    });
  });
  lb.addEventListener("click", function () { lb.classList.remove("open"); });
  document.addEventListener("keydown", function (e) {
    if (e.key === "Escape") lb.classList.remove("open");
  });

  // 3. Copy buttons for code blocks
  document.querySelectorAll(".copy-btn").forEach(function (btn) {
    btn.addEventListener("click", function () {
      var pre = btn.parentElement.querySelector("pre");
      if (!pre) return;
      navigator.clipboard.writeText(pre.textContent.trim()).then(function () {
        var orig = btn.textContent;
        btn.textContent = "Copied";
        setTimeout(function () { btn.textContent = orig; }, 1400);
      });
    });
  });

  // 4. Live search filter on Troubleshooting page
  var search = document.getElementById("faq-search");
  if (search) {
    var items = document.querySelectorAll(".faq-item");
    search.addEventListener("input", function () {
      var q = search.value.trim().toLowerCase();
      items.forEach(function (item) {
        item.style.display = item.textContent.toLowerCase().indexOf(q) !== -1 ? "" : "none";
      });
    });
  }
})();

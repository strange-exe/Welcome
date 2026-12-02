// Welcome settings page. Talks to Welcome.exe with small JSON messages (see SettingsForm): load, save, preview,
// autostart. Welcome.exe checks and cleans every value again before saving, so this page only helps the user.
// Opened outside the app (design checks), it runs on defaults and never saves.
"use strict";

const host = window.chrome && window.chrome.webview;
const $ = (id) => document.getElementById(id);
const cp = (...c) => String.fromCodePoint(...c);

const GREETINGS = ["hello", "Welcome", "Bonjour", "Hola", "Namaste", cp(0x928, 0x92e, 0x938, 0x94d, 0x924, 0x947)];
const EMOJIS = [
  { value: "", label: "None" },
  { value: cp(0x1f64f), label: "Folded hands" },
  { value: cp(0x1f44b), label: "Waving hand" },
  { value: cp(0x2764), label: "Heart" },
  { value: cp(0x2728), label: "Sparkles" },
  { value: cp(0x2600), label: "Sun" },
  { value: cp(0x1f319), label: "Crescent moon" },
  { value: cp(0x2b50), label: "Star" },
  { value: cp(0x263a), label: "Smiling face" },
];
const COLORS = [
  { value: "", label: "Automatic: dark text on light, light text on dark" },
  { value: "#DDBE78", label: "Gold" },
  { value: "#F28C6B", label: "Coral" },
  { value: "#7CC4F2", label: "Sky" },
  { value: "#7FD6A8", label: "Mint" },
  { value: "#F3A6C8", label: "Rose" },
  { value: "#B9A5F0", label: "Lavender" },
  { value: "#2F5BD3", label: "Blue" },
  { value: "#A3482A", label: "Rust" },
];
// Two-colour blends, painted across each line from the first colour to the second.
const GRADIENTS = [
  { value: "", label: "No gradient" },
  { value: "#F7D98B|#E0904A", label: "Gold leaf" },
  { value: "#FFB86B|#FF6B9A", label: "Sunrise" },
  { value: "#FF8A9A|#B39DFF", label: "Dusk" },
  { value: "#6BD3FF|#7A6BFF", label: "Ocean" },
  { value: "#7FE3C4|#6BB8FF", label: "Lagoon" },
  { value: "#2F5BD3|#8E3FB8", label: "Ink (for light backgrounds)" },
  { value: "#B5562C|#7A2E5E", label: "Clay (for light backgrounds)" },
];
// The hands the greeting can be written in; family matches greet.js so each chip shows its own lettering.
const FONTS = [
  { value: "script", label: "Script", family: '"Segoe Script"', weight: 700 },
  { value: "flowing", label: "Flowing", family: '"Edwardian Script ITC", "Segoe Script"', weight: 400, scale: 1.5 },
  { value: "brush", label: "Brush", family: '"Brush Script MT", "Segoe Script"', weight: 400, scale: 1.25 },
  { value: "print", label: "Print", family: '"Segoe Print"', weight: 700 },
  { value: "ink", label: "Ink", family: '"Ink Free", "Segoe Script"', weight: 400, scale: 1.15 },
  { value: "elegant", label: "Elegant", family: 'Gabriola, "Segoe Script"', weight: 400, scale: 1.35 },
  { value: "clean", label: "Clean", family: '"Segoe UI Variable Display", "Segoe UI"', weight: 600 },
];
const SIZES = [{ value: "small", label: "Small" }, { value: "medium", label: "Medium" }, { value: "large", label: "Large" }];
const BACKGROUNDS =[{ value: "auto", label: "Match Windows" }, { value: "dark", label: "Dark" }, { value: "light", label: "Light" }];
const FREQUENCIES = [{ value: "everyTime", label: "Every time" }, { value: "oncePerDay", label: "Once a day" }];
const BG = { dark: [0, 0, 0], light: [0xf5, 0xf5, 0xf7] };
const HEX = /^#[0-9A-Fa-f]{6}$/;

let s = {
  greeting: "hello", emoji: "", timeOfDay: false, name: "", caps: true, color: "", color2: "", font: "script",
  size: "medium", background: "auto",
  onSignIn: true, onUnlock: true, frequency: "everyTime", durationMs: 5000,
};
let accountName = "you";
let autostart = { signIn: false, unlock: false };

// ---------- radio groups (WAI-ARIA APG radio group: arrows move and select, one tab stop) ----------
const groups = {};
function radioGroup(id, items, key, makeLabel, pick = (value) => set(key, value)) {
  const box = $(id);
  const buttons = items.map((it) => {
    const b = document.createElement("button");
    b.type = "button";
    b.setAttribute("role", "radio");
    makeLabel(b, it);
    b.addEventListener("click", () => { pick(it.value); b.focus(); });
    b.addEventListener("keydown", (e) => {
      const i = buttons.indexOf(b);
      const step = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[e.key];
      if (!step) return;
      e.preventDefault();
      const next = buttons[(i + step + buttons.length) % buttons.length];
      next.click();
    });
    box.append(b);
    return b;
  });
  groups[key] = { items, buttons };
}
function syncGroup(key, value) {
  const g = groups[key];
  if (!g) return;
  let any = false;
  g.items.forEach((it, i) => {
    const on = it.value === value;
    any = any || on;
    g.buttons[i].setAttribute("aria-checked", String(on));
    g.buttons[i].tabIndex = on ? 0 : -1;
  });
  if (!any && g.buttons[0]) g.buttons[0].tabIndex = 0;
}

radioGroup("greetings", GREETINGS.map((g) => ({ value: g })), "greeting", (b, it) => { b.textContent = it.value; });
// Each drawing chip shows the line art the greeting will draw (drawings.js), not a colour emoji.
const SVG_NS = "http://www.w3.org/2000/svg";
function lineArt(value) {
  const drawing = (window.WELCOME_DRAWINGS || {})[value.codePointAt(0)];
  if (!drawing) { const span = document.createElement("span"); span.textContent = value; return span; }
  const svg = document.createElementNS(SVG_NS, "svg");
  svg.setAttribute("viewBox", "0 0 100 100");
  svg.setAttribute("aria-hidden", "true");
  // Detailed drawings carry their own fine pen; draw those thinner so their lines stay apart at chip size.
  svg.style.strokeWidth = drawing.line ? "3" : "6";
  for (const p of drawing.paths) {
    const path = document.createElementNS(SVG_NS, "path");
    path.setAttribute("d", p.d);
    svg.append(path);
  }
  return svg;
}
radioGroup("emojis", EMOJIS, "emoji", (b, it) => {
  b.setAttribute("aria-label", it.label);
  b.title = it.label;
  if (it.value) b.append(lineArt(it.value));
  else { b.textContent = "None"; b.classList.add("none"); }
});
radioGroup("colors", COLORS, "color", (b, it) => {
  b.setAttribute("aria-label", it.label);
  b.title = it.label;
  if (it.value) b.style.background = it.value; else b.classList.add("auto");
}, (value) => { s.color = value; s.color2 = ""; dirty(); render(); });   // a solid colour ends any gradient
radioGroup("gradients", GRADIENTS, "gradient", (b, it) => {
  b.setAttribute("aria-label", it.label);
  b.title = it.label;
  if (it.value) { const [a, z] = it.value.split("|"); b.style.background = `linear-gradient(135deg, ${a}, ${z})`; }
  else b.classList.add("none");
}, (value) => {
  if (value) [s.color, s.color2] = value.split("|"); else s.color2 = "";
  dirty(); render();
});
radioGroup("fonts", FONTS, "font", (b, it) => {
  b.setAttribute("aria-label", it.label);
  const word = document.createElement("span");
  word.className = "sample";
  word.textContent = "hello";
  word.style.fontFamily = it.family;
  word.style.fontWeight = String(it.weight);
  word.style.fontSize = `${Math.round(20 * (it.scale || 1))}px`;
  const name = document.createElement("span");
  name.className = "font-name";
  name.textContent = it.label;
  b.append(word, name);
});
radioGroup("sizes", SIZES, "size", (b, it) => { b.textContent = it.label; });
radioGroup("backgrounds", BACKGROUNDS, "background", (b, it) => { b.textContent = it.label; });
radioGroup("frequencies", FREQUENCIES, "frequency", (b, it) => { b.textContent = it.label; });

// ---------- tabs (WAI-ARIA APG tabs, automatic activation: arrows, Home and End move and select) ----------
const tabs = [...document.querySelectorAll('[role="tab"]')];
function selectTab(tab, focus) {
  for (const t of tabs) {
    const on = t === tab;
    t.setAttribute("aria-selected", String(on));
    t.tabIndex = on ? 0 : -1;
    $(t.getAttribute("aria-controls")).hidden = !on;
  }
  if (focus) tab.focus();
}
for (const t of tabs) {
  t.addEventListener("click", () => selectTab(t, false));
  t.addEventListener("keydown", (e) => {
    const i = tabs.indexOf(t);
    const next = { ArrowRight: tabs[(i + 1) % tabs.length], ArrowLeft: tabs[(i - 1 + tabs.length) % tabs.length],
      Home: tabs[0], End: tabs[tabs.length - 1] }[e.key];
    if (!next) return;
    e.preventDefault();
    selectTab(next, true);
  });
}

// ---------- state ----------
function set(key, value) { s[key] = value; dirty(); render(); }

function render() {
  syncGroup("greeting", s.greeting);
  syncGroup("emoji", s.emoji);
  syncGroup("color", s.color2 ? null : s.color);
  syncGroup("gradient", s.color2 ? `${s.color}|${s.color2}` : "");
  syncGroup("font", s.font);
  syncGroup("size", s.size);
  syncGroup("background", s.background);
  syncGroup("frequency", s.frequency);
  if (document.activeElement !== $("greeting")) $("greeting").value = s.greeting;
  if (document.activeElement !== $("name")) $("name").value = s.name;
  $("timeOfDay").checked = s.timeOfDay;
  $("caps").checked = s.caps;
  $("onSignIn").checked = s.onSignIn;
  $("onUnlock").checked = s.onUnlock;
  $("duration").value = String(s.durationMs / 1000);
  $("durationOut").textContent = `${(s.durationMs / 1000).toFixed(1).replace(/\.0$/, "")} seconds`;
  $("customColor").value = HEX.test(s.color) ? s.color.toLowerCase() : "#ddbe78";
  $("customColor2").value = HEX.test(s.color2) ? s.color2.toLowerCase() : "#e0904a";
  $("nameHelp").textContent = `Leave empty to use your Windows account name (${accountName}).`;
  $("contrast").textContent = contrastWarning();
  const on = autostart.signIn || autostart.unlock;
  $("autoSummary").textContent = on
    ? `On: ${[autostart.signIn && "sign-in", autostart.unlock && "unlock"].filter(Boolean).join(" and ")}`
    : "Off: turn it on under When";
  $("autostart").textContent = on ? "Turn off" : "Turn on";
  $("autoState").textContent = on
    ? `On. Windows starts Welcome${autostart.signIn ? " when you sign in" : ""}${autostart.signIn && autostart.unlock ? " and" : ""}${autostart.unlock ? " when you unlock" : ""}. Nothing runs in between.`
    : "Off. Turn it on to have Windows start Welcome when you sign in or unlock. Nothing runs in between.";
  schedulePreview();
}

function greetingText() {
  if (!s.timeOfDay) return s.greeting;
  const h = new Date().getHours();
  return h >= 5 && h < 12 ? "Good morning" : h >= 12 && h < 17 ? "Good afternoon" : "Good evening";
}
function nameText() {
  const n = s.name.trim() || accountName;
  return s.caps ? n.toLocaleUpperCase() : n;
}

// ---------- contrast of the chosen colour on the background(s) it will meet ----------
function rgb(hex) { return [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16)); }
function lum(c) {
  const f = (v) => { v /= 255; return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); };
  return 0.2126 * f(c[0]) + 0.7152 * f(c[1]) + 0.0722 * f(c[2]);
}
function ratio(a, b) { const [x, y] = [lum(a), lum(b)].sort((m, n) => n - m); return (x + 0.05) / (y + 0.05); }
// Checks every colour in use (both ends of a gradient) on every background the greeting may meet, and reports the
// weakest pair. The greeting is very large text, so 3:1 is the bar.
function contrastWarning() {
  const colors = [s.color, s.color2].filter((c) => HEX.test(c));
  if (!colors.length) return "";
  const bgs = s.background === "auto" ? ["dark", "light"] : [s.background];
  const weak = [];
  for (const b of bgs) {
    const r = Math.min(...colors.map((c) => ratio(rgb(c), BG[b])));
    if (r < 3) weak.push(`the ${b} background (${r.toFixed(1)}:1, aim for 3:1 or more)`);
  }
  return weak.length ? `Hard to read on ${weak.join(" and ")}.` : "";
}

// ---------- live preview ----------
let previewTimer = 0;
function schedulePreview() { clearTimeout(previewTimer); previewTimer = setTimeout(updatePreview, 250); }
function updatePreview(force) {
  const p = new URLSearchParams({
    g: greetingText(), n: nameText(), e: s.emoji, c: s.color, c2: s.color2, f: s.font, s: s.size, b: s.background,
    d: String(s.durationMs), loop: "1",
  });
  if (force) p.set("r", String(Date.now()));
  // The stage's own label and buttons sit on the preview, so they take its background (settings.css, .stage).
  $("frame").closest(".stage").dataset.bg = s.background;
  $("frame").contentWindow.location.hash = p.toString();
}

// ---------- inputs ----------
$("greeting").addEventListener("input", (e) => { s.greeting = e.target.value; dirty(); render(); });
$("name").addEventListener("input", (e) => { s.name = e.target.value; dirty(); render(); });
for (const id of ["timeOfDay", "caps", "onSignIn", "onUnlock"]) $(id).addEventListener("change", (e) => set(id, e.target.checked));
$("duration").addEventListener("input", (e) => set("durationMs", Math.round(Number(e.target.value) * 1000)));
$("customColor").addEventListener("input", (e) => set("color", e.target.value.toUpperCase()));
// A gradient needs a start colour; if none is chosen yet, start from the colour shown in the first picker.
$("customColor2").addEventListener("input", (e) => {
  if (!HEX.test(s.color)) s.color = $("customColor").value.toUpperCase();
  set("color2", e.target.value.toUpperCase());
});
$("replay").addEventListener("click", () => updatePreview(true));
$("frame").addEventListener("load", () => updatePreview(true));

function status(text, error) { const el = $("status"); el.textContent = text; el.classList.toggle("error", !!error); }
function dirty() { status("Not saved yet."); }

$("form").addEventListener("submit", (e) => {
  e.preventDefault();
  if (!host) { status("Saving works inside the Welcome app."); return; }
  host.postMessage({ type: "save", settings: s });
  status("Saving...");
});
$("fullPreview").addEventListener("click", () => {
  if (host) host.postMessage({ type: "preview", settings: s }); else status("Full-screen preview works inside the Welcome app.");
});
$("autostart").addEventListener("click", () => {
  if (!host) { status("This works inside the Welcome app."); return; }
  host.postMessage({ type: "autostart", on: !(autostart.signIn || autostart.unlock) });
  status("Asking Windows...");
});

if (host) {
  host.addEventListener("message", (e) => {
    const m = e.data;
    if (!m || typeof m !== "object") return;
    if (m.settings) s = { ...s, ...m.settings };
    if (typeof m.accountName === "string") accountName = m.accountName;
    if (m.autostart) autostart = m.autostart;
    render();
    if (m.error) status(m.error, true);
    else if (m.type === "saved") status("Saved.");
    else status("");
  });
  host.postMessage({ type: "load" });
}
render();
status("");

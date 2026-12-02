// Welcome greeting page. Two scenes: the greeting is written by hand (any emoji is drawn as a line drawing and then
// comes to life), the scene lifts away, and the name is written on a clean second screen.
// In the app, Welcome.exe posts the view as JSON (see GreetingForm). Opened any other way (the Settings preview, design
// checks), the view comes from the URL hash: #g=hello&n=STRANGE&e=...&c=%23DDBE78&c2=%23FF6B9A&f=script&s=medium
// &b=dark&d=5000&loop=1, and at=<ms> freezes the animation at that moment. All text goes in with textContent.
"use strict";

// Only the top-level page talks to Welcome.exe; inside the Settings preview (an iframe) it reads the hash instead.
const host = window.top === window && window.chrome && window.chrome.webview;
const root = document.documentElement;
const SVG = "http://www.w3.org/2000/svg";
const $ = (id) => document.getElementById(id);
const HEX = /^#[0-9A-Fa-f]{6}$/;
const TEXT_PRESENTATION = String.fromCodePoint(0xfe0e);   // asks for the single-colour form of an emoji

// Each hand: font family, weight, an outline that thickens thin scripts (in font units at size 100), and a scale
// that evens out how large each font draws at the same size. Missing fonts fall back to Segoe Script; Devanagari
// falls through to Nirmala UI.
// pen: the drawing's line width in font units, matched to how heavy that hand's strokes look.
const FONTS = {
  script: { family: '"Segoe Script"', weight: 700, embolden: 0, scale: 1, pen: 7 },
  flowing: { family: '"Edwardian Script ITC"', weight: 400, embolden: 2.4, scale: 1.55, pen: 3.6 },
  brush: { family: '"Brush Script MT"', weight: 400, embolden: 1.2, scale: 1.3, pen: 5 },
  print: { family: '"Segoe Print"', weight: 700, embolden: 0, scale: 1.05, pen: 6.5 },
  ink: { family: '"Ink Free"', weight: 400, embolden: 1.6, scale: 1.2, pen: 5 },
  elegant: { family: "Gabriola", weight: 400, embolden: 1.8, scale: 1.4, pen: 4.2 },
  clean: { family: '"Segoe UI Variable Display", "Segoe UI"', weight: 600, embolden: 0, scale: 0.95, pen: 7.5 },
};
const SIZES = { small: 0.82, medium: 1, large: 1.18 };

// Timing, in seconds.
const T = { draw: 0.6, stagger: 0.07, life: 1.2, hold1: 0.5, exit: 0.5, gap: 0.12, hold2: 0.9 };

let finishTimer = 0;
let lineCount = 0;

function send(msg) { if (host) host.postMessage(msg); }

// Devanagari block (U+0900 to U+097F), tested by code point so no Hindi letters sit in this file.
function hasDevanagari(s) {
  return Array.from(s).some((c) => { const cp = c.codePointAt(0); return cp >= 0x900 && cp <= 0x97f; });
}

function viewFromHash() {
  const p = new URLSearchParams(location.hash.slice(1));
  const g = p.get("g") || "hello", n = p.has("n") ? p.get("n") : "STRANGE";
  return {
    greeting: g, name: n, emoji: p.get("e") || "", color: p.get("c") || "", color2: p.get("c2") || "",
    font: p.get("f") || "script", size: p.get("s") || "medium", background: p.get("b") || "auto",
    durationMs: Number(p.get("d")) || 5000,
    greetingLang: hasDevanagari(g) ? "hi" : "", nameLang: hasDevanagari(n) ? "hi" : "",
    loop: p.get("loop") === "1", at: p.has("at") ? Number(p.get("at")) : null,
  };
}

function done() {
  if (host) { send("done"); return; }
  root.classList.add("leaving");                         // preview: fade out, then play again if looping
  setTimeout(() => { const v = viewFromHash(); if (v.loop) render(v); }, 900);
}

// Writing takes about 0.17 s per character, between 0.9 and 2.2 s.
function writeSeconds(text) { return Math.min(2.2, Math.max(0.9, Array.from(text).length * 0.17)); }

function el(name, attrs) {
  const e = document.createElementNS(SVG, name);
  for (const [k, v] of Object.entries(attrs || {})) e.setAttribute(k, v);
  return e;
}

// The drawing for an emoji (drawings.js), or null.
function drawingFor(emoji) {
  const cps = Array.from(emoji).map((c) => c.codePointAt(0)).filter((cp) => cp !== 0xfe0f && cp !== 0xfe0e);
  return cps.length === 1 ? (window.WELCOME_DRAWINGS || {})[cps[0]] || null : null;
}

// One written line: <svg class="line"> with a paint gradient, two masks (pen and ink wipes) and two copies of the
// text. A drawing is added after the text as pen strokes grouped by part, so parts can move on their own.
function makeLine(text, emoji, lang) {
  const id = `l${++lineCount}`;
  const svg = el("svg", { class: "line" });
  const drawing = emoji ? drawingFor(emoji) : null;
  if (drawing) emoji = "";
  const defs = el("defs");
  const edge = el("linearGradient", { id: `${id}-edge`, x1: "0", x2: "1", y1: "0", y2: "0" });
  edge.append(el("stop", { offset: "0", "stop-color": "#fff" }), el("stop", { offset: "0.8", "stop-color": "#fff" }),
    el("stop", { offset: "1", "stop-color": "#fff", "stop-opacity": "0" }));
  const paint = el("linearGradient", { id: `${id}-paint`, class: "paint", gradientUnits: "userSpaceOnUse" });
  paint.append(el("stop", { offset: "0", class: "from" }), el("stop", { offset: "1", class: "to" }));
  defs.append(edge, paint);
  const url = `url(#${id}-paint)`;

  const layers = [];
  for (const layer of ["ink", "pen"]) {
    const mask = el("mask", { id: `${id}-${layer}`, maskUnits: "userSpaceOnUse" });
    mask.append(el("rect", { class: `wipe ${layer}-wipe`, fill: `url(#${id}-edge)` }));
    defs.append(mask);
    const t = el("text", { class: layer, mask: `url(#${id}-${layer})`, x: "0", y: "0", stroke: url });
    if (layer === "ink") t.setAttribute("fill", url);
    if (lang) t.setAttribute("lang", lang);
    t.append(document.createTextNode(text));
    if (emoji) {
      const g = el("tspan", { class: "glyph", dx: "30" });
      g.textContent = Array.from(emoji).filter((c) => c.codePointAt(0) !== 0xfe0f).join("") + TEXT_PRESENTATION;
      t.append(g);
    }
    layers.push(t);
  }
  const content = el("g", { class: "content" });
  content.append(...layers);
  if (drawing) {
    const place = el("g", { class: "place" });             // positioned by fitLine
    const figure = el("g", { class: `drawing life-${drawing.life || "none"}`, stroke: url });
    const groups = {};
    drawing.paths.forEach((p, i) => {
      const part = p.part || "main";
      const path = el("path", { d: p.d, pathLength: "1", class: `stroke ${part}` });
      path.style.setProperty("--i", String(i));
      if (part === "rays" || part === "eyes") {
        if (!groups[part]) { groups[part] = el("g", { class: part }); figure.append(groups[part]); }
        groups[part].append(path);
      } else figure.append(path);
    });
    figure.style.setProperty("--n", String(drawing.paths.length));
    if (drawing.line) figure.dataset.line = String(Math.min(8, Math.max(0.5, drawing.line)));
    place.append(figure);
    content.append(place);
  }
  svg.append(defs, content);
  return { svg, drawing };
}

// Fit a line's viewBox, masks and paint to what was drawn, and size it on screen. A mask region defaults to
// -10%..120% of the viewport from the origin, which would cut off the tops of letters (text sits above y = 0).
function fitLine(svg, px, pen) {
  const tb = svg.querySelector("text").getBBox();
  const place = svg.querySelector(".place");
  if (place) {
    // About as tall as the capitals (85 units at size 100), never taller than the line; centred on the letters.
    // Swash fonts have a tall box, so the box alone would make the drawing too big.
    const size = Math.min(tb.height * 0.92, 85);
    place.setAttribute("transform",
      `translate(${tb.x + tb.width + size * 0.22} ${tb.y + (tb.height - size) / 2}) scale(${size / 100})`);
    // A drawing has more lines in less space than a letter, so its pen is a little lighter than the letters'. A
    // detailed drawing sets its own fine pen (in letter units) instead, the same in every font, so its lines never
    // run together under a heavy script pen.
    const line = Number(place.firstChild.dataset.line) || pen * 0.85;
    place.firstChild.style.setProperty("--sw", `${(line * 100) / size}`);
  }
  const b = svg.querySelector(".content").getBBox();
  const pad = 18;
  const box = { x: b.x - pad, y: b.y - pad, w: b.width + pad * 2, h: b.height + pad * 2 };
  svg.setAttribute("viewBox", `${box.x} ${box.y} ${box.w} ${box.h}`);
  for (const m of svg.querySelectorAll("mask")) {
    m.setAttribute("x", String(box.x)); m.setAttribute("y", String(box.y));
    m.setAttribute("width", String(box.w * 1.3)); m.setAttribute("height", String(box.h));
  }
  // The wipe's soft edge is its last 20%; ending at 1.3x the width keeps that edge past the last letter.
  for (const r of svg.querySelectorAll(".wipe")) {
    r.setAttribute("x", String(box.x)); r.setAttribute("y", String(box.y));
    r.setAttribute("height", String(box.h)); r.setAttribute("width", String(box.w * 1.3));
  }
  const paint = svg.querySelector(".paint");
  paint.setAttribute("x1", String(b.x)); paint.setAttribute("x2", String(b.x + b.width));
  paint.setAttribute("y1", "0"); paint.setAttribute("y2", "0");
  svg.style.setProperty("--wipe-w", `${box.w * 1.3}px`);
  svg.style.setProperty("--dash", "640");                // a script letter's outline at size 100 is 250 to 600 long
  svg.dataset.w = String(box.w); svg.dataset.h = String(box.h); svg.dataset.px = String(px);
  sizeLine(svg);
}

// On screen the line is drawn at its font size, shrunk if needed to stay inside the screen.
function sizeLine(svg) {
  const w = Number(svg.dataset.w), h = Number(svg.dataset.h), k0 = Number(svg.dataset.px) / 100;
  const k = Math.min(k0, (innerWidth * 0.88) / w, (innerHeight * 0.7) / h);
  svg.style.width = `${w * k}px`;
  svg.style.height = `${h * k}px`;
}

function fontPx(kind, v) {
  const f = FONTS[v.font] || FONTS.script, s = SIZES[v.size] || 1;
  // Each scene has the screen to itself, so the words are set large; sizeLine keeps long ones inside the screen.
  const base = kind === "greeting" ? Math.min(380, Math.max(110, innerWidth * 0.2))
                                   : Math.min(320, Math.max(96, innerWidth * 0.16));
  return base * s * f.scale;
}

function scene(cls, line) {
  const d = document.createElement("div");
  d.className = `scene ${cls}`;
  d.append(line);
  return d;
}

async function render(v) {
  clearTimeout(finishTimer);
  root.classList.remove("play", "leaving");
  if (v.background === "light" || v.background === "dark") root.dataset.bg = v.background; else delete root.dataset.bg;
  const c1 = HEX.test(v.color || "") ? v.color : "", c2 = c1 && HEX.test(v.color2 || "") ? v.color2 : "";
  if (c1) root.style.setProperty("--user-ink", c1); else root.style.removeProperty("--user-ink");
  if (c2) root.style.setProperty("--user-ink2", c2); else root.style.removeProperty("--user-ink2");
  const f = FONTS[v.font] || FONTS.script;
  root.style.setProperty("--family", f.family);
  root.style.setProperty("--weight", String(f.weight));
  root.style.setProperty("--embolden", `${f.embolden}px`);

  const greeting = String(v.greeting || ""), name = String(v.name || ""), emoji = String(v.emoji || "");
  const lockup = $("lockup");
  lockup.textContent = "";
  const one = makeLine(greeting, emoji, v.greetingLang);
  const first = scene("first", one.svg);
  lockup.append(first);
  const second = name ? scene("second", makeLine(name, "", v.nameLang).svg) : null;
  if (second) lockup.append(second);
  $("sentence").textContent = [greeting, name].filter(Boolean).join(", ");

  // Scene timings (seconds from the start).
  const w1 = writeSeconds(greeting + (one.drawing ? "" : emoji));
  let written1 = w1 + 0.4;
  if (one.drawing) {
    const drawAt = w1 * 0.85, drawLen = T.draw + T.stagger * (one.drawing.paths.length - 1);
    first.style.setProperty("--draw-at", `${drawAt.toFixed(2)}s`);
    first.style.setProperty("--life-at", `${(drawAt + drawLen + 0.05).toFixed(2)}s`);
    written1 = drawAt + drawLen + 0.05 + T.life;
  }
  first.style.setProperty("--write", `${w1}s`);
  first.style.setProperty("--at", "0s");
  const chosen = Math.min(10, Math.max(1.5, (Number(v.durationMs) || 5000) / 1000));
  let total;
  if (second) {
    const w2 = writeSeconds(name);
    const least = written1 + T.hold1 + T.exit + T.gap + w2 + 0.4 + T.hold2;
    total = Math.max(chosen, least);
    const out = written1 + T.hold1 + (total - least) * 0.4;
    first.style.setProperty("--out", `${out.toFixed(2)}s`);
    first.classList.add("leaves");
    second.style.setProperty("--write", `${w2}s`);
    second.style.setProperty("--at", `${(out + T.exit + T.gap).toFixed(2)}s`);
  } else {
    total = Math.max(chosen, written1 + T.hold2);
  }

  try { await document.fonts.ready; } catch (e) { /* fonts are local; draw with whatever is ready */ }
  fitLine(one.svg, fontPx("greeting", v), f.pen);
  if (second) fitLine(second.firstChild, fontPx("name", v), f.pen);
  void root.offsetWidth;                                 // restart the CSS animations
  root.classList.add("play");
  if (!host && Number.isFinite(v.at)) {
    document.getAnimations().forEach((a) => { a.pause(); a.currentTime = v.at; });
    return;
  }
  send("ready");
  finishTimer = setTimeout(done, total * 1000);
}

function dismiss() { clearTimeout(finishTimer); done(); }

addEventListener("resize", () => document.querySelectorAll(".line").forEach((s) => { if (s.dataset.w) sizeLine(s); }));
if (host) {
  host.addEventListener("message", (e) => { if (e.data && typeof e.data === "object") render(e.data); });
  addEventListener("keydown", dismiss);
  addEventListener("mousedown", dismiss);
} else {
  addEventListener("hashchange", () => render(viewFromHash()));
  render(viewFromHash());
}

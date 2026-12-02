// Line drawings used in place of emoji, keyed by code point, on a 100 x 100 grid. All are original drawings made for
// Welcome. Each is drawn stroke by stroke after the greeting, then plays its "life" motion once (see greet.css).
// Parts: plain strokes trace first; "accent" strokes (glints, motion marks) flicker during the life motion; "eyes"
// blink; "rays" turn. Emoji not listed here are drawn from the single-colour outlines in Segoe UI Symbol.
"use strict";

window.WELCOME_DRAWINGS = {
  // Folded hands: two palms pressed together, thumbs along the front, cuffs, and three glints on each side.
  0x1f64f: {
    life: "press",
    paths: [
      { d: "M35 86 C30 78 26.5 68 27.5 58 C28.5 46 35 32 42 19 C44.5 14.5 48 12.5 50 14" },
      { d: "M65 86 C70 78 73.5 68 72.5 58 C71.5 46 65 32 58 19 C55.5 14.5 52 12.5 50 14" },
      { d: "M50 14 L50 50" },
      { d: "M35.5 46 C38.5 38 42 30 46 22.5" },
      { d: "M64.5 46 C61.5 38 58 30 54 22.5" },
      { d: "M35 73 C39.5 67 43.5 61 46 55 C47 52 48.5 50.5 50 51" },
      { d: "M65 73 C60.5 67 56.5 61 54 55 C53 52 51.5 50.5 50 51" },
      { d: "M50 62 L50 86" },
      { d: "M31.5 86.5 C38 84 45 85 50 89.5 C55 85 62 84 68.5 86.5" },
      { d: "M27 17 L32.5 23", part: "accent" },
      { d: "M19.5 30 L26.5 33", part: "accent" },
      { d: "M17.5 45 L24.5 45", part: "accent" },
      { d: "M73 17 L67.5 23", part: "accent" },
      { d: "M80.5 30 L73.5 33", part: "accent" },
      { d: "M82.5 45 L75.5 45", part: "accent" },
    ],
  },
  // Waving hand: open palm, four fingers and a thumb, with two motion arcs.
  0x1f44b: {
    life: "wave",
    paths: [
      { d: "M40 90 C30 84 26 70 29 56 L32 32 C32.5 26 40 26 40.5 32 L42 48 L45 22 C46 15 54 15 54 22 L53.5 46 L58 25 C59.5 19 67 20 66 27 L62.5 49 L68.5 39 C71.5 34 78.5 37 76.5 43 L69 63 C65 77 58 90 48 92 C45 92.5 42.5 91.5 40 90" },
      { d: "M17 36 C13.5 43 13.5 50 17 57", part: "accent" },
      { d: "M85 17 C90 22 92 29 90.5 36", part: "accent" },
    ],
  },
  // Heart, with a small glint.
  0x2764: {
    life: "beat",
    paths: [
      { d: "M50 86 C30 72 14 58 14 38 C14 26 23 18 33 18 C41 18 47 23 50 30 C53 23 59 18 67 18 C77 18 86 26 86 38 C86 58 70 72 50 86" },
      { d: "M24 38 C24 32 27.5 28 32 27", part: "accent" },
    ],
  },
  // Sparkles: one large and two small four-point stars.
  0x2728: {
    life: "twinkle",
    paths: [
      { d: "M42 16 C44 37 49 43 70 46 C49 49 44 55 42 76 C40 55 35 49 14 46 C35 43 40 37 42 16" },
      { d: "M75 10 C76 18 78 20.5 85 21.5 C78 22.5 76 25 75 33 C74 25 72 22.5 65 21.5 C72 20.5 74 18 75 10" },
      { d: "M75 62 C76 68.5 77.5 70 83 71 C77.5 72 76 73.5 75 80 C74 73.5 72.5 72 67 71 C72.5 70 74 68.5 75 62" },
    ],
  },
  // Sun: a disc and eight rays.
  0x2600: {
    life: "spin",
    paths: [
      { d: "M68 50 A18 18 0 1 1 32 50 A18 18 0 1 1 68 50" },
      { d: "M50 24 L50 13", part: "rays" }, { d: "M68.4 31.6 L76.2 23.8", part: "rays" },
      { d: "M76 50 L87 50", part: "rays" }, { d: "M68.4 68.4 L76.2 76.2", part: "rays" },
      { d: "M50 76 L50 87", part: "rays" }, { d: "M31.6 68.4 L23.8 76.2", part: "rays" },
      { d: "M24 50 L13 50", part: "rays" }, { d: "M31.6 31.6 L23.8 23.8", part: "rays" },
    ],
  },
  // Crescent moon with a small star.
  0x1f319: {
    life: "rock",
    paths: [
      { d: "M60 14 C42 17 28 32 28 52 C28 72 44 87 64 87 C72 87 79 84 84 79 C80 80.5 76 81 72 81 C54 81 39 66 39 48 C39 33 47 21 60 14" },
      { d: "M76 26 L76 38", part: "accent" },
      { d: "M70 32 L82 32", part: "accent" },
    ],
  },
  // Star, with two glints.
  0x2b50: {
    life: "twinkle",
    paths: [
      { d: "M50 14 L59 39.5 L86 40.5 L64.6 57 L72.2 83 L50 67.8 L27.8 83 L35.4 57 L14 40.5 L41 39.5 Z" },
      { d: "M36 30 L32 24", part: "accent" },
      { d: "M64 30 L68 24", part: "accent" },
    ],
  },
  // Smiling face.
  0x263a: {
    life: "blink",
    paths: [
      { d: "M84 50 A34 34 0 1 1 16 50 A34 34 0 1 1 84 50" },
      { d: "M39 38 L39 46", part: "eyes" },
      { d: "M61 38 L61 46", part: "eyes" },
      { d: "M33 58 C39 70 61 70 67 58" },
    ],
  },
};

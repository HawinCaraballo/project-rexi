// Revisiones automáticas del prototipo (punto 12 del sistema de diseño).
//
//   npm run check:layout  → sin scroll horizontal de página y ningún control fuera de su caja, a 390, 768 y 1280 px
//   npm run check:focus   → el anillo de foco de cada elemento interactivo mide 3:1 o más contra su fondo (390 y 1280)
//   npm run check:a11y    → axe sin infracciones serias ni críticas (390 y 1280)
//   npm run check:texto   → con la letra al 200 % (raíz a 32 px), nada se sale de su caja ni se corta (390 y 1280)
//   npm run check:contraste → en alto contraste de Windows cada campo conserva su borde y cada opción dice si está elegida (390 y 1280)
//   npm run check:consistencia → estados siempre en chip, chips de una columna del mismo ancho, modales con máximo 2 botones
//                                y días y meses con mayúscula inicial
//                                en el pie (auditoría visual del 2026-12-13; 390 y 1280)
//
// Recorre todas las rutas que Next.js generó en el último `next build` (.next/prerender-manifest.json).
// Si no se pasa CHECK_URL, levanta `next start` en un puerto libre y lo apaga al terminar.
// Usa el Chrome instalado en el equipo (playwright-core no descarga navegadores).
// Opcional: CHECK_DETALLE=1 muestra el HTML del primer caso de cada infracción de axe.
// Opcional: CHECK_RUTAS="/residente/inicio,/porteria" para revisar solo algunas rutas.
import { spawn } from "node:child_process";
import { readFileSync, readdirSync, existsSync } from "node:fs";
import { createRequire } from "node:module";
import { fileURLToPath } from "node:url";
import { chromium } from "playwright-core";

const require = createRequire(import.meta.url);
const modo = process.argv[2];
if (!["layout", "focus", "a11y", "texto", "contraste", "consistencia"].includes(modo)) {
  console.error("Uso: node scripts/check-ui.mjs layout|focus|a11y|texto|contraste|consistencia");
  process.exit(2);
}

// fileURLToPath y no .pathname: en Windows .pathname da «/C:/…» y no encuentra el build.
const raiz = fileURLToPath(new URL("..", import.meta.url));
const manifiesto = `${raiz}.next/prerender-manifest.json`;
if (!existsSync(manifiesto)) {
  console.error("Falta el build: corre `npx next build` antes.");
  process.exit(2);
}
let rutas = Object.keys(JSON.parse(readFileSync(manifiesto, "utf8")).routes)
  .filter((r) => !/_not-found|^\/_|\.(txt|ico|xml|png)$/.test(r))
  .sort();
if (process.env.CHECK_RUTAS) rutas = process.env.CHECK_RUTAS.split(",").map((r) => r.trim());

const anchos = modo === "layout" ? [390, 768, 1280] : [390, 1280];

// ---------- servidor ----------
let servidor;
let base = process.env.CHECK_URL;
async function levantar() {
  if (base) return;
  const puerto = 3019;
  base = `http://localhost:${puerto}`;
  servidor = spawn("npx", ["next", "start", "-p", String(puerto)], { cwd: raiz, stdio: "ignore", shell: process.platform === "win32" });
  for (let i = 0; i < 60; i++) {
    try {
      const r = await fetch(base);
      if (r.ok) return;
    } catch {}
    await new Promise((r) => setTimeout(r, 500));
  }
  throw new Error("El servidor no respondió en 30 s");
}
const apagar = () => servidor?.kill();

// ---------- navegador ----------
async function navegador() {
  try {
    return await chromium.launch({ channel: "chrome" });
  } catch {
    return await chromium.launch();
  }
}

// ---------- revisiones (se ejecutan dentro de la página) ----------
function revisarLayout() {
  const problemas = [];
  const doc = document.documentElement;
  if (doc.scrollWidth > doc.clientWidth + 1) problemas.push(`scroll horizontal de página: ${doc.scrollWidth - doc.clientWidth} px`);
  const visible = (el) => {
    const r = el.getBoundingClientRect();
    const cs = getComputedStyle(el);
    return r.width > 1 && r.height > 1 && cs.visibility !== "hidden" && cs.opacity !== "0";
  };
  const tieneCaja = (el) => {
    const cs = getComputedStyle(el);
    const fondo = cs.backgroundColor !== "rgba(0, 0, 0, 0)" && cs.backgroundColor !== "transparent";
    const borde = ["Top", "Right", "Bottom", "Left"].some((l) => parseFloat(cs[`border${l}Width`]) > 0 && cs[`border${l}Style`] !== "none");
    return fondo || borde;
  };
  const nombre = (el) => (el.getAttribute("aria-label") || el.textContent || el.getAttribute("name") || el.tagName).trim().replace(/\s+/g, " ").slice(0, 40);
  for (const el of document.querySelectorAll("input, select, textarea, label, button")) {
    if (!visible(el) || el.closest("[data-wireframe]")) continue;
    let caja = el.parentElement;
    while (caja && caja !== document.body && !tieneCaja(caja)) caja = caja.parentElement;
    if (!caja || caja === document.body) continue;
    const r = el.getBoundingClientRect();
    const c = caja.getBoundingClientRect();
    const fuera = Math.max(r.right - c.right, c.left - r.left, r.bottom - c.bottom, c.top - r.top);
    if (fuera > 1) { problemas.push(`«${nombre(el)}» sale ${Math.round(fuera)} px de su caja`); continue; }
    // Control escondido detrás del scroll horizontal de una tabla: no se ve sin desplazar.
    for (let n = el.parentElement; n && n !== document.body; n = n.parentElement) {
      const ox = getComputedStyle(n).overflowX;
      if (ox === "visible") continue;
      const v = n.getBoundingClientRect();
      const oculto = r.right - v.right;
      if (oculto > 1) problemas.push(`«${nombre(el)}» queda escondido ${Math.round(oculto)} px a la derecha (hay que desplazar)`);
      break;
    }
  }
  return problemas;
}

// Texto cortado: una caja con overflow escondido cuyo texto no cabe. Se exceptúan los puntos suspensivos y el sr-only.
function revisarRecorte() {
  const problemas = [];
  for (const el of document.querySelectorAll("body *")) {
    if (el.closest("[data-wireframe]")) continue;
    const texto = [...el.childNodes].some((n) => n.nodeType === 3 && n.textContent.trim());
    if (!texto) continue;
    const cs = getComputedStyle(el);
    const esconde = [cs.overflowX, cs.overflowY].some((o) => o === "hidden" || o === "clip");
    if (!esconde || cs.textOverflow === "ellipsis" || cs.webkitLineClamp !== "none" || el.clientWidth <= 1) continue;
    const r = el.getBoundingClientRect();
    if (r.width <= 1 || r.height <= 1) continue;
    if (el.scrollHeight > el.clientHeight + 2 || el.scrollWidth > el.clientWidth + 2)
      problemas.push(`«${el.textContent.trim().replace(/\s+/g, " ").slice(0, 40)}» se corta`);
  }
  return problemas;
}

// Consistencia visual (auditoría del 2026-12-13): lo que la accesibilidad no mide.
//  - Un estado conocido nunca va en texto plano: `Estado` marca con data-estado-sin-tono el texto que no reconoce,
//    y un «| Por aprobar» suelto en un párrafo es un estado sin chip.
//  - En una columna de estado de una tabla, todos los chips miden lo mismo.
function revisarConsistencia() {
  const problemas = [];
  for (const el of document.querySelectorAll("[data-estado-sin-tono]")) {
    if (el.closest("[data-wireframe]")) continue;
    problemas.push(`estado sin chip: «${el.textContent.trim().slice(0, 40)}»`);
  }
  const suelto = /\|\s*(Por aprobar|Pendiente|Aprobad[oa]|Rechazad[oa]|Confirmad[oa]|Vencid[oa]|En mora|Activ[oa])\b/;
  // Días y meses con mayúscula inicial (CEO, 2026-12-14): «15 Dic», «Lunes 4 de Enero», «Lun a Vie».
  const mes = "ene|feb|mar|abr|may|jun|jul|ago|sep|sept|oct|nov|dic|enero|febrero|marzo|abril|mayo|junio|julio|agosto|septiembre|octubre|noviembre|diciembre";
  const dia = "lun|mar|mié|jue|vie|sáb|dom|lunes|martes|miércoles|jueves|viernes|sábado|domingo";
  const fechaMinuscula = new RegExp(`\\b\\d{1,2}( de)? (${mes})(?![\\p{L}])|(?<![\\p{L}])(${dia}) (\\d{1,2}\\b|a (${dia}))|(?<![\\p{L}])(${mes}) de \\d{4}|\\b(el|los|en|de) (${dia}|${mes.split("|").filter((m) => m.length > 4).join("|")})(?![\\p{L}])`, "u");
  const recorrer = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
  for (let n = recorrer.nextNode(); n; n = recorrer.nextNode()) {
    const el = n.parentElement;
    if (!el || el.closest("[data-estado], [data-wireframe], script, style")) continue;
    if (suelto.test(n.textContent)) problemas.push(`estado en texto plano: «${n.textContent.trim().slice(0, 50)}»`);
    const f = n.textContent.match(fechaMinuscula);
    if (f) problemas.push(`fecha en minúscula: «${f[0]}» (días y meses van con mayúscula inicial)`);
  }
  for (const tabla of document.querySelectorAll("table")) {
    if (!tabla.getBoundingClientRect().width) continue;
    const columnas = new Map();
    for (const fila of tabla.querySelectorAll("tbody tr")) {
      [...fila.children].forEach((celda, i) => {
        const chip = celda.querySelector(":scope > [data-estado]");
        if (!chip) return;
        if (!columnas.has(i)) columnas.set(i, []);
        columnas.get(i).push(Math.round(chip.getBoundingClientRect().width));
      });
    }
    for (const [i, anchos] of columnas) {
      if (anchos.length > 1 && Math.max(...anchos) - Math.min(...anchos) > 1)
        problemas.push(`chips de distinto ancho en la columna ${i + 1} de «${tabla.querySelector("caption")?.textContent ?? "tabla"}»`);
    }
  }
  return problemas;
}

// Pie de modal con más de 2 botones (revisión del código: los modales cerrados no se ven en la página).
function revisarPiesDeModal() {
  const problemas = [];
  const recorrer = (dir) => {
    for (const f of readdirSync(dir, { withFileTypes: true })) {
      const p = `${dir}/${f.name}`;
      if (f.isDirectory()) recorrer(p);
      else if (/\.tsx$/.test(f.name) && !/ \d+\.tsx$/.test(f.name) && !p.includes("/componentes/")) {
        const s = readFileSync(p, "utf8");
        for (const m of s.matchAll(/footer=\{/g)) {
          let i = m.index + m[0].length, d = 1;
          for (; d && i < s.length; i++) d += s[i] === "{" ? 1 : s[i] === "}" ? -1 : 0;
          // Las ramas de un condicional (a ? <>…</> : <>…</>) se cuentan por separado.
          for (const rama of s.slice(m.index, i).split(/\)\s*:\s*\(/)) {
            const n = (rama.match(/<(Button|ButtonLink)\b/g) ?? []).length;
            if (n > 2) problemas.push(`${p.replace(raiz, "")}:${s.slice(0, m.index).split("\n").length} pie de modal con ${n} botones (máximo 2; la destructiva va en \`destructive\`)`);
          }
        }
      }
    }
  };
  recorrer(`${raiz}src/app`);
  return problemas;
}

// Alto contraste (forced-colors): el sistema pinta todos los fondos del color de la página y quita las sombras.
// globals.css dibuja un contorno del sistema en los enlaces y botones con fondo propio y en la página actual del menú.
// Aquí se revisa lo que esa regla no cubre: cada campo de texto debe tener borde propio o en su caja (label o contenedor).
function revisarContraste(detalle) {
  const problemas = [];
  const nombre = (el) => (el.getAttribute("aria-label") || el.getAttribute("placeholder") || el.getAttribute("name") || el.tagName).trim().slice(0, 40);
  const borde = (n) => {
    const cs = getComputedStyle(n);
    return ["Top", "Right", "Bottom", "Left"].every((l) => parseFloat(cs[`border${l}Width`]) > 0 && cs[`border${l}Style`] !== "none");
  };
  for (const el of document.querySelectorAll("input:not([type=hidden]):not([type=checkbox]):not([type=radio]):not([type=file]), select, textarea")) {
    if (el.closest("[data-wireframe]")) continue;
    const r = el.getBoundingClientRect();
    if (r.width <= 1 || r.height <= 1 || getComputedStyle(el).visibility === "hidden") continue;
    if (borde(el) || (el.parentElement && borde(el.parentElement)) || (el.parentElement?.parentElement && borde(el.parentElement.parentElement))) continue;
    problemas.push(`«${nombre(el)}» no tiene borde: en alto contraste no se ve el campo` + (detalle ? `\n      ${el.outerHTML.slice(0, 200)}` : ""));
  }
  // Selector segmentado, casillas y pestañas: el seleccionado debe decirlo con un atributo que la regla de globals.css pinte.
  for (const el of document.querySelectorAll("[role=tab], [role=radio]:not(input)")) {
    if (el.closest("[data-wireframe]")) continue;
    const marcado = el.getAttribute("aria-selected") ?? el.getAttribute("aria-checked");
    if (marcado === null) problemas.push(`«${(el.textContent || "").trim().slice(0, 40)}» no dice si está seleccionado (aria-selected o aria-checked)`);
  }
  return problemas;
}

function revisarFoco() {
  const lum = ([r, g, b]) => {
    const f = (v) => ((v /= 255) <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4);
    return 0.2126 * f(r) + 0.7152 * f(g) + 0.0722 * f(b);
  };
  const rgb = (s) => (s.match(/[\d.]+/g) || []).map(Number);
  const contraste = (a, b) => {
    const [x, y] = [lum(a), lum(b)].sort((m, n) => n - m);
    return (x + 0.05) / (y + 0.05);
  };
  const fondoDe = (el) => {
    for (let n = el; n; n = n.parentElement) {
      const c = rgb(getComputedStyle(n).backgroundColor);
      if (c.length >= 3 && (c[3] === undefined || c[3] > 0.5)) return c.slice(0, 3);
    }
    return [255, 255, 255];
  };
  const sel = 'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';
  const problemas = [];
  for (const el of document.querySelectorAll(sel)) {
    const r = el.getBoundingClientRect();
    if (r.width < 1 || r.height < 1 || getComputedStyle(el).visibility === "hidden" || el.closest("[data-wireframe], [inert], [aria-hidden='true']")) continue;
    el.focus({ focusVisible: true, preventScroll: true });
    if (document.activeElement !== el) continue;
    // El anillo puede estar en el elemento o en su contenedor (has-focus-visible).
    let anillo = null;
    for (let n = el, i = 0; n && i < 3; n = n.parentElement, i++) {
      const cs = getComputedStyle(n);
      if (cs.outlineStyle !== "none" && parseFloat(cs.outlineWidth) > 0) { anillo = { color: rgb(cs.outlineColor), nodo: n }; break; }
      if (cs.boxShadow && cs.boxShadow !== "none") { anillo = { color: rgb(cs.boxShadow), nodo: n }; break; }
    }
    const nombre = (el.getAttribute("aria-label") || el.textContent || el.getAttribute("name") || el.tagName).trim().replace(/\s+/g, " ").slice(0, 40);
    if (!anillo) { problemas.push(`«${nombre}» sin foco visible`); continue; }
    const fondo = fondoDe(anillo.nodo.parentElement || anillo.nodo);
    const c = contraste(anillo.color.slice(0, 3), fondo);
    if (c < 3) problemas.push(`«${nombre}» foco ${c.toFixed(2)}:1`);
  }
  document.activeElement?.blur?.();
  return problemas;
}

// ---------- recorrido ----------
const axeFuente = modo === "a11y" ? readFileSync(require.resolve("axe-core/axe.min.js"), "utf8") : "";
const resultado = [];
let navegadorAbierto;
try {
  await levantar();
  navegadorAbierto = await navegador();
  for (const ancho of anchos) {
    const contexto = await navegadorAbierto.newContext({
      viewport: { width: ancho, height: 900 },
      reducedMotion: "reduce",
    });
    const pagina = await contexto.newPage();
    for (const ruta of rutas) {
      await pagina.goto(base + ruta, { waitUntil: "networkidle" });
      let problemas;
      if (modo === "layout") problemas = await pagina.evaluate(revisarLayout);
      else if (modo === "texto") {
        await pagina.addStyleTag({ content: "html { font-size: 200% !important; }" });
        await pagina.waitForTimeout(150);
        problemas = [...(await pagina.evaluate(revisarLayout)), ...(await pagina.evaluate(revisarRecorte))];
      } else if (modo === "contraste") problemas = await pagina.evaluate(revisarContraste, Boolean(process.env.CHECK_DETALLE));
      else if (modo === "focus") problemas = await pagina.evaluate(revisarFoco);
      else if (modo === "consistencia") problemas = await pagina.evaluate(revisarConsistencia);
      else {
        await pagina.addScriptTag({ content: axeFuente });
        const r = await pagina.evaluate(async (detalle) => {
          const res = await window.axe.run(document, {
            runOnly: { type: "tag", values: ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"] },
            exclude: [["[data-wireframe]"]],
          });
          return res.violations.filter((v) => ["serious", "critical"].includes(v.impact)).map((v) => `${v.id} (${v.impact}) × ${v.nodes.length}: ${v.help}` + (detalle ? `\n      ${v.nodes[0].html.slice(0, 220)}` : ""));
        }, Boolean(process.env.CHECK_DETALLE));
        problemas = r;
      }
      if (problemas.length) resultado.push({ ruta, ancho, problemas: [...new Set(problemas)] });
    }
    await contexto.close();
  }
} finally {
  await navegadorAbierto?.close();
  apagar();
}

if (modo === "consistencia") {
  const pies = revisarPiesDeModal();
  if (pies.length) resultado.push({ ruta: "(código)", ancho: "-", problemas: pies });
}

const vistas = rutas.length * anchos.length;
const total = resultado.reduce((n, r) => n + r.problemas.length, 0);
for (const r of resultado) {
  console.log(`\n${r.ruta} @ ${r.ancho}`);
  for (const p of r.problemas.slice(0, 12)) console.log(`  - ${p}`);
  if (r.problemas.length > 12) console.log(`  … y ${r.problemas.length - 12} más`);
}
console.log(`\ncheck:${modo}: ${vistas} vistas (${rutas.length} rutas × ${anchos.join(", ")} px), ${total} problemas en ${resultado.length} vistas.`);
process.exit(total ? 1 : 0);

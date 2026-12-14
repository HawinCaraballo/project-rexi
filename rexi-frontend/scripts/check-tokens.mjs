// Revisa que globals.css y tokens/tokens.json digan lo mismo (paso 7 del sistema de diseño).
// Falla si una variable CSS no está en tokens.json, si un token apunta a una variable que no existe
// o si el valor no coincide. Uso: npm run tokens:check
import { readFileSync } from "node:fs";

const tokens = JSON.parse(readFileSync(new URL("../tokens/tokens.json", import.meta.url), "utf8"));
const css = readFileSync(new URL("../src/app/globals.css", import.meta.url), "utf8");

const flat = new Map();
(function walk(node, path) {
  if (!node || typeof node !== "object") return;
  if ("$value" in node) flat.set(path.join("."), node);
  for (const [k, v] of Object.entries(node)) if (!k.startsWith("$")) walk(v, [...path, k]);
})(tokens, []);

const resolve = (v) => {
  let seen = 0;
  while (typeof v === "string" && v.startsWith("{") && seen++ < 10) v = flat.get(v.slice(1, -1))?.$value;
  return v;
};
// Los tamaños de letra van en rem en globals.css (punto 15): 16 px = 1 rem.
const norm = (v) =>
  (Array.isArray(v) ? `cubic-bezier(${v.join(", ")})` : String(v))
    .toLowerCase()
    .replace(/\s+/g, " ")
    .trim()
    .replace(/^([\d.]+)rem$/, (_, n) => `${parseFloat(n) * 16}px`);

// Primera definición de cada variable (la de celular cuando hay media query).
const cssVars = new Map();
for (const m of css.matchAll(/(--[a-z0-9-]+):\s*([^;]+);/g)) {
  if (m[1].endsWith("-*") || m[1].includes("--line-height") || cssVars.has(m[1])) continue;
  cssVars.set(m[1], m[2].trim());
}
// Variables de Tailwind o del navegador que no son decisiones de diseño.
const ignorar = new Set(["--color-transparent", "--color-current", "--spacing-page", "--spacing-card", "--spacing-gutter"]);

const errores = [];
const usadas = new Set();
for (const [path, node] of flat) {
  const web = node.$extensions?.codeSyntax?.web;
  if (!web || !web.startsWith("--") || web.includes("*")) continue;
  usadas.add(web);
  if (!cssVars.has(web)) { errores.push(`${path}: ${web} no existe en globals.css`); continue; }
  if (/tablet|desktop/.test(path) && /margin|gutter/.test(path)) continue; // cambian por media query
  const valor = resolve(node.$value);
  if (typeof valor === "object" && (!Array.isArray(valor) || typeof valor[0] === "object")) continue; // tipografía y sombras compuestas
  if (norm(valor) !== norm(cssVars.get(web)) && !cssVars.get(web).startsWith("var(")) {
    errores.push(`${path}: tokens.json dice ${norm(valor)} y globals.css dice ${cssVars.get(web)}`);
  }
}
for (const v of cssVars.keys()) if (!usadas.has(v) && !ignorar.has(v)) errores.push(`${v} está en globals.css y no en tokens.json`);

// Roles de texto: «Manrope 600 40/48; celular 32/40» contra el @utility type-* de globals.css.
const familia = { Manrope: "var(--font-display)", Inter: "var(--font-body)" };
const roles = new Set();
for (const [path, node] of flat) {
  const web = node.$extensions?.codeSyntax?.web;
  if (!web?.startsWith("type-")) continue;
  roles.add(web);
  const bloque = css.match(new RegExp(`@utility ${web} \\{([\\s\\S]*?)\\n\\}`))?.[1];
  if (!bloque) { errores.push(`${path}: ${web} no existe en globals.css`); continue; }
  const m = String(node.$value).match(/^(\w+) (\d+) (\d+)\/(\d+)(?:; celular (\d+)\/(\d+))?/);
  if (!m) { errores.push(`${path}: no se entiende «${node.$value}»`); continue; }
  const [, fam, peso, tam, lin, tamCel, linCel] = m;
  const base = bloque.split("@media")[0];
  // Los tamaños van en rem en globals.css (punto 15); se comparan en px con 16 px = 1 rem.
  const aPx = (v) => v?.replace(/^([\d.]+)rem$/, (_, n) => `${parseFloat(n) * 16}px`);
  const prop = (txt, p) => aPx(txt.match(new RegExp(`${p}:\\s*([^;]+);`))?.[1].trim());
  const media = bloque.split("@media")[1] ?? "";
  const esperado = { "font-family": familia[fam], "font-weight": peso, "font-size": `${tamCel ?? tam}px`, "line-height": `${linCel ?? lin}px` };
  for (const [p, v] of Object.entries(esperado)) if (prop(base, p) !== v) errores.push(`${path}: tokens.json dice ${p} ${v} y ${web} dice ${prop(base, p)}`);
  if (tamCel && (prop(media, "font-size") !== `${tam}px` || prop(media, "line-height") !== `${lin}px`)) errores.push(`${path}: el tamaño desde tablet no coincide con ${web}`);
}
for (const m of css.matchAll(/@utility (type-[a-z0-9-]+) \{/g)) if (!roles.has(m[1])) errores.push(`${m[1]} está en globals.css y no en tokens.json`);

if (errores.length) {
  console.error(`Tokens desincronizados (${errores.length}):\n- ${errores.join("\n- ")}`);
  process.exit(1);
}
console.log(`Tokens sincronizados: ${usadas.size} variables y ${roles.size} roles de texto.`);

#!/usr/bin/env node
/**
 * Phase 1: Compile TypeScript to JavaScript using esbuild.
 * Replaces Microsoft.TypeScript.MSBuild. Output matches tsconfig (wwwroot/scripts).
 * Excludes .d.ts and typings. Run before esbuild-bundle.mjs.
 *
 * After emit, qualifies cross-file WarriorsGuild namespace references. esbuild leaves
 * bare identifiers (new Foo / extends Foo / Foo.bar) that tsc would emit as
 * WarriorsGuild.Foo — which breaks concatenated non-module bundles.
 */
import * as esbuild from 'esbuild';
import * as fs from 'fs';
import * as path from 'path';
import { fileURLToPath } from 'url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const projectRoot = path.resolve(__dirname, '..');
const scriptsDir = path.join(projectRoot, 'Scripts');
const outDir = path.join(projectRoot, 'wwwroot', 'scripts');

function findTsFiles(dir, files = []) {
  if (!fs.existsSync(dir)) return files;
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      if (entry.name !== 'node_modules' && entry.name !== 'typings' && entry.name !== 'lib' && entry.name !== 'entries') {
        findTsFiles(full, files);
      }
    } else if (entry.name.endsWith('.ts') && !entry.name.endsWith('.d.ts')) {
      files.push(full);
    }
  }
  return files;
}

function findJsFiles(dir, files = []) {
  if (!fs.existsSync(dir)) return files;
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      findJsFiles(full, files);
    } else if (entry.name.endsWith('.js')) {
      files.push(full);
    }
  }
  return files;
}

/** Names assigned onto the WarriorsGuild namespace object across all emitted files. */
function collectNamespaceExports(jsFiles) {
  const exports = new Set();
  const assignRe = /WarriorsGuild\d*\.([A-Za-z_][A-Za-z0-9_]*)\s*=/g;
  for (const file of jsFiles) {
    const code = fs.readFileSync(file, 'utf8');
    for (const m of code.matchAll(assignRe)) {
      exports.add(m[1]);
    }
  }
  return exports;
}

function detectNamespaceParam(code) {
  const m = code.match(/\(\((\w+)\)\s*=>\s*\{/);
  return m ? m[1] : 'WarriorsGuild';
}

function collectLocalBindings(code) {
  const locals = new Set();
  for (const m of code.matchAll(/\bclass\s+([A-Za-z_][A-Za-z0-9_]*)/g)) locals.add(m[1]);
  for (const m of code.matchAll(/\bfunction\s+([A-Za-z_][A-Za-z0-9_]*)/g)) locals.add(m[1]);
  return locals;
}

/** camelCase namespace exports often used as ctor params — never rewrite their member access. */
const memberAccessDenylist = new Set(['app']);

/**
 * Qualify bare cross-file namespace refs inside one emitted file.
 * - new X / extends X for all non-local exports
 * - X.member for exports except denylisted camelCase names (e.g. app) that shadow params
 */
function qualifyNamespaceRefs(code, allExports) {
  if (!code.includes('WarriorsGuild')) return code;

  const param = detectNamespaceParam(code);
  const locals = collectLocalBindings(code);
  let result = code;

  // Longer names first so FooBar is rewritten before Foo
  const names = [...allExports].sort((a, b) => b.length - a.length);

  for (const name of names) {
    if (locals.has(name)) continue;
    if (name === param || name === 'WarriorsGuild') continue;

    const qual = `${param}.${name}`;

    // new Name(  →  new Param.Name(
    result = result.replace(
      new RegExp(`(?<!\\.)\\bnew\\s+${name}\\s*\\(`, 'g'),
      `new ${qual}(`
    );

    // extends Name  →  extends Param.Name
    result = result.replace(
      new RegExp(`\\bextends\\s+${name}\\b`, 'g'),
      `extends ${qual}`
    );

    // Name.member  →  Param.Name.member (skip already-qualified and denylisted)
    if (!memberAccessDenylist.has(name)) {
      result = result.replace(
        new RegExp(`(?<!\\.)\\b${name}\\.`, 'g'),
        `${qual}.`
      );
    }
  }

  // Avoid double qualification if something already had Param.Param.Name
  result = result.replace(new RegExp(`${param}\\.${param}\\.`, 'g'), `${param}.`);

  return result;
}

/** Classic <script> tags and concat bundles cannot keep ESM export; ranks reads .ts instead. */
function stripModuleExport(code) {
  return code.replace(/\n?\s*export\s*\{\s*[^}]*\}\s*;\s*\n?/g, '\n');
}

function fixNamespaceEmit() {
  const jsFiles = findJsFiles(outDir);
  const allExports = collectNamespaceExports(jsFiles);
  let fixedFiles = 0;

  for (const file of jsFiles) {
    const before = fs.readFileSync(file, 'utf8');
    const after = stripModuleExport(qualifyNamespaceRefs(before, allExports));
    if (after !== before) {
      fs.writeFileSync(file, after, 'utf8');
      fixedFiles++;
    }
  }

  console.log(
    `Qualified WarriorsGuild refs in ${fixedFiles}/${jsFiles.length} JS files (${allExports.size} namespace exports).`
  );
}

/** Copy hand-authored .js from Scripts/ into wwwroot/scripts (main, layout, libs). */
function copyStaticJs(dir = scriptsDir, relBase = '') {
  let copied = 0;
  if (!fs.existsSync(dir)) return copied;
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    const rel = path.join(relBase, entry.name);
    if (entry.isDirectory()) {
      if (entry.name === 'node_modules' || entry.name === 'typings' || entry.name === 'entries') continue;
      copied += copyStaticJs(full, rel);
      continue;
    }
    if (!entry.name.endsWith('.js') || entry.name.endsWith('.min.js.map')) continue;
    const dest = path.join(outDir, rel);
    fs.mkdirSync(path.dirname(dest), { recursive: true });
    fs.copyFileSync(full, dest);
    copied++;
  }
  return copied;
}

async function build() {
  const entryPoints = findTsFiles(scriptsDir);
  if (entryPoints.length === 0) {
    console.log('No TypeScript files to compile.');
    return;
  }

  await esbuild.build({
    entryPoints,
    outdir: outDir,
    outbase: scriptsDir,
    bundle: false,
    target: 'es2015',
    sourcemap: true,
    logLevel: 'info',
  });

  console.log(`Compiled ${entryPoints.length} TypeScript files to ${path.relative(projectRoot, outDir)}.`);
  const copied = copyStaticJs();
  console.log(`Copied ${copied} static JS files to ${path.relative(projectRoot, outDir)}.`);
  fixNamespaceEmit();
}

build().catch((err) => {
  console.error(err);
  process.exit(1);
});

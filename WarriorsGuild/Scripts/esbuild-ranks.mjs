#!/usr/bin/env node
/**
 * Phase 2: Bundle ranks using esbuild with full module resolution.
 * Output: wwwroot/bundles/ranks.js
 *
 * Each ranks module has its own local WarriorsGuild namespace object; __wgMerge__
 * copies exports onto globalThis.WarriorsGuild. Cross-file value access must use
 * that global (not the local binding). An onLoad plugin rewrites value access only.
 */
import * as esbuild from 'esbuild';
import * as fs from 'fs';
import * as path from 'path';
import { fileURLToPath } from 'url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const projectRoot = path.resolve(__dirname, '..');
const entryPoint = path.join(projectRoot, 'Scripts', 'entries', 'ranks.entry.ts');
const outFile = path.join(projectRoot, 'wwwroot', 'bundles', 'ranks.js');

const globalWg =
  "((typeof globalThis !== 'undefined' ? globalThis : window).WarriorsGuild)";

/** Runtime namespace members accessed as values (not type annotations / namespace decls). */
const valueRoots = [
  'app',
  'common',
  'serviceBase',
  'DateConversion',
  'ParseResponseError',
  'ParseResponseErrorWithLeadingPeriod',
  'responseErrorParser',
  'formValidationDisplay',
  'ResponseErrorParser',
  'FormValidationDisplay',
  'Utilities',
  'KnockoutMapperConfigurations',
  'WgStripeStatuses',
  'isValidUrl',
];

function rewriteWarriorsGuildAccess(source) {
  const protectedChunks = [];
  const protect = (re) => {
    source = source.replace(re, (m) => {
      protectedChunks.push(m);
      return `__WG_PROTECT_${protectedChunks.length - 1}__`;
    });
  };

  // Keep namespace decls and __wgMerge__ bodies untouched.
  protect(/namespace WarriorsGuild(?:\.[A-Za-z_][A-Za-z0-9_]*)*/g);
  protect(/\(function __wgMerge__[\s\S]*?\)\([^;]*\);/g);

  let s = source
    .replace(/\bnew WarriorsGuild\./g, `new ${globalWg}.`)
    .replace(/\bextends WarriorsGuild\./g, `extends ${globalWg}.`);

  for (const name of valueRoots) {
    // (?<![.\w]) skips already-qualified access like window).WarriorsGuild.app
    s = s.replace(
      new RegExp(`(?<![.\\w])WarriorsGuild\\.${name}\\b`, 'g'),
      `${globalWg}.${name}`
    );
  }

  s = s.replace(/__WG_PROTECT_(\d+)__/g, (_, i) => protectedChunks[Number(i)]);
  return s;
}

const shareWarriorsGuildPlugin = {
  name: 'share-warriorsguild-global',
  setup(build) {
    build.onLoad({ filter: /[\\/]Scripts[\\/]app[\\/].*\.ts$/ }, async (args) => {
      const source = await fs.promises.readFile(args.path, 'utf8');
      return {
        contents: rewriteWarriorsGuildAccess(source),
        loader: 'ts',
      };
    });
  },
};

/**
 * Layout owns window.jQuery (3.x). Bundling npm jquery or taking UMD's CJS/AMD
 * branch leaves ajaxForm/sortable on the wrong instance — force classic script
 * behavior for sammy / jquery-ui / jquery.form.
 */
const jqueryPluginsOnWindowPlugin = {
  name: 'jquery-plugins-on-window',
  setup(build) {
    build.onResolve({ filter: /^jquery$/ }, () => ({
      path: 'jquery',
      namespace: 'window-jquery',
    }));
    build.onLoad({ filter: /.*/, namespace: 'window-jquery' }, () => ({
      contents:
        'module.exports = (typeof globalThis !== "undefined" ? globalThis : window).jQuery;',
      loader: 'js',
    }));

    build.onLoad({ filter: /[\\/]wwwroot[\\/]lib[\\/].*\.js$/ }, async (args) => {
      const normalized = args.path.replace(/\\/g, '/');
      const isPlugin =
        /\/jquery\.form\//.test(normalized) ||
        /\/jqueryui\//.test(normalized) ||
        /\/sammy\.js\//.test(normalized);
      if (!isPlugin) return null;

      const source = await fs.promises.readFile(args.path, 'utf8');
      return {
        contents:
          '(function(global){var define,module,exports;var jQuery=global.jQuery;\n' +
          source +
          '\n})(typeof globalThis!=="undefined"?globalThis:window);\n',
        loader: 'js',
      };
    });
  },
};

async function buildRanks() {
  await esbuild.build({
    entryPoints: [entryPoint],
    bundle: true,
    outfile: outFile,
    format: 'iife',
    target: 'es2015',
    minify: true,
    sourcemap: false,
    plugins: [jqueryPluginsOnWindowPlugin, shareWarriorsGuildPlugin],
  });
  console.log('  ranks.js (esbuild bundle)');
}

buildRanks().catch((err) => {
  console.error(err);
  process.exit(1);
});

import { build } from "esbuild";
import { existsSync, mkdirSync, writeFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import ts from "typescript";

const entryPoint = resolve("src/nucleus/entry.ts");
const outfile = resolve("dist/CitiesSkylines_LocalCoop.js");

if (!existsSync(entryPoint)) {
  console.error(`Entry point not found yet: ${entryPoint}`);
  process.exit(1);
}

const bundled = await build({
  entryPoints: [entryPoint],
  bundle: true,
  write: false,
  format: "iife",
  target: ["es2018"],
  platform: "neutral",
  mainFields: ["module", "main"],
});

const rawCode = bundled.outputFiles[0].text;
const es5Result = ts.transpileModule(rawCode, {
  compilerOptions: {
    target: ts.ScriptTarget.ES5,
    module: ts.ModuleKind.None,
    removeComments: false,
  },
});

const banner =
  "// Cities: Skylines (2015) Two-Player Local Co-Op Handler for Nucleus Co-Op (ES5 bundle)\n";

mkdirSync(dirname(outfile), { recursive: true });
writeFileSync(outfile, banner + es5Result.outputText, "utf8");

console.log(`Built ES5 Nucleus handler: ${outfile}`);

import { build } from "esbuild";
import { existsSync } from "node:fs";
import { resolve } from "node:path";

const entryPoint = resolve("src/nucleus/entry.ts");
const outfile = resolve("dist/CitiesSkylines_LocalCoop.js");

if (!existsSync(entryPoint)) {
  console.error(`Entry point not found yet: ${entryPoint}`);
  process.exit(1);
}

await build({
  entryPoints: [entryPoint],
  outfile,
  bundle: true,
  format: "iife",
  target: ["es5"],
  platform: "neutral",
  mainFields: ["module", "main"],
  banner: {
    js: "// Cities: Skylines (2015) Two-Player Local Co-Op Handler for Nucleus Co-Op (ES5 bundle)",
  },
});

console.log(`Built ES5 Nucleus handler: ${outfile}`);

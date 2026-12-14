#!/usr/bin/env bash
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
RELEASE_DIR="$REPO_ROOT/release/CS_LocalCoop"
MOD_OUT_DIR="$RELEASE_DIR/CoopMods/CoopBridge"

if [ -d "$HOME/.dotnet" ]; then
  export PATH="$HOME/.dotnet:$PATH"
fi

echo "==> [1/4] Building Nucleus Co-Op ES5 Handler..."
(
  cd "$REPO_ROOT/handler"
  npm run typecheck
  npm run build
)

echo "==> [2/4] Building CoopBridge Companion Mod (net35 Release)..."
(
  cd "$REPO_ROOT/mod"
  dotnet build src/CoopBridge.Mod/CoopBridge.Mod.csproj -c Release --no-restore
)

echo "==> [3/4] Assembling Windows distributable package at $RELEASE_DIR..."
rm -rf "$RELEASE_DIR"
mkdir -p "$MOD_OUT_DIR"

cp "$REPO_ROOT/handler/dist/CitiesSkylines_LocalCoop.js" "$RELEASE_DIR/CitiesSkylines_LocalCoop.js"
cp "$REPO_ROOT/mod/src/CoopBridge.Mod/bin/Release/CoopBridge.Core.dll" "$MOD_OUT_DIR/CoopBridge.Core.dll"
cp "$REPO_ROOT/mod/src/CoopBridge.Mod/bin/Release/CoopBridge.Mod.dll" "$MOD_OUT_DIR/CoopBridge.Mod.dll"
cp "$REPO_ROOT/README.md" "$RELEASE_DIR/README.md"

echo "==> [4/4] Package contents:"
ls -la "$RELEASE_DIR" "$MOD_OUT_DIR"
echo "Release package ready: $RELEASE_DIR"

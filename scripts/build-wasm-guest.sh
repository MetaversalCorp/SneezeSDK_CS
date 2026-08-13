#!/usr/bin/env bash
# Publish module_cs.wasm on a Linux host.
#
# Runs either inside the Lima VM started by scripts/build-wasm-mac.sh (the
# default /opt paths) or on a normal Linux box, where DOTNET_ROOT and
# WASI_SDK_PATH should point at your own installs.
#
#   ./scripts/build-wasm-guest.sh [repo-root]

set -euo pipefail

REPO_ROOT="${1:-$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)}"

DOTNET_ROOT="${DOTNET_ROOT:-/opt/dotnet}"
export DOTNET_ROOT
export PATH="$DOTNET_ROOT:$PATH"
export WASI_SDK_PATH="${WASI_SDK_PATH:-/opt/wasi-sdk}"

# Under Lima $HOME is the Mac home; keep NuGet and CLI state inside the VM.
export NUGET_PACKAGES="${NUGET_PACKAGES:-/var/tmp/nuget}"
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-/var/tmp/dotnet-cli-home}"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1

if [[ ! -d "$REPO_ROOT/examples/csstool" ]]; then
   echo "ERROR: no csstool example under $REPO_ROOT" >&2
   exit 1
fi
if [[ ! -x "$DOTNET_ROOT/dotnet" ]]; then
   echo "ERROR: no dotnet at $DOTNET_ROOT/dotnet" >&2
   exit 1
fi
if [[ ! -x "$WASI_SDK_PATH/bin/clang" ]]; then
   echo "ERROR: no WASI SDK clang at $WASI_SDK_PATH/bin/clang" >&2
   exit 1
fi
if ! head -c 4 "$WASI_SDK_PATH/bin/clang" | grep -q ELF; then
   echo "ERROR: $WASI_SDK_PATH/bin/clang is not a Linux binary." >&2
   echo "A macOS WASI SDK cannot link inside the VM. Delete it and re-provision." >&2
   exit 1
fi

cd "$REPO_ROOT"
mkdir -p examples/csstool/wasm build

dotnet publish examples/csstool/csstool.csproj -r wasi-wasm -c Release \
   -p:DebugType=none \
   -p:IlcLlvmTarget=wasm32-unknown-wasip1 \
   --configfile examples/csstool/nuget.config

PUBLISHED="examples/csstool/bin/Release/net10.0/wasi-wasm/publish/module_cs.wasm"
if [[ ! -f "$PUBLISHED" ]]; then
   echo "ERROR: publish succeeded but $PUBLISHED is missing" >&2
   find examples/csstool/bin -name '*.wasm' >&2 2>/dev/null || true
   exit 1
fi

cp "$PUBLISHED" examples/csstool/wasm/module_cs.wasm
cp "$PUBLISHED" build/module_cs.wasm
ls -lh examples/csstool/wasm/module_cs.wasm

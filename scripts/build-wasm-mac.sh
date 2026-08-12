#!/usr/bin/env bash
# Build module_cs.wasm on macOS via a local Lima Linux VM.
#
# NativeAOT-LLVM 10.0 does not ship macOS host packages. This script runs the
# Linux publish inside Lima (aarch64 on Apple Silicon, x86_64 on Intel Mac).
#
# Prerequisites (once):
#   arch -arm64 brew install lima    # Apple Silicon — use native ARM Homebrew
#
# Usage (from repo root):
#   ./scripts/build-wasm-mac.sh
#   make mac

set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

if [[ "$(uname -s)" != "Darwin" ]]; then
   echo "This script is for macOS only. On Linux or Windows, run: make" >&2
   exit 1
fi

# Rosetta terminals report uname -m=x86_64 on Apple Silicon; use sysctl instead.
if [[ "$(sysctl -n hw.optional.arm64 2>/dev/null || echo 0)" == "1" ]]; then
   LIMA_CONFIG="${REPO_ROOT}/scripts/lima.yaml"
   INSTANCE="${LIMA_INSTANCE:-sneeze-wasm}"
else
   LIMA_CONFIG="${REPO_ROOT}/scripts/lima-x64.yaml"
   INSTANCE="${LIMA_INSTANCE:-sneeze-wasm-x64}"
fi

if ! command -v limactl >/dev/null 2>&1; then
   echo "Lima is required to build wasi-wasm on macOS." >&2
   echo "Install it with: arch -arm64 brew install lima" >&2
   echo "Then re-run: $0" >&2
   exit 1
fi

if limactl list -q 2>/dev/null | grep -qx "$INSTANCE"; then
   limactl start "$INSTANCE" >/dev/null 2>&1 || true
else
   echo "Creating Lima VM '$INSTANCE' (first run downloads Ubuntu + .NET + WASI SDK)..."
   echo "If a previous attempt failed with 'unsupported arch: x86_64', delete broken VMs first:"
   echo "  limactl delete sneeze-wasm sneeze-wasm-x64"
   limactl start --name="$INSTANCE" "$LIMA_CONFIG"
fi

echo "Publishing wasi-wasm inside Lima VM ($INSTANCE)..."
limactl shell "$INSTANCE" -- bash -lc "
   set -euo pipefail
   export PATH=\"\$HOME/.dotnet:\$PATH\"
   export WASI_SDK_PATH=\"\$HOME/wasi-sdk-install/wasi-sdk\"
   export DOTNET_CLI_TELEMETRY_OPTOUT=1
   export DOTNET_NOLOGO=1
   cd \"$REPO_ROOT\"
   mkdir -p examples/csstool/wasm
   dotnet publish examples/csstool/csstool.csproj -r wasi-wasm -c Release \
      -p:DebugType=none \
      -p:IlcLlvmTarget=wasm32-unknown-wasip1 \
      --configfile examples/csstool/nuget.config
   cp examples/csstool/bin/Release/net10.0/wasi-wasm/publish/module_cs.wasm \
      examples/csstool/wasm/module_cs.wasm
"

echo "Built: ${REPO_ROOT}/examples/csstool/wasm/module_cs.wasm"

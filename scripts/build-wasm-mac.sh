#!/usr/bin/env bash
# Build module_cs.wasm on macOS through a local Lima Linux VM.
#
# NativeAOT-LLVM 10.0 publishes host packages for linux-x64, linux-arm64 and
# win-x64 only, so the compiler cannot run on macOS at all. The VM hosts the
# compiler; the repo stays on the Mac filesystem and the wasm lands in it.
#
# Prerequisites (once):
#   arch -arm64 brew install lima
#
# Usage (from the repo root):
#   ./scripts/build-wasm-mac.sh
#   make mac

set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

if [[ "$(uname -s)" != "Darwin" ]]; then
   echo "This script is for macOS. On Linux run: ./scripts/build-wasm-guest.sh" >&2
   exit 1
fi

# A Rosetta terminal reports uname -m as x86_64 even on Apple Silicon.
if [[ "$(sysctl -n hw.optional.arm64 2>/dev/null || echo 0)" == "1" ]]; then
   LIMA_CONFIG="${REPO_ROOT}/scripts/lima.yaml"
   INSTANCE="${LIMA_INSTANCE:-sneeze-wasm}"
   WANT_ARCH="aarch64"
else
   LIMA_CONFIG="${REPO_ROOT}/scripts/lima-x64.yaml"
   INSTANCE="${LIMA_INSTANCE:-sneeze-wasm-x64}"
   WANT_ARCH="x86_64"
fi

if ! command -v limactl >/dev/null 2>&1; then
   echo "Lima is required to build wasi-wasm on macOS." >&2
   echo "Install it with: arch -arm64 brew install lima" >&2
   exit 1
fi

if limactl list -q 2>/dev/null | grep -qx "$INSTANCE"; then
   HAVE_ARCH="$(limactl list --format '{{.Arch}}' "$INSTANCE" 2>/dev/null || echo "$WANT_ARCH")"
   if [[ "$HAVE_ARCH" != "$WANT_ARCH" ]]; then
      echo "VM '$INSTANCE' is $HAVE_ARCH but this Mac needs $WANT_ARCH." >&2
      echo "Delete it and re-run: limactl delete -f $INSTANCE" >&2
      exit 1
   fi
   echo "Starting Lima VM '$INSTANCE'..."
   limactl start "$INSTANCE"
else
   echo "Creating Lima VM '$INSTANCE'. The first run downloads Ubuntu,"
   echo ".NET 10 and the WASI SDK, so expect several minutes."
   limactl start --name="$INSTANCE" "$LIMA_CONFIG"
fi

echo "Publishing wasi-wasm inside '$INSTANCE'..."
limactl shell "$INSTANCE" -- bash "${REPO_ROOT}/scripts/build-wasm-guest.sh" "$REPO_ROOT"

OUT="${REPO_ROOT}/examples/csstool/wasm/module_cs.wasm"
if [[ ! -f "$OUT" ]]; then
   echo "ERROR: the VM reported success but $OUT is missing on the Mac." >&2
   echo "Check that Lima mounts your home directory as writable." >&2
   exit 1
fi

echo "Built $OUT ($(stat -f%z "$OUT") bytes)."
echo "It is covered by .gitignore, so confirm it with ls rather than git status."

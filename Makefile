# Build the Sneeze C# SDK example into a guest WASM module with NativeAOT-LLVM.
#
# Requires the .NET 10 SDK and the NativeAOT-LLVM prerequisites (see README).
# Unlike the C and C++ ports there is no compiler invocation to spell out here -
# dotnet publish drives the whole build from examples/csstool/csstool.csproj -
# so this file exists only so that `make` means the same thing across the ports.
#
# The result imports Sneeze.Call plus standard wasi_snapshot_preview1 symbols
# (provided by the engine) and exports the seven ABI entry points. Verify with:
#
#    wasm-objdump -x examples/csstool/wasm/module_cs.wasm

# Recipe lines are prefixed with '>' instead of a tab (no tabs, per house style).
.RECIPEPREFIX := >

DOTNET    := dotnet
RID       := wasi-wasm
CONFIG    := Release
EXAMPLE   := examples/csstool/csstool.csproj
PUBLISH   := examples/csstool/bin/$(CONFIG)/net10.0/$(RID)/publish
BUILD     := build
WASM_DIR  := examples/csstool/wasm
TARGET    := $(WASM_DIR)/module_cs.wasm

# The toolchain defaults to wasm32-unknown-wasip2, which produces a component
# whose type section cannot carry the custom Sneeze import. Preview 1 gives a
# plain core module, which is what the engine instantiates.
TRIPLE    := wasm32-unknown-wasip1

all: $(TARGET)

# macOS: NativeAOT-LLVM 10.0 has no host packages; build via Lima Linux VM.
# Semicolon recipe — works with BSD make (default on macOS) and GNU make.
mac: ; ./scripts/build-wasm-mac.sh

$(TARGET): $(wildcard src/*.cs) $(wildcard examples/csstool/src/*.cs) | $(BUILD) $(WASM_DIR)
> $(DOTNET) publish $(EXAMPLE) -r $(RID) -c $(CONFIG) -p:DebugType=none -p:IlcLlvmTarget=$(TRIPLE)
> cp $(PUBLISH)/module_cs.wasm $@
> cp $(PUBLISH)/module_cs.wasm $(BUILD)/module_cs.wasm

$(BUILD):
> mkdir -p $(BUILD)

$(WASM_DIR):
> mkdir -p $(WASM_DIR)

clean:
> rm -rf $(BUILD)
> rm -rf src/bin src/obj
> rm -rf examples/csstool/bin examples/csstool/obj

.PHONY: all mac clean

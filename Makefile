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
#
# Recipe lines use tabs (required for BSD make on macOS and GNU make on Linux).

DOTNET    := dotnet
RID       := wasi-wasm
CONFIG    := Release
EXAMPLE   := examples/csstool/csstool.csproj
PUBLISH   := examples/csstool/bin/$(CONFIG)/net10.0/$(RID)/publish
BUILD     := build
WASM_DIR  := examples/csstool/wasm
TARGET    := $(WASM_DIR)/module_cs.wasm
NUGETCFG  := --configfile examples/csstool/nuget.config

# The VERSION file is the source of truth for the SDK's release version. Pass it
# through as -p: overrides so a make build carries exactly what the file says.
# tr strips both line-ending bytes (CRLF-safe), matching SneezeSDK_C.
SDK_VERSION       := $(strip $(shell tr -d '\r\n' < VERSION))
SDK_VERSION_MAJOR := $(word 1,$(subst ., ,$(SDK_VERSION)))
SDK_VERSION_MINOR := $(word 2,$(subst ., ,$(SDK_VERSION)))
SDK_VERSION_PATCH := $(word 3,$(subst ., ,$(SDK_VERSION)))

VERSION_PROPS := -p:SneezeSdkVersionMajor=$(SDK_VERSION_MAJOR) \
                 -p:SneezeSdkVersionMinor=$(SDK_VERSION_MINOR) \
                 -p:SneezeSdkVersionPatch=$(SDK_VERSION_PATCH)

# The toolchain defaults to wasm32-unknown-wasip2, which produces a component
# whose type section cannot carry the custom Sneeze import. Preview 1 gives a
# plain core module, which is what the engine instantiates.
TRIPLE    := wasm32-unknown-wasip1

all: $(TARGET)

# macOS: NativeAOT-LLVM 10.0 has no host packages; build via Lima Linux VM.
mac:
	./scripts/build-wasm-mac.sh

$(TARGET): $(wildcard src/*.cs) $(wildcard examples/csstool/src/*.cs) VERSION | $(BUILD) $(WASM_DIR)
	$(DOTNET) publish $(EXAMPLE) -r $(RID) -c $(CONFIG) -p:DebugType=none -p:IlcLlvmTarget=$(TRIPLE) $(NUGETCFG) $(VERSION_PROPS)
	cp $(PUBLISH)/module_cs.wasm $@
	cp $(PUBLISH)/module_cs.wasm $(BUILD)/module_cs.wasm

$(BUILD):
	mkdir -p $(BUILD)

$(WASM_DIR):
	mkdir -p $(WASM_DIR)

clean:
	rm -rf $(BUILD)
	rm -rf src/bin src/obj
	rm -rf examples/csstool/bin examples/csstool/obj

.PHONY: all mac clean version

version:
	@echo $(SDK_VERSION)

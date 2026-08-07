# SneezeSDK_CS

Sneeze C# API - the guest-side C# SDK for Sneeze WASM modules, built with
NativeAOT-LLVM. It is the ergonomic C# binding over the canonical ABI
(`sneeze_abi.h`), mirroring the Rust SDK class for class, alongside the C
(`SneezeSDK_C`) and C++ (`SneezeSDK_CPP`) ports.

The object model, the `Open` lifecycle, and every method's semantics are exactly
those documented in the sibling `SneezeSDK` repo (`docs/api/overview.md` and the
per-class pages) - this file does not repeat them. It covers what is specific to
C#: how you implement the lifecycle, how memory and strings are handled, and how
to build.

```
src/
+-- Sneeze_Abi.cs         the ABI mirror: wType / wMethod numbers, enums, OBJECTIX
+-- Sneeze_Ffi.cs         the one host import (Sneeze.Call) and the packet writer
+-- Sneeze_Json.cs        a dependency-free JSON reader for the Open snapshot
+-- Sneeze_MapObject.cs   the 528-byte map-object wire struct and its builder
+-- Sneeze_Objects.cs     FABRIC, CONSOLE, STORAGE, DATA, SCENE, NODE
+-- Sneeze_Snapshot.cs    the typed snapshot views and the snapshot parser
+-- Sneeze_Instance.cs    the INSTANCE lifecycle, Alloc / Free / Notify, registry
+-- Sneeze.csproj         the SDK class library
```
---

### Prerequisites

You need the following installed before publishing **csstool**. Open a terminal
and check each one:

| Tool | Purpose | Check command | Minimum version |
|------|---------|---------------|-----------------|
| **Git** | Clones the SDK and example sources | `git --version` | any |
| **.NET SDK** | Restores, builds, and publishes `wasi-wasm` Native AOT output | `dotnet --version` | 10.0 (this repo targets `net10.0`) |
| **Visual Studio 2026** (optional) | IDE integration for .NET / WASI Native AOT | Open **About Microsoft Visual Studio** | Install the workload that includes **.NET desktop development** and **WebAssembly / Native AOT** support as offered for your edition |
| **Visual Studio 2022** (optional) | Older IDE; CLI publish is the supported path | Open **About Microsoft Visual Studio** | Use **.NET from the CLI** and publish with **`-r wasi-wasm`** (install the [NativeAOT-LLVM WASI prerequisites](https://github.com/dotnet/runtimelab/blob/feature/NativeAOT-LLVM/docs/using-nativeaot/prerequisites.md)) |

If `git --version` and `dotnet --version` print a version number, skip ahead to
[Publish csstool](#publish-csstool-release-wasi-wasm). Otherwise, install what is
missing:

---

### Git

- **Windows:** Download from [git-scm.com](https://git-scm.com/). Accept defaults.
  When asked about PATH, choose **Git from the command line and also from 3rd-party
  software.**
- **Linux:** `sudo apt install git` (Debian/Ubuntu) or `sudo dnf install git` (Fedora)
- **macOS:** `xcode-select --install`

---

### .NET SDK

The SDK drives restore, publish, and the Native AOT `wasi-wasm` cross-compile. You
do **not** need Visual Studio if you use the CLI only.

- **All platforms:** Download the latest **.NET SDK** (not just the runtime) from
  [dotnet.microsoft.com/download](https://dotnet.microsoft.com/download).
- **Windows (optional):** `winget install Microsoft.DotNet.SDK.10` (or the current
  major SDK package shown on the download page).

After installing, close and reopen your terminal so `dotnet` is on PATH.

---

### Visual Studio (optional)

Use this only if you want IDE debugging and project templates. Command-line publish
works with the .NET SDK alone.

- **Visual Studio 2026:** [Visual Studio downloads](https://visualstudio.microsoft.com/) -
  install the workload that includes **.NET desktop development** and **WebAssembly /
  Native AOT** support as offered for your edition.
- **Visual Studio 2022:** [Visual Studio 2022 downloads](https://visualstudio.microsoft.com/vs/) -
  do not rely on the IDE alone for [**`wasi-wasm`**](https://github.com/WebAssembly/wasi-sdk/releases/download/wasi-sdk-29/wasi-sdk-29.0-x86_64-windows.tar.gz). Install the **.NET SDK**, install the
  [NativeAOT-LLVM WASI prerequisites](https://github.com/dotnet/runtimelab/blob/feature/NativeAOT-LLVM/docs/using-nativeaot/prerequisites.md),
  and run **`dotnet publish`** with **`-r wasi-wasm`** from a terminal.

If you do **not** want to upgrade Visual Studio beyond 2022, use the **.NET SDK** and
**`dotnet publish`** (below) — you do not need Visual Studio 2026 for a successful
CLI build.

---

## The csstool example

`examples/csstool` is the C# version of the "single stool" fabric: a spatial
fabric that puts one 3D model on screen. It is the smallest complete example - a
guest module, its manifest, and the model it draws.

```
examples/csstool/
+-- cswasm.json             the spatial fabric (the scene, as data)
+-- csstool.csproj          the guest module project (carries the toolchain)
+-- nuget.config            the dotnet-experimental feed NativeAOT-LLVM ships from
+-- src/Module.cs           the guest module source
+-- wasm/module_cs.wasm     the compiled module (build output)
+-- assets/Stool.glb        the 3D model
```

### What the module does

`src/Module.cs` subclasses `SNEEZE.INSTANCE` and overrides `Open`, which the
engine calls once when a fabric loads the module. It logs a line, builds a
physical map object named "Stool" that references the model, creates it as the
fabric's root node, and doubles its scale:

```csharp
using SNEEZE;

internal sealed class MY_MODULE : INSTANCE
{
   public override void Open (FABRIC pFabric)
   {
      SNEEZE_ABI_MAPOBJECT pRoot = SNEEZE_ABI_MAPOBJECT.Physical ();
      NODE                 pNode;

      pFabric.Console ().Log ("hello from wasm");

      pRoot.Name ("Stool").Reference ("assets/Stool.glb");

      pNode = pFabric.Scene ().Node_Root (pRoot);

      if (pNode.IsValid ())
      {
         pNode.Scale (2.0);
      }
   }
}
```

### Declaring the exports

Rust emits the seven ABI exports from the `instance!` macro and C++ from
`SNEEZE_INSTANCE (T)`. C# has no macro, so a module declares them itself - one
line of body each, routed straight into `RUNTIME`. The block is fixed: copy it
as-is and change only the type named in `g_pInstance`. See `SNEEZE_EXPORT` in
`examples/csstool/src/Module.cs` for the whole thing; it looks like this:

```csharp
internal static class SNEEZE_EXPORT
{
   private static readonly MY_MODULE g_pInstance = new MY_MODULE ();

   private static void Register ()
   {
      RUNTIME.Instance_Set (g_pInstance);
   }

   [UnmanagedCallersOnly (EntryPoint = "Open")]
   public static void Open (ulong twFabricIx, int nOffset, int nSize)
   {
      Register ();

      RUNTIME.Snapshot_Load (nOffset, nSize);
      RUNTIME.Instance_Get ().Open (new FABRIC (twFabricIx));
   }

   // ... Alloc, Free, Notify, Init, Close, Shutdown
}
```

`[UnmanagedCallersOnly (EntryPoint = "...")]` is what gives the wasm export its
ABI name, and it only works on a `static` method with blittable arguments - which
is why the seven signatures use `int` / `long` / `ulong` and nothing else.
`Register` runs first in every export, exactly as the C++ macro does, so the
instance is in place whichever export the engine reaches first.

Because one WASM instance can serve several fabrics at once, key any per-fabric
state you retain by `FABRIC.Index ()`.

### The fabric

`cswasm.json` is the scene as data. It names the container, lists the one module
to run, and carries an (empty here) `Data` block:

```json
{
   "Container": "example-cswasm",
   "Services": [],
   "Modules": [
      { "sUrl": "wasm/module_cs.wasm" }
   ],
   "Data": {}
}
```

The engine loads `wasm/module_cs.wasm`, which runs the code above to build the
scene. The model address in the module (`assets/Stool.glb`) is relative to the
fabric, so `Stool.glb` sits under `assets/` beside `cswasm.json`.

## Memory and strings

- **The `Alloc` / `Free` handshake is handled for you.** `RUNTIME.Alloc` and
  `RUNTIME.Free` back the Open snapshot handshake with `NativeMemory`; you only
  forward the two exports to them. See `docs/incorporating-the-abi.md` in the
  `SneezeSDK` repo for the handshake itself.
- **`STORAGE.Get` and `DATA.Get` return a nullable string.** Where Rust returns
  `Option<String>` and C++ `std::optional<std::string>`, these return `string?` -
  `null` for a missing or null value. Both do the ABI's size-probe-then-exact-
  reread internally.
- **Snapshot getters never return null.** A missing field yields `""`. The view
  objects are valid until the next `Open`, which replaces the parsed store.
- **Builders need no freeing.** `SNEEZE_ABI_MAPOBJECT` holds its 528 wire bytes in
  a managed array, so the C SDK's `MapObject_Free` has no twin here. It also has
  no `Pointer ()` twin, because the GC may move that array: `SCENE` pins the bytes
  for the duration of the call instead.
- **Text arguments are copied into unmanaged scratch.** The ABI passes strings as
  an `(offset, length)` pair into guest memory, so the bytes must hold still across
  the synchronous `Call`. `PACKET` owns that scratch and releases it in `Send`.

## 10.0 Building csstool with .NET

The **csstool** example is the C# twin of the single-stool fabric: build a
standalone `.wasm` guest and deploy it beside `cswasm.json` and `assets/Stool.glb`.

You can compile from the **.NET SDK on the command line** (no Visual Studio IDE
required). Full **WASI Native AOT** integration in Visual Studio targets
**Visual Studio 2026**. If you stay on **Visual Studio 2022** and do not want to
upgrade, install the **.NET SDK** and run **`dotnet publish`** from a terminal
instead of relying on the VS 2022 IDE alone.

### Publish csstool (Release, wasi-wasm)

From a shell with `dotnet` on PATH, run (adjust the repo root if yours is not under
`OMB`):

```bat
dotnet publish "C:\Dev\OMB\SneezeSDK\CS\examples\csstool\csstool.csproj" -r wasi-wasm -c Release -p:DebugType=none -p:IlcLlvmTarget=wasm32-unknown-wasip1
```

Equivalent when the C# tree lives under **`SneezeSDK\CS`** next to the other language
SDKs:

```bat
dotnet publish "C:\Dev\RP1\SneezeSDK\CS\examples\csstool\csstool.csproj" -r wasi-wasm -c Release -p:DebugType=none -p:IlcLlvmTarget=wasm32-unknown-wasip1
```

When you use this standalone repository (**`SneezeSDK_CS`**), from the repo root:

```bat
dotnet publish examples\csstool\csstool.csproj -r wasi-wasm -c Release -p:DebugType=none -p:IlcLlvmTarget=wasm32-unknown-wasip1 --configfile examples\csstool\nuget.config
```

Copy the published `.wasm` into your fabric's `wasm/` folder (for example
`wasm/module_cs.wasm`), point `cswasm.json` `Modules` at that URL, and deploy
`assets/Stool.glb` beside the manifest the same way as the C **cstool** example.

## Compiling it

C# reaches WebAssembly through **NativeAOT-LLVM**, which is experimental and
lives outside the shipped SDK (`dotnet/runtimelab`, branch
`feature/NativeAOT-LLVM`) - the in-box `PublishAot` has no WASM target. You need:

1. The **.NET 10 SDK**. `WasmImportLinkageAttribute`, which turns the
   `Sneeze.Call` P/Invoke into a real wasm import, is a .NET 9+ API.
2. The **NativeAOT-LLVM prerequisites** (WASI SDK for linking); see
   [prerequisites](https://github.com/dotnet/runtimelab/blob/feature/NativeAOT-LLVM/docs/using-nativeaot/prerequisites.md).
3. The **dotnet-experimental feed**, already configured in
   `examples/csstool/nuget.config`, which is where the two `ILCompiler.LLVM`
   packages referenced by `csstool.csproj` come from.

From `examples/csstool`:

```sh
dotnet publish -r wasi-wasm -c Release -p:DebugType=none -p:IlcLlvmTarget=wasm32-unknown-wasip1
copy bin/Release/net10.0/wasi-wasm/publish/module_cs.wasm wasm/module_cs.wasm
```

The **wasi-wasm** RID is the one to use, but the triple matters. NativeAOT-LLVM
defaults to `wasm32-unknown-wasip2`, which links a *component* whose type section
cannot encode the custom `Sneeze` import; `wasm32-unknown-wasip1` emits a plain
core module instead. `csstool.csproj` also drops the component-type WIT the WASI
linker would otherwise embed (target `DropWasiComponentType`).

Or from the repo root with Make (same RID and triple), which copies to
`examples/csstool/wasm/module_cs.wasm` and `build/module_cs.wasm`:

```sh
make
```

If restore fails with `Microsoft.NET.ILLink.Tasks` >= 10.0.12 missing, the repo
root `Directory.Build.props` pins 10.0.10 until that package ships on nuget.org.

Key settings, all in `csstool.csproj`:

- `OutputType=library` builds a reactor-style module with no `main`; the engine
  drives it through the exported lifecycle symbols.
- `WasmEnableExceptionHandling=false` keeps wasm EH out of the module. The WASI
  build links `libEmulatedExceptionHandling` instead, so no post-link pass is
  needed. Optionally set **`sHash`** on each module entry when you replace WASM
  at a stable URL so clients refetch instead of reusing a cached copy.
- `PublishTrimmed` / `SelfContained` are required by NativeAOT-LLVM, and
  `MSBuildEnableWorkloadResolver=false` keeps the unused wasm-tools workload from
  confusing the toolchain.
- `InvariantGlobalization`, `UseSystemResourceKeys`, `EventSourceSupport=false`
  and `StackTraceSupport=false` keep ICU data, resource strings, and diagnostic
  machinery out of the module. Size is the main cost of a managed guest: expect a
  C# module to be substantially larger than the C, C++, or Rust one, because the
  .NET runtime is compiled in alongside your code.

### Verify the surface before shipping

Two things about a managed guest cannot be settled from the source alone, so
check them on the first build with a WASM disassembler
(`wasm-objdump -x build/module_cs.wasm`):

- **Imports.** Unlike the C and C++ guests, which are freestanding and import only
  `Sneeze.Call`, a managed guest links wasi-libc and also imports around a dozen
  `wasi_snapshot_preview1` functions (clocks, random, environ, stdio). The engine
  provides these through wasmtime's own WASI implementation
  (`WASM_STORE::Wasi_Initialize`), with no preopened directories and no inherited
  environment, so `Sneeze.Call` remains the only way into the host. Confirm with
  `wasm-objdump -x examples/csstool/wasm/module_cs.wasm` that the only non-WASI
  import is `Sneeze.Call`, alongside exports for the seven ABI entry points.
- **Runtime initialisation.** Artemis calls the ABI `Init` export directly. The
  module also exports the WASI reactor `_initialize`, but NativeAOT's entry points
  bring the runtime up on their own, so the engine does not need to call it first.

## Running it

The finished metaverse browser loads a fabric from the network, not from local
disk. Upload `cswasm.json`, `wasm/module_cs.wasm`, and `assets/Stool.glb` to a web
server (keeping the same relative layout), then open the fabric's URL in the
Artemis browser.

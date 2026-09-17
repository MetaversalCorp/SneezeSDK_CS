# SneezeSDK_CS — C# SDK for Sneeze WASM Modules

SneezeSDK_CS is the guest-side C# binding for writing WebAssembly modules that run
inside the Open Metaverse Browser, developed by the Open Metaverse Browser
Initiative (OMBI), a project under the Metaverse Standards Forum. It layers an
ergonomic, object-oriented API over the canonical ABI (`sneeze_abi.h`), mirroring
the Rust, C, and C++ SDKs class for class.

A guest module talks to the engine through exactly **one host import**
(`Sneeze.Call`) and **seven exports** (`Alloc`, `Free`, `Notify`, `Init`, `Open`,
`Close`, `Shutdown`). C# has no macro: you subclass `INSTANCE`, override the
hooks you need, and declare the seven exports once in a `SNEEZE_EXPORT` block with
`[UnmanagedCallersOnly (EntryPoint = "...")]`.

The object model is rooted at a **`HOST`**. The engine passes your `Open` hook a
`HOST` handle keyed by fabric index; reach the singleton subsystems through it
(`Console`, `Storage`, `Data`, `Services`), the node-tree API (`Fabric`), the clock
(`Chrono`, `Performance`, `Timer`), the network (`Network`, which opens `REQUEST`
and `SOCKET` objects), and the immutable Open snapshot views (`Location`,
`Resource`, `Container`, `Signature`, `Agent`, `Modules`). Nodes are many per
fabric, so a `NODE` carries its own composed index and is mutated by it. Builders
are `SNEEZE_ABI_MAPOBJECT` values filled with fluent setters and then handed to
`Fabric.Node_Root` / `Fabric.Node_Open`.

Building a module conceptually has one phase: **publish the SDK library plus your
module source into a single standalone `.wasm`** with NativeAOT-LLVM. There is no
separate static library step. The ABI constants and wire layouts live in
`src/Sneeze_Abi.cs`, mirrored from the sibling **SneezeSDK** repository.

The build output is **platform independent**. One `.wasm` file runs on Windows,
macOS, and Linux hosts, so you do not produce per-platform artifacts. The
**compiler** that emits that file must run on **Linux or Windows** (or inside a
local Linux VM on macOS — see [macOS build via Lima](#macos-build-via-lima)).

---

## Documentation

This README covers building and the full C# API surface. Two other bodies of
documentation exist:

- **The SDK reference docs** - the cross-language API manual lives in the sibling
  **SneezeSDK** repository under `docs/`. Start at `docs/README.md`, then
  `docs/api/*.md` - one page per class (`HOST`, `CONSOLE`, `STORAGE`, `DATA`,
  `SERVICES`, `MAPOBJECT`, `FABRIC`, `NODE`, `MOMENT`, `CHRONO`, `PERFORMANCE`,
  `TIMER`, `NETWORK`, `REQUEST`, `SOCKET`, `INSTANCE`, `SNAPSHOT`, `LOCATION`,
  `RESOURCE`, `CONTAINER`, `SIGNATURE`, `AGENT`, `MODULE`). That manual carries the
  semantics; this README lists the C# spelling of every call that is implemented
  here.
- **The canonical ABI** - `sneeze_abi.h` in the **SneezeSDK** repository is the
  contract between guest and host. `src/Sneeze_Abi.cs` mirrors its types, enums,
  and wire constants. The ABI wins if this README ever drifts.

---

## Prerequisites

You need the following installed before publishing **csstool**. Open a terminal
and check each one:

| Tool | Purpose | Check command | Minimum version |
|------|---------|---------------|-----------------|
| **Git** | Clones this repo | `git --version` | any |
| **.NET SDK** | Restores, builds, and publishes `wasi-wasm` NativeAOT-LLVM output | `dotnet --version` | 10.0 (this repo targets `net10.0`) |
| **WASI SDK** | Links the final `module_cs.wasm` (clang + wasi-libc) | `test -x "$WASI_SDK_PATH/bin/clang"` (Linux/macOS) or `Test-Path "$env:WASI_SDK_PATH\bin\clang.exe"` (Windows) | **29.0** — see [WASI SDK](#wasi-sdk) |
| **Lima** (macOS only) | Hosts the Linux NativeAOT-LLVM compiler locally | `limactl --version` | any — see [macOS build via Lima](#macos-build-via-lima) |
| **Make** (optional) | Convenience wrapper around `dotnet publish` | `make --version` | any |
| **Visual Studio 2026** (optional, Windows) | IDE integration for .NET / WASI Native AOT | Open **About Microsoft Visual Studio** | Install the workload that includes **.NET desktop development** and **WebAssembly / Native AOT** support as offered for your edition |
| **Visual Studio 2022** (optional, Windows) | Older IDE; CLI publish is the supported path | Open **About Microsoft Visual Studio** | Use **.NET from the CLI** and publish with **`-r wasi-wasm`** (install [WASI SDK](#wasi-sdk)) |

If `git --version`, `dotnet --version`, and `WASI_SDK_PATH` (with clang reachable
via that variable) all check out on Linux or Windows, skip ahead to
[Quick Start](#quick-start). On **macOS**, skip to [macOS build via Lima](#macos-build-via-lima).
Otherwise, install what is missing:

---

### Git

- **Windows:** Download from [git-scm.com](https://git-scm.com/). Accept defaults. When asked about PATH, choose "Git from the command line and also from 3rd-party software."
- **Linux:** `sudo apt install git` (Debian/Ubuntu) or `sudo dnf install git` (Fedora)
- **macOS:** `xcode-select --install`

---

### .NET SDK

The SDK drives restore, publish, and the NativeAOT-LLVM `wasi-wasm` cross-compile.
You do **not** need Visual Studio if you use the CLI only.

- **All platforms:** Download the latest **.NET SDK** (not just the runtime) from
  [dotnet.microsoft.com/download](https://dotnet.microsoft.com/download).
- **Windows (optional):** `winget install Microsoft.DotNet.SDK.10` (or the current
  major SDK package shown on the download page).

After installing, close and reopen your terminal so `dotnet` is on PATH.

`WasmImportLinkageAttribute`, which turns the `Sneeze.Call` import into a real wasm
import, is a .NET 9+ API; this repo targets **.NET 10**.

---

### WASI SDK

NativeAOT-LLVM expects **wasi-sdk 29.0** when publishing with **`-r wasi-wasm`**. If
the version marker is missing, the build warns `Wasi SDK version ?` and linking fails.

Download the release for your platform from the
[wasi-sdk 29 release page](https://github.com/WebAssembly/wasi-sdk/releases/tag/wasi-sdk-29).
Pick **x86_64** or **arm64** to match your **host** machine (Apple Silicon Macs use
**arm64**). On macOS the Lima VM installs its own Linux WASI SDK — you do not need
this step on the Mac host unless you are doing something else with clang locally.

After extracting, set **`WASI_SDK_PATH`** to the directory that contains
**`bin/clang`** and **`share/wasi-sysroot`**, then create the version marker file
the .NET toolchain looks for:

```sh
echo "29.0" > "$WASI_SDK_PATH/WASI-SDK-VERSION-29.0"
```

Verify before publishing:

```sh
echo "$WASI_SDK_PATH"
test -x "$WASI_SDK_PATH/bin/clang" && echo "clang OK"
cat "$WASI_SDK_PATH/WASI-SDK-VERSION-29.0"    # should print 29.0
```

#### Linux

```sh
mkdir -p ~/wasi-sdk-install && cd ~/wasi-sdk-install

# x86_64 (most Linux PCs):
curl -LO https://github.com/WebAssembly/wasi-sdk/releases/download/wasi-sdk-29/wasi-sdk-29.0-x86_64-linux.tar.gz
tar xzf wasi-sdk-29.0-x86_64-linux.tar.gz
mv wasi-sdk-29.0-x86_64-linux wasi-sdk

# arm64 Linux: use wasi-sdk-29.0-arm64-linux.tar.gz instead

export WASI_SDK_PATH="$HOME/wasi-sdk-install/wasi-sdk"
echo "29.0" > "$WASI_SDK_PATH/WASI-SDK-VERSION-29.0"
echo 'export WASI_SDK_PATH="$HOME/wasi-sdk-install/wasi-sdk"' >> ~/.bashrc
```

#### macOS (host install — optional)

You still **cannot** run `dotnet publish` natively on macOS for this project (see
[macOS build via Lima](#macos-build-via-lima)). This install is only needed if you
want a local clang for other work:

```sh
mkdir -p ~/wasi-sdk-install && cd ~/wasi-sdk-install

# Apple Silicon (M1/M2/M3):
curl -LO https://github.com/WebAssembly/wasi-sdk/releases/download/wasi-sdk-29/wasi-sdk-29.0-arm64-macos.tar.gz
tar xzf wasi-sdk-29.0-arm64-macos.tar.gz
mv wasi-sdk-29.0-arm64-macos wasi-sdk

# Intel Mac: use wasi-sdk-29.0-x86_64-macos.tar.gz instead

export WASI_SDK_PATH="$HOME/wasi-sdk-install/wasi-sdk"
echo "29.0" > "$WASI_SDK_PATH/WASI-SDK-VERSION-29.0"
echo 'export WASI_SDK_PATH="$HOME/wasi-sdk-install/wasi-sdk"' >> ~/.zprofile
```

#### Windows

Run in **PowerShell** (Windows 10+ includes `tar`):

```powershell
$InstallDir = "$env:USERPROFILE\wasi-sdk-install"
New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
Set-Location $InstallDir

Invoke-WebRequest -Uri "https://github.com/WebAssembly/wasi-sdk/releases/download/wasi-sdk-29/wasi-sdk-29.0-x86_64-windows.tar.gz" -OutFile wasi-sdk.tar.gz
tar xzf wasi-sdk.tar.gz
Rename-Item wasi-sdk-29.0-x86_64-windows wasi-sdk

$env:WASI_SDK_PATH = "$InstallDir\wasi-sdk"
"29.0" | Set-Content -Path "$env:WASI_SDK_PATH\WASI-SDK-VERSION-29.0" -NoNewline
[System.Environment]::SetEnvironmentVariable("WASI_SDK_PATH", $env:WASI_SDK_PATH, "User")
```

Open a **new** terminal so `WASI_SDK_PATH` is picked up, then confirm:

```powershell
echo $env:WASI_SDK_PATH
Test-Path "$env:WASI_SDK_PATH\bin\clang.exe"
Get-Content "$env:WASI_SDK_PATH\WASI-SDK-VERSION-29.0"
```

More background: [NativeAOT-LLVM prerequisites](https://github.com/dotnet/runtimelab/blob/feature/NativeAOT-LLVM/docs/using-nativeaot/prerequisites.md).

---

### macOS build via Lima

**`dotnet publish` cannot run natively on macOS** for this project. NativeAOT-LLVM is
the only .NET compiler with a WebAssembly backend, and its 10.0 host packages exist
for **linux-x64**, **linux-arm64**, and **win-x64** only — there is no
`runtime.osx-*` build on the experimental feed. Stock NativeAOT
(`Microsoft.DotNet.ILCompiler`) does run on macOS but has no wasm target, so it
cannot produce `module_cs.wasm` either.

To build on your Mac anyway, [Lima](https://github.com/lima-vm/lima) hosts the
compiler in a local Ubuntu VM while the repo stays on the Mac filesystem. On Apple
Silicon the VM is native **arm64**: Virtualization.framework cannot run x86_64 guests
on ARM Macs.

```sh
arch -arm64 brew install lima
cd ~/Dev/RP1/SneezeSDK_CS
chmod +x scripts/build-wasm-mac.sh scripts/build-wasm-guest.sh
make mac
```

The first run creates the VM and installs .NET 10 and the WASI SDK into `/opt` inside
it, which takes several minutes. Later runs only publish. The output is
`examples/csstool/wasm/module_cs.wasm`. Because `.gitignore` covers `*.wasm`, confirm
it with `ls` rather than `git status`.

The toolchain deliberately lives in `/opt` rather than `$HOME`: Lima mounts your Mac
home into the VM, so a WASI SDK installed under `~` would be the **macOS** build, and
Linux cannot execute its `clang`.

If an earlier attempt left a VM with the wrong architecture, delete it and retry:

```sh
limactl delete -f sneeze-wasm sneeze-wasm-x64
./scripts/build-wasm-mac.sh
```

On a normal Linux box you can call the same inner script directly:

```sh
DOTNET_ROOT=/usr/share/dotnet WASI_SDK_PATH="$HOME/wasi-sdk-install/wasi-sdk" \
  ./scripts/build-wasm-guest.sh
```

On Apple Silicon, install Homebrew packages natively — `brew` run under Rosetta
against the ARM prefix (`/opt/homebrew`) fails with "Cannot install under Rosetta 2
in ARM default prefix". Prefix the command if needed: `arch -arm64 brew install lima`.

---

### Visual Studio (optional, Windows)

Use this only on Windows if you want IDE debugging and project templates. Command-line
publish works with the **.NET SDK** and **WASI SDK** alone.

- **Visual Studio 2026:** [Visual Studio downloads](https://visualstudio.microsoft.com/) -
  install the workload that includes **.NET desktop development** and **WebAssembly /
  Native AOT** support as offered for your edition.
- **Visual Studio 2022:** [Visual Studio 2022 downloads](https://visualstudio.microsoft.com/vs/) -
  do not rely on the IDE alone for **`wasi-wasm`**. Install the **.NET SDK**, install
  [WASI SDK](#wasi-sdk), and run **`dotnet publish`** with **`-r wasi-wasm`** from a
  terminal.

On **Linux**, use the CLI only. On **macOS**, use **`make mac`** (Lima). Visual
Studio is not required on Unix.

---

## Quick Start

Run from the **repository root**. Unlike the C port's `emcc` command (which expects
paths relative to `examples/cstool`), `dotnet publish` takes a project file path and
works the same from the root on every platform.

The single-line forms below sidestep shell line-continuation differences.

### Linux / macOS (`bash`)

**Linux** (direct publish):

```bash
cd SneezeSDK_CS
dotnet publish examples/csstool/csstool.csproj -r wasi-wasm -c Release -p:DebugType=none -p:IlcLlvmTarget=wasm32-unknown-wasip1 --configfile examples/csstool/nuget.config
cp examples/csstool/bin/Release/net10.0/wasi-wasm/publish/module_cs.wasm examples/csstool/wasm/module_cs.wasm
```

**macOS** (Lima VM — do not run `dotnet publish` directly):

```bash
cd SneezeSDK_CS
make mac
```

Or:

```bash
./scripts/build-wasm-mac.sh
```

### Windows (PowerShell)

```powershell
cd SneezeSDK_CS
dotnet publish examples/csstool/csstool.csproj -r wasi-wasm -c Release -p:DebugType=none -p:IlcLlvmTarget=wasm32-unknown-wasip1 --configfile examples/csstool/nuget.config
Copy-Item examples/csstool/bin/Release/net10.0/wasi-wasm/publish/module_cs.wasm examples/csstool/wasm/module_cs.wasm
```

All three write the same artifact: **`examples/csstool/wasm/module_cs.wasm`**.

### Publish properties

| Property / flag | Why it is there |
|-----------------|-----------------|
| `-r wasi-wasm` | Selects the WASI WebAssembly runtime identifier |
| `-c Release` | Optimized output; guest modules are fetched over the network |
| `-p:DebugType=none` | Keeps debug metadata out of the published module |
| `-p:IlcLlvmTarget=wasm32-unknown-wasip1` | Emits a plain core module. The default `wasm32-unknown-wasip2` links a *component* whose type section cannot carry the custom `Sneeze` import |
| `--configfile examples/csstool/nuget.config` | Points restore at the **dotnet-experimental** feed where `ILCompiler.LLVM` packages ship |

Key settings in `examples/csstool/csstool.csproj`:

| Setting | Why it is there |
|---------|-----------------|
| `OutputType=library` | Reactor-style module with no `main`; the engine drives it through the exported lifecycle symbols |
| `PublishTrimmed` / `SelfContained` | Required by NativeAOT-LLVM |
| `MSBuildEnableWorkloadResolver=false` | Keeps the unused wasm-tools workload from confusing the toolchain |
| `WasmEnableExceptionHandling=false` | Keeps wasm EH out of the module; the WASI build links emulated exception handling instead |
| `InvariantGlobalization`, `UseSystemResourceKeys`, `EventSourceSupport=false`, `StackTraceSupport=false` | Keeps ICU data, resource strings, and diagnostic machinery out of the module |
| `DropWasiComponentType` target | Strips the component-type WIT the WASI linker would otherwise embed when targeting wasip1 |

If restore fails with `Microsoft.NET.ILLink.Tasks` >= 10.0.12 missing, the repo root
`Directory.Build.props` pins 10.0.10 until that package ships on nuget.org.

### The optional Makefile

`Makefile` at the repo root wraps the same `dotnet publish` invocation and copies
the output to `examples/csstool/wasm/module_cs.wasm`:

```bash
make          # Linux / Windows (with GNU make or BSD make)
make mac      # macOS (Lima)
```

The documented, supported path is the direct `dotnet publish` command above (or
`make mac` on macOS).

---

## Verifying the Build

A correct module imports **`Sneeze.Call`** plus around a dozen **`wasi_snapshot_preview1`**
functions (clocks, random, environ, stdio — provided by the engine through wasmtime's
WASI implementation) and exports **seven** lifecycle entry points. Inspect it with
any WebAssembly disassembler — `wasm-objdump` (WABT) or `wasm-dis` (Binaryen):

```bash
wasm-objdump -x examples/csstool/wasm/module_cs.wasm
```

What you should see:

| Kind | Name | Purpose |
|------|------|---------|
| import | `Sneeze.Call` | The single guest -> host crossover; the host supplies it |
| import | `wasi_snapshot_preview1.*` | WASI preview 1 syscalls linked by wasi-libc; the engine supplies them |
| export | `Alloc` | Host allocates guest memory (to place the Open snapshot and event packets) |
| export | `Free` | Host releases guest memory it allocated |
| export | `Notify` | Host -> guest event entry point; decodes the packet and dispatches to `Timer`, `Request`, or one of the four `Socket_*` hooks |
| export | `Init` | Module loaded, before any fabric |
| export | `Open` | A fabric opened; loads the snapshot, calls your `Open` hook |
| export | `Close` | A fabric closed; calls your `Close` hook |
| export | `Shutdown` | Module unloading; calls your `Shutdown` |

Unlike the C and C++ guests, which are freestanding and import only `Sneeze.Call`, a
managed guest links wasi-libc and therefore imports WASI preview 1. The engine
registers wasmtime WASI with no preopened directories and no inherited environment, so
`Sneeze.Call` remains the only way into the host application.

The module also exports the WASI reactor `_initialize`, but NativeAOT's entry points
bring the runtime up on their own, so the engine does not need to call it first.

---

## The csstool example

`examples/csstool` is the C# version of the "single stool" fabric: a spatial fabric
that puts one 3D model on screen. It is the smallest complete example - a guest
module, its manifest, and the model it draws.

```
examples/csstool/
+-- cswasm.json             the spatial fabric (the scene, as data)
+-- csstool.csproj          the guest module project (carries the toolchain)
+-- nuget.config            the dotnet-experimental feed NativeAOT-LLVM ships from
+-- src/module.cs           the guest module source
+-- wasm/module_cs.wasm     the compiled module (build output)
+-- assets/Stool.glb        the 3D model
```

### What the module does

`src/module.cs` subclasses `INSTANCE` and overrides `Open`, which the engine calls
once when a fabric loads the module. It logs a line, builds a physical map object
named "Stool" that references the model, creates it as the fabric's root node, and
doubles its scale:

```csharp
using SNEEZE;

internal sealed class MY_MODULE : INSTANCE
{
   public override void Open (HOST pHost)
   {
      SNEEZE_ABI_MAPOBJECT pRoot = SNEEZE_ABI_MAPOBJECT.Physical ();
      NODE                 pNode;

      pHost.Console ().Log ("hello from wasm");

      pRoot.Name ("Stool").Reference ("assets/Stool.glb");

      pNode = pHost.Fabric ().Node_Root (pRoot);

      if (pNode.IsValid ())
      {
         pNode.Scale (2.0);
      }
   }
}
```

You never write the raw ABI exports yourself in the hook — you declare them once in
the `SNEEZE_EXPORT` block at the bottom of the file (see [Declaring the exports](#declaring-the-exports)).

### Declaring the exports

Rust emits the seven ABI exports from the `instance!` macro and C++ from
`SNEEZE_INSTANCE (T)`. C# has no macro, so a module declares them itself - one line
of body each, routed straight into `RUNTIME`. Copy the block as-is and change only
the type named in `g_pInstance`:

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
      RUNTIME.Instance_Get ().Open (RUNTIME.Host_Acquire (twFabricIx));
   }

   // ... Alloc, Free, Notify, Init, Close, Shutdown
}
```

`[UnmanagedCallersOnly (EntryPoint = "...")]` is what gives the wasm export its ABI
name, and it only works on a `static` method with blittable arguments - which is
why the seven signatures use `int` / `long` / `ulong` and nothing else. `Register`
runs first in every export, exactly as the C++ macro does, so the instance is in
place whichever export the engine reaches first.

Because one WASM instance can serve several fabrics at once, key any per-fabric
state you retain by `HOST.Index ()`. The SDK keeps a per-fabric `HOST` registry, so
the handle passed to `Open`, to `Close`, and to every asynchronous callback in
between is the same one. The `Close` export releases it: call `Host_Release` after
your `Close` hook returns, as the example does.

### The fabric

`cswasm.json` is the scene as data. It names the container, lists the one module to
run, and carries an (empty here) `Data` block:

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

**`Modules` is an array of objects, one per module** - exactly as shown above. Do
not repeat `sUrl` inside a single object to load two modules: JSON keeps only the
last duplicate key.

### Running it

The browser loads a fabric from the network, not from local disk. Upload
`cswasm.json`, `wasm/module_cs.wasm`, and `assets/Stool.glb` to a web server
**keeping the same relative layout**, then open the fabric's URL in the browser.

On load the engine logs the instantiation and the export lookup, so a successful
run looks roughly like:

```
INFO: WASM_INSTANCE Instantiated [https://<host>/wasm/module_cs.wasm]
      (exports: Init=1 Shutdown=1 Open=1 Close=1)
```

followed by your `Console.Log` line. Anything logged as `Open trapped` or
`Failed to load WASM` after that points at [Troubleshooting](#troubleshooting).

---

## Memory and strings

- **The `Alloc` / `Free` handshake is handled for you.** `RUNTIME.Alloc` and
  `RUNTIME.Free` back the Open snapshot handshake with `NativeMemory`; you only
  forward the two exports to them.
- **`STORAGE.Get` and `DATA.Get` return a nullable string.** Where Rust returns
  `Option<String>` and C++ `std::optional<std::string>`, these return `string?` -
  `null` for a missing or null value. Both do the ABI's size-probe-then-exact-read
  internally.
- **Snapshot getters never return null.** A missing field yields `""`. The view
  objects are valid until the next `Open`, which replaces the parsed store.
- **Builders need no freeing.** `SNEEZE_ABI_MAPOBJECT` holds its 528 wire bytes in a
  managed array, so the C SDK's `MapObject_Free` has no twin here. The GC may move
  that array, so `FABRIC` pins the bytes for the duration of the call instead.
  `MAP_SERVICE` (592 bytes) and `MOMENT` (44 bytes) work the same way.
- **Text arguments are copied into unmanaged scratch.** The ABI passes strings as an
  `(offset, length)` pair into guest memory, so the bytes must hold still across the
  synchronous `Call`. `PACKET` owns that scratch and releases it in `Send`.
- **`REQUEST` and `SOCKET` text getters never return null.** They return `""` when
  the value is absent, matching the Rust and C++ ports. `REQUEST.Body` and
  `SOCKET.Recv` return a `byte[]` (empty on failure), sized by a query call and then
  read in one pass rather than probed.
- **Handles are closed explicitly.** A `REQUEST` lives until `Close`; a `SOCKET`
  stays readable after it closes and is released by `Free`. Both are also reclaimed
  when the fabric closes, so a leak is bounded by the fabric.

---

## API reference

Semantics live in the sibling **SneezeSDK** repository under `docs/api/` (one page
per class). Only the C# signatures implemented in this repo are given here.

These handle types recur throughout:

| Type | Width | Meaning |
|------|-------|---------|
| `HOST` | struct (ulong index) | The SDK root handle, one per fabric, passed into `Open` / `Close`. |
| `NODE` | struct (ulong composed) | A live scene node's composed object index (16-bit class + 48-bit index). |
| `REQUEST` | struct (ulong handle) | One HTTP exchange, opened by `Network.Request_Open`, released by `Close`. |
| `SOCKET` | struct (ulong handle) | One WebSocket connection, opened by `Network.Socket_Open`, released by `Free`. |
| `SNEEZE_ABI_MAPOBJECT` | class | A guest-local map-object builder with fluent setters. |
| `MAP_SERVICE` | class | A guest-local map-service builder, passed to `Fabric.Node_Map_Service`. |
| `MOMENT` | class | A wall-clock value: both scalar forms plus both calendar breakdowns, filled by the host. |

### SDK version

This SDK's own release version, generated at build time from the repo-root
`VERSION` file. Distinct from `SNEEZE_ABI.SNEEZE_ABI_VERSION`, which versions the
wire framing and moves only on a breaking packet-format change. See
[Versioning](#versioning).

```csharp
string RUNTIME.getSDKVersion ();           // "0.2.0" - baked in at compile time

SNEEZE_SDK_VERSION.Major                     // 0
SNEEZE_SDK_VERSION.Minor                     // 1
SNEEZE_SDK_VERSION.Patch                     // 0
SNEEZE_SDK_VERSION.String                    // "0.2.0"
```

### Instance

See SneezeSDK `docs/api/INSTANCE.md`. Subclass `INSTANCE` and override any subset;
unoverridden hooks are no-ops. Key per-fabric state by `HOST.Index ()`.

```csharp
public class INSTANCE
{
   public virtual void Init ();
   public virtual void Open  (HOST pHost);
   public virtual void Close (HOST pHost);
   public virtual void Shutdown ();

   public virtual void Timer   (HOST pHost, ulong twTimerIx, ulong qwParam);
   public virtual void Request (HOST pHost, REQUEST pRequest, bool bSuccess);

   public virtual void Socket_Opened   (HOST pHost, SOCKET pSocket);
   public virtual void Socket_Received (HOST pHost, SOCKET pSocket, bool bBinary, long nSize);
   public virtual void Socket_Failed   (HOST pHost, SOCKET pSocket);
   public virtual void Socket_Closed   (HOST pHost, SOCKET pSocket, int wCode, bool bClean);
}
```

The five asynchronous hooks arrive on the engine thread that drives the module, one
at a time per fabric. `Request` fires once per sent request; the four `Socket_*`
hooks mirror the browser's `open` / `message` / `error` / `close` events. All of them
are dispatched from `RUNTIME.Notify`, so a module that forwards that export gets
them for free.

### Console

Reach it through `pHost.Console ()`. See SneezeSDK `docs/api/CONSOLE.md`.

```csharp
void Log             (string? sText);
void Debug           (string? sText);
void Info            (string? sText);
void Warn            (string? sText);
void Error           (string? sText);
void Group           (string? sText);
void Group_Collapsed (string? sText);
void Count           (string? sText);
void Count_Reset     (string? sText);
void Time            (string? sText);
void Time_End        (string? sText);
void Time_Log        (string? sText);
void Assert          (bool bCondition, string? sText);
void Group_End       ();
```

### Storage

See SneezeSDK `docs/api/STORAGE.md`. `eSNEEZE_ABI_SILO_SCOPE` selects the silo.
An empty path (`""`) addresses the scope's whole root document.

```csharp
bool     Has    (eSNEEZE_ABI_SILO_SCOPE eScope, string? sPath);
string?  Get    (eSNEEZE_ABI_SILO_SCOPE eScope, string? sPath);
bool     Set    (eSNEEZE_ABI_SILO_SCOPE eScope, string? sPath, string? sJson);
bool     Remove (eSNEEZE_ABI_SILO_SCOPE eScope, string? sPath);
```

### Data

See SneezeSDK `docs/api/DATA.md`. The immutable analog of storage: `Has` and `Get`
only, no scope.

```csharp
bool    Has (string? sPath);
string? Get (string? sPath);
```

### Services

See SneezeSDK `docs/api/SERVICES.md`. Reached through `pHost.Services ()`. Keyed by
service name; `Get` hands back the named service's whole JSON object as text (or
`null` when the fabric declares no such service), which the guest parses itself - a
service carries whatever fields its author chose.

```csharp
bool    Has (string? sName);
string? Get (string? sName);
```

### Map-object builder

See SneezeSDK `docs/api/MAPOBJECT.md`. Factory methods allocate a builder; fill it
with fluent setters, hand it to `Fabric.Node_Root` / `Fabric.Node_Open`, then let it
be collected. `dwColor` is `0xRRGGBB`, packed into `fColor`'s bits.

```csharp
static SNEEZE_ABI_MAPOBJECT New         (ushort wClass);
static SNEEZE_ABI_MAPOBJECT Root        ();
static SNEEZE_ABI_MAPOBJECT Celestial   ();
static SNEEZE_ABI_MAPOBJECT Terrestrial ();
static SNEEZE_ABI_MAPOBJECT Physical    ();
static SNEEZE_ABI_MAPOBJECT Panel       ();
static SNEEZE_ABI_MAPOBJECT Light       ();

SNEEZE_ABI_MAPOBJECT Parent     (ushort wClass, ulong twObjectIx);
SNEEZE_ABI_MAPOBJECT ObjectIx   (ulong twObjectIx);
SNEEZE_ABI_MAPOBJECT Name       (string? sName);
SNEEZE_ABI_MAPOBJECT Reference  (string? sReference);
SNEEZE_ABI_MAPOBJECT Type       (byte bType);
SNEEZE_ABI_MAPOBJECT Subtype    (byte bSubtype);
SNEEZE_ABI_MAPOBJECT Position   (double dX, double dY, double dZ);
SNEEZE_ABI_MAPOBJECT Rotation   (double dX, double dY, double dZ, double dW);
SNEEZE_ABI_MAPOBJECT Scale      (double dScale);
SNEEZE_ABI_MAPOBJECT Scale_Axes (double dX, double dY, double dZ);
SNEEZE_ABI_MAPOBJECT Bound      (double dX, double dY, double dZ);
SNEEZE_ABI_MAPOBJECT Orbit      (double dA, double dB, long tmPeriod, long tmOrigin);
SNEEZE_ABI_MAPOBJECT Properties_Celestial (float fMass, float fGravity, uint dwColor, float fBrightness, float fReflectivity);
SNEEZE_ABI_MAPOBJECT Properties_Light     (float fOpeningAngle, float fFalloffAngle, uint dwColor, float fBrightness);
```

### Map-service builder

See SneezeSDK `docs/api/FABRIC.md`. A 592-byte builder describing the map service a
fabric's nodes come from, handed to `Fabric.Node_Map_Service`.

```csharp
static MAP_SERVICE New ();

MAP_SERVICE Namespace (string? sNamespace);
MAP_SERVICE Service   (string? sService);
MAP_SERVICE Connect   (string? sConnect);
MAP_SERVICE RootUrl   (string? sRootUrl);
MAP_SERVICE Auth      (bool bAuth);
MAP_SERVICE Class     (ushort wClass);
MAP_SERVICE ObjectIx  (ulong twObjectIx);
```

### Fabric / Node

See SneezeSDK `docs/api/FABRIC.md` and `docs/api/NODE.md`. `Fabric` is reached
through `pHost.Fabric ()`. Connecting a map service (either `Node_Map_Service` call)
and building nodes by hand are **mutually exclusive**: once the browser owns the
mapping, the guest no longer mutates that fabric's nodes.

```csharp
bool Node_Map_Service    (MAP_SERVICE pService);
bool Node_Map_Service_Ex (string? sName);
NODE Node_Map_Data       (string? sPath);
NODE Node_Root           (SNEEZE_ABI_MAPOBJECT pObject);
NODE Node_Open           (SNEEZE_ABI_MAPOBJECT pObject);
bool Node_Close          (NODE pNode);

ulong  Composed   ();
ushort Class      ();
ulong  ObjectIx   ();
bool   IsValid    ();
void   Position   (double dX, double dY, double dZ);
void   Rotation   (double dX, double dY, double dZ, double dW);
void   Scale      (double dScale);
void   Scale_Axes (double dX, double dY, double dZ);
void   Bound      (double dX, double dY, double dZ);
void   Name       (string? sName);
void   Resource   (string? sUrl);
void   Panel      (string? sRml);
```

`pHost.Scene ()` still exists as an empty scaffold for the scene-wide ambient,
directional, and background calls; it carries no node methods.

### Moment

See SneezeSDK `docs/api/MOMENT.md`. A 44-byte wall-clock value the host fills in one
call: both scalar forms (`Time`, `Date`) plus the full UTC and local calendar
breakdowns, so every getter reads a cached field. Setters re-cross to the host, which
owns all civil normalization, and rewrite the value in place - JavaScript `Date`
semantics. A zeroed MOMENT (`IsValid () == false`) is the invalid sentinel.

```csharp
static MOMENT Null       ();
static MOMENT From_Time  (long tm);
static MOMENT From_Date  (long dt);
static MOMENT From_Parts (int nYear, int nMonth, int nDay, int nHour, int nMinute, int nSecond, eSNEEZE_ABI_CHRONO_ZONE eZone);
static MOMENT Parse      (string? sText, eSNEEZE_ABI_CHRONO_ZONE eZone);

bool IsValid     ();
long Time        ();
long Date        ();
int  Zone_Offset ();

int Year (); int Month (); int Day (); int Weekday ();
int Hour (); int Minute (); int Second (); int Milli (); int Tick ();
// ... the _Utc twin of each, and the _Set / _Utc_Set mutators ...

void Date_Set (long dt);

string String_Iso ();
string Json       ();
string Format     (eSNEEZE_ABI_CHRONO_ZONE eZone, string? sSpec);
string String     ();
string String_Utc ();
```

### Chrono

See SneezeSDK `docs/api/CHRONO.md`. Reached through `pHost.Chrono ()`. The two
scalars skip the MOMENT struct entirely; `Now` fills a fresh one.

```csharp
long   Time ();   // 1/64 s since 1601-01-01, UTC
long   Date ();   // Unix ms since 1970-01-01, UTC
MOMENT Now  ();
```

### Performance

See SneezeSDK `docs/api/PERFORMANCE.md`. Reached through `pHost.Performance ()`. The
monotonic clock, in 100 ns units since this fabric's own origin (the browser's
`performance.timeOrigin` is per document; a Sneeze origin is per fabric).

```csharp
long   Now    ();
MOMENT Origin ();
```

### Timer

See SneezeSDK `docs/api/TIMER.md`. Reached through `pHost.Timer ()`. Both arming
calls return a `twTimerIx` (0 on failure) and echo `qwParam` on the fire delivered to
`INSTANCE.Timer`.

```csharp
ulong Set      (int nValue, eSNEEZE_ABI_TIMER_UNIT eUnit, ulong qwParam);
ulong Interval (int nValue, eSNEEZE_ABI_TIMER_UNIT eUnit, ulong qwParam);
bool  Clear    (ulong twTimerIx);
```

### Network

See SneezeSDK `docs/api/NETWORK.md`. Reached through `pHost.Network ()`. Opens the
two kinds of network object. A request URL may be relative to the fabric; a socket
URL must be absolute (`ws://` or `wss://`). The `_Ex` opens add an integrity hash and
an offered subprotocol respectively. A failed open returns an invalid handle
(`IsValid () == false`), never null.

```csharp
REQUEST Request_Open    (eSNEEZE_ABI_REQUEST_VERB eVerb, string? sUrl);
REQUEST Request_Open_Ex (eSNEEZE_ABI_REQUEST_VERB eVerb, string? sUrl, string? sIntegrity);
SOCKET  Socket_Open     (string? sUrl);
SOCKET  Socket_Open_Ex  (string? sUrl, string? sProtocol);
```

### Request

See SneezeSDK `docs/api/REQUEST.md`. One HTTP exchange: open it, configure it, send
it, read the response from `INSTANCE.Request`, close it. A `GET` is served from the
browser cache when it can be; every other verb bypasses the cache. The response
getters are meaningful only after the callback.

```csharp
bool Header_Set  (string? sName, string? sValue);
bool Timeout_Set (int nMilli);
bool Send        ();
bool Send_Text   (string? sText);
bool Send_Bytes  (byte[]? aByte);
bool Abort       ();
bool Close       ();

eSNEEZE_ABI_REQUEST_STATE State ();
int    Status       ();
long   Size         ();
bool   IsCached     ();
string Status_Text  ();
string Url          ();
string Header       (string? sName);
string Header_All   ();
string Content_Type ();
string Error        ();
string Text         ();
byte[] Body         ();

ulong Index   ();
bool  IsValid ();
```

### Socket

See SneezeSDK `docs/api/SOCKET.md`. One WebSocket connection. Sends before
`INSTANCE.Socket_Opened` are refused. `Socket_Received` reports that a message is
waiting; take it off the receive queue with `Recv_Text` or `Recv`. `Close` starts the
closing handshake and the handle stays readable afterwards - `Free` releases it.

```csharp
bool Send_Text  (string? sText);
bool Send_Bytes (byte[]? aByte);
bool Close      ();
bool Close_Ex   (int wCode, string? sReason);
bool Free       ();

eSNEEZE_ABI_SOCKET_STATE State ();
long   Buffered  ();
string Url       ();
string Protocol  ();
string Error     ();
string Recv_Text ();
byte[] Recv      ();

ulong Index   ();
bool  IsValid ();
```

### Snapshot views

See SneezeSDK `docs/api/SNAPSHOT.md`. Parsed once, privately, before your `Open`
runs. Reach them through `pHost.Location ()`, `pHost.Resource ()`, and so on.
Every getter returns a non-null string; a missing field yields `""`.

```csharp
// LOCATION - see docs/api/LOCATION.md
string Href     ();
string Protocol ();
string Host     ();
string Pathname ();
string Origin   ();

// RESOURCE - see docs/api/RESOURCE.md
ulong  Id   ();
string Name ();

// CONTAINER - see docs/api/CONTAINER.md
string Name                ();
string Organization      ();
string OrganizationHash  ();
string Persona           ();
string PersonaHash       ();
string Fingerprint       ();
int    Trust             ();
string DisplayName       ();
string DisplayOrganization ();

// SIGNATURE - see docs/api/SIGNATURE.md
string Algorithm      ();
bool   IsValid        ();
bool   IsChainTrusted ();
bool   IsChainExpired ();

// AGENT - see docs/api/AGENT.md
string Browser_Name    ();
string Browser_Version ();
string Engine_Name     ();
string Engine_Version  ();
string Platform        ();
string Language        ();

// MODULE list - see docs/api/MODULE.md (read through HOST.Modules ())
MODULE[] aModules = pHost.Modules ();
string   sUrl     = aModules[nIz].Url  ();
string   sHash    = aModules[nIz].Hash ();
```

---

## Rebuilding After Code Changes

Every build is a full `dotnet publish` that compiles the SDK library and your module
into one wasm module. Re-run the [Quick Start](#quick-start) command whenever any of
these change:

- your module source (`examples/csstool/src/module.cs` or your own)
- any SDK source under `src/`
- `examples/csstool/csstool.csproj` toolchain settings

**Always redeploy after rebuilding.** A stale `.wasm` on the CDN is
indistinguishable from a code bug at load time.

On macOS, use **`make mac`** or **`./scripts/build-wasm-mac.sh`**, not
`dotnet publish` directly.

---

## Versioning

Two versions travel with a module, on separate axes:

| Version | Declared in | Meaning | Moves when |
|---------|-------------|---------|------------|
| `SNEEZE_SDK_VERSION_*` | `VERSION` (this repo) | The release version of this C# binding | This SDK cuts a release |
| `SNEEZE_ABI_VERSION` | `src/Sneeze_Abi.cs` (mirrors `sneeze_abi.h`) | The wire-framing version | The packet format breaks - never for adding a method |

### Reading it

```csharp
using SNEEZE;

public override void Open (HOST pHost)
{
   pHost.Console ().Log (RUNTIME.getSDKVersion ());   // "0.2.0"

   if (SNEEZE_SDK_VERSION.Major >= 1)
   {
      // compile-time branch on the SDK release
   }
}
```

`getSDKVersion` returns a compile-time constant string — there is nothing to dispose.

### Setting it

The `VERSION` file at the repo root is the human-facing source of truth
(currently `0.2.0`). **`Directory.Build.targets`** reads it before every compile and
generates `Sneeze_Version.g.cs` with `SNEEZE_SDK_VERSION.Major` / `Minor` / `Patch` /
`String`.

Every build can override the numbers without editing any file:

```bash
dotnet publish examples/csstool/csstool.csproj -r wasi-wasm -c Release \
  -p:SneezeSdkVersionMajor=1 -p:SneezeSdkVersionMinor=2 -p:SneezeSdkVersionPatch=0 \
  ...
```

Pass `-p:SneezeSdkVersionString=1.2.0-rc1` when the label cannot be spelled from
three integers alone.

A `make` build reads `VERSION` and passes the three numbers through automatically:

```bash
make version        # print the version in VERSION
make                # build with VERSION's numbers injected
make mac            # same, via Lima on macOS
```

---

## Keeping the ABI in sync

Unlike the C port, this repository does **not** `#include` `sneeze_abi.h` at compile
time. The ABI is mirrored in `src/Sneeze_Abi.cs`. When the canonical ABI changes in
the sibling **SneezeSDK** repository, update that file to match.

Keep **SneezeSDK** and **SneezeSDK_CS** on the same branch (normally `main`):

```bash
cd ../SneezeSDK    && git pull origin main
cd ../SneezeSDK_CS && git pull origin main
```

Compare the ABI revision in both trees when something looks wrong at runtime. A stale
mirror in `Sneeze_Abi.cs` produces compile errors (missing constants) or, worse, silent
wire mismatches if only the method numbers drifted.

---

## How the Build Works

If you just want to build a module, [Quick Start](#quick-start) is all you need. This
section is for when something breaks.

### One publish, two projects

There is no separate SDK static library. A single `dotnet publish` on
`examples/csstool/csstool.csproj`:

1. **Compiles the SDK** (`src/Sneeze.csproj`) - the FFI packet writer, the JSON
   reader, the snapshot parser, the map-object builder, the typed subsystem surface,
   and the instance registry.
2. **Compiles your module** (`examples/csstool/src/module.cs`) - the class that
   subclasses `INSTANCE` and the `SNEEZE_EXPORT` block.
3. **NativeAOT-LLVM** trims and compiles the whole graph to `module_cs.wasm`.

The guest project (`csstool.csproj`) carries the NativeAOT-LLVM toolchain packages
from the **dotnet-experimental** feed (`examples/csstool/nuget.config`). The SDK
project (`Sneeze.csproj`) is an ordinary managed class library with no toolchain
references.

### The moving parts

- **`src/Sneeze_Abi.cs`** - the ABI mirror: `wType` / `wMethod` numbers, enums,
  `OBJECTIX` helpers, and the wire-struct size constants.
- **`src/Sneeze_Ffi.cs`** - the single host import (`Sneeze.Call`) and the `PACKET`
  writer that feeds it.
- **`src/Sneeze_Objects.cs`** - the typed subsystem surface (`CONSOLE`, `STORAGE`,
  `DATA`, `SERVICES`, `FABRIC`, `NODE`, `CHRONO`, `PERFORMANCE`, `TIMER`, `NETWORK`,
  `REQUEST`, `SOCKET`) plus the `HOST` root handle.
- **`src/Sneeze_MapObject.cs`** - the `SNEEZE_ABI_MAPOBJECT` builder and wire struct.
- **`src/Sneeze_MapService.cs`** - the `MAP_SERVICE` builder and wire struct.
- **`src/Sneeze_Moment.cs`** - the `MOMENT` wall-clock value and its host fills.
- **`src/Sneeze_Snapshot.cs`** - parses the Open snapshot JSON once, privately, into
  owned records before your `Open` runs.
- **`src/Sneeze_Json.cs`** - a tiny dependency-free JSON reader used only by the
  snapshot parser.
- **`src/Sneeze_Instance.cs`** - the `INSTANCE` lifecycle base class and the
  `RUNTIME` registry plus `Alloc` / `Free` / `Notify` plumbing.
- **`src/Sneeze_Version.cs`** + generated **`Sneeze_Version.g.cs`** - the SDK release
  version constants and `RUNTIME.getSDKVersion ()`. See [Versioning](#versioning).

### Why wasip1, not wasip2

NativeAOT-LLVM defaults to `wasm32-unknown-wasip2`, which links a WebAssembly
*component* whose type section cannot encode the custom `Sneeze` import. Pass
`-p:IlcLlvmTarget=wasm32-unknown-wasip1` to emit a plain core module instead.
`csstool.csproj` also drops the component-type WIT the linker would otherwise embed
(target `DropWasiComponentType`).

### Why not `browser-wasm`

The `browser-wasm` RID targets Emscripten and emits JavaScript glue (`invoke_*`,
`EM_JS`). Artemis instantiates a plain WASI core module through wasmtime; using
`browser-wasm` causes indirect-call traps. Use **`wasi-wasm`** with
**`wasm32-unknown-wasip1`**.

---

## Directory Layout

```
SneezeSDK_CS/
+-- README.md
+-- LICENSE                     Apache 2.0
+-- VERSION                     SDK release version - source of truth (see Versioning)
+-- Makefile                    Optional convenience wrapper around dotnet publish
+-- Directory.Build.props       Pins ILLink.Tasks until 10.0.12 ships on nuget.org
+-- Directory.Build.targets     Generates SNEEZE_SDK_VERSION from VERSION
+-- .gitignore
+-- src/                        SDK implementation (compiled into every module)
|   +-- Sneeze.csproj           The SDK class library (no toolchain packages)
|   +-- Sneeze_Abi.cs           ABI mirror: types, enums, wire constants
|   +-- Sneeze_Version.cs       getSDKVersion ()
|   +-- Sneeze_Ffi.cs           Sneeze.Call import + PACKET writer
|   +-- Sneeze_Json.cs          Minimal JSON reader (private; snapshot parsing only)
|   +-- Sneeze_Snapshot.cs      Open-snapshot parse + typed views
|   +-- Sneeze_MapObject.cs     528-byte MAPOBJECT wire struct + builder
|   +-- Sneeze_MapService.cs    592-byte MAP_SERVICE wire struct + builder
|   +-- Sneeze_Moment.cs        44-byte MOMENT wall-clock value
|   +-- Sneeze_Objects.cs       HOST / CONSOLE / STORAGE / DATA / FABRIC / NODE / NETWORK / ...
|   +-- Sneeze_Instance.cs      INSTANCE lifecycle + RUNTIME + HOST registry
+-- scripts/
|   +-- build-wasm-mac.sh       macOS entry point (starts Lima, runs guest script)
|   +-- build-wasm-guest.sh     Linux publish script (used inside Lima too)
|   +-- lima.yaml               Lima VM definition (Apple Silicon / arm64 Linux)
|   +-- lima-x64.yaml           Lima VM definition (Intel Mac / x86_64 Linux)
+-- examples/
    +-- csstool/                The "single stool" fabric - smallest complete example
        +-- cswasm.json         The fabric (the scene, as data)
        +-- csstool.csproj      The guest module project (carries the toolchain)
        +-- nuget.config        dotnet-experimental feed for ILCompiler.LLVM
        +-- src/module.cs       The guest module source
        +-- assets/Stool.glb    The 3D model
        |
        |   --- Generated at build time ---
        +-- wasm/
            +-- module_cs.wasm  The compiled module
```

The sibling **SneezeSDK** repository (not shown above, and not a submodule of this
one) holds the canonical ABI header and the cross-language API manual. See
[Keeping the ABI in sync](#keeping-the-abi-in-sync).

---

## Dependencies

| Dependency | Ref | Repository / source | Purpose |
|------------|-----|---------------------|---------|
| .NET SDK | 10.0 | [dotnet.microsoft.com/download](https://dotnet.microsoft.com/download) | Restore, MSBuild, and the managed compiler front end. Build-time only. |
| NativeAOT-LLVM (`ILCompiler.LLVM`) | 10.0.0-* | [dotnet-experimental feed](https://dev.azure.com/dnceng/public/_artifacts/feed/dotnet-experimental) | The only .NET toolchain with a WebAssembly backend. Configured in `examples/csstool/nuget.config`. Build-time only. |
| WASI SDK | 29.0 | [WebAssembly/wasi-sdk releases](https://github.com/WebAssembly/wasi-sdk/releases/tag/wasi-sdk-29) | clang + wasi-libc for the final link step. Build-time only. |
| Lima (macOS only) | any | [lima-vm/lima](https://github.com/lima-vm/lima) | Hosts the Linux compiler on macOS. Build-time only. |

The one **runtime** dependency is the host itself: the module imports `Sneeze.Call`
and WASI preview 1 syscalls, which the Sneeze engine supplies at instantiation.

There are **no third-party NuGet packages** in the SDK library itself beyond what
NativeAOT-LLVM pulls in for the guest publish. The JSON reader is written in-tree
(`src/Sneeze_Json.cs`) so the SDK stays dependency free.

---

## Troubleshooting

| Problem | Likely cause | Fix |
|---------|-------------|-----|
| `NativeAOT-LLVM 10.0 has no macOS host packages` | You ran `dotnet publish` directly on macOS | Use **`make mac`** or **`./scripts/build-wasm-mac.sh`**. See [macOS build via Lima](#macos-build-via-lima). |
| `NU1101: Unable to find package runtime.osx-arm64.Microsoft.DotNet.ILCompiler.LLVM` | Same — native macOS publish is unsupported | Use Lima, or build on Linux/Windows and copy the wasm. |
| `unsupported arch: x86_64` (Lima) | Apple Silicon picked an x86_64 VM, or a Rosetta terminal confused host detection | Delete broken VMs: `limactl delete -f sneeze-wasm sneeze-wasm-x64`. Pull latest scripts (they use `sysctl hw.optional.arm64`). Re-run `./scripts/build-wasm-mac.sh`. |
| `Cannot install under Rosetta 2 in ARM default prefix` (Homebrew) | Terminal is running under Rosetta against `/opt/homebrew` | Use a native ARM terminal, or: `arch -arm64 brew install lima`. |
| `Wasi SDK version ?` then link failure | `WASI_SDK_PATH` unset or missing `WASI-SDK-VERSION-29.0` | Set `WASI_SDK_PATH` to the SDK root and run `echo "29.0" > "$WASI_SDK_PATH/WASI-SDK-VERSION-29.0"`. |
| Restore fails on `ILCompiler.LLVM` | Missing `--configfile examples/csstool/nuget.config` | Pass the config file on every publish, or use `make` / `make mac` which include it. |
| `Microsoft.NET.ILLink.Tasks` >= 10.0.12 missing | Newer SDK asks for an ILLink package not on nuget.org yet | The repo root `Directory.Build.props` pins 10.0.10. Pull latest. |
| Build script ran but no wasm file | `.gitignore` hides `*.wasm`; or publish failed inside Lima silently | Run `ls -la examples/csstool/wasm/`. Re-run with latest scripts — they verify output and print byte size. |
| `clang is not a Linux binary` (inside Lima) | macOS WASI SDK visible in `$HOME` confused provisioning | Delete VM and re-create so `/opt/wasi-sdk` is installed: `limactl delete -f sneeze-wasm && ./scripts/build-wasm-mac.sh`. |
| Engine logs `Open trapped` / indirect call trap | Stale wasm built with `browser-wasm` or wrong triple | Rebuild with `-r wasi-wasm -p:IlcLlvmTarget=wasm32-unknown-wasip1`. See [Why not browser-wasm](#why-not-browser-wasm). |
| Engine logs `Failed to load WASM: <url>` | Fetch succeeded but instantiation or `Open` failed | Read the preceding log line. Confirm the URL serves the freshly built file. |
| Black screen instead of the model | The fabric loaded a module that creates no geometry | Only modules calling `Fabric.Node_*` draw anything. Check `cswasm.json` points at `module_cs.wasm`. |
| Module loads but the model is missing | `assets/Stool.glb` not deployed at the path the module references | `Reference ("assets/Stool.glb")` is relative to the fabric; keep `assets/` beside `cswasm.json` on the server. |
| `make mac`: `missing separator` | Old Makefile used GNU-make-only `>` recipe prefix | Pull latest — recipes use tabs for BSD make compatibility. Or run `./scripts/build-wasm-mac.sh` directly. |
| MSB1008: Only one project can be specified | Broken line continuations in a multi-line `dotnet publish` | Use the single-line form from [Quick Start](#quick-start). A trailing `\` with nothing after it injects an empty argument. |

---

## License

Apache License 2.0 - see `LICENSE` and the header of each source file.

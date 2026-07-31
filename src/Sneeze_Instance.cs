// Copyright 2026 Metaversal Corporation
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

// The lifecycle a guest module implements (INSTANCE), and the plumbing its ABI
// exports route through (RUNTIME). Mirrors the INSTANCE trait in
// SneezeSDK/Rust/src/lib.rs and the C++ port's sneeze_instance.cpp.
//
// Rust wires the exports up with the instance! macro and C++ with the
// SNEEZE_INSTANCE (T) macro. C# has no macro, so the guest module declares the
// seven [UnmanagedCallersOnly] exports itself - one line each - and routes them
// here. See examples/csstool/src/Module.cs for the block to copy.

using System.Runtime.InteropServices;

namespace SNEEZE
{
   // ---------------------------------------------------------------------------
   // INSTANCE - the lifecycle a guest wasm instance implements. Subclass and
   // override only what you use; the defaults are no-ops. (The engine calls the
   // running module a WASM_INSTANCE; a declared module in the manifest is the
   // separate MODULE record.) Open receives only the FABRIC handle; the Open
   // snapshot is parsed privately and read through the fabric's typed views.
   //
   // Because one WASM instance can serve several fabrics at once, key any
   // per-fabric state you retain by FABRIC::Index ().
   // ---------------------------------------------------------------------------

   public class INSTANCE
   {
      public virtual void Init ()
      {
      }

      public virtual void Open (FABRIC pFabric)
      {
      }

      public virtual void Close (FABRIC pFabric)
      {
      }

      public virtual void Shutdown ()
      {
      }
   }

   // ---------------------------------------------------------------------------
   // RUNTIME - the instance registry plus the memory and event entry points the
   // guest's exports call. Alloc/Free let the host place bytes into guest memory
   // (the Open snapshot, and later event packets); Notify is the host -> guest
   // event entry point (inert until node events land).
   //
   // The rest of RUNTIME (Snapshot / Snapshot_Load) lives in Sneeze_Snapshot.cs.
   // ---------------------------------------------------------------------------

   public static partial class RUNTIME
   {
      // Defaulted to a do-nothing INSTANCE so an export can never arrive before a
      // guest has registered its own.
      private static INSTANCE g_pInstance = new INSTANCE ();

      public static void Instance_Set (INSTANCE pInstance)
      {
         if (pInstance != null)
         {
            g_pInstance = pInstance;
         }
      }

      public static INSTANCE Instance_Get ()
      {
         return g_pInstance;
      }

      // The block's address crosses back to the host as an i32 offset and returns
      // to Free the same way, so the pair is sound only where a pointer fits in 32
      // bits - which is the ABI's premise, wasm32 being the only target.
      public static unsafe int Alloc (int nSize)
      {
         int nOffset = 0;

         if (nSize > 0)
         {
            nOffset = FFI.Offset (NativeMemory.Alloc ((nuint) nSize));
         }

         return nOffset;
      }

      // nSize is part of the ABI's shape, not something the guest needs: the
      // allocator tracks the block's own size.
      public static unsafe void Free (int nOffset, int nSize)
      {
         if (nOffset != 0)
         {
            NativeMemory.Free ((void*) (nuint) (uint) nOffset);
         }
      }

      public static long Notify (int nOffset, int nSize)
      {
         return 0;
      }
   }
}

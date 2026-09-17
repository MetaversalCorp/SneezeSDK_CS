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

// A minimal guest module: subclass INSTANCE, override the hooks you need, and
// place the SNEEZE_EXPORT block once. The twin of the Rust doc example in
// SneezeSDK/Rust/src/lib.rs, the C example in SneezeSDK_C/examples/cstool, and
// the C++ one in SneezeSDK_CPP/examples/cppstool.

using System.Runtime.InteropServices;

using SNEEZE;

namespace CSSTOOL
{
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

   // ---------------------------------------------------------------------------
   // The seven ABI exports the engine looks up, delegating the lifecycle to a
   // type that subclasses INSTANCE. This block is the C# twin of Rust's
   // instance! macro and the C++ SNEEZE_INSTANCE (T) macro: C# has no macro, so
   // it is written out once per module. Copy it as-is and change only the type
   // named in g_pInstance.
   //
   // Register runs first in every export, exactly as the C++ macro does, so the
   // instance is in place whichever export the engine reaches first. The static
   // field is initialised once, before Register's first read of it.
   // ---------------------------------------------------------------------------

   internal static class SNEEZE_EXPORT
   {
      private static readonly MY_MODULE g_pInstance = new MY_MODULE ();

      private static void Register ()
      {
         RUNTIME.Instance_Set (g_pInstance);
      }

      [UnmanagedCallersOnly (EntryPoint = "Alloc")]
      public static int Alloc (int nSize)
      {
         Register ();

         return RUNTIME.Alloc (nSize);
      }

      [UnmanagedCallersOnly (EntryPoint = "Free")]
      public static void Free (int nOffset, int nSize)
      {
         Register ();

         RUNTIME.Free (nOffset, nSize);
      }

      [UnmanagedCallersOnly (EntryPoint = "Notify")]
      public static long Notify (int nOffset, int nSize)
      {
         Register ();

         return RUNTIME.Notify (nOffset, nSize);
      }

      [UnmanagedCallersOnly (EntryPoint = "Init")]
      public static void Init ()
      {
         Register ();

         RUNTIME.Instance_Get ().Init ();
      }

      [UnmanagedCallersOnly (EntryPoint = "Open")]
      public static void Open (ulong twFabricIx, int nOffset, int nSize)
      {
         Register ();

         RUNTIME.Snapshot_Load (nOffset, nSize);
         RUNTIME.Instance_Get ().Open (RUNTIME.Host_Acquire (twFabricIx));
      }

      [UnmanagedCallersOnly (EntryPoint = "Close")]
      public static void Close (ulong twFabricIx)
      {
         Register ();

         RUNTIME.Instance_Get ().Close (RUNTIME.Host_Acquire (twFabricIx));
         RUNTIME.Host_Release (twFabricIx);
      }

      [UnmanagedCallersOnly (EntryPoint = "Shutdown")]
      public static void Shutdown ()
      {
         Register ();

         RUNTIME.Instance_Get ().Shutdown ();
      }
   }
}

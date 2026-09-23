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

using System.Collections.Generic;
using System.Runtime.InteropServices;

using static SNEEZE.SNEEZE_ABI;

namespace SNEEZE
{
   // ---------------------------------------------------------------------------
   // INSTANCE - the lifecycle a guest wasm instance implements. Subclass and
   // override only what you use; the defaults are no-ops. (The engine calls the
   // running module a WASM_INSTANCE; a declared module in the manifest is the
   // separate MODULE record.) Open receives only the HOST handle; the Open
   // snapshot is parsed privately and read through the host's typed views.
   //
   // Past the four lifecycle methods are the asynchronous events: a timer fire, a
   // finished HTTP request, and the four WebSocket events. Each carries the same
   // HOST the fabric was opened with.
   //
   // Because one WASM instance can serve several fabrics at once, key any
   // per-fabric state you retain by HOST::Index ().
   // ---------------------------------------------------------------------------

   public class INSTANCE
   {
      public virtual void Init ()
      {
      }

      public virtual void Open (HOST pHost)
      {
      }

      public virtual void Close (HOST pHost)
      {
      }

      public virtual void Shutdown ()
      {
      }

      // A timer armed through HOST::Timer fired, echoing the qwParam it was armed
      // with.
      public virtual void Timer (HOST pHost, ulong twTimerIx, ulong qwParam)
      {
      }

      // An HTTP exchange finished. bSuccess is false when the transport failed, in
      // which case REQUEST::Error says why; an HTTP error status (404 and friends)
      // is a successful exchange.
      public virtual void Request (HOST pHost, REQUEST pRequest, bool bSuccess)
      {
      }

      // The WebSocket handshake completed: the socket is OPEN and sends will go
      // out.
      public virtual void Socket_Opened (HOST pHost, SOCKET pSocket)
      {
      }

      // A message is waiting on the socket's receive queue. Take it with
      // SOCKET::Recv or SOCKET::Recv_Text; a message left on the queue stays
      // there.
      public virtual void Socket_Received (HOST pHost, SOCKET pSocket, bool bBinary, long nSize)
      {
      }

      // The socket failed - it never opened, or the connection broke. SOCKET::Error
      // carries the reason.
      public virtual void Socket_Failed (HOST pHost, SOCKET pSocket)
      {
      }

      // The socket closed. bClean is false when the peer vanished without a
      // closing handshake.
      public virtual void Socket_Closed (HOST pHost, SOCKET pSocket, int wCode, bool bClean)
      {
      }

      public virtual void Io_Opened (HOST pHost, IO pIo)
      {
      }

      public virtual void Io_Received (HOST pHost, IO pIo, bool bBinary, long nSize)
      {
      }

      public virtual void Io_Failed (HOST pHost, IO pIo)
      {
      }

      public virtual void Io_Closed (HOST pHost, IO pIo, int wCode, bool bClean)
      {
      }

      public virtual void Io_Acked (HOST pHost, IO pIo, ulong qwParam, long nSize)
      {
      }
   }

   // ---------------------------------------------------------------------------
   // RUNTIME - the instance registry, the per-fabric HOST registry, and the memory
   // and event entry points the guest's exports call. Alloc/Free let the host place
   // bytes into guest memory (the Open snapshot and every event packet); Notify is
   // the host -> guest event entry point, which decodes the packet and dispatches
   // to the matching INSTANCE hook.
   //
   // The rest of RUNTIME (Snapshot / Snapshot_Load) lives in Sneeze_Snapshot.cs.
   // ---------------------------------------------------------------------------

   public static partial class RUNTIME
   {
      // Defaulted to a do-nothing INSTANCE so an export can never arrive before a
      // guest has registered its own.
      private static INSTANCE g_pInstance = new INSTANCE ();

      // One HOST per live fabric, keyed by fabric index. Open adds, Close removes,
      // and every callback in between finds the same handle. Wasm is
      // single-threaded, so plain statics are sound.
      private static readonly List<HOST> g_apHost = new List<HOST> ();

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

      // --- HOST registry. Called by the guest's Open / Close exports. ---

      public static HOST Host_Acquire (ulong twFabricIx)
      {
         int nIz = Host_Index (twFabricIx);

         if (nIz < 0)
         {
            g_apHost.Add (new HOST (twFabricIx));

            nIz = (g_apHost.Count - 1);
         }

         return g_apHost[nIz];
      }

      public static void Host_Release (ulong twFabricIx)
      {
         int nIz = Host_Index (twFabricIx);

         if (nIz >= 0)
         {
            g_apHost.RemoveAt (nIz);
         }
      }

      private static int Host_Index (ulong twFabricIx)
      {
         int nResult = -1;
         int nIz     = 0;

         while (nIz < g_apHost.Count)
         {
            if (g_apHost[nIz].Index () == twFabricIx)
            {
               nResult = nIz;
               nIz     = g_apHost.Count;
            }
            else
            {
               nIz++;
            }
         }

         return nResult;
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

      // One host -> guest event. The packet is an 8-byte header (wType, wMethod,
      // dwSize) followed by little-endian qwords: the fabric, the object the event
      // is about, and one or two event-specific values (a timer fire carries one,
      // every NETWORK event two). An event for a fabric this module has no HOST for,
      // or one it has no hook for, is inert - which is what makes a new host event
      // safe for an old module.
      public static unsafe long Notify (int nOffset, int nSize)
      {
         if ((nOffset != 0)  &&  (nSize >= 32))
         {
            byte*  pByte      = (byte*) (nuint) (uint) nOffset;
            ushort wType      = (ushort) (pByte[0]  |  (pByte[1] << 8));
            ushort wMethod    = (ushort) (pByte[2]  |  (pByte[3] << 8));
            ulong  twFabricIx = Read_Qword (pByte +  8);
            ulong  twHandle   = Read_Qword (pByte + 16);
            ulong  qwA        = Read_Qword (pByte + 24);
            ulong  qwB        = (nSize >= 40) ? Read_Qword (pByte + 32) : 0;
            int    nHost      = Host_Index (twFabricIx);

            if (nHost >= 0)
            {
               HOST pHost = g_apHost[nHost];

               if ((wType == kSNEEZE_ABI_TYPE_TIMER)  &&  (wMethod == kSNEEZE_ABI_METHOD_TIMER_FIRED))
               {
                  g_pInstance.Timer (pHost, twHandle, qwA);
               }
               else if ((wType == kSNEEZE_ABI_TYPE_NETWORK)  &&  (nSize >= 40))
               {
                  switch (wMethod)
                  {
                     case kSNEEZE_ABI_METHOD_NETWORK_REQUEST_COMPLETED:
                        g_pInstance.Request (pHost, new REQUEST (twHandle), (qwA != 0));
                        break;

                     case kSNEEZE_ABI_METHOD_NETWORK_SOCKET_OPENED:
                        g_pInstance.Socket_Opened (pHost, new SOCKET (twHandle));
                        break;

                     case kSNEEZE_ABI_METHOD_NETWORK_SOCKET_RECEIVED:
                        g_pInstance.Socket_Received (pHost, new SOCKET (twHandle), (qwA != 0), (long) qwB);
                        break;

                     case kSNEEZE_ABI_METHOD_NETWORK_SOCKET_FAILED:
                        g_pInstance.Socket_Failed (pHost, new SOCKET (twHandle));
                        break;

                     case kSNEEZE_ABI_METHOD_NETWORK_SOCKET_CLOSED:
                        g_pInstance.Socket_Closed (pHost, new SOCKET (twHandle), (int) qwA, (qwB != 0));
                        break;

                     case kSNEEZE_ABI_METHOD_NETWORK_IO_OPENED:
                        g_pInstance.Io_Opened (pHost, new IO (twHandle));
                        break;

                     case kSNEEZE_ABI_METHOD_NETWORK_IO_RECEIVED:
                        g_pInstance.Io_Received (pHost, new IO (twHandle), (qwA != 0), (long) qwB);
                        break;

                     case kSNEEZE_ABI_METHOD_NETWORK_IO_FAILED:
                        g_pInstance.Io_Failed (pHost, new IO (twHandle));
                        break;

                     case kSNEEZE_ABI_METHOD_NETWORK_IO_CLOSED:
                        g_pInstance.Io_Closed (pHost, new IO (twHandle), (int) qwA, (qwB != 0));
                        break;

                     case kSNEEZE_ABI_METHOD_NETWORK_IO_ACKED:
                        g_pInstance.Io_Acked (pHost, new IO (twHandle), qwA, (long) qwB);
                        break;
                  }
               }
            }
         }

         return 0;
      }

      private static unsafe ulong Read_Qword (byte* pByte)
      {
         ulong qwValue = 0;
         int   nIz     = 7;

         while (nIz >= 0)
         {
            qwValue = (qwValue << 8)  |  pByte[nIz];
            nIz--;
         }

         return qwValue;
      }
   }
}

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

// The single host import (Sneeze.Call) and the packet writer that feeds it.
// Internal to the SDK - mirrors SneezeSDK/Rust/src/ffi.rs and the C++ port's
// sneeze_ffi.cpp.

using System;
using System.Runtime.InteropServices;
using System.Text;

namespace SNEEZE
{
   internal static unsafe class FFI
   {
      // The one guest -> host crossover. The guest packs a request into its own
      // linear memory and passes (offset, size); the host reads the header, routes
      // on (wType, wMethod), and returns an i64. WasmImportLinkage is what turns
      // this P/Invoke into a real wasm import of module "Sneeze", symbol "Call"
      // (without it the symbol would be looked for at static-link time).
      [WasmImportLinkage]
      [DllImport ("Sneeze", EntryPoint = "Call")]
      private static extern long Call (int nOffset, int nSize);

      internal static long CallHost (int nOffset, int nSize)
      {
         return Call (nOffset, nSize);
      }

      // A guest pointer as the ABI's i32 linear-memory offset. wasm32 pointers are
      // 32-bit, so the narrowing is lossless.
      internal static int Offset (void* pByte)
      {
         return (int) (uint) (nuint) pByte;
      }
   }

   // Builds one request packet: an 8-byte header (wType, wMethod, dwSize) followed
   // by little-endian scalar fields. Send patches the size and calls the host.
   //
   // String and byte arguments are passed by (offset, length) into the guest's own
   // memory, so the referenced bytes must sit at a stable address across Send. A
   // managed array can be moved by the GC at any time, so the packet buffer and
   // every text argument live in unmanaged memory that Send releases once the
   // synchronous call returns. Byte arguments (the map-object blob, and the
   // out-buffers the host writes into) stay the caller's: it pins them and hands
   // Write_Bytes a pointer.
   internal sealed unsafe class PACKET
   {
      // Every current packet is a tiny header plus a handful of scalar fields;
      // strings and blobs travel as (offset, length) pairs into guest memory, never
      // inlined, so the largest packet is well under this. (Header 8 + qword 8 +
      // three doubles 24 = 40 bytes for the biggest, a node transform.)
      private const int PACKET_CAPACITY                        = 64;

      // STORAGE Set is the widest, with two text arguments.
      private const int SCRATCH_CAPACITY                       = 4;

      private byte*    m_pByte;
      private int      m_nLength;
      private IntPtr[] m_apScratch;
      private int      m_nScratch;

      public PACKET (ushort wType, ushort wMethod)
      {
         uint dwSize = 0;                                      // patched in Send

         m_pByte     = (byte*) NativeMemory.Alloc (PACKET_CAPACITY);
         m_nLength   = 0;
         m_apScratch = new IntPtr[SCRATCH_CAPACITY];
         m_nScratch  = 0;

         Append (&wType,   sizeof (ushort));
         Append (&wMethod, sizeof (ushort));
         Append (&dwSize,  sizeof (uint));
      }

      // Scalars are appended in the target's native byte order. The SDK only ever
      // targets little-endian wasm, so this is the little-endian wire the ABI wants.
      private void Append (void* pByte, int nLength)
      {
         if ((m_pByte != null)  &&  ((m_nLength + nLength) <= PACKET_CAPACITY))
         {
            Buffer.MemoryCopy (pByte, m_pByte + m_nLength, PACKET_CAPACITY - m_nLength, nLength);
            m_nLength += nLength;
         }
      }

      public PACKET Write_Qword (ulong qwValue)
      {
         Append (&qwValue, sizeof (ulong));

         return this;
      }

      public PACKET Write_Number (int nValue)
      {
         Append (&nValue, sizeof (int));

         return this;
      }

      public PACKET Write_Double (double dValue)
      {
         Append (&dValue, sizeof (double));

         return this;
      }

      public PACKET Write_Bytes (void* pByte, int nLength)
      {
         Write_Number (FFI.Offset (pByte));
         Write_Number (nLength);

         return this;
      }

      public PACKET Write_Text (string? sText)
      {
         string sSafe   = (sText != null) ? sText : "";
         int    nLength = Encoding.UTF8.GetByteCount (sSafe);
         byte*  pByte   = Scratch (nLength);

         if (pByte == null)
         {
            nLength = 0;
         }
         else if (nLength > 0)
         {
            fixed (char* pChar = sSafe)
            {
               Encoding.UTF8.GetBytes (pChar, sSafe.Length, pByte, nLength);
            }
         }

         return Write_Bytes (pByte, nLength);
      }

      // One unmanaged text block, owned by the packet until Send. A trailing NUL is
      // written past the reported length so the block is also a valid C string; the
      // ABI itself carries the length and never needs it.
      private byte* Scratch (int nLength)
      {
         byte* pByte = null;

         if (m_nScratch < SCRATCH_CAPACITY)
         {
            pByte                   = (byte*) NativeMemory.Alloc ((nuint) (nLength + 1));
            pByte[nLength]          = 0;
            m_apScratch[m_nScratch] = (IntPtr) pByte;
            m_nScratch++;
         }

         return pByte;
      }

      public long Send ()
      {
         uint dwSize  = (uint) (m_nLength - 8);
         long nResult = 0;

         if (m_pByte != null)
         {
            Buffer.MemoryCopy (&dwSize, m_pByte + 4, sizeof (uint), sizeof (uint));

            nResult = FFI.CallHost (FFI.Offset (m_pByte), m_nLength);
         }

         Release ();

         return nResult;
      }

      private void Release ()
      {
         int nIz = 0;

         while (nIz < m_nScratch)
         {
            NativeMemory.Free ((void*) m_apScratch[nIz]);
            m_apScratch[nIz] = IntPtr.Zero;
            nIz++;
         }

         m_nScratch = 0;

         if (m_pByte != null)
         {
            NativeMemory.Free (m_pByte);
            m_pByte   = null;
            m_nLength = 0;
         }
      }
   }
}

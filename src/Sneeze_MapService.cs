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

// MAP_SERVICE - the 592-byte map-service wire struct and its fluent builder. Fill
// one and hand it to FABRIC::Node_Map_Service, which passes its (offset, length)
// to the host. Mirrors SneezeSDK/Rust/src/mapservice.rs and the C++ port; the
// layout mirrors SneezeSDK/include/sneeze_abi.h field for field.
//
// Like SNEEZE_ABI_MAPOBJECT the bytes live in a managed array, so there is
// nothing to free and no Pointer () accessor: FABRIC pins them for the call.

using System.Text;

using static SNEEZE.SNEEZE_ABI;

namespace SNEEZE
{
   public sealed class MAP_SERVICE
   {
      public const int SIZE                                    = SNEEZE_ABI.SNEEZE_ABI_MAP_SERVICE_SIZE;

      // Field offsets and widths, from the packed C struct. The strings are
      // fixed-width NUL-padded UTF-8; wClass/twObjectIx are an OBJECTIX pair, and
      // the five reserved bytes after bAuth land twObjectIx 8-aligned.
      private const int OFFSET_NAMESPACE                       =   0;   // char[32]
      private const int OFFSET_SERVICE                         =  32;   // char[32]
      private const int OFFSET_CONNECT                         =  64;   // char[256]
      private const int OFFSET_ROOT_URL                        = 320;   // char[256]
      private const int OFFSET_AUTH                            = 576;   // uint8
      private const int OFFSET_CLASS                           = 582;   // uint16
      private const int OFFSET_OBJECT_IX                       = 584;   // uint64

      private const int LENGTH_NAMESPACE                       =  32;
      private const int LENGTH_SERVICE                         =  32;
      private const int LENGTH_CONNECT                         = 256;
      private const int LENGTH_ROOT_URL                        = 256;

      private readonly byte[] m_aByte;

      private MAP_SERVICE ()
      {
         m_aByte = new byte[SIZE];
      }

      public static MAP_SERVICE New ()
      {
         return new MAP_SERVICE ();
      }

      // --- Identity ---

      // The map service's namespace, as the service publisher names it.
      public MAP_SERVICE Namespace (string? sNamespace) { return Field_Set (OFFSET_NAMESPACE, LENGTH_NAMESPACE, sNamespace); }

      // The service within that namespace.
      public MAP_SERVICE Service (string? sService) { return Field_Set (OFFSET_SERVICE, LENGTH_SERVICE, sService); }

      // --- Connection ---

      // Where to connect (the service's socket or endpoint URL).
      public MAP_SERVICE Connect (string? sConnect) { return Field_Set (OFFSET_CONNECT, LENGTH_CONNECT, sConnect); }

      // The root the service's relative resource references resolve against.
      public MAP_SERVICE RootUrl (string? sRootUrl) { return Field_Set (OFFSET_ROOT_URL, LENGTH_ROOT_URL, sRootUrl); }

      // True if the connection needs the persona's credentials.
      public MAP_SERVICE Auth (bool bAuth)
      {
         m_aByte[OFFSET_AUTH] = (byte) (bAuth ? 1 : 0);

         return this;
      }

      // --- The node the service's tree hangs from ---

      public MAP_SERVICE Class (ushort wClass)
      {
         m_aByte[OFFSET_CLASS]     = (byte) (wClass & 0xFF);
         m_aByte[OFFSET_CLASS + 1] = (byte) (wClass >> 8);

         return this;
      }

      public MAP_SERVICE ObjectIx (ulong twObjectIx)
      {
         int nIz = 0;

         while (nIz < 8)
         {
            m_aByte[OFFSET_OBJECT_IX + nIz] = (byte) ((twObjectIx >> (nIz * 8)) & 0xFF);
            nIz++;
         }

         return this;
      }

      // --- Wire access (internal: FABRIC pins these bytes for the call) ---

      internal byte[] Bytes ()
      {
         return m_aByte;
      }

      // One fixed-width NUL-padded UTF-8 field. Text longer than the field is
      // truncated to fit with room for the terminator, as the C port does.
      private MAP_SERVICE Field_Set (int nOffset, int nLength, string? sText)
      {
         string sSafe   = (sText != null) ? sText : "";
         byte[] aSource = Encoding.UTF8.GetBytes (sSafe);
         int    nCount  = (aSource.Length < (nLength - 1)) ? aSource.Length : (nLength - 1);
         int    nIz     = 0;

         while (nIz < nLength)
         {
            m_aByte[nOffset + nIz] = 0;
            nIz++;
         }

         nIz = 0;

         while (nIz < nCount)
         {
            m_aByte[nOffset + nIz] = aSource[nIz];
            nIz++;
         }

         return this;
      }
   }
}

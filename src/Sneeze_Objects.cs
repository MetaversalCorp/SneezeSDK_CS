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

// The typed API surface: FABRIC and its subsystems (CONSOLE, STORAGE, DATA,
// SCENE) plus NODE. Each object is a thin, copyable handle that packs and sends
// the matching packet. Everything hangs off a FABRIC. Mirrors
// SneezeSDK/Rust/src/objects.rs and the C++ port's sneeze_objects.cpp.
//
// The handles are readonly structs, so reaching a subsystem off a FABRIC costs
// nothing - the twin of Rust's Copy handles and the C++ port's value classes.
// Where Rust returns Option<String> and C++ std::optional<std::string>, the
// getters here return a nullable string: null for a missing or null value.

using System.Text;

using static SNEEZE.SNEEZE_ABI;

namespace SNEEZE
{
   // ---------------------------------------------------------------------------
   // FABRIC - the root handle. All subsystems are reached through it.
   // ---------------------------------------------------------------------------

   public readonly struct FABRIC
   {
      private readonly ulong m_twFabricIx;

      public FABRIC (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      public ulong Index () { return m_twFabricIx; }

      public CONSOLE Console () { return new CONSOLE (m_twFabricIx); }
      public STORAGE Storage () { return new STORAGE (m_twFabricIx); }
      public SCENE   Scene   () { return new SCENE   (m_twFabricIx); }
      public DATA    Data    () { return new DATA    (m_twFabricIx); }

      // Typed read-only views over the private Open snapshot. LOCATION is built
      // from the resource reference; the rest hand back their section directly.
      public LOCATION  Location  () { return LOCATION.New (RUNTIME.Snapshot ().Resource.Reference ()); }
      public RESOURCE  Resource  () { return RUNTIME.Snapshot ().Resource; }
      public SIGNATURE Signature () { return RUNTIME.Snapshot ().Signature; }
      public AGENT     Agent     () { return RUNTIME.Snapshot ().Agent; }
      public CONTAINER Container () { return RUNTIME.Snapshot ().Container; }
      public SERVICE[] Services  () { return RUNTIME.Snapshot ().Services; }
      public MODULE[]  Modules   () { return RUNTIME.Snapshot ().Modules; }
   }

   // ---------------------------------------------------------------------------
   // CONSOLE - developer console, forwarded to the container's stream.
   // ---------------------------------------------------------------------------

   public readonly struct CONSOLE
   {
      private readonly ulong m_twFabricIx;

      internal CONSOLE (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      private void Message (ushort wMethod, string? sText)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_CONSOLE, wMethod);

         pPacket.Write_Qword (m_twFabricIx);
         pPacket.Write_Text  (sText);

         pPacket.Send ();
      }

      public void Log             (string? sText) { Message (kSNEEZE_ABI_METHOD_CONSOLE_LOG,             sText); }
      public void Debug           (string? sText) { Message (kSNEEZE_ABI_METHOD_CONSOLE_DEBUG,           sText); }
      public void Info            (string? sText) { Message (kSNEEZE_ABI_METHOD_CONSOLE_INFO,            sText); }
      public void Warn            (string? sText) { Message (kSNEEZE_ABI_METHOD_CONSOLE_WARN,            sText); }
      public void Error           (string? sText) { Message (kSNEEZE_ABI_METHOD_CONSOLE_ERROR,           sText); }
      public void Group           (string? sText) { Message (kSNEEZE_ABI_METHOD_CONSOLE_GROUP,           sText); }
      public void Group_Collapsed (string? sText) { Message (kSNEEZE_ABI_METHOD_CONSOLE_GROUP_COLLAPSED, sText); }
      public void Count           (string? sText) { Message (kSNEEZE_ABI_METHOD_CONSOLE_COUNT,           sText); }
      public void Count_Reset     (string? sText) { Message (kSNEEZE_ABI_METHOD_CONSOLE_COUNT_RESET,     sText); }
      public void Time            (string? sText) { Message (kSNEEZE_ABI_METHOD_CONSOLE_TIME,            sText); }
      public void Time_End        (string? sText) { Message (kSNEEZE_ABI_METHOD_CONSOLE_TIME_END,        sText); }
      public void Time_Log        (string? sText) { Message (kSNEEZE_ABI_METHOD_CONSOLE_TIME_LOG,        sText); }

      public void Assert (bool bCondition, string? sText)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_CONSOLE, kSNEEZE_ABI_METHOD_CONSOLE_ASSERT);

         pPacket.Write_Qword  (m_twFabricIx);
         pPacket.Write_Number (bCondition ? 1 : 0);
         pPacket.Write_Text   (sText);

         pPacket.Send ();
      }

      public void Group_End ()
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_CONSOLE, kSNEEZE_ABI_METHOD_CONSOLE_GROUP_END);

         pPacket.Write_Qword (m_twFabricIx);

         pPacket.Send ();
      }
   }

   // ---------------------------------------------------------------------------
   // STORAGE - persistent JSON document store. Values are JSON text in both
   // directions. An empty path ("") addresses the scope's whole root document.
   // ---------------------------------------------------------------------------

   public readonly unsafe struct STORAGE
   {
      private readonly ulong m_twFabricIx;

      internal STORAGE (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      public bool Has (eSNEEZE_ABI_SILO_SCOPE eScope, string? sPath)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_STORAGE, kSNEEZE_ABI_METHOD_STORAGE_HAS);

         pPacket.Write_Qword  (m_twFabricIx);
         pPacket.Write_Number ((int) eScope);
         pPacket.Write_Text   (sPath);

         return (pPacket.Send () != 0);
      }

      public bool Set (eSNEEZE_ABI_SILO_SCOPE eScope, string? sPath, string? sJson)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_STORAGE, kSNEEZE_ABI_METHOD_STORAGE_SET);

         pPacket.Write_Qword  (m_twFabricIx);
         pPacket.Write_Number ((int) eScope);
         pPacket.Write_Text   (sPath);
         pPacket.Write_Text   (sJson);

         return (pPacket.Send () != 0);
      }

      public bool Remove (eSNEEZE_ABI_SILO_SCOPE eScope, string? sPath)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_STORAGE, kSNEEZE_ABI_METHOD_STORAGE_REMOVE);

         pPacket.Write_Qword  (m_twFabricIx);
         pPacket.Write_Number ((int) eScope);
         pPacket.Write_Text   (sPath);

         return (pPacket.Send () != 0);
      }

      // Reads the JSON value at sPath as text. Returns null for a missing or null
      // value. Sizes the buffer in one probe and, if needed, one exact re-read.
      public string? Get (eSNEEZE_ABI_SILO_SCOPE eScope, string? sPath)
      {
         string? sResult = null;
         byte[]  aByte   = new byte[256];
         long    nProbe  = 0;

         fixed (byte* pByte = aByte)
         {
            nProbe = Get_Into (eScope, sPath, pByte, aByte.Length);
         }

         if (nProbe > 0)
         {
            int  nSizeNeeded = (int) nProbe;
            bool bValid      = true;

            if (nSizeNeeded > aByte.Length)
            {
               long nAgain = 0;

               aByte = new byte[nSizeNeeded];

               fixed (byte* pByte = aByte)
               {
                  nAgain = Get_Into (eScope, sPath, pByte, aByte.Length);
               }

               if (nAgain > 0)
               {
                  nSizeNeeded = (int) nAgain;
               }
               else
               {
                  bValid = false;
               }
            }

            if (bValid)
            {
               int nCount = (nSizeNeeded < aByte.Length) ? nSizeNeeded : aByte.Length;

               sResult = Encoding.UTF8.GetString (aByte, 0, nCount);
            }
         }

         return sResult;
      }

      private long Get_Into (eSNEEZE_ABI_SILO_SCOPE eScope, string? sPath, byte* pByte, int nSize)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_STORAGE, kSNEEZE_ABI_METHOD_STORAGE_GET);

         pPacket.Write_Qword  (m_twFabricIx);
         pPacket.Write_Number ((int) eScope);
         pPacket.Write_Text   (sPath);
         pPacket.Write_Bytes  (pByte, nSize);

         return pPacket.Send ();
      }
   }

   // ---------------------------------------------------------------------------
   // DATA - the fabric's read-only config "Data" tree. Values are JSON text. An
   // empty path ("") addresses the whole document. The immutable analog of
   // STORAGE: Has and Get only, no scope (the data belongs to the one fabric).
   // ---------------------------------------------------------------------------

   public readonly unsafe struct DATA
   {
      private readonly ulong m_twFabricIx;

      internal DATA (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      public bool Has (string? sPath)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_DATA, kSNEEZE_ABI_METHOD_DATA_HAS);

         pPacket.Write_Qword (m_twFabricIx);
         pPacket.Write_Text  (sPath);

         return (pPacket.Send () != 0);
      }

      // Reads the JSON value at sPath as text. Returns null for a missing or null
      // value. Sizes the buffer in one probe and, if needed, one exact re-read.
      public string? Get (string? sPath)
      {
         string? sResult = null;
         byte[]  aByte   = new byte[256];
         long    nProbe  = 0;

         fixed (byte* pByte = aByte)
         {
            nProbe = Get_Into (sPath, pByte, aByte.Length);
         }

         if (nProbe > 0)
         {
            int  nSizeNeeded = (int) nProbe;
            bool bValid      = true;

            if (nSizeNeeded > aByte.Length)
            {
               long nAgain = 0;

               aByte = new byte[nSizeNeeded];

               fixed (byte* pByte = aByte)
               {
                  nAgain = Get_Into (sPath, pByte, aByte.Length);
               }

               if (nAgain > 0)
               {
                  nSizeNeeded = (int) nAgain;
               }
               else
               {
                  bValid = false;
               }
            }

            if (bValid)
            {
               int nCount = (nSizeNeeded < aByte.Length) ? nSizeNeeded : aByte.Length;

               sResult = Encoding.UTF8.GetString (aByte, 0, nCount);
            }
         }

         return sResult;
      }

      private long Get_Into (string? sPath, byte* pByte, int nSize)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_DATA, kSNEEZE_ABI_METHOD_DATA_GET);

         pPacket.Write_Qword (m_twFabricIx);
         pPacket.Write_Text  (sPath);
         pPacket.Write_Bytes (pByte, nSize);

         return pPacket.Send ();
      }
   }

   // ---------------------------------------------------------------------------
   // SCENE - node-tree construction on the fabric's container.
   // ---------------------------------------------------------------------------

   public readonly unsafe struct SCENE
   {
      private readonly ulong m_twFabricIx;

      internal SCENE (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      // Creates the fabric's root node from a map object.
      public NODE Node_Root (SNEEZE_ABI_MAPOBJECT pObject)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_SCENE, kSNEEZE_ABI_METHOD_SCENE_NODE_ROOT);
         NODE   pNode;

         fixed (byte* pByte = pObject.Bytes ())
         {
            pPacket.Write_Qword (m_twFabricIx);
            pPacket.Write_Bytes (pByte, SNEEZE_ABI_MAPOBJECT.SIZE);

            pNode = new NODE ((ulong) pPacket.Send ());
         }

         return pNode;
      }

      // Builds the fabric's node tree from the MSF "Data" block at sPath (an empty
      // path is the "Data" object itself). Returns the created root node.
      public NODE Node_Map (string? sPath)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_SCENE, kSNEEZE_ABI_METHOD_SCENE_NODE_MAP);

         pPacket.Write_Qword (m_twFabricIx);
         pPacket.Write_Text  (sPath);

         return new NODE ((ulong) pPacket.Send ());
      }

      // Creates a child node from a map object. The parent is taken from the map
      // object's own parent index (set via SNEEZE_ABI_MAPOBJECT::Parent), so any
      // parent index may be named directly - no parent NODE handle is required.
      public NODE Node_Open (SNEEZE_ABI_MAPOBJECT pObject)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_SCENE, kSNEEZE_ABI_METHOD_SCENE_NODE_OPEN);
         NODE   pNode;

         fixed (byte* pByte = pObject.Bytes ())
         {
            pPacket.Write_Bytes (pByte, SNEEZE_ABI_MAPOBJECT.SIZE);

            pNode = new NODE ((ulong) pPacket.Send ());
         }

         return pNode;
      }

      // Removes and deletes a node.
      public bool Node_Close (NODE pNode)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_SCENE, kSNEEZE_ABI_METHOD_SCENE_NODE_CLOSE);

         pPacket.Write_Qword (pNode.Composed ());

         return (pPacket.Send () != 0);
      }
   }

   // ---------------------------------------------------------------------------
   // NODE - a live scene object, mutated by its composed index. A default NODE
   // holds zero, which IsValid rejects just as it rejects SNEEZE_OBJECTIX_ERROR.
   // ---------------------------------------------------------------------------

   public readonly struct NODE
   {
      private readonly ulong m_qwComposed;

      public NODE (ulong qwComposed)
      {
         m_qwComposed = qwComposed;
      }

      public ulong  Composed () { return m_qwComposed; }
      public ushort Class    () { return SNEEZE_OBJECTIX_CLASS (m_qwComposed); }
      public ulong  ObjectIx () { return SNEEZE_OBJECTIX_INDEX (m_qwComposed); }

      // True unless the creating call failed (SNEEZE_OBJECTIX_ERROR / zero).
      public bool IsValid ()
      {
         return ((m_qwComposed != SNEEZE_OBJECTIX_ERROR)  &&  (m_qwComposed != 0));
      }

      public void Position (double dX, double dY, double dZ)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NODE, kSNEEZE_ABI_METHOD_NODE_POSITION);

         pPacket.Write_Qword  (m_qwComposed);
         pPacket.Write_Double (dX);
         pPacket.Write_Double (dY);
         pPacket.Write_Double (dZ);

         pPacket.Send ();
      }

      public void Scale (double dScale)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NODE, kSNEEZE_ABI_METHOD_NODE_SCALE);

         pPacket.Write_Qword  (m_qwComposed);
         pPacket.Write_Double (dScale);

         pPacket.Send ();
      }

      public void Scale_Axes (double dX, double dY, double dZ)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NODE, kSNEEZE_ABI_METHOD_NODE_SCALE_AXES);

         pPacket.Write_Qword  (m_qwComposed);
         pPacket.Write_Double (dX);
         pPacket.Write_Double (dY);
         pPacket.Write_Double (dZ);

         pPacket.Send ();
      }

      public void Bound (double dX, double dY, double dZ)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NODE, kSNEEZE_ABI_METHOD_NODE_BOUND);

         pPacket.Write_Qword  (m_qwComposed);
         pPacket.Write_Double (dX);
         pPacket.Write_Double (dY);
         pPacket.Write_Double (dZ);

         pPacket.Send ();
      }

      public void Name (string? sName)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NODE, kSNEEZE_ABI_METHOD_NODE_NAME);

         pPacket.Write_Qword (m_qwComposed);
         pPacket.Write_Text  (sName);

         pPacket.Send ();
      }

      public void Resource (string? sUrl)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NODE, kSNEEZE_ABI_METHOD_NODE_RESOURCE);

         pPacket.Write_Qword (m_qwComposed);
         pPacket.Write_Text  (sUrl);

         pPacket.Send ();
      }

      // Sets a PANEL node's RML+CSS source (no effect on non-panel nodes).
      public void Panel (string? sRml)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NODE, kSNEEZE_ABI_METHOD_NODE_PANEL);

         pPacket.Write_Qword (m_qwComposed);
         pPacket.Write_Text  (sRml);

         pPacket.Send ();
      }
   }
}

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

// The typed API surface: HOST and its subsystems (CONSOLE, STORAGE, DATA,
// SERVICES, SCENE, FABRIC, CHRONO, PERFORMANCE, TIMER, NETWORK) plus the objects
// they hand back (NODE, REQUEST, SOCKET). Each is a thin, copyable handle that
// packs and sends the matching packet. Everything hangs off a HOST. Mirrors
// SneezeSDK/Rust/src/objects.rs and the C++ port's sneeze_objects.cpp.
//
// The handles are readonly structs, so reaching a subsystem off a HOST costs
// nothing - the twin of Rust's Copy handles and the C++ port's value classes.
// Where Rust returns Option<String> and C++ std::optional<std::string>, the
// STORAGE and DATA getters here return a nullable string: null for a missing or
// null value. The REQUEST and SOCKET text getters instead return "" when absent,
// matching those SDKs.

using System.Text;

using static SNEEZE.SNEEZE_ABI;

namespace SNEEZE
{
   // ---------------------------------------------------------------------------
   // HOST - the root handle: the browser host as the guest module sees it. All
   // subsystems are reached through it. The engine hands one to Open and keeps it
   // alive, unchanged, until after Close.
   // ---------------------------------------------------------------------------

   public readonly struct HOST
   {
      private readonly ulong m_twFabricIx;

      public HOST (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      public ulong Index () { return m_twFabricIx; }

      public CONSOLE     Console     () { return new CONSOLE     (m_twFabricIx); }
      public STORAGE     Storage     () { return new STORAGE     (m_twFabricIx); }
      public DATA        Data        () { return new DATA        (m_twFabricIx); }
      public SERVICES    Services    () { return new SERVICES    (m_twFabricIx); }
      public SCENE       Scene       () { return new SCENE       (m_twFabricIx); }
      public FABRIC      Fabric      () { return new FABRIC      (m_twFabricIx); }
      public CHRONO      Chrono      () { return new CHRONO      (m_twFabricIx); }
      public PERFORMANCE Performance () { return new PERFORMANCE (m_twFabricIx); }
      public TIMER       Timer       () { return new TIMER       (m_twFabricIx); }
      public NETWORK     Network     () { return new NETWORK     (m_twFabricIx); }

      // Typed read-only views over the private Open snapshot. LOCATION is built
      // from the resource reference; the rest hand back their section directly.
      public LOCATION  Location  () { return LOCATION.New (RUNTIME.Snapshot ().Resource.Reference ()); }
      public RESOURCE  Resource  () { return RUNTIME.Snapshot ().Resource; }
      public SIGNATURE Signature () { return RUNTIME.Snapshot ().Signature; }
      public AGENT     Agent     () { return RUNTIME.Snapshot ().Agent; }
      public CONTAINER Container () { return RUNTIME.Snapshot ().Container; }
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
   // SERVICES - the fabric's declared services, read-only and on demand, keyed by
   // service name. Get hands back the named service's whole JSON object as text:
   // a service carries whatever fields its author chose, so the guest parses it
   // itself rather than reading a fixed struct.
   // ---------------------------------------------------------------------------

   public readonly unsafe struct SERVICES
   {
      private readonly ulong m_twFabricIx;

      internal SERVICES (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      public bool Has (string? sName)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_SERVICES, kSNEEZE_ABI_METHOD_SERVICES_HAS);

         pPacket.Write_Qword (m_twFabricIx);
         pPacket.Write_Text  (sName);

         return (pPacket.Send () != 0);
      }

      // The service's JSON object as text, or null when the fabric declares no
      // such service. Sizes the buffer in one probe and, if needed, one exact
      // re-read.
      public string? Get (string? sName)
      {
         string? sResult = null;
         byte[]  aByte   = new byte[256];
         long    nProbe  = 0;

         fixed (byte* pByte = aByte)
         {
            nProbe = Get_Into (sName, pByte, aByte.Length);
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
                  nAgain = Get_Into (sName, pByte, aByte.Length);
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

      private long Get_Into (string? sName, byte* pByte, int nSize)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_SERVICES, kSNEEZE_ABI_METHOD_SERVICES_GET);

         pPacket.Write_Qword (m_twFabricIx);
         pPacket.Write_Text  (sName);
         pPacket.Write_Bytes (pByte, nSize);

         return pPacket.Send ();
      }
   }

   // ---------------------------------------------------------------------------
   // SCENE - the scene-wide settings (ambient light, directional light,
   // background). None of them are implemented host-side yet, so this is an empty
   // scaffold: the node methods that once lived here are FABRIC's now.
   // ---------------------------------------------------------------------------

   public readonly struct SCENE
   {
      private readonly ulong m_twFabricIx;

      internal SCENE (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      public ulong Index () { return m_twFabricIx; }
   }

   // ---------------------------------------------------------------------------
   // FABRIC - the fabric's node tree, and the map service it may take that tree
   // from. The two are mutually exclusive: once a map service is connected the
   // browser owns the mapping and the guest no longer mutates the fabric's nodes.
   // ---------------------------------------------------------------------------

   public readonly unsafe struct FABRIC
   {
      private readonly ulong m_twFabricIx;

      internal FABRIC (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      // Connects a map service the guest describes itself.
      public bool Node_Map_Service (MAP_SERVICE pService)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_FABRIC, kSNEEZE_ABI_METHOD_FABRIC_NODE_MAP_SERVICE);
         bool   bResult = false;

         fixed (byte* pByte = pService.Bytes ())
         {
            pPacket.Write_Qword (m_twFabricIx);
            pPacket.Write_Bytes (pByte, MAP_SERVICE.SIZE);

            bResult = (pPacket.Send () != 0);
         }

         return bResult;
      }

      // Connects the map service the fabric declares under sName, which the host
      // reads from its own copy of the manifest.
      public bool Node_Map_Service_Ex (string? sName)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_FABRIC, kSNEEZE_ABI_METHOD_FABRIC_NODE_MAP_SERVICE_EX);

         pPacket.Write_Qword (m_twFabricIx);
         pPacket.Write_Text  (sName);

         return (pPacket.Send () != 0);
      }

      // Builds the fabric's node tree from the MSF "Data" block at sPath (an empty
      // path is the "Data" object itself). Returns the created root node.
      public NODE Node_Map_Data (string? sPath)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_FABRIC, kSNEEZE_ABI_METHOD_FABRIC_NODE_MAP_DATA);

         pPacket.Write_Qword (m_twFabricIx);
         pPacket.Write_Text  (sPath);

         return new NODE ((ulong) pPacket.Send ());
      }

      // Creates the fabric's root node from a map object.
      public NODE Node_Root (SNEEZE_ABI_MAPOBJECT pObject)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_FABRIC, kSNEEZE_ABI_METHOD_FABRIC_NODE_ROOT);
         NODE   pNode;

         fixed (byte* pByte = pObject.Bytes ())
         {
            pPacket.Write_Qword (m_twFabricIx);
            pPacket.Write_Bytes (pByte, SNEEZE_ABI_MAPOBJECT.SIZE);

            pNode = new NODE ((ulong) pPacket.Send ());
         }

         return pNode;
      }

      // Creates a child node from a map object. The parent is taken from the map
      // object's own parent index (set via SNEEZE_ABI_MAPOBJECT::Parent), so any
      // parent index may be named directly - no parent NODE handle is required.
      public NODE Node_Open (SNEEZE_ABI_MAPOBJECT pObject)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_FABRIC, kSNEEZE_ABI_METHOD_FABRIC_NODE_OPEN);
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
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_FABRIC, kSNEEZE_ABI_METHOD_FABRIC_NODE_CLOSE);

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

      public void Rotation (double dX, double dY, double dZ, double dW)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NODE, kSNEEZE_ABI_METHOD_NODE_ROTATION);

         pPacket.Write_Qword  (m_qwComposed);
         pPacket.Write_Double (dX);
         pPacket.Write_Double (dY);
         pPacket.Write_Double (dZ);
         pPacket.Write_Double (dW);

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

   // ---------------------------------------------------------------------------
   // CHRONO - the wall clock. Time and Date are bare scalars, which skip the
   // MOMENT struct entirely; Now fills a fresh MOMENT in one crossing.
   // ---------------------------------------------------------------------------

   public readonly struct CHRONO
   {
      private readonly ulong m_twFabricIx;

      internal CHRONO (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      // 1/64 s since 1601-01-01, UTC - the engine's native instant.
      public long Time ()
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_CHRONO, kSNEEZE_ABI_METHOD_CHRONO_TIME);

         pPacket.Write_Qword (m_twFabricIx);

         return pPacket.Send ();
      }

      // Unix ms since 1970-01-01, UTC - the web's native instant.
      public long Date ()
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_CHRONO, kSNEEZE_ABI_METHOD_CHRONO_DATE);

         pPacket.Write_Qword (m_twFabricIx);

         return pPacket.Send ();
      }

      // "Now" as a full MOMENT, both scalars plus both calendar breakdowns.
      public MOMENT Now ()
      {
         return MOMENT.From_Host (kSNEEZE_ABI_TYPE_CHRONO, kSNEEZE_ABI_METHOD_CHRONO_NOW, m_twFabricIx);
      }
   }

   // ---------------------------------------------------------------------------
   // PERFORMANCE - the monotonic high-resolution clock (JS performance). Values
   // are 100 ns units since this fabric's own origin, which Origin reports as the
   // wall-clock MOMENT the monotonic zero corresponds to.
   // ---------------------------------------------------------------------------

   public readonly struct PERFORMANCE
   {
      private readonly ulong m_twFabricIx;

      internal PERFORMANCE (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      public long Now ()
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_PERFORMANCE, kSNEEZE_ABI_METHOD_PERFORMANCE_NOW);

         pPacket.Write_Qword (m_twFabricIx);

         return pPacket.Send ();
      }

      public MOMENT Origin ()
      {
         return MOMENT.From_Host (kSNEEZE_ABI_TYPE_PERFORMANCE, kSNEEZE_ABI_METHOD_PERFORMANCE_ORIGIN, m_twFabricIx);
      }
   }

   // ---------------------------------------------------------------------------
   // TIMER - one-shot and repeating callbacks. Both arming calls return a
   // twTimerIx (0 on failure) and echo qwParam back on every fire delivered to
   // INSTANCE::Timer.
   // ---------------------------------------------------------------------------

   public readonly struct TIMER
   {
      private readonly ulong m_twFabricIx;

      internal TIMER (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      public ulong Set (int nValue, eSNEEZE_ABI_TIMER_UNIT eUnit, ulong qwParam)
      {
         return Arm (nValue, eUnit, qwParam, false);
      }

      public ulong Interval (int nValue, eSNEEZE_ABI_TIMER_UNIT eUnit, ulong qwParam)
      {
         return Arm (nValue, eUnit, qwParam, true);
      }

      public bool Clear (ulong twTimerIx)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_TIMER, kSNEEZE_ABI_METHOD_TIMER_CLEAR);

         pPacket.Write_Qword (m_twFabricIx);
         pPacket.Write_Qword (twTimerIx);

         return (pPacket.Send () != 0);
      }

      private ulong Arm (int nValue, eSNEEZE_ABI_TIMER_UNIT eUnit, ulong qwParam, bool bRepeat)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_TIMER, kSNEEZE_ABI_METHOD_TIMER_SET);

         pPacket.Write_Qword  (m_twFabricIx);
         pPacket.Write_Number ((int) eUnit);
         pPacket.Write_Number (nValue);
         pPacket.Write_Qword  (qwParam);
         pPacket.Write_Number (bRepeat ? 1 : 0);

         return (ulong) pPacket.Send ();
      }
   }

   // ---------------------------------------------------------------------------
   // NETWORK - the fabric's window onto the network. It opens two kinds of
   // object: a REQUEST per HTTP exchange (shaped like the browser's
   // XMLHttpRequest) and a SOCKET per WebSocket connection (shaped like the
   // browser's WebSocket).
   //
   // A request URL is resolved host-side against the fabric's own URL, so
   // "api/state" means the fabric's folder. A socket URL is not - it must be an
   // absolute ws:// or wss:// URL, the rule the browser's WebSocket applies.
   // ---------------------------------------------------------------------------

   public readonly struct NETWORK
   {
      private readonly ulong m_twFabricIx;

      internal NETWORK (ulong twFabricIx)
      {
         m_twFabricIx = twFabricIx;
      }

      // Opens one HTTP exchange. The returned REQUEST is invalid (IsValid false)
      // if the host refused, which happens when the URL is empty or the fabric is
      // no longer live.
      public REQUEST Request_Open (eSNEEZE_ABI_REQUEST_VERB eVerb, string? sUrl)
      {
         return Request_Open_Ex (eVerb, sUrl, "");
      }

      // As Request_Open, but pins the response to a subresource-integrity hash
      // ("sha256-<hex>"); the request fails if the bytes do not match.
      public REQUEST Request_Open_Ex (eSNEEZE_ABI_REQUEST_VERB eVerb, string? sUrl, string? sIntegrity)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, kSNEEZE_ABI_METHOD_NETWORK_REQUEST_OPEN);

         pPacket.Write_Qword  (m_twFabricIx);
         pPacket.Write_Number ((int) eVerb);
         pPacket.Write_Text   (sUrl);
         pPacket.Write_Text   (sIntegrity);

         return new REQUEST ((ulong) pPacket.Send ());
      }

      // Opens one WebSocket connection. The returned SOCKET is invalid (IsValid
      // false) if the host refused, which happens when the URL is not an absolute
      // ws:// or wss:// URL or the fabric is no longer live.
      public SOCKET Socket_Open (string? sUrl)
      {
         return Socket_Open_Ex (sUrl, "");
      }

      // As Socket_Open, but offers subprotocols, comma-separated in order of
      // preference.
      public SOCKET Socket_Open_Ex (string? sUrl, string? sProtocol)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, kSNEEZE_ABI_METHOD_NETWORK_SOCKET_OPEN);

         pPacket.Write_Qword (m_twFabricIx);
         pPacket.Write_Text  (sUrl);
         pPacket.Write_Text  (sProtocol);

         return new SOCKET ((ulong) pPacket.Send ());
      }

      public IO Io_Open (string? sUrl)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, kSNEEZE_ABI_METHOD_NETWORK_IO_OPEN);

         pPacket.Write_Qword (m_twFabricIx);
         pPacket.Write_Text  (sUrl);

         return new IO ((ulong) pPacket.Send ());
      }
   }

   // ---------------------------------------------------------------------------
   // REQUEST - one HTTP exchange, shaped like the browser's XMLHttpRequest. Open
   // one from HOST::Network, configure it, send it, and read the answer when
   // INSTANCE::Request fires.
   //
   // Lifetime is the guest's: Close is the mirror of Request_Open and must be
   // called, or the host keeps the response buffered for the fabric's life. A GET
   // is cached like any other engine fetch; every other verb bypasses the cache.
   // ---------------------------------------------------------------------------

   public readonly unsafe struct REQUEST
   {
      private readonly ulong m_twRequestIx;

      public REQUEST (ulong twRequestIx)
      {
         m_twRequestIx = twRequestIx;
      }

      public ulong Index () { return m_twRequestIx; }

      // True unless the opening call failed.
      public bool IsValid () { return (m_twRequestIx != 0); }

      // Sets one request header. Before the send; ignored afterwards.
      public bool Header_Set (string? sName, string? sValue)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, kSNEEZE_ABI_METHOD_NETWORK_REQUEST_HEADER_SET);

         pPacket.Write_Qword (m_twRequestIx);
         pPacket.Write_Text  (sName);
         pPacket.Write_Text  (sValue);

         return (pPacket.Send () != 0);
      }

      // Caps this exchange at nMilli milliseconds. Before the send.
      public bool Timeout_Set (int nMilli)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, kSNEEZE_ABI_METHOD_NETWORK_REQUEST_TIMEOUT_SET);

         pPacket.Write_Qword  (m_twRequestIx);
         pPacket.Write_Number (nMilli);

         return (pPacket.Send () != 0);
      }

      // Issues the request with no body - once per REQUEST.
      public bool Send ()
      {
         return Issue (null, 0);
      }

      // Issues the request with a UTF-8 text body. Meaningless on a GET or HEAD.
      public bool Send_Text (string? sText)
      {
         string sSafe = (sText != null) ? sText : "";

         return Send_Bytes (Encoding.UTF8.GetBytes (sSafe));
      }

      // Issues the request with a binary body. Meaningless on a GET or HEAD.
      public bool Send_Bytes (byte[]? aByte)
      {
         bool bResult = false;

         if ((aByte == null)  ||  (aByte.Length == 0))
         {
            bResult = Issue (null, 0);
         }
         else
         {
            fixed (byte* pByte = aByte)
            {
               bResult = Issue (pByte, aByte.Length);
            }
         }

         return bResult;
      }

      // Stops delivery to this module. The handle stays alive to be read and
      // closed.
      public bool Abort () { return (Scalar (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_ABORT) != 0); }

      // Releases the handle and discards the response. The mirror of Request_Open.
      public bool Close () { return (Scalar (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_CLOSE) != 0); }

      // Where the exchange stands, the analog of XHR's readyState.
      public eSNEEZE_ABI_REQUEST_STATE State ()
      {
         return Request_State_From_Value (Scalar (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_STATE));
      }

      // The HTTP status, or 0 if the server never answered.
      public int Status () { return (int) Scalar (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_STATUS); }

      // The response byte count.
      public long Size () { return Scalar (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_SIZE); }

      // True if the engine answered this from its cache instead of the network.
      public bool IsCached () { return (Scalar (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_IS_CACHED) != 0); }

      // The reason phrase matching Status.
      public string Status_Text () { return Value_Get (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_STATUS_TEXT, null); }

      // The final URL, after any redirects.
      public string Url () { return Value_Get (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_URL, null); }

      // Every response header, as CRLF-separated "Name: value" lines.
      public string Header_All () { return Value_Get (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_HEADER_ALL, null); }

      // The response's content type.
      public string Content_Type () { return Value_Get (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_CONTENT_TYPE, null); }

      // The transport error, empty on success. Not an HTTP status - a 404 is a
      // successful exchange with no error text.
      public string Error () { return Value_Get (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_ERROR, null); }

      // One response header by name, empty if absent.
      public string Header (string? sName) { return Value_Get (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_HEADER_GET, sName); }

      // The response body as text (XHR responseText).
      public string Text ()
      {
         byte[] aByte = Body ();

         return Encoding.UTF8.GetString (aByte, 0, aByte.Length);
      }

      // The response body. Bodies are the one read that can be megabytes, so this
      // asks for the size first (a zero-length buffer is a size query the host
      // answers without writing) and then reads it exactly, rather than probing
      // into a small buffer the way the header-sized strings above do.
      public byte[] Body ()
      {
         return BLOCK.Read (kSNEEZE_ABI_METHOD_NETWORK_REQUEST_BODY, m_twRequestIx);
      }

      // The shape shared by every handle-only scalar read (state/status/size/cached).
      private long Scalar (ushort wMethod)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, wMethod);

         pPacket.Write_Qword (m_twRequestIx);

         return pPacket.Send ();
      }

      // The send, with an optional body the three public forms supply differently.
      private bool Issue (byte* pByte, int nLength)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, kSNEEZE_ABI_METHOD_NETWORK_REQUEST_SEND);

         pPacket.Write_Qword (m_twRequestIx);
         pPacket.Write_Bytes (pByte, nLength);

         return (pPacket.Send () != 0);
      }

      // One out-buffer read. sName carries the header name for HEADER_GET and is
      // null for every other read, which takes no argument beyond the handle.
      private long Value_Into (ushort wMethod, string? sName, bool bNamed, byte* pByte, int nSize)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, wMethod);

         pPacket.Write_Qword (m_twRequestIx);

         if (bNamed)
         {
            pPacket.Write_Text (sName);
         }

         pPacket.Write_Bytes (pByte, nSize);

         return pPacket.Send ();
      }

      // The STORAGE::Get dance: one probe into a small buffer, then one exact
      // re-read if the value did not fit. Every string read this way is
      // header-sized, so the probe almost always wins.
      private string Value_Get (ushort wMethod, string? sName)
      {
         bool   bNamed  = (wMethod == kSNEEZE_ABI_METHOD_NETWORK_REQUEST_HEADER_GET);
         string sResult = "";
         byte[] aByte   = new byte[256];
         long   nProbe  = 0;

         fixed (byte* pByte = aByte)
         {
            nProbe = Value_Into (wMethod, sName, bNamed, pByte, aByte.Length);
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
                  nAgain = Value_Into (wMethod, sName, bNamed, pByte, aByte.Length);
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
   }

   // ---------------------------------------------------------------------------
   // SOCKET - one WebSocket connection, shaped like the browser's. Open one from
   // HOST::Network, then let the four INSTANCE hooks drive it: Socket_Opened,
   // Socket_Received, Socket_Failed, Socket_Closed.
   //
   // Two calls end a socket, and they are not the same one. Close runs the
   // closing handshake and leaves the handle readable, so a guest can still ask
   // what the close code was. Free is the mirror of Socket_Open and must be
   // called, or the host holds the connection for the fabric's life.
   //
   // Every Socket_Received must be followed by a Recv: a message stays queued
   // until it is taken, and a guest that stops taking them eventually overflows
   // the queue, after which messages are dropped and Error says so.
   // ---------------------------------------------------------------------------

   public readonly unsafe struct SOCKET
   {
      private readonly ulong m_twSocketIx;

      public SOCKET (ulong twSocketIx)
      {
         m_twSocketIx = twSocketIx;
      }

      public ulong Index () { return m_twSocketIx; }

      // True unless the opening call failed.
      public bool IsValid () { return (m_twSocketIx != 0); }

      // Sends a UTF-8 text frame. Refused unless the socket is OPEN.
      public bool Send_Text (string? sText)
      {
         string sSafe = (sText != null) ? sText : "";

         return Frame (kSNEEZE_ABI_METHOD_NETWORK_SOCKET_SEND_TEXT, Encoding.UTF8.GetBytes (sSafe));
      }

      // Sends a binary frame. Refused unless the socket is OPEN.
      public bool Send_Bytes (byte[]? aByte)
      {
         return Frame (kSNEEZE_ABI_METHOD_NETWORK_SOCKET_SEND_BINARY, aByte);
      }

      // Runs the closing handshake with a normal-closure code and no reason.
      public bool Close ()
      {
         return Close_Ex (1000, "");
      }

      // Runs the closing handshake with a specific code and reason (the protocol
      // caps the reason at 123 bytes).
      public bool Close_Ex (int wCode, string? sReason)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, kSNEEZE_ABI_METHOD_NETWORK_SOCKET_CLOSE);

         pPacket.Write_Qword  (m_twSocketIx);
         pPacket.Write_Number (wCode);
         pPacket.Write_Text   (sReason);

         return (pPacket.Send () != 0);
      }

      // Releases the handle. The mirror of Socket_Open.
      public bool Free () { return (Scalar (kSNEEZE_ABI_METHOD_NETWORK_SOCKET_FREE) != 0); }

      // Where the connection stands, mirroring WebSocket.readyState.
      public eSNEEZE_ABI_SOCKET_STATE State ()
      {
         return Socket_State_From_Value (Scalar (kSNEEZE_ABI_METHOD_NETWORK_SOCKET_STATE));
      }

      // Bytes handed to the socket but not yet on the wire (bufferedAmount).
      public long Buffered () { return Scalar (kSNEEZE_ABI_METHOD_NETWORK_SOCKET_BUFFERED); }

      // The socket's URL, known from the moment it opens.
      public string Url () { return Value_Get (kSNEEZE_ABI_METHOD_NETWORK_SOCKET_URL); }

      // The negotiated subprotocol - empty until the socket opens, and empty after
      // if none was agreed.
      public string Protocol () { return Value_Get (kSNEEZE_ABI_METHOD_NETWORK_SOCKET_PROTOCOL); }

      // The last error, empty unless something failed.
      public string Error () { return Value_Get (kSNEEZE_ABI_METHOD_NETWORK_SOCKET_ERROR); }

      // Takes the head of the receive queue as text.
      public string Recv_Text ()
      {
         byte[] aByte = Recv ();

         return Encoding.UTF8.GetString (aByte, 0, aByte.Length);
      }

      // Takes the head of the receive queue, empty when nothing is waiting. A
      // message is only taken once it has somewhere to fit, so asking the size
      // first is not merely an optimization - it is what keeps a message that
      // would not fit from being consumed and lost.
      public byte[] Recv ()
      {
         return BLOCK.Read (kSNEEZE_ABI_METHOD_NETWORK_SOCKET_RECV, m_twSocketIx);
      }

      // The three shapes every socket method past the open takes, mirroring
      // REQUEST's: a handle-only scalar, a frame send, and an out-buffer read.
      private long Scalar (ushort wMethod)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, wMethod);

         pPacket.Write_Qword (m_twSocketIx);

         return pPacket.Send ();
      }

      private bool Frame (ushort wMethod, byte[]? aByte)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, wMethod);
         bool   bResult = false;

         if ((aByte == null)  ||  (aByte.Length == 0))
         {
            pPacket.Write_Qword (m_twSocketIx);
            pPacket.Write_Bytes (null, 0);

            bResult = (pPacket.Send () != 0);
         }
         else
         {
            fixed (byte* pByte = aByte)
            {
               pPacket.Write_Qword (m_twSocketIx);
               pPacket.Write_Bytes (pByte, aByte.Length);

               bResult = (pPacket.Send () != 0);
            }
         }

         return bResult;
      }

      private long Value_Into (ushort wMethod, byte* pByte, int nSize)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, wMethod);

         pPacket.Write_Qword (m_twSocketIx);
         pPacket.Write_Bytes (pByte, nSize);

         return pPacket.Send ();
      }

      // The probe-then-reread string read, as REQUEST does it.
      private string Value_Get (ushort wMethod)
      {
         string sResult = "";
         byte[] aByte   = new byte[256];
         long   nProbe  = 0;

         fixed (byte* pByte = aByte)
         {
            nProbe = Value_Into (wMethod, pByte, aByte.Length);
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
                  nAgain = Value_Into (wMethod, pByte, aByte.Length);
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
   }

   // ---------------------------------------------------------------------------
   // IO - one Socket.IO connection. The host runs official socket.io-client.
   // Emit is fire-and-forget; Emit_Ex requests an ack and echoes qwParam on
   // Io_Acked. Recv_Event then Recv drain the event queue; Recv_Ack drains the
   // ack queue. Close disconnects; Free retires the handle.
   // ---------------------------------------------------------------------------

   public readonly unsafe struct IO
   {
      private readonly ulong m_twIoIx;

      public IO (ulong twIoIx)
      {
         m_twIoIx = twIoIx;
      }

      public ulong Index   () { return m_twIoIx; }
      public bool  IsValid () { return (m_twIoIx != 0); }

      public bool Emit_Text (string? sEvent, string? sText)
      {
         string sSafe = (sText != null) ? sText : "";

         return Issue (kSNEEZE_ABI_METHOD_NETWORK_IO_EMIT_TEXT, sEvent, Encoding.UTF8.GetBytes (sSafe), false, 0);
      }

      public bool Emit_Bytes (string? sEvent, byte[]? aByte)
      {
         return Issue (kSNEEZE_ABI_METHOD_NETWORK_IO_EMIT_BINARY, sEvent, aByte, false, 0);
      }

      public bool Emit_Text_Ex (string? sEvent, string? sText, ulong qwParam)
      {
         string sSafe = (sText != null) ? sText : "";

         return Issue (kSNEEZE_ABI_METHOD_NETWORK_IO_EMIT_TEXT_EX, sEvent, Encoding.UTF8.GetBytes (sSafe), true, qwParam);
      }

      public bool Emit_Bytes_Ex (string? sEvent, byte[]? aByte, ulong qwParam)
      {
         return Issue (kSNEEZE_ABI_METHOD_NETWORK_IO_EMIT_BINARY_EX, sEvent, aByte, true, qwParam);
      }

      public bool Close () { return (Scalar (kSNEEZE_ABI_METHOD_NETWORK_IO_CLOSE) != 0); }
      public bool Free  () { return (Scalar (kSNEEZE_ABI_METHOD_NETWORK_IO_FREE) != 0); }

      public eSNEEZE_ABI_IO_STATE State ()
      {
         return Io_State_From_Value (Scalar (kSNEEZE_ABI_METHOD_NETWORK_IO_STATE));
      }

      public long   Buffered () { return Scalar (kSNEEZE_ABI_METHOD_NETWORK_IO_BUFFERED); }
      public string Url      () { return Value_Get (kSNEEZE_ABI_METHOD_NETWORK_IO_URL); }
      public string Error    () { return Value_Get (kSNEEZE_ABI_METHOD_NETWORK_IO_ERROR); }
      public string Recv_Event () { return Value_Get (kSNEEZE_ABI_METHOD_NETWORK_IO_RECV_EVENT); }

      public string Recv_Text ()
      {
         byte[] aByte = Recv ();

         return Encoding.UTF8.GetString (aByte, 0, aByte.Length);
      }

      public string Recv_Ack_Text ()
      {
         byte[] aByte = Recv_Ack ();

         return Encoding.UTF8.GetString (aByte, 0, aByte.Length);
      }

      public byte[] Recv     () { return BLOCK.Read (kSNEEZE_ABI_METHOD_NETWORK_IO_RECV,     m_twIoIx); }
      public byte[] Recv_Ack () { return BLOCK.Read (kSNEEZE_ABI_METHOD_NETWORK_IO_RECV_ACK, m_twIoIx); }

      private long Scalar (ushort wMethod)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, wMethod);

         pPacket.Write_Qword (m_twIoIx);

         return pPacket.Send ();
      }

      private bool Issue (ushort wMethod, string? sEvent, byte[]? aByte, bool bAck, ulong qwParam)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, wMethod);
         bool   bResult = false;

         pPacket.Write_Qword (m_twIoIx);
         pPacket.Write_Text  (sEvent);

         if ((aByte == null)  ||  (aByte.Length == 0))
         {
            pPacket.Write_Bytes (null, 0);
         }
         else
         {
            fixed (byte* pByte = aByte)
            {
               pPacket.Write_Bytes (pByte, aByte.Length);
            }
         }

         if (bAck)
         {
            pPacket.Write_Qword (qwParam);
         }

         bResult = (pPacket.Send () != 0);

         return bResult;
      }

      private long Value_Into (ushort wMethod, byte* pByte, int nSize)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, wMethod);

         pPacket.Write_Qword (m_twIoIx);
         pPacket.Write_Bytes (pByte, nSize);

         return pPacket.Send ();
      }

      private string Value_Get (ushort wMethod)
      {
         string sResult = "";
         byte[] aByte   = new byte[256];
         long   nProbe  = 0;

         fixed (byte* pByte = aByte)
         {
            nProbe = Value_Into (wMethod, pByte, aByte.Length);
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
                  nAgain = Value_Into (wMethod, pByte, aByte.Length);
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
   }

   // ---------------------------------------------------------------------------
   // BLOCK - the size-then-read pair the two bulk NETWORK reads share (a response
   // body and a received socket message). Both can be far larger than a probe
   // buffer, so the size is asked for first with a zero-length out-buffer, which
   // the host answers without writing or consuming anything.
   // ---------------------------------------------------------------------------

   internal static unsafe class BLOCK
   {
      internal static byte[] Read (ushort wMethod, ulong twHandle)
      {
         byte[] aResult = System.Array.Empty<byte> ();
         long   nSize   = Into (wMethod, twHandle, null, 0);

         if (nSize > 0)
         {
            byte[] aByte = new byte[(int) nSize];
            long   nRead = 0;

            fixed (byte* pByte = aByte)
            {
               nRead = Into (wMethod, twHandle, pByte, aByte.Length);
            }

            if (nRead > 0)
            {
               int nCount = ((int) nRead < aByte.Length) ? (int) nRead : aByte.Length;

               if (nCount == aByte.Length)
               {
                  aResult = aByte;
               }
               else
               {
                  aResult = new byte[nCount];

                  System.Array.Copy (aByte, aResult, nCount);
               }
            }
         }

         return aResult;
      }

      private static long Into (ushort wMethod, ulong twHandle, byte* pByte, int nSize)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_NETWORK, wMethod);

         pPacket.Write_Qword (twHandle);
         pPacket.Write_Bytes (pByte, nSize);

         return pPacket.Send ();
      }
   }
}

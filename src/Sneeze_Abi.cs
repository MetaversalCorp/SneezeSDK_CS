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

// ABI constants, mirrored from SneezeSDK/include/sneeze_abi.h (the single source
// of truth) and matching SneezeSDK/Rust/src/abi.rs. Keep them in lockstep: a
// wMethod number is permanent, monotonic, and append-only.
//
// C# has no free constants, so the mirror lives on the static class SNEEZE_ABI.
// SDK sources pull it in with "using static SNEEZE.SNEEZE_ABI;", which makes the
// call sites read exactly as the Rust and C++ ones do.

namespace SNEEZE
{
   // SILO scope - selects one of a SILO's four storage units.
   public enum eSNEEZE_ABI_SILO_SCOPE : int
   {
      kSNEEZE_ABI_SILO_SCOPE_PERMANENT_ORG                     = 0,
      kSNEEZE_ABI_SILO_SCOPE_PERMANENT_CONTAINER               = 1,
      kSNEEZE_ABI_SILO_SCOPE_TEMPORARY_ORG                     = 2,
      kSNEEZE_ABI_SILO_SCOPE_TEMPORARY_CONTAINER               = 3,
   }

   // TIMER unit - how a timer's nValue is read.
   public enum eSNEEZE_ABI_TIMER_UNIT : int
   {
      kSNEEZE_ABI_TIMER_UNIT_TICK                              = 0,   // 1/64 s ticks
      kSNEEZE_ABI_TIMER_UNIT_MS                                = 1,   // milliseconds
      kSNEEZE_ABI_TIMER_UNIT_HZ                                = 2,   // times per second
   }

   // CHRONO zone - which calendar a civil value is expressed in.
   public enum eSNEEZE_ABI_CHRONO_ZONE : int
   {
      kSNEEZE_ABI_CHRONO_ZONE_UTC                              = 0,
      kSNEEZE_ABI_CHRONO_ZONE_LOCAL                            = 1,
   }

   // REQUEST verb - the HTTP method. GET is cached like any engine fetch; every
   // other verb bypasses the cache.
   public enum eSNEEZE_ABI_REQUEST_VERB : int
   {
      kSNEEZE_ABI_REQUEST_VERB_GET                             = 0,
      kSNEEZE_ABI_REQUEST_VERB_POST                            = 1,
      kSNEEZE_ABI_REQUEST_VERB_PUT                             = 2,
      kSNEEZE_ABI_REQUEST_VERB_PATCH                           = 3,
      kSNEEZE_ABI_REQUEST_VERB_DELETE                          = 4,
      kSNEEZE_ABI_REQUEST_VERB_HEAD                            = 5,
   }

   // REQUEST state - where an exchange stands (the analog of XHR readyState).
   public enum eSNEEZE_ABI_REQUEST_STATE : int
   {
      kSNEEZE_ABI_REQUEST_STATE_IDLE                           = 0,   // opened, not yet sent
      kSNEEZE_ABI_REQUEST_STATE_SENDING                        = 1,   // in flight
      kSNEEZE_ABI_REQUEST_STATE_COMPLETE                       = 2,   // answered
      kSNEEZE_ABI_REQUEST_STATE_FAILED                         = 3,   // transport failed
      kSNEEZE_ABI_REQUEST_STATE_ABORTED                        = 4,   // caller stopped listening
   }

   // SOCKET state - mirrors WebSocket.readyState.
   public enum eSNEEZE_ABI_SOCKET_STATE : int
   {
      kSNEEZE_ABI_SOCKET_STATE_CONNECTING                      = 0,
      kSNEEZE_ABI_SOCKET_STATE_OPEN                            = 1,
      kSNEEZE_ABI_SOCKET_STATE_CLOSING                         = 2,
      kSNEEZE_ABI_SOCKET_STATE_CLOSED                          = 3,
   }

   // IO state - same four values as SOCKET_STATE.
   public enum eSNEEZE_ABI_IO_STATE : int
   {
      kSNEEZE_ABI_IO_STATE_CONNECTING                          = 0,
      kSNEEZE_ABI_IO_STATE_OPEN                                = 1,
      kSNEEZE_ABI_IO_STATE_CLOSING                             = 2,
      kSNEEZE_ABI_IO_STATE_CLOSED                              = 3,
   }

   public static class SNEEZE_ABI
   {
      public const uint   SNEEZE_ABI_VERSION                    = 1;

      // wType - subsystem registry.
      public const ushort kSNEEZE_ABI_TYPE_DATA                 =  1;
      public const ushort kSNEEZE_ABI_TYPE_CONSOLE              =  2;
      public const ushort kSNEEZE_ABI_TYPE_STORAGE              =  3;
      public const ushort kSNEEZE_ABI_TYPE_NETWORK              =  4;
      public const ushort kSNEEZE_ABI_TYPE_VIEWPORT             =  5;
      public const ushort kSNEEZE_ABI_TYPE_SCENE                =  6;
      public const ushort kSNEEZE_ABI_TYPE_FABRIC               =  7;
      public const ushort kSNEEZE_ABI_TYPE_NODE                 =  8;
      public const ushort kSNEEZE_ABI_TYPE_CHRONO               =  9;
      public const ushort kSNEEZE_ABI_TYPE_PERFORMANCE          = 10;
      public const ushort kSNEEZE_ABI_TYPE_TIMER                = 11;
      public const ushort kSNEEZE_ABI_TYPE_SERVICES             = 12;

      // CONSOLE methods.
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_LOG              =  1;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_DEBUG            =  2;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_INFO             =  3;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_WARN             =  4;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_ERROR            =  5;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_ASSERT           =  6;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_GROUP            =  7;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_GROUP_COLLAPSED  =  8;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_GROUP_END        =  9;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_COUNT            = 10;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_COUNT_RESET      = 11;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_TIME             = 12;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_TIME_END         = 13;
      public const ushort kSNEEZE_ABI_METHOD_CONSOLE_TIME_LOG         = 14;

      // STORAGE methods.
      public const ushort kSNEEZE_ABI_METHOD_STORAGE_HAS              =  1;
      public const ushort kSNEEZE_ABI_METHOD_STORAGE_GET              =  2;
      public const ushort kSNEEZE_ABI_METHOD_STORAGE_SET              =  3;
      public const ushort kSNEEZE_ABI_METHOD_STORAGE_REMOVE           =  4;

      // NETWORK methods - REQUEST (1..29) then SOCKET (30..59). COMPLETED,
      // PROGRESS and the four SOCKET events are host -> guest Notify packets, not
      // calls the guest makes.
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_OPEN        =  1;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_HEADER_SET  =  2;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_TIMEOUT_SET =  3;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_SEND        =  4;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_ABORT       =  5;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_CLOSE       =  6;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_STATE       =  7;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_STATUS      =  8;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_STATUS_TEXT =  9;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_URL         = 10;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_HEADER_GET  = 11;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_HEADER_ALL  = 12;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_BODY        = 13;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_SIZE        = 14;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_CONTENT_TYPE = 15;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_ERROR       = 16;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_IS_CACHED   = 17;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_COMPLETED   = 18;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_REQUEST_PROGRESS    = 19;

      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_OPEN         = 30;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_SEND_TEXT    = 31;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_SEND_BINARY  = 32;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_CLOSE        = 33;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_STATE        = 34;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_BUFFERED     = 35;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_PROTOCOL     = 36;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_URL          = 37;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_RECV         = 38;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_ERROR        = 39;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_OPENED       = 40;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_RECEIVED     = 41;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_FAILED       = 42;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_CLOSED       = 43;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_SOCKET_FREE         = 44;

      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_OPEN             = 60;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_EMIT_TEXT        = 61;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_EMIT_BINARY      = 62;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_EMIT_TEXT_EX     = 63;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_EMIT_BINARY_EX   = 64;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_CLOSE            = 65;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_STATE            = 66;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_BUFFERED         = 67;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_URL              = 68;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_RECV_EVENT       = 69;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_RECV             = 70;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_RECV_ACK         = 71;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_ERROR            = 72;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_OPENED           = 73;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_RECEIVED         = 74;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_FAILED           = 75;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_CLOSED           = 76;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_ACKED            = 77;
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_IO_FREE             = 78;

      // VIEWPORT methods (not implemented yet host-side).
      public const ushort kSNEEZE_ABI_METHOD_VIEWPORT_POSITION_GET    =  1;
      public const ushort kSNEEZE_ABI_METHOD_VIEWPORT_POSITION_SET    =  2;
      public const ushort kSNEEZE_ABI_METHOD_VIEWPORT_ROTATION_GET    =  3;
      public const ushort kSNEEZE_ABI_METHOD_VIEWPORT_ROTATION_SET    =  4;

      // SCENE methods. The four node methods are DEPRECATED - the host still
      // honors them but warns; use the FABRIC methods below. The scene-wide
      // ambient / directional / background methods are not implemented yet
      // host-side and are numbered from 1 once the node methods are removed.
      public const ushort kSNEEZE_ABI_METHOD_SCENE_NODE_ROOT          =  1;
      public const ushort kSNEEZE_ABI_METHOD_SCENE_NODE_MAP_DATA      =  2;
      public const ushort kSNEEZE_ABI_METHOD_SCENE_NODE_OPEN          =  3;
      public const ushort kSNEEZE_ABI_METHOD_SCENE_NODE_CLOSE         =  4;

      // FABRIC methods - the node tree, plus connecting the fabric to a map
      // service. The two orderings are deliberate: a fabric either takes its
      // nodes from a map service or the guest builds them, never both.
      public const ushort kSNEEZE_ABI_METHOD_FABRIC_NODE_MAP_SERVICE    =  1;
      public const ushort kSNEEZE_ABI_METHOD_FABRIC_NODE_MAP_SERVICE_EX =  2;
      public const ushort kSNEEZE_ABI_METHOD_FABRIC_NODE_MAP_DATA       =  3;
      public const ushort kSNEEZE_ABI_METHOD_FABRIC_NODE_ROOT           =  4;
      public const ushort kSNEEZE_ABI_METHOD_FABRIC_NODE_OPEN           =  5;
      public const ushort kSNEEZE_ABI_METHOD_FABRIC_NODE_CLOSE          =  6;

      // NODE methods.
      public const ushort kSNEEZE_ABI_METHOD_NODE_POSITION            =  1;
      public const ushort kSNEEZE_ABI_METHOD_NODE_ROTATION            =  2;
      public const ushort kSNEEZE_ABI_METHOD_NODE_SCALE               =  3;
      public const ushort kSNEEZE_ABI_METHOD_NODE_SCALE_AXES          =  4;
      public const ushort kSNEEZE_ABI_METHOD_NODE_BOUND               =  5;
      public const ushort kSNEEZE_ABI_METHOD_NODE_NAME                =  6;
      public const ushort kSNEEZE_ABI_METHOD_NODE_RESOURCE            =  7;
      public const ushort kSNEEZE_ABI_METHOD_NODE_PANEL               =  8;

      // DATA methods (read-only; the immutable analog of STORAGE).
      public const ushort kSNEEZE_ABI_METHOD_DATA_HAS                 =  1;
      public const ushort kSNEEZE_ABI_METHOD_DATA_GET                 =  2;

      // CHRONO methods. TIME and DATE return bare scalars; the rest fill a
      // caller-supplied SNEEZE_ABI_MOMENT, so the guest reads calendar fields
      // locally without crossing back.
      public const ushort kSNEEZE_ABI_METHOD_CHRONO_TIME              =  1;
      public const ushort kSNEEZE_ABI_METHOD_CHRONO_DATE              =  2;
      public const ushort kSNEEZE_ABI_METHOD_CHRONO_NOW               =  3;
      public const ushort kSNEEZE_ABI_METHOD_CHRONO_MOMENT            =  4;
      public const ushort kSNEEZE_ABI_METHOD_CHRONO_SET               =  5;
      public const ushort kSNEEZE_ABI_METHOD_CHRONO_PARSE             =  6;
      public const ushort kSNEEZE_ABI_METHOD_CHRONO_FORMAT            =  7;

      // PERFORMANCE methods - the monotonic clock.
      public const ushort kSNEEZE_ABI_METHOD_PERFORMANCE_NOW          =  1;
      public const ushort kSNEEZE_ABI_METHOD_PERFORMANCE_ORIGIN       =  2;

      // TIMER methods. FIRED is the host -> guest Notify event.
      public const ushort kSNEEZE_ABI_METHOD_TIMER_SET                =  1;
      public const ushort kSNEEZE_ABI_METHOD_TIMER_CLEAR              =  2;
      public const ushort kSNEEZE_ABI_METHOD_TIMER_FIRED              =  3;

      // SERVICES methods - the fabric's declared services, keyed by name.
      public const ushort kSNEEZE_ABI_METHOD_SERVICES_HAS             =  1;
      public const ushort kSNEEZE_ABI_METHOD_SERVICES_GET             =  2;

      // TRUST levels - the container's verification standing (Container.eTrust in
      // the Open snapshot). Ordered least-to-most trusted.
      public const int    kSNEEZE_ABI_TRUST_NONE                      =  0;
      public const int    kSNEEZE_ABI_TRUST_UNTRUSTED                 =  1;
      public const int    kSNEEZE_ABI_TRUST_UNVERIFIED                =  2;
      public const int    kSNEEZE_ABI_TRUST_EXPIRED                   =  3;
      public const int    kSNEEZE_ABI_TRUST_VERIFIED                  =  4;
      public const int    kSNEEZE_ABI_TRUST_ROOT                      =  5;

      // MAP_OBJECT class ids.
      public const ushort kSNEEZE_ABI_MAP_OBJECT_CLASS_ROOT           = 70;
      public const ushort kSNEEZE_ABI_MAP_OBJECT_CLASS_CELESTIAL      = 71;
      public const ushort kSNEEZE_ABI_MAP_OBJECT_CLASS_TERRESTRIAL    = 72;
      public const ushort kSNEEZE_ABI_MAP_OBJECT_CLASS_PHYSICAL       = 73;
      public const ushort kSNEEZE_ABI_MAP_OBJECT_CLASS_PANEL          = 74;
      public const ushort kSNEEZE_ABI_MAP_OBJECT_CLASS_LIGHT          = 75;

      // The 528-byte map-object wire struct (SNEEZE_ABI_MAPOBJECT_SIZE).
      public const int    SNEEZE_ABI_MAPOBJECT_SIZE                   = 528;

      // The 592-byte map-service wire struct (SNEEZE_ABI_MAP_SERVICE_SIZE).
      public const int    SNEEZE_ABI_MAP_SERVICE_SIZE                 = 592;

      // The 44-byte wall-clock value struct (SNEEZE_ABI_MOMENT).
      public const int    SNEEZE_ABI_MOMENT_SIZE                      = 44;

      // OBJECTIX sentinels + composition (macros in the C header, hence SNEEZE_*
      // not kSNEEZE_ABI_*).
      public const ulong  SNEEZE_OBJECTIX_ERROR                       = 0x0000FFFFFFFFFFFEUL;
      public const ulong  SNEEZE_OBJECTIX_IDENTITY                    = 0x0000FFFFFFFFFFFFUL;

      public static ulong  SNEEZE_OBJECTIX_COMPOSE (ushort wClass, ulong twObjectIx) { return (((ulong) wClass) << 48)  |  (twObjectIx & 0x0000FFFFFFFFFFFFUL); }
      public static ushort SNEEZE_OBJECTIX_CLASS   (               ulong qwComposed) { return (ushort) (qwComposed >> 48); }
      public static ulong  SNEEZE_OBJECTIX_INDEX   (               ulong qwComposed) { return (qwComposed & 0x0000FFFFFFFFFFFFUL); }

      // A host scalar read back as an enum. The wire carries an i64, so an
      // unknown value is clamped to the safest member rather than cast blindly.
      public static eSNEEZE_ABI_REQUEST_STATE Request_State_From_Value (long nValue)
      {
         eSNEEZE_ABI_REQUEST_STATE eState = eSNEEZE_ABI_REQUEST_STATE.kSNEEZE_ABI_REQUEST_STATE_FAILED;

         if ((nValue >= 0)  &&  (nValue <= 4))
         {
            eState = (eSNEEZE_ABI_REQUEST_STATE) (int) nValue;
         }

         return eState;
      }

      public static eSNEEZE_ABI_SOCKET_STATE Socket_State_From_Value (long nValue)
      {
         eSNEEZE_ABI_SOCKET_STATE eState = eSNEEZE_ABI_SOCKET_STATE.kSNEEZE_ABI_SOCKET_STATE_CLOSED;

         if ((nValue >= 0)  &&  (nValue <= 3))
         {
            eState = (eSNEEZE_ABI_SOCKET_STATE) (int) nValue;
         }

         return eState;
      }

      public static eSNEEZE_ABI_IO_STATE Io_State_From_Value (long nValue)
      {
         eSNEEZE_ABI_IO_STATE eState = eSNEEZE_ABI_IO_STATE.kSNEEZE_ABI_IO_STATE_CLOSED;

         if ((nValue >= 0)  &&  (nValue <= 3))
         {
            eState = (eSNEEZE_ABI_IO_STATE) (int) nValue;
         }

         return eState;
      }
   }
}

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

      // NETWORK methods (not implemented yet host-side).
      public const ushort kSNEEZE_ABI_METHOD_NETWORK_FETCH            =  1;

      // VIEWPORT methods (not implemented yet host-side).
      public const ushort kSNEEZE_ABI_METHOD_VIEWPORT_POSITION_GET    =  1;
      public const ushort kSNEEZE_ABI_METHOD_VIEWPORT_POSITION_SET    =  2;
      public const ushort kSNEEZE_ABI_METHOD_VIEWPORT_ROTATION_GET    =  3;
      public const ushort kSNEEZE_ABI_METHOD_VIEWPORT_ROTATION_SET    =  4;

      // SCENE methods (globals 5..10 not implemented yet host-side).
      public const ushort kSNEEZE_ABI_METHOD_SCENE_NODE_ROOT          =  1;
      public const ushort kSNEEZE_ABI_METHOD_SCENE_NODE_MAP           =  2;
      public const ushort kSNEEZE_ABI_METHOD_SCENE_NODE_OPEN          =  3;
      public const ushort kSNEEZE_ABI_METHOD_SCENE_NODE_CLOSE         =  4;
      public const ushort kSNEEZE_ABI_METHOD_SCENE_AMBIENT_GET        =  5;
      public const ushort kSNEEZE_ABI_METHOD_SCENE_AMBIENT_SET        =  6;
      public const ushort kSNEEZE_ABI_METHOD_SCENE_DIRECTIONAL_GET    =  7;
      public const ushort kSNEEZE_ABI_METHOD_SCENE_DIRECTIONAL_SET    =  8;
      public const ushort kSNEEZE_ABI_METHOD_SCENE_BACKGROUND_GET     =  9;
      public const ushort kSNEEZE_ABI_METHOD_SCENE_BACKGROUND_SET     = 10;

      // NODE methods (ROTATION 2 reserved, not yet implemented host-side).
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

      // OBJECTIX sentinels + composition (macros in the C header, hence SNEEZE_*
      // not kSNEEZE_ABI_*).
      public const ulong  SNEEZE_OBJECTIX_ERROR                       = 0x0000FFFFFFFFFFFEUL;
      public const ulong  SNEEZE_OBJECTIX_IDENTITY                    = 0x0000FFFFFFFFFFFFUL;

      public static ulong  SNEEZE_OBJECTIX_COMPOSE (ushort wClass, ulong twObjectIx) { return (((ulong) wClass) << 48)  |  (twObjectIx & 0x0000FFFFFFFFFFFFUL); }
      public static ushort SNEEZE_OBJECTIX_CLASS   (               ulong qwComposed) { return (ushort) (qwComposed >> 48); }
      public static ulong  SNEEZE_OBJECTIX_INDEX   (               ulong qwComposed) { return (qwComposed & 0x0000FFFFFFFFFFFFUL); }
   }
}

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

// SNEEZE_ABI_MAPOBJECT - the 528-byte map-object wire struct and its fluent
// builder. Fill one, then hand it to FABRIC::Node_Root / FABRIC::Node_Open, which
// pass its (offset, length) to the host. Mirrors SneezeSDK/Rust/src/mapobject.rs
// and the C++ port's sneeze_mapobject.cpp; the layout mirrors
// SneezeSDK/include/sneeze_abi.h field for field.
//
// The builder holds the wire bytes in a managed array rather than unmanaged
// memory, so a guest never has to free one (the C SDK's MapObject_Free has no
// twin here). The GC may move that array, so there is no Pointer () twin either:
// FABRIC pins the bytes for the duration of the call instead.

using System;
using System.Runtime.InteropServices;
using System.Text;

using static SNEEZE.SNEEZE_ABI;

namespace SNEEZE
{
   // The wire layout, straight from sneeze_abi.h (the C struct tag name is kept so
   // the field-for-field mirror is obvious across languages). Pack = 1 makes it
   // byte-packed like the C original, and the declared Size is the C# stand-in for
   // the C static assert: a layout that no longer totals 528 bytes fails to load.
   [StructLayout (LayoutKind.Sequential, Pack = 1, Size = SNEEZE_ABI.SNEEZE_ABI_MAPOBJECT_SIZE)]
   internal unsafe struct tagSNEEZE_ABI_MAPOBJECT
   {
      // OBJECT_HEAD (24 bytes)
      internal ulong                                           qwComposed_Parent;
      internal ulong                                           qwComposed_Self;
      internal ulong                                           qwEvent;

      // MAP_OBJECT_NAME (96 bytes) - UTF-16 code units
      internal fixed ushort                                    wsName[48];

      // MAP_OBJECT_TYPE (8 bytes)
      internal byte                                            bType;
      internal byte                                            bSubtype;
      internal byte                                            bFiction;
      internal fixed byte                                      abReserved_Type[5];

      // MAP_OBJECT_OWNER (8 bytes)
      internal ulong                                           twOwner;

      // MAP_OBJECT_RESOURCE (200 bytes)
      internal ulong                                           qwResource;
      internal fixed byte                                      sName_Resource[64];
      internal fixed byte                                      sReference[128];

      // MAP_OBJECT_TRANSFORM (80 bytes)
      internal fixed double                                    d3Position[3];
      internal fixed double                                    d4Rotation[4];
      internal fixed double                                    d3Scale[3];

      // MAP_OBJECT_ORBIT (32 bytes)
      internal long                                            tmPeriod;
      internal long                                            tmOrigin;
      internal double                                          dA;
      internal double                                          dB;

      // MAP_OBJECT_BOUND (48 bytes)
      internal fixed byte                                      abReserved_Bound[24];
      internal fixed double                                    d3Max[3];

      // MAP_OBJECT_PROPERTIES (32 bytes)
      internal float                                           fMass;
      internal float                                           fGravity;
      internal float                                           fColor;
      internal float                                           fBrightness;
      internal float                                           fReflectivity;
      internal fixed byte                                      abReserved_Properties[12];
   }

   public sealed unsafe class SNEEZE_ABI_MAPOBJECT
   {
      public const int NAME_LENGTH                             = 48;
      public const int REFERENCE_LENGTH                        = 128;
      public const int SIZE                                    = SNEEZE_ABI.SNEEZE_ABI_MAPOBJECT_SIZE;

      private readonly byte[] m_aByte;

      private SNEEZE_ABI_MAPOBJECT ()
      {
         m_aByte = new byte[SIZE];
      }

      // --- Construction: one factory per class. Self starts as
      //     SNEEZE_OBJECTIX_IDENTITY ("assign me the next free index"); override
      //     with ObjectIx. ---

      public static SNEEZE_ABI_MAPOBJECT New (ushort wClass)
      {
         SNEEZE_ABI_MAPOBJECT pObject = new SNEEZE_ABI_MAPOBJECT ();

         fixed (byte* pByte = pObject.m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire = (tagSNEEZE_ABI_MAPOBJECT*) pByte;

            pWire->qwComposed_Self = SNEEZE_OBJECTIX_COMPOSE (wClass, SNEEZE_OBJECTIX_IDENTITY);

            pWire->d3Scale[0] = 1.0;
            pWire->d3Scale[1] = 1.0;
            pWire->d3Scale[2] = 1.0;

            pWire->d4Rotation[0] = 0.0;
            pWire->d4Rotation[1] = 0.0;
            pWire->d4Rotation[2] = 0.0;
            pWire->d4Rotation[3] = 1.0;
         }

         return pObject;
      }

      public static SNEEZE_ABI_MAPOBJECT Root        () { return New (kSNEEZE_ABI_MAP_OBJECT_CLASS_ROOT); }
      public static SNEEZE_ABI_MAPOBJECT Celestial   () { return New (kSNEEZE_ABI_MAP_OBJECT_CLASS_CELESTIAL); }
      public static SNEEZE_ABI_MAPOBJECT Terrestrial () { return New (kSNEEZE_ABI_MAP_OBJECT_CLASS_TERRESTRIAL); }
      public static SNEEZE_ABI_MAPOBJECT Physical    () { return New (kSNEEZE_ABI_MAP_OBJECT_CLASS_PHYSICAL); }
      public static SNEEZE_ABI_MAPOBJECT Panel       () { return New (kSNEEZE_ABI_MAP_OBJECT_CLASS_PANEL); }
      public static SNEEZE_ABI_MAPOBJECT Light       () { return New (kSNEEZE_ABI_MAP_OBJECT_CLASS_LIGHT); }

      // --- Identity ---

      public SNEEZE_ABI_MAPOBJECT Parent (ushort wClass, ulong twObjectIx)
      {
         fixed (byte* pByte = m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire = (tagSNEEZE_ABI_MAPOBJECT*) pByte;

            pWire->qwComposed_Parent = SNEEZE_OBJECTIX_COMPOSE (wClass, twObjectIx);
         }

         return this;
      }

      public SNEEZE_ABI_MAPOBJECT ObjectIx (ulong twObjectIx)
      {
         fixed (byte* pByte = m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire  = (tagSNEEZE_ABI_MAPOBJECT*) pByte;
            ushort                   wClass = SNEEZE_OBJECTIX_CLASS (pWire->qwComposed_Self);

            pWire->qwComposed_Self = SNEEZE_OBJECTIX_COMPOSE (wClass, twObjectIx);
         }

         return this;
      }

      // --- Name / resource (UTF-16 name; UTF-8 reference URL) ---

      public SNEEZE_ABI_MAPOBJECT Name (string? sName)
      {
         string sSafe = (sName != null) ? sName : "";
         int    nIz   = 0;

         fixed (byte* pByte = m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire = (tagSNEEZE_ABI_MAPOBJECT*) pByte;

            while (nIz < NAME_LENGTH)
            {
               pWire->wsName[nIz] = 0;
               nIz++;
            }

            nIz = 0;

            while ((nIz < sSafe.Length)  &&  (nIz < NAME_LENGTH))
            {
               pWire->wsName[nIz] = (ushort) sSafe[nIz];
               nIz++;
            }
         }

         return this;
      }

      public SNEEZE_ABI_MAPOBJECT Reference (string? sReference)
      {
         string sSafe   = (sReference != null) ? sReference : "";
         byte[] aSource = Encoding.UTF8.GetBytes (sSafe);
         int    nLength = (aSource.Length < (REFERENCE_LENGTH - 1)) ? aSource.Length : (REFERENCE_LENGTH - 1);
         int    nIz     = 0;

         fixed (byte* pByte = m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire = (tagSNEEZE_ABI_MAPOBJECT*) pByte;

            while (nIz < REFERENCE_LENGTH)
            {
               pWire->sReference[nIz] = 0;
               nIz++;
            }

            nIz = 0;

            while (nIz < nLength)
            {
               pWire->sReference[nIz] = aSource[nIz];
               nIz++;
            }
         }

         return this;
      }

      // --- Type ---

      public SNEEZE_ABI_MAPOBJECT Type (byte bType)
      {
         fixed (byte* pByte = m_aByte)
         {
            ((tagSNEEZE_ABI_MAPOBJECT*) pByte)->bType = bType;
         }

         return this;
      }

      public SNEEZE_ABI_MAPOBJECT Subtype (byte bSubtype)
      {
         fixed (byte* pByte = m_aByte)
         {
            ((tagSNEEZE_ABI_MAPOBJECT*) pByte)->bSubtype = bSubtype;
         }

         return this;
      }

      // --- Transform ---

      public SNEEZE_ABI_MAPOBJECT Position (double dX, double dY, double dZ)
      {
         fixed (byte* pByte = m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire = (tagSNEEZE_ABI_MAPOBJECT*) pByte;

            pWire->d3Position[0] = dX;
            pWire->d3Position[1] = dY;
            pWire->d3Position[2] = dZ;
         }

         return this;
      }

      public SNEEZE_ABI_MAPOBJECT Rotation (double dX, double dY, double dZ, double dW)
      {
         fixed (byte* pByte = m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire = (tagSNEEZE_ABI_MAPOBJECT*) pByte;

            pWire->d4Rotation[0] = dX;
            pWire->d4Rotation[1] = dY;
            pWire->d4Rotation[2] = dZ;
            pWire->d4Rotation[3] = dW;
         }

         return this;
      }

      public SNEEZE_ABI_MAPOBJECT Scale (double dScale)
      {
         fixed (byte* pByte = m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire = (tagSNEEZE_ABI_MAPOBJECT*) pByte;

            pWire->d3Scale[0] = dScale;
            pWire->d3Scale[1] = dScale;
            pWire->d3Scale[2] = dScale;
         }

         return this;
      }

      public SNEEZE_ABI_MAPOBJECT Scale_Axes (double dX, double dY, double dZ)
      {
         fixed (byte* pByte = m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire = (tagSNEEZE_ABI_MAPOBJECT*) pByte;

            pWire->d3Scale[0] = dX;
            pWire->d3Scale[1] = dY;
            pWire->d3Scale[2] = dZ;
         }

         return this;
      }

      public SNEEZE_ABI_MAPOBJECT Bound (double dX, double dY, double dZ)
      {
         fixed (byte* pByte = m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire = (tagSNEEZE_ABI_MAPOBJECT*) pByte;

            pWire->d3Max[0] = dX;
            pWire->d3Max[1] = dY;
            pWire->d3Max[2] = dZ;
         }

         return this;
      }

      // --- Orbit ---

      public SNEEZE_ABI_MAPOBJECT Orbit (double dA, double dB, long tmPeriod, long tmOrigin)
      {
         fixed (byte* pByte = m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire = (tagSNEEZE_ABI_MAPOBJECT*) pByte;

            pWire->dA       = dA;
            pWire->dB       = dB;
            pWire->tmPeriod = tmPeriod;
            pWire->tmOrigin = tmOrigin;
         }

         return this;
      }

      // --- Properties (set as a unit, one call per class; dwColor is 0xRRGGBB,
      //     packed into fColor's bits - the engine reads the bits as the color) ---

      public SNEEZE_ABI_MAPOBJECT Properties_Celestial (float fMass, float fGravity, uint dwColor, float fBrightness, float fReflectivity)
      {
         fixed (byte* pByte = m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire = (tagSNEEZE_ABI_MAPOBJECT*) pByte;

            pWire->fMass         = fMass;
            pWire->fGravity      = fGravity;
            pWire->fColor        = MapObject_Color (dwColor);
            pWire->fBrightness   = fBrightness;
            pWire->fReflectivity = fReflectivity;
         }

         return this;
      }

      // A light overlays the celestial region: fOpeningAngle/fFalloffAngle occupy
      // the fMass/fGravity bytes (degrees; spot only), sharing fColor/fBrightness.
      public SNEEZE_ABI_MAPOBJECT Properties_Light (float fOpeningAngle, float fFalloffAngle, uint dwColor, float fBrightness)
      {
         fixed (byte* pByte = m_aByte)
         {
            tagSNEEZE_ABI_MAPOBJECT* pWire = (tagSNEEZE_ABI_MAPOBJECT*) pByte;

            pWire->fMass       = fOpeningAngle;
            pWire->fGravity    = fFalloffAngle;
            pWire->fColor      = MapObject_Color (dwColor);
            pWire->fBrightness = fBrightness;
         }

         return this;
      }

      private static float MapObject_Color (uint dwColor)
      {
         return BitConverter.UInt32BitsToSingle (dwColor);
      }

      // --- Wire access ---

      public ulong Composed_Parent ()
      {
         ulong qwResult;

         fixed (byte* pByte = m_aByte)
         {
            qwResult = ((tagSNEEZE_ABI_MAPOBJECT*) pByte)->qwComposed_Parent;
         }

         return qwResult;
      }

      internal byte[] Bytes ()
      {
         return m_aByte;
      }
   }
}

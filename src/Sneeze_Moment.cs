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

// MOMENT - the 44-byte guest-resident wall-clock value produced by CHRONO.
//
// Like SNEEZE_ABI_MAPOBJECT this is a raw wire struct, but it flows host ->
// guest: the guest hands the host a zeroed MOMENT by (offset, length) and the
// host fills it in one call - both scalar forms (tm, dt) plus the full UTC and
// local calendar breakdowns - so every getter reads a cached field with no host
// crossing. Setters re-cross (the host owns all civil normalization) and rewrite
// the struct in place, matching JavaScript Date's mutable semantics.
//
// Sub-second is stored once, canonically, as dwFraction in 100 ns units; Tick
// (1/64 s) and Milli (ms) are derived views. A zeroed MOMENT (bMonth == 0) is
// the invalid sentinel.
//
// Mirrors SneezeSDK/Rust/src/moment.rs and the C++ port's sneeze_moment.cpp.

using System.Text;

using static SNEEZE.SNEEZE_ABI;

namespace SNEEZE
{
   public sealed unsafe class MOMENT
   {
      public const int SIZE                                    = SNEEZE_ABI.SNEEZE_ABI_MOMENT_SIZE;

      // 100 ns units per derived sub-second grain. 1/64 s and 1 ms both divide
      // 100 ns evenly (but not each other), so dwFraction round-trips both.
      private const int HNS_PER_TICK                           = 156250;   // 1/64 s
      private const int HNS_PER_MS                             = 10000;    // 1 ms

      // CHRONO_MOMENT eSource discriminant.
      private const int SOURCE_TIME                            = 0;        // tm (1/64 s since 1601)
      private const int SOURCE_DATE                            = 1;        // dt (Unix ms)

      private const int OFFSET_TIME                            =  0;       // tm       int64
      private const int OFFSET_DATE                            =  8;       // dt       int64
      private const int OFFSET_UTC                             = 16;       // Utc      SNEEZE_ABI_CIVIL
      private const int OFFSET_LOCAL                           = 28;       // Local    SNEEZE_ABI_CIVIL
      private const int OFFSET_ZONE                            = 40;       // nOffset  int32

      // SNEEZE_ABI_CIVIL - one calendar breakdown, 12 bytes, embedded twice above.
      private const int CIVIL_YEAR                             =  0;       // wYear      int16
      private const int CIVIL_MONTH                            =  2;       // bMonth     uint8
      private const int CIVIL_DAY                              =  3;       // bDay       uint8
      private const int CIVIL_WEEKDAY                          =  4;       // bWeekday   uint8
      private const int CIVIL_HOUR                             =  5;       // bHour      uint8
      private const int CIVIL_MINUTE                           =  6;       // bMinute    uint8
      private const int CIVIL_SECOND                           =  7;       // bSecond    uint8
      private const int CIVIL_FRACTION                         =  8;       // dwFraction uint32

      private const int ZONE_UTC                               = (int) eSNEEZE_ABI_CHRONO_ZONE.kSNEEZE_ABI_CHRONO_ZONE_UTC;
      private const int ZONE_LOCAL                             = (int) eSNEEZE_ABI_CHRONO_ZONE.kSNEEZE_ABI_CHRONO_ZONE_LOCAL;

      private readonly byte[] m_aByte;

      private MOMENT ()
      {
         m_aByte = new byte[SIZE];
      }

      // --- Construction. A fresh MOMENT is the zeroed invalid sentinel until a
      //     host fill stamps it. The reserved twFabricIx in every CHRONO call is 0:
      //     clocks and civil logic are global, so a MOMENT needs no fabric. ---

      public static MOMENT Null ()
      {
         return new MOMENT ();
      }

      // Fills from a tm scalar (1/64 s since 1601, UTC).
      public static MOMENT From_Time (long tm)
      {
         MOMENT pMoment = Null ();

         pMoment.Scalar (SOURCE_TIME, tm);

         return pMoment;
      }

      // Fills from a dt scalar (Unix ms, UTC).
      public static MOMENT From_Date (long dt)
      {
         MOMENT pMoment = Null ();

         pMoment.Scalar (SOURCE_DATE, dt);

         return pMoment;
      }

      // Builds from civil components in the given zone (normalizes overflow, e.g.
      // month 13 -> next January). Sub-second is zero.
      public static MOMENT From_Parts (int nYear, int nMonth, int nDay, int nHour, int nMinute, int nSecond, eSNEEZE_ABI_CHRONO_ZONE eZone)
      {
         MOMENT pMoment = Null ();

         pMoment.Set_Civil ((int) eZone, nYear, nMonth, nDay, nHour, nMinute, nSecond, 0);

         return pMoment;
      }

      // Parses an ISO-8601 string. A trailing Z (or offset) is honored; a naive
      // string is read in eZone.
      public static MOMENT Parse (string? sText, eSNEEZE_ABI_CHRONO_ZONE eZone)
      {
         MOMENT pMoment = Null ();
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_CHRONO, kSNEEZE_ABI_METHOD_CHRONO_PARSE);

         fixed (byte* pByte = pMoment.m_aByte)
         {
            pPacket.Write_Qword  (0);
            pPacket.Write_Number ((int) eZone);
            pPacket.Write_Text   (sText);
            pPacket.Write_Bytes  (pByte, SIZE);

            pPacket.Send ();
         }

         return pMoment;
      }

      // SDK-internal fills for the CHRONO / PERFORMANCE facades.

      internal static MOMENT From_Host (ushort wType, ushort wMethod, ulong twFabricIx)
      {
         MOMENT pMoment = Null ();
         PACKET pPacket = new PACKET (wType, wMethod);

         fixed (byte* pByte = pMoment.m_aByte)
         {
            pPacket.Write_Qword (twFabricIx);
            pPacket.Write_Bytes (pByte, SIZE);

            pPacket.Send ();
         }

         return pMoment;
      }

      // --- Validity + raw scalars ---

      public bool IsValid () { return (Civil_Month (OFFSET_LOCAL) != 0); }

      public long Time        () { return Read_Long (OFFSET_TIME); }
      public long Date        () { return Read_Long (OFFSET_DATE); }
      public int  Zone_Offset () { return Read_Int  (OFFSET_ZONE); }

      // --- Local calendar accessors (JS Date's getFullYear/getMonth/... family) ---

      public int Year    () { return Civil_Year    (OFFSET_LOCAL); }
      public int Month   () { return Civil_Month   (OFFSET_LOCAL); }
      public int Day     () { return Civil_Day     (OFFSET_LOCAL); }
      public int Weekday () { return Civil_Weekday (OFFSET_LOCAL); }
      public int Hour    () { return Civil_Hour    (OFFSET_LOCAL); }
      public int Minute  () { return Civil_Minute  (OFFSET_LOCAL); }
      public int Second  () { return Civil_Second  (OFFSET_LOCAL); }
      public int Milli   () { return (Civil_Fraction (OFFSET_LOCAL) / HNS_PER_MS); }
      public int Tick    () { return (Civil_Fraction (OFFSET_LOCAL) / HNS_PER_TICK); }

      // --- UTC calendar accessors (JS Date's getUTCFullYear/... family) ---

      public int Year_Utc    () { return Civil_Year    (OFFSET_UTC); }
      public int Month_Utc   () { return Civil_Month   (OFFSET_UTC); }
      public int Day_Utc     () { return Civil_Day     (OFFSET_UTC); }
      public int Weekday_Utc () { return Civil_Weekday (OFFSET_UTC); }
      public int Hour_Utc    () { return Civil_Hour    (OFFSET_UTC); }
      public int Minute_Utc  () { return Civil_Minute  (OFFSET_UTC); }
      public int Second_Utc  () { return Civil_Second  (OFFSET_UTC); }
      public int Milli_Utc   () { return (Civil_Fraction (OFFSET_UTC) / HNS_PER_MS); }
      public int Tick_Utc    () { return (Civil_Fraction (OFFSET_UTC) / HNS_PER_TICK); }

      // --- Local mutators. Each substitutes one component into the cached local
      //     breakdown and re-sends the whole set; the host renormalizes and
      //     rewrites both breakdowns + scalars in place (JS Date set* semantics). ---

      public void Year_Set   (int nYear)   { Component_Set (OFFSET_LOCAL, ZONE_LOCAL, 0, nYear); }
      public void Month_Set  (int nMonth)  { Component_Set (OFFSET_LOCAL, ZONE_LOCAL, 1, nMonth); }
      public void Day_Set    (int nDay)    { Component_Set (OFFSET_LOCAL, ZONE_LOCAL, 2, nDay); }
      public void Hour_Set   (int nHour)   { Component_Set (OFFSET_LOCAL, ZONE_LOCAL, 3, nHour); }
      public void Minute_Set (int nMinute) { Component_Set (OFFSET_LOCAL, ZONE_LOCAL, 4, nMinute); }
      public void Second_Set (int nSecond) { Component_Set (OFFSET_LOCAL, ZONE_LOCAL, 5, nSecond); }
      public void Milli_Set  (int nMilli)  { Component_Set (OFFSET_LOCAL, ZONE_LOCAL, 6, nMilli * HNS_PER_MS); }
      public void Tick_Set   (int nTick)   { Component_Set (OFFSET_LOCAL, ZONE_LOCAL, 6, nTick * HNS_PER_TICK); }

      // --- UTC mutators (JS Date setUTC* family) ---

      public void Year_Utc_Set   (int nYear)   { Component_Set (OFFSET_UTC, ZONE_UTC, 0, nYear); }
      public void Month_Utc_Set  (int nMonth)  { Component_Set (OFFSET_UTC, ZONE_UTC, 1, nMonth); }
      public void Day_Utc_Set    (int nDay)    { Component_Set (OFFSET_UTC, ZONE_UTC, 2, nDay); }
      public void Hour_Utc_Set   (int nHour)   { Component_Set (OFFSET_UTC, ZONE_UTC, 3, nHour); }
      public void Minute_Utc_Set (int nMinute) { Component_Set (OFFSET_UTC, ZONE_UTC, 4, nMinute); }
      public void Second_Utc_Set (int nSecond) { Component_Set (OFFSET_UTC, ZONE_UTC, 5, nSecond); }
      public void Milli_Utc_Set  (int nMilli)  { Component_Set (OFFSET_UTC, ZONE_UTC, 6, nMilli * HNS_PER_MS); }
      public void Tick_Utc_Set   (int nTick)   { Component_Set (OFFSET_UTC, ZONE_UTC, 6, nTick * HNS_PER_TICK); }

      // Sets the whole instant from a dt scalar (Unix ms), JS Date's setTime.
      public void Date_Set (long dt) { Scalar (SOURCE_DATE, dt); }

      // --- Formatting ---

      // ISO-8601 UTC (YYYY-MM-DDTHH:MM:SS.mmmZ), built guest-side from the cached
      // UTC breakdown - no host crossing (JS toISOString).
      public string String_Iso ()
      {
         StringBuilder pText = new StringBuilder (24);

         Text_Pad (pText, Year_Utc (),   4);
         pText.Append ('-');
         Text_Pad (pText, Month_Utc (),  2);
         pText.Append ('-');
         Text_Pad (pText, Day_Utc (),    2);
         pText.Append ('T');
         Text_Pad (pText, Hour_Utc (),   2);
         pText.Append (':');
         Text_Pad (pText, Minute_Utc (), 2);
         pText.Append (':');
         Text_Pad (pText, Second_Utc (), 2);
         pText.Append ('.');
         Text_Pad (pText, Milli_Utc (),  3);
         pText.Append ('Z');

         return pText.ToString ();
      }

      // JSON serialization: the ISO-8601 UTC string (JS toJSON).
      public string Json () { return String_Iso (); }

      // Renders via the host's formatter. An empty sSpec yields the default ISO
      // rendering for the zone; a non-empty spec uses strftime-style fields.
      public string Format (eSNEEZE_ABI_CHRONO_ZONE eZone, string? sSpec)
      {
         string sResult = "";
         byte[] aByte   = new byte[64];
         long   nProbe  = Format_Into (eZone, sSpec, aByte);

         if (nProbe > 0)
         {
            int  nSizeNeeded = (int) nProbe;
            bool bValid      = true;

            if (nSizeNeeded > aByte.Length)
            {
               long nAgain = 0;

               aByte  = new byte[nSizeNeeded];
               nAgain = Format_Into (eZone, sSpec, aByte);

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

      // Local default rendering (JS toString).
      public string String () { return Format (eSNEEZE_ABI_CHRONO_ZONE.kSNEEZE_ABI_CHRONO_ZONE_LOCAL, ""); }

      // UTC default rendering (JS toUTCString).
      public string String_Utc () { return Format (eSNEEZE_ABI_CHRONO_ZONE.kSNEEZE_ABI_CHRONO_ZONE_UTC, ""); }

      // -----------------------------------------------------------------------
      // Internals.
      // -----------------------------------------------------------------------

      // Both breakdowns are read in place out of the cached bytes, so a getter
      // never crosses to the host and never copies the struct out.
      private int  Civil_Year     (int nCivil) { return (short) (m_aByte[nCivil + CIVIL_YEAR]  |  (m_aByte[nCivil + CIVIL_YEAR + 1] << 8)); }
      private int  Civil_Month    (int nCivil) { return m_aByte[nCivil + CIVIL_MONTH]; }
      private int  Civil_Day      (int nCivil) { return m_aByte[nCivil + CIVIL_DAY]; }
      private int  Civil_Weekday  (int nCivil) { return m_aByte[nCivil + CIVIL_WEEKDAY]; }
      private int  Civil_Hour     (int nCivil) { return m_aByte[nCivil + CIVIL_HOUR]; }
      private int  Civil_Minute   (int nCivil) { return m_aByte[nCivil + CIVIL_MINUTE]; }
      private int  Civil_Second   (int nCivil) { return m_aByte[nCivil + CIVIL_SECOND]; }
      private int  Civil_Fraction (int nCivil) { return Read_Int (nCivil + CIVIL_FRACTION); }

      private int Read_Int (int nOffset)
      {
         return (m_aByte[nOffset]  |  (m_aByte[nOffset + 1] << 8)  |  (m_aByte[nOffset + 2] << 16)  |  (m_aByte[nOffset + 3] << 24));
      }

      private long Read_Long (int nOffset)
      {
         long nValue = 0;
         int  nIz    = 7;

         while (nIz >= 0)
         {
            nValue = (nValue << 8)  |  m_aByte[nOffset + nIz];
            nIz--;
         }

         return nValue;
      }

      // One component substituted into a cached breakdown, then the whole set
      // re-sent. nField indexes year/month/day/hour/minute/second/fraction, which
      // keeps the eight setter pairs above to one line each.
      private void Component_Set (int nCivil, int eZone, int nField, int nValue)
      {
         int nYear     = Civil_Year     (nCivil);
         int nMonth    = Civil_Month    (nCivil);
         int nDay      = Civil_Day      (nCivil);
         int nHour     = Civil_Hour     (nCivil);
         int nMinute   = Civil_Minute   (nCivil);
         int nSecond   = Civil_Second   (nCivil);
         int nFraction = Civil_Fraction (nCivil);

         switch (nField)
         {
            case 0:  nYear     = nValue;  break;
            case 1:  nMonth    = nValue;  break;
            case 2:  nDay      = nValue;  break;
            case 3:  nHour     = nValue;  break;
            case 4:  nMinute   = nValue;  break;
            case 5:  nSecond   = nValue;  break;
            default: nFraction = nValue;  break;
         }

         Set_Civil (eZone, nYear, nMonth, nDay, nHour, nMinute, nSecond, nFraction);
      }

      private void Scalar (int eSource, long qwValue)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_CHRONO, kSNEEZE_ABI_METHOD_CHRONO_MOMENT);

         fixed (byte* pByte = m_aByte)
         {
            pPacket.Write_Qword  (0);
            pPacket.Write_Number (eSource);
            pPacket.Write_Qword  ((ulong) qwValue);
            pPacket.Write_Bytes  (pByte, SIZE);

            pPacket.Send ();
         }
      }

      private void Set_Civil (int eZone, int nYear, int nMonth, int nDay, int nHour, int nMinute, int nSecond, int nFraction)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_CHRONO, kSNEEZE_ABI_METHOD_CHRONO_SET);

         fixed (byte* pByte = m_aByte)
         {
            pPacket.Write_Qword  (0);
            pPacket.Write_Number (eZone);
            pPacket.Write_Number (nYear);
            pPacket.Write_Number (nMonth);
            pPacket.Write_Number (nDay);
            pPacket.Write_Number (nHour);
            pPacket.Write_Number (nMinute);
            pPacket.Write_Number (nSecond);
            pPacket.Write_Number (nFraction);
            pPacket.Write_Bytes  (pByte, SIZE);

            pPacket.Send ();
         }
      }

      private long Format_Into (eSNEEZE_ABI_CHRONO_ZONE eZone, string? sSpec, byte[] aByte)
      {
         PACKET pPacket = new PACKET (kSNEEZE_ABI_TYPE_CHRONO, kSNEEZE_ABI_METHOD_CHRONO_FORMAT);
         long   nResult = 0;

         fixed (byte* pMoment = m_aByte)
         {
            fixed (byte* pOut = aByte)
            {
               pPacket.Write_Qword  (0);
               pPacket.Write_Number ((int) eZone);
               pPacket.Write_Text   (sSpec);
               pPacket.Write_Bytes  (pMoment, SIZE);
               pPacket.Write_Bytes  (pOut, aByte.Length);

               nResult = pPacket.Send ();
            }
         }

         return nResult;
      }

      private static void Text_Pad (StringBuilder pText, int nValue, int nWidth)
      {
         string sValue = nValue.ToString ();
         int    nIz    = sValue.Length;

         while (nIz < nWidth)
         {
            pText.Append ('0');
            nIz++;
         }

         pText.Append (sValue);
      }
   }
}

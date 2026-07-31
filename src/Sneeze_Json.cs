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

// A tiny, dependency-free JSON reader used to parse the Open snapshot, mirroring
// the C++ port's sneeze_json.cpp. The Rust SDK uses nanoserde for this; the .NET
// BCL does have System.Text.Json, but pulling it in would put a large trim
// surface into every guest module for one small fixed-shape document, so the SDK
// carries its own reader (the backend is a private detail, not part of the ABI).
//
// It builds an owned value tree copied out of the source text, so the tree
// outlives the transient snapshot blob. There is no Json_Free twin of the C++
// one - the tree is managed memory, collected once the parse is done with.

using System;
using System.Globalization;
using System.Text;

using static SNEEZE.eJSON_TYPE;

namespace SNEEZE
{
   internal enum eJSON_TYPE : int
   {
      kJSON_TYPE_NULL                                          =  0,
      kJSON_TYPE_BOOL                                          =  1,
      kJSON_TYPE_NUMBER                                        =  2,
      kJSON_TYPE_STRING                                        =  3,
      kJSON_TYPE_ARRAY                                         =  4,
      kJSON_TYPE_OBJECT                                        =  5,
   }

   internal sealed class JSON
   {
      internal eJSON_TYPE                                      eType;
      internal bool                                            bValue;     // BOOL
      internal double                                          dValue;     // NUMBER
      internal string?                                         sValue;     // STRING
      internal string?                                         sKey;       // member key inside an OBJECT
      internal JSON?                                           pChild;     // first ARRAY element / OBJECT member
      internal JSON?                                           pNext;      // next sibling
   }

   // A read cursor over the source text.
   internal sealed class CURSOR
   {
      internal string                                          s;
      internal int                                             nPos;
      internal int                                             nLen;

      internal CURSOR (string sText)
      {
         s    = sText;
         nPos = 0;
         nLen = sText.Length;
      }
   }

   internal static class JSON_READER
   {
      // -----------------------------------------------------------------------
      // Public surface. Missing lookups return null / empty; never throw on a
      // null node.
      // -----------------------------------------------------------------------

      // Parse whole text into a value tree (null on malformed input). Parsing is
      // tolerant of trailing content after the root value.
      internal static JSON? Json_Parse (string? sText)
      {
         JSON? pResult = null;

         if (sText != null)
         {
            pResult = Parse_Value (new CURSOR (sText));
         }

         return pResult;
      }

      internal static JSON? Json_Member (JSON? pJson, string? sKey)
      {
         JSON? pResult = null;

         if ((pJson != null)  &&  (pJson.eType == kJSON_TYPE_OBJECT)  &&  (sKey != null))
         {
            JSON? pChild = pJson.pChild;

            while ((pChild != null)  &&  (pResult == null))
            {
               if ((pChild.sKey != null)  &&  (pChild.sKey == sKey))
               {
                  pResult = pChild;
               }

               pChild = pChild.pNext;
            }
         }

         return pResult;
      }

      internal static JSON? Json_Index (JSON? pJson, int nIz)
      {
         JSON? pResult = null;

         if ((pJson != null)  &&  (pJson.eType == kJSON_TYPE_ARRAY)  &&  (nIz >= 0))
         {
            JSON? pChild = pJson.pChild;
            int   nAt    = 0;

            while ((pChild != null)  &&  (pResult == null))
            {
               if (nAt == nIz)
               {
                  pResult = pChild;
               }

               nAt++;
               pChild = pChild.pNext;
            }
         }

         return pResult;
      }

      internal static int Json_Length (JSON? pJson)
      {
         int nResult = 0;

         if ((pJson != null)  &&  ((pJson.eType == kJSON_TYPE_ARRAY)  ||  (pJson.eType == kJSON_TYPE_OBJECT)))
         {
            JSON? pChild = pJson.pChild;

            while (pChild != null)
            {
               nResult++;
               pChild = pChild.pNext;
            }
         }

         return nResult;
      }

      internal static string Json_As_String (JSON? pJson)
      {
         string sResult = "";

         if ((pJson != null)  &&  (pJson.eType == kJSON_TYPE_STRING)  &&  (pJson.sValue != null))
         {
            sResult = pJson.sValue;
         }

         return sResult;
      }

      internal static bool Json_As_Bool (JSON? pJson)
      {
         bool bResult = false;

         if ((pJson != null)  &&  (pJson.eType == kJSON_TYPE_BOOL))
         {
            bResult = pJson.bValue;
         }

         return bResult;
      }

      internal static double Json_As_Number (JSON? pJson)
      {
         double dResult = 0.0;

         if ((pJson != null)  &&  (pJson.eType == kJSON_TYPE_NUMBER))
         {
            dResult = pJson.dValue;
         }

         return dResult;
      }

      // -----------------------------------------------------------------------
      // Lexing helpers.
      // -----------------------------------------------------------------------

      private static void Skip_Whitespace (CURSOR pCursor)
      {
         bool bDone = false;

         while ((!bDone)  &&  (pCursor.nPos < pCursor.nLen))
         {
            char cByte = pCursor.s[pCursor.nPos];

            if ((cByte == ' ')  ||  (cByte == '\t')  ||  (cByte == '\n')  ||  (cByte == '\r'))
            {
               pCursor.nPos++;
            }
            else
            {
               bDone = true;
            }
         }
      }

      // Read exactly four hex digits into dwOut, advancing the cursor. False (no
      // advance) if fewer than four hex digits are present.
      private static bool Json_Hex4 (CURSOR pCursor, out uint dwOut)
      {
         bool bResult = false;
         uint dwValue = 0;

         if ((pCursor.nPos + 4) <= pCursor.nLen)
         {
            int nIz = 0;

            bResult = true;

            while ((nIz < 4)  &&  bResult)
            {
               char cByte  = pCursor.s[pCursor.nPos + nIz];
               uint dwHalf = 0;

               if ((cByte >= '0')  &&  (cByte <= '9'))
               {
                  dwHalf = (uint) (cByte - '0');
               }
               else if ((cByte >= 'a')  &&  (cByte <= 'f'))
               {
                  dwHalf = (uint) (cByte - 'a' + 10);
               }
               else if ((cByte >= 'A')  &&  (cByte <= 'F'))
               {
                  dwHalf = (uint) (cByte - 'A' + 10);
               }
               else
               {
                  bResult = false;
               }

               if (bResult)
               {
                  dwValue = (dwValue << 4) | dwHalf;
                  nIz++;
               }
            }

            if (bResult)
            {
               pCursor.nPos += 4;
            }
         }

         dwOut = dwValue;

         return bResult;
      }

      // Digits, decimal point, and exponent - the exponent's own sign included.
      private static bool Is_Number_Byte (char cByte)
      {
         return ((cByte >= '0')  &&  (cByte <= '9'))  ||  (cByte == '.')  ||  (cByte == 'e')  ||  (cByte == 'E')  ||  (cByte == '+')  ||  (cByte == '-');
      }

      private static JSON Node_New (eJSON_TYPE eType)
      {
         JSON pNode = new JSON ();

         pNode.eType = eType;

         return pNode;
      }

      // -----------------------------------------------------------------------
      // String parsing (shared by string values and object member keys). Returns
      // an escape-decoded copy, or null on malformed input.
      // -----------------------------------------------------------------------

      private static string? Parse_String_Raw (CURSOR pCursor)
      {
         string?       sResult = null;
         StringBuilder pBuild  = new StringBuilder ();
         bool          bValid  = true;
         bool          bDone   = false;

         if ((pCursor.nPos < pCursor.nLen)  &&  (pCursor.s[pCursor.nPos] == '"'))
         {
            pCursor.nPos++;                                    // opening quote

            while (bValid  &&  (!bDone)  &&  (pCursor.nPos < pCursor.nLen))
            {
               char cByte = pCursor.s[pCursor.nPos];

               pCursor.nPos++;

               if (cByte == '"')
               {
                  bDone = true;
               }
               else if (cByte == '\\')
               {
                  bValid = Parse_Escape (pCursor, pBuild);
               }
               else
               {
                  pBuild.Append (cByte);
               }
            }
         }
         else
         {
            bValid = false;
         }

         if (bValid  &&  bDone)
         {
            sResult = pBuild.ToString ();
         }

         return sResult;
      }

      // A C# string is already UTF-16, so a \uXXXX escape appends one code unit
      // directly: a surrogate pair needs no assembly, since the two halves land
      // beside each other and form the astral character on their own. (The C and
      // C++ ports have to decode escapes to UTF-8 by hand here.)
      private static bool Parse_Escape (CURSOR pCursor, StringBuilder pBuild)
      {
         bool bResult = false;

         if (pCursor.nPos < pCursor.nLen)
         {
            char cEscape = pCursor.s[pCursor.nPos];

            pCursor.nPos++;
            bResult = true;

            if      (cEscape == '"')  { pBuild.Append ('"'); }
            else if (cEscape == '\\') { pBuild.Append ('\\'); }
            else if (cEscape == '/')  { pBuild.Append ('/'); }
            else if (cEscape == 'b')  { pBuild.Append ('\b'); }
            else if (cEscape == 'f')  { pBuild.Append ('\f'); }
            else if (cEscape == 'n')  { pBuild.Append ('\n'); }
            else if (cEscape == 'r')  { pBuild.Append ('\r'); }
            else if (cEscape == 't')  { pBuild.Append ('\t'); }
            else if (cEscape == 'u')
            {
               uint dwCode = 0;

               if (Json_Hex4 (pCursor, out dwCode))
               {
                  pBuild.Append ((char) dwCode);
               }
               else
               {
                  bResult = false;
               }
            }
            else
            {
               bResult = false;
            }
         }

         return bResult;
      }

      // -----------------------------------------------------------------------
      // Value parsers.
      // -----------------------------------------------------------------------

      private static JSON? Parse_String (CURSOR pCursor)
      {
         JSON?   pResult = null;
         string? sValue  = Parse_String_Raw (pCursor);

         if (sValue != null)
         {
            JSON pNode = Node_New (kJSON_TYPE_STRING);

            pNode.sValue = sValue;
            pResult      = pNode;
         }

         return pResult;
      }

      private static JSON? Parse_Number (CURSOR pCursor)
      {
         JSON?  pResult = null;
         int    nStart  = pCursor.nPos;
         int    nAt     = pCursor.nPos;
         double dValue  = 0.0;

         if ((nAt < pCursor.nLen)  &&  ((pCursor.s[nAt] == '-')  ||  (pCursor.s[nAt] == '+')))
         {
            nAt++;
         }

         while ((nAt < pCursor.nLen)  &&  Is_Number_Byte (pCursor.s[nAt]))
         {
            nAt++;
         }

         if ((nAt > nStart)  &&  double.TryParse (pCursor.s.AsSpan (nStart, nAt - nStart), NumberStyles.Float, CultureInfo.InvariantCulture, out dValue))
         {
            JSON pNode = Node_New (kJSON_TYPE_NUMBER);

            pNode.dValue = dValue;
            pCursor.nPos = nAt;
            pResult      = pNode;
         }

         return pResult;
      }

      private static JSON? Parse_Keyword (CURSOR pCursor)
      {
         JSON? pResult = null;
         int   nLeft   = pCursor.nLen - pCursor.nPos;

         if ((nLeft >= 4)  &&  (string.CompareOrdinal (pCursor.s, pCursor.nPos, "true", 0, 4) == 0))
         {
            JSON pNode = Node_New (kJSON_TYPE_BOOL);

            pNode.bValue  = true;
            pCursor.nPos += 4;
            pResult       = pNode;
         }
         else if ((nLeft >= 5)  &&  (string.CompareOrdinal (pCursor.s, pCursor.nPos, "false", 0, 5) == 0))
         {
            JSON pNode = Node_New (kJSON_TYPE_BOOL);

            pNode.bValue  = false;
            pCursor.nPos += 5;
            pResult       = pNode;
         }
         else if ((nLeft >= 4)  &&  (string.CompareOrdinal (pCursor.s, pCursor.nPos, "null", 0, 4) == 0))
         {
            JSON pNode = Node_New (kJSON_TYPE_NULL);

            pCursor.nPos += 4;
            pResult       = pNode;
         }

         return pResult;
      }

      private static JSON? Parse_Array (CURSOR pCursor)
      {
         JSON? pResult = null;
         JSON  pArray  = Node_New (kJSON_TYPE_ARRAY);
         JSON? pTail   = null;
         bool  bValid  = true;
         bool  bDone   = false;

         pCursor.nPos++;                                       // '['
         Skip_Whitespace (pCursor);

         if ((pCursor.nPos < pCursor.nLen)  &&  (pCursor.s[pCursor.nPos] == ']'))
         {
            pCursor.nPos++;
            bDone = true;                                      // empty array
         }

         while (bValid  &&  (!bDone))
         {
            JSON? pItem = Parse_Value (pCursor);

            if (pItem == null)
            {
               bValid = false;
            }
            else
            {
               if (pTail == null)
               {
                  pArray.pChild = pItem;
               }
               else
               {
                  pTail.pNext = pItem;
               }
               pTail = pItem;

               Skip_Whitespace (pCursor);

               if (pCursor.nPos < pCursor.nLen)
               {
                  char cByte = pCursor.s[pCursor.nPos];

                  pCursor.nPos++;

                  if (cByte == ',')
                  {
                     Skip_Whitespace (pCursor);
                  }
                  else if (cByte == ']')
                  {
                     bDone = true;
                  }
                  else
                  {
                     bValid = false;
                  }
               }
               else
               {
                  bValid = false;
               }
            }
         }

         if (bValid)
         {
            pResult = pArray;
         }

         return pResult;
      }

      private static JSON? Parse_Object (CURSOR pCursor)
      {
         JSON? pResult = null;
         JSON  pObject = Node_New (kJSON_TYPE_OBJECT);
         JSON? pTail   = null;
         bool  bValid  = true;
         bool  bDone   = false;

         pCursor.nPos++;                                       // '{'
         Skip_Whitespace (pCursor);

         if ((pCursor.nPos < pCursor.nLen)  &&  (pCursor.s[pCursor.nPos] == '}'))
         {
            pCursor.nPos++;
            bDone = true;                                      // empty object
         }

         while (bValid  &&  (!bDone))
         {
            string? sKey = null;

            Skip_Whitespace (pCursor);
            sKey = Parse_String_Raw (pCursor);

            if (sKey == null)
            {
               bValid = false;
            }
            else
            {
               Skip_Whitespace (pCursor);

               if ((pCursor.nPos < pCursor.nLen)  &&  (pCursor.s[pCursor.nPos] == ':'))
               {
                  JSON? pValue = null;

                  pCursor.nPos++;
                  pValue = Parse_Value (pCursor);

                  if (pValue == null)
                  {
                     bValid = false;
                  }
                  else
                  {
                     pValue.sKey = sKey;

                     if (pTail == null)
                     {
                        pObject.pChild = pValue;
                     }
                     else
                     {
                        pTail.pNext = pValue;
                     }
                     pTail = pValue;

                     Skip_Whitespace (pCursor);

                     if (pCursor.nPos < pCursor.nLen)
                     {
                        char cByte = pCursor.s[pCursor.nPos];

                        pCursor.nPos++;

                        if (cByte == ',')
                        {
                           // next member
                        }
                        else if (cByte == '}')
                        {
                           bDone = true;
                        }
                        else
                        {
                           bValid = false;
                        }
                     }
                     else
                     {
                        bValid = false;
                     }
                  }
               }
               else
               {
                  bValid = false;
               }
            }
         }

         if (bValid)
         {
            pResult = pObject;
         }

         return pResult;
      }

      private static JSON? Parse_Value (CURSOR pCursor)
      {
         JSON? pResult = null;

         Skip_Whitespace (pCursor);

         if (pCursor.nPos < pCursor.nLen)
         {
            char cByte = pCursor.s[pCursor.nPos];

            if (cByte == '{')
            {
               pResult = Parse_Object (pCursor);
            }
            else if (cByte == '[')
            {
               pResult = Parse_Array (pCursor);
            }
            else if (cByte == '"')
            {
               pResult = Parse_String (pCursor);
            }
            else if ((cByte == '-')  ||  ((cByte >= '0')  &&  (cByte <= '9')))
            {
               pResult = Parse_Number (pCursor);
            }
            else
            {
               pResult = Parse_Keyword (pCursor);
            }
         }

         return pResult;
      }
   }
}

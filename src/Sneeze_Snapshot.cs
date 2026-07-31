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

// The typed snapshot views. The engine pushes one immutable JSON document at
// Open; Snapshot_Load parses it once (privately) into the module's single
// snapshot store, before user code runs, and FABRIC hands out each section as a
// read-only view (RESOURCE / CONTAINER / SIGNATURE / AGENT / SERVICE / MODULE),
// plus LOCATION, a URL parser derived from RESOURCE's reference. A module never
// touches the raw JSON: fields are private, read through getter methods. Every
// field is defaulted, so a missing, partial, or rearranged blob yields empty
// values rather than a failure - a getter returns "" and never null.
//
// Mirrors SneezeSDK/Rust/src/snapshot.rs and the C++ port's sneeze_snapshot.cpp.

using System;
using System.Text;

using static SNEEZE.JSON_READER;
using static SNEEZE.SNEEZE_ABI;

namespace SNEEZE
{
   // ---------------------------------------------------------------------------
   // RESOURCE - the launching resource (the attaching node's map object). Id is a
   // decimal string on the wire (a u64 on the host, beyond JSON's safe range).
   // Reference is not exposed to modules - it surfaces as Location ().Href ().
   // ---------------------------------------------------------------------------

   public sealed class RESOURCE
   {
      internal string                                          m_sId        = "";
      internal string                                          m_sName      = "";
      internal string                                          m_sReference = "";

      internal RESOURCE ()
      {
      }

      public ulong Id ()
      {
         ulong qwResult = 0;

         if (!ulong.TryParse (m_sId, out qwResult))
         {
            qwResult = 0;
         }

         return qwResult;
      }

      public string Name () { return m_sName; }

      internal string Reference () { return m_sReference; }
   }

   // ---------------------------------------------------------------------------
   // CONTAINER - the container identity (CID). Raw fields plus the two composed
   // display names (mirroring CID::DisplayName / MSF::DisplayOrganization). Trust
   // is the eSNEEZE_ABI_TRUST integer (compare against the kSNEEZE_ABI_TRUST_*
   // constants on SNEEZE_ABI).
   // ---------------------------------------------------------------------------

   public sealed class CONTAINER
   {
      internal string                                          m_sContainer        = "";
      internal string                                          m_sOrganization     = "";
      internal string                                          m_sOrganizationHash = "";
      internal string                                          m_sPersona          = "";
      internal string                                          m_sPersonaHash      = "";
      internal string                                          m_sFingerprint      = "";
      internal int                                             m_nTrust            = 0;

      internal CONTAINER ()
      {
      }

      public string Name             () { return m_sContainer; }
      public string Organization     () { return m_sOrganization; }
      public string OrganizationHash () { return m_sOrganizationHash; }
      public string Persona          () { return m_sPersona; }
      public string PersonaHash      () { return m_sPersonaHash; }
      public string Fingerprint      () { return m_sFingerprint; }
      public int    Trust            () { return m_nTrust; }

      // Friendly container name, composed guest-side like CID::DisplayName: the
      // friendly organization (or its hash, below the expired-trust threshold)
      // joined to the container name.
      public string DisplayName ()
      {
         string sOrg = (m_nTrust >= kSNEEZE_ABI_TRUST_EXPIRED) ? m_sOrganization : m_sOrganizationHash;

         return sOrg + "/" + m_sContainer;
      }

      // Friendly organization name, composed guest-side like
      // MSF::DisplayOrganization: the friendly name once the chain is
      // trusted-or-expired, else the hash.
      public string DisplayOrganization ()
      {
         string sResult;

         if (m_nTrust >= kSNEEZE_ABI_TRUST_EXPIRED)
         {
            sResult = m_sOrganization;
         }
         else
         {
            sResult = m_sOrganizationHash;
         }

         return sResult;
      }
   }

   // ---------------------------------------------------------------------------
   // SIGNATURE - the MSF verification result.
   // ---------------------------------------------------------------------------

   public sealed class SIGNATURE
   {
      internal string                                          m_sAlgorithm      = "";
      internal bool                                            m_bSignatureValid = false;
      internal bool                                            m_bChainTrusted   = false;
      internal bool                                            m_bChainExpired   = false;

      internal SIGNATURE ()
      {
      }

      public string Algorithm      () { return m_sAlgorithm; }
      public bool   IsValid        () { return m_bSignatureValid; }
      public bool   IsChainTrusted () { return m_bChainTrusted; }
      public bool   IsChainExpired () { return m_bChainExpired; }
   }

   // ---------------------------------------------------------------------------
   // AGENT - host-supplied identity (navigator analog).
   // ---------------------------------------------------------------------------

   public sealed class AGENT
   {
      internal string                                          m_sBrowser_Name    = "";
      internal string                                          m_sBrowser_Version = "";
      internal string                                          m_sEngine_Name     = "";
      internal string                                          m_sEngine_Version  = "";
      internal string                                          m_sPlatform        = "";
      internal string                                          m_sLanguage        = "";

      internal AGENT ()
      {
      }

      public string Browser_Name    () { return m_sBrowser_Name; }
      public string Browser_Version () { return m_sBrowser_Version; }
      public string Engine_Name     () { return m_sEngine_Name; }
      public string Engine_Version  () { return m_sEngine_Version; }
      public string Platform        () { return m_sPlatform; }
      public string Language        () { return m_sLanguage; }
   }

   // ---------------------------------------------------------------------------
   // SERVICE - a declared service: name/type/endpoint plus the module names it
   // uses.
   // ---------------------------------------------------------------------------

   public sealed class SERVICE
   {
      internal string                                          m_sName     = "";
      internal string                                          m_sType     = "";
      internal string                                          m_sEndpoint = "";
      internal string[]                                        m_aModule   = Array.Empty<string> ();

      internal SERVICE ()
      {
      }

      public string   Name     () { return m_sName; }
      public string   Type     () { return m_sType; }
      public string   Endpoint () { return m_sEndpoint; }
      public string[] Modules  () { return m_aModule; }
   }

   // ---------------------------------------------------------------------------
   // MODULE - a declared wasm module (url + SRI hash).
   // ---------------------------------------------------------------------------

   public sealed class MODULE
   {
      internal string                                          m_sUrl  = "";
      internal string                                          m_sHash = "";

      internal MODULE ()
      {
      }

      public string Url  () { return m_sUrl; }
      public string Hash () { return m_sHash; }
   }

   // ---------------------------------------------------------------------------
   // LOCATION - a URL, split into its parts. Derived from RESOURCE's reference at
   // Open (FABRIC::Location), but also constructable directly (LOCATION::New) so
   // it doubles as a general URL parser, like the web's URL class. Read-only
   // getters mirror the web location: Href / Protocol / Host / Pathname / Origin.
   // ---------------------------------------------------------------------------

   public sealed class LOCATION
   {
      private string                                           m_sHref     = "";
      private string                                           m_sProtocol = "";
      private string                                           m_sHost     = "";
      private string                                           m_sPathname = "";

      private LOCATION ()
      {
      }

      public static LOCATION New (string? sUrl)
      {
         LOCATION pLocation = new LOCATION ();
         string   sSafe     = (sUrl != null) ? sUrl : "";
         int      nScheme   = sSafe.IndexOf ("://", StringComparison.Ordinal);

         pLocation.m_sHref     = sSafe;
         pLocation.m_sProtocol = "";
         pLocation.m_sHost     = "";
         pLocation.m_sPathname = "/";

         if (nScheme >= 0)
         {
            string sRest = sSafe.Substring (nScheme + 3);
            int    nPath = sRest.IndexOf ('/');

            pLocation.m_sProtocol = sSafe.Substring (0, nScheme) + ":";

            if (nPath >= 0)
            {
               pLocation.m_sHost     = sRest.Substring (0, nPath);
               pLocation.m_sPathname = sRest.Substring (nPath);
            }
            else
            {
               pLocation.m_sHost = sRest;
            }
         }
         else
         {
            pLocation.m_sPathname = sSafe;
         }

         return pLocation;
      }

      public string Href     () { return m_sHref; }
      public string Protocol () { return m_sProtocol; }
      public string Host     () { return m_sHost; }
      public string Pathname () { return m_sPathname; }

      // Scheme + host, e.g. "https://cdn.rp1.com". Empty when there is no scheme.
      public string Origin ()
      {
         string sResult;

         if (m_sProtocol.Length == 0)
         {
            sResult = "";
         }
         else
         {
            sResult = m_sProtocol + "//" + m_sHost;
         }

         return sResult;
      }
   }

   // ---------------------------------------------------------------------------
   // SNAPSHOT_DATA - the whole Open snapshot parsed into owned records. SDK
   // internal: FABRIC hands out its sections; a module never sees this aggregate
   // or the raw JSON. Section field names match the pushed JSON keys.
   // ---------------------------------------------------------------------------

   internal sealed class SNAPSHOT_DATA
   {
      internal RESOURCE                                        Resource  = new RESOURCE ();
      internal CONTAINER                                       Container = new CONTAINER ();
      internal SIGNATURE                                       Signature = new SIGNATURE ();
      internal AGENT                                           Agent     = new AGENT ();
      internal SERVICE[]                                       Services  = Array.Empty<SERVICE> ();
      internal MODULE[]                                        Modules   = Array.Empty<MODULE> ();
   }

   public static partial class RUNTIME
   {
      private static SNAPSHOT_DATA g_pSnapshot = new SNAPSHOT_DATA ();

      internal static SNAPSHOT_DATA Snapshot ()
      {
         return g_pSnapshot;
      }

      // Internal: parse the Open snapshot blob before INSTANCE::Open runs. The
      // blob is UTF-8 JSON sitting in a block the engine took from Alloc, and it
      // is valid only for the duration of Open - hence the copy out here.
      //
      // The C++ port bounds-checks the range against the wasm memory size first;
      // C# has no intrinsic for that, so this trusts the ABI's own guarantee (the
      // engine writes into a block this module handed it) and falls back to an
      // empty document when the range is not plausible.
      public static void Snapshot_Load (int nOffset, int nSize)
      {
         string sText = Snapshot_Text (nOffset, nSize);
         JSON?  pRoot = Json_Parse (sText);

         g_pSnapshot = SNAPSHOT_PARSER.Build (pRoot);
      }

      private static unsafe string Snapshot_Text (int nOffset, int nSize)
      {
         string sResult = "{}";

         if ((nOffset > 0)  &&  (nSize > 0))
         {
            sResult = Encoding.UTF8.GetString ((byte*) (nuint) (uint) nOffset, nSize);
         }

         return sResult;
      }
   }

   // ---------------------------------------------------------------------------
   // Parse the store. The view classes keep their fields internal so this can
   // fill them (the C# twin of the C++ port's friend declarations and of Rust's
   // crate-private DeJson fields).
   // ---------------------------------------------------------------------------

   internal static class SNAPSHOT_PARSER
   {
      private static string Member_String (JSON? pObject, string sKey)
      {
         return Json_As_String (Json_Member (pObject, sKey));
      }

      private static SERVICE[] Services_Parse (JSON? pRoot)
      {
         JSON?     pServices = Json_Member (pRoot, "Services");
         int       nService  = Json_Length (pServices);
         SERVICE[] aService  = new SERVICE[nService];
         int       nIz       = 0;

         while (nIz < nService)
         {
            JSON?    pService  = Json_Index (pServices, nIz);
            JSON?    pModules  = Json_Member (pService, "aModules");
            int      nModule   = Json_Length (pModules);
            SERVICE  pEntry    = new SERVICE ();
            int      nIzModule = 0;

            pEntry.m_sName     = Member_String (pService, "sName");
            pEntry.m_sType     = Member_String (pService, "sType");
            pEntry.m_sEndpoint = Member_String (pService, "sEndpoint");
            pEntry.m_aModule   = new string[nModule];

            while (nIzModule < nModule)
            {
               pEntry.m_aModule[nIzModule] = Json_As_String (Json_Index (pModules, nIzModule));
               nIzModule++;
            }

            aService[nIz] = pEntry;
            nIz++;
         }

         return aService;
      }

      private static MODULE[] Modules_Parse (JSON? pRoot)
      {
         JSON?    pModules = Json_Member (pRoot, "Modules");
         int      nModule  = Json_Length (pModules);
         MODULE[] aModule  = new MODULE[nModule];
         int      nIz      = 0;

         while (nIz < nModule)
         {
            JSON?  pModule = Json_Index (pModules, nIz);
            MODULE pEntry  = new MODULE ();

            pEntry.m_sUrl  = Member_String (pModule, "sUrl");
            pEntry.m_sHash = Member_String (pModule, "sHash");

            aModule[nIz] = pEntry;
            nIz++;
         }

         return aModule;
      }

      internal static SNAPSHOT_DATA Build (JSON? pRoot)
      {
         SNAPSHOT_DATA pStore     = new SNAPSHOT_DATA ();
         JSON?         pResource  = Json_Member (pRoot, "Resource");
         JSON?         pContainer = Json_Member (pRoot, "Container");
         JSON?         pSignature = Json_Member (pRoot, "Signature");
         JSON?         pAgent     = Json_Member (pRoot, "Agent");

         pStore.Resource.m_sId        = Member_String (pResource, "qwResource");
         pStore.Resource.m_sName      = Member_String (pResource, "sName");
         pStore.Resource.m_sReference = Member_String (pResource, "sReference");

         pStore.Container.m_sContainer        = Member_String (pContainer, "sContainer");
         pStore.Container.m_sOrganization     = Member_String (pContainer, "sOrganization");
         pStore.Container.m_sOrganizationHash = Member_String (pContainer, "sOrganizationHash");
         pStore.Container.m_sPersona          = Member_String (pContainer, "sPersona");
         pStore.Container.m_sPersonaHash      = Member_String (pContainer, "sPersonaHash");
         pStore.Container.m_sFingerprint      = Member_String (pContainer, "sFingerprint");
         pStore.Container.m_nTrust            = (int) Json_As_Number (Json_Member (pContainer, "eTrust"));

         pStore.Signature.m_sAlgorithm      = Member_String (pSignature, "sAlgorithm");
         pStore.Signature.m_bSignatureValid = Json_As_Bool (Json_Member (pSignature, "bSignatureValid"));
         pStore.Signature.m_bChainTrusted   = Json_As_Bool (Json_Member (pSignature, "bChainTrusted"));
         pStore.Signature.m_bChainExpired   = Json_As_Bool (Json_Member (pSignature, "bChainExpired"));

         pStore.Agent.m_sBrowser_Name    = Member_String (pAgent, "sBrowser_Name");
         pStore.Agent.m_sBrowser_Version = Member_String (pAgent, "sBrowser_Version");
         pStore.Agent.m_sEngine_Name     = Member_String (pAgent, "sEngine_Name");
         pStore.Agent.m_sEngine_Version  = Member_String (pAgent, "sEngine_Version");
         pStore.Agent.m_sPlatform        = Member_String (pAgent, "sPlatform");
         pStore.Agent.m_sLanguage        = Member_String (pAgent, "sLanguage");

         pStore.Services = Services_Parse (pRoot);
         pStore.Modules  = Modules_Parse  (pRoot);

         return pStore;
      }
   }
}

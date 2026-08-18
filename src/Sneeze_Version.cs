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

// This SDK's own release version. Distinct from SNEEZE_ABI.SNEEZE_ABI_VERSION,
// which versions the wire framing in sneeze_abi.h.
//
// SNEEZE_SDK_VERSION (Major / Minor / Patch / String) is generated at build time
// from the repo-root VERSION file, or from -p:SneezeSdkVersion* overrides.
// See Directory.Build.targets and README.md (Versioning).

namespace SNEEZE
{
   public static partial class RUNTIME
   {
      // Returns the SDK release version baked into this build, e.g. "0.1.0".
      // The string is a compile-time constant — do not dispose it.
      public static string getSDKVersion ()
      {
         return SNEEZE_SDK_VERSION.String;
      }
   }
}

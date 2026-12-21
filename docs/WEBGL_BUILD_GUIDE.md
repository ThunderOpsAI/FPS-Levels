# WebGL Build & Vercel Deploy Guide

Runbook for building Unity 6 WebGL (`Builds/WebGL/`) and deploying `https://fps-levels.vercel.app` without OOM, missing colliders, or `main.tsx` regressions.

## Why Past Builds Broke (And Permanent Guards)

| Symptom | Root Cause | Permanent Guard in Repo |
|---|---|---|
| **Instant `OOM` (`abortOnCannotGrowMemory`) right after PhysX init** | `Keep_URP_Lit.mat` in `Assets/Resources/ShaderKeep/` caused `URP/Lit` to compile ~71,272 GLSL ES 3.0 variants (~1.7 GB unpacked in WASM heap at boot), blowing past the 2048 MB WebAssembly ceiling. Initial heap was also 32 MB with `decompressionFallback = true`. | [`WebGLShaderVariantStripper.cs`](../Assets/Scripts/Editor/WebGLShaderVariantStripper.cs) filters on `data[0].buildTarget == BuildTarget.WebGL`, strips unused `URP/Lit` local features and passes (`GBuffer`, `DepthNormals`, `Meta`, `MotionVectors`), and [`WebGLBuildSetup.cs`](../Assets/Scripts/Editor/WebGLBuildSetup.cs) sets `initialMemorySize = 384`, `decompressionFallback = false`, and WebGL texture compression overrides. |
| **Fell through floor in Story Mode (`BoxCollider` / `SphereCollider` missing)** | `ArenaLevelBuilder` creates floors/walls/obstacles with `GameObject.CreatePrimitive()`, which attaches `BoxCollider` and `SphereCollider` in C++ without C# `AddComponent<BoxCollider>()` calls. `stripEngineCode = true` + `ManagedStrippingLevel.Medium` stripped both collider types from `WebGL.wasm.br` and `global-metadata.dat`. | [`Assets/link.xml`](../Assets/link.xml) preserves `UnityEngine.PhysicsModule`, `AudioModule`, and `VideoModule`; [`ArenaLevelBuilder.cs`](../Assets/Scripts/View/Integration/ArenaLevelBuilder.cs) explicitly references `BoxCollider` and `SphereCollider`; [`ArenaRuntimeSmokeTests.cs`](../Assets/Scripts/Tests/Editor/Integration/ArenaRuntimeSmokeTests.cs) asserts `L1_Floor` has an enabled `BoxCollider`. |
| **Invisible walls, floor, roof & decks in WebGL (only red/cyan trim & weapon visible)** | `WebGLShaderVariantStripper` (order 100) stripped `EVALUATE_SH_VERTEX` / `EVALUATE_SH_MIXED` / `_REFLECTION_PROBE_BLENDING` after URP's built-in stripper (order 0) selected them for `WebGL_URP_Asset`, leaving `URP/Lit` `ForwardLit` with **0 variants** (invisible meshes with intact colliders). | [`WebGLShaderVariantStripper.cs`](../Assets/Scripts/Editor/WebGLShaderVariantStripper.cs) no longer strips `EVALUATE_SH_*` or `_REFLECTION_PROBE_BLENDING` and falls back to local-feature-only stripping if `ForwardLit` would hit 0 variants; [`WebGL_URP_Asset.asset`](../Assets/Rendering/WebGL_URP_Asset.asset) disables `m_ReflectionProbeBlending`, `m_SupportsLightCookies`, and `m_EnableLODCrossFade`; guarded by [`EnvironmentLightingSmokeTests.cs`](../Assets/Scripts/Tests/Editor/Art/EnvironmentLightingSmokeTests.cs). |
| **`main.tsx` MIME error on `fps-levels.vercel.app`** | `Builds/` is in `.gitignore`. Pushing to GitHub triggered Vercel's Git auto-deploy, which didn't find `Builds/WebGL` and served the retired Three.js root `index.html` (`/src/main.tsx`). | Root [`vercel.json`](../vercel.json) sets `"ignoreCommand": "test -f Builds/WebGL/index.html && exit 1 || exit 0"` so GitHub pushes skip auto-deploy; [`WebGLBuildSetup.cs`](../Assets/Scripts/Editor/WebGLBuildSetup.cs) writes [`Builds/WebGL/vercel.json`](../Builds/WebGL/vercel.json) with `Content-Encoding: br` rules for `*.(br\|unityweb)`. |

## Standard Build & Deploy Steps

1. **Run EditMode Tests First (Unity Editor):**
   - Open **Window > General > Test Runner > EditMode**.
   - Run **`FPS.Tests.Art.Editor`** and **`FPS.Tests.Integration.Editor`** — all tests must pass.
2. **Build WebGL (Unity Editor):**
   - Click **`Tools > Vanguard > Build WebGL for Vercel`**.
   - Confirm `Builds/WebGL/Build/` contains `WebGL.data.br`, `WebGL.wasm.br`, `WebGL.framework.js.br`, and `WebGL.loader.js` (with `WebGL.data.br` around ~16 MB, not 68 MB).
3. **Verify Before Deploying (Optional Quick Check in Repo Root):**
   - Ensure [`Assets/link.xml`](../Assets/link.xml) exists and `BoxCollider` / `SphereCollider` are present in the built `global-metadata.dat` (`Builds/WebGL/Build/WebGL.data.br`).
4. **Deploy to Vercel Production:**
   ```powershell
   npx vercel --prod Builds/WebGL --yes
   ```
   *(Never rely on `git push` alone to update the live WebGL site — `Builds/WebGL` is gitignored).*
5. **Verify Live Site:**
   - Hard-refresh (`Ctrl + Shift + R`) `https://fps-levels.vercel.app` so `UnityCache` drops older cached bundles.
   - Check DevTools Console for zero `OOM`, zero `BoxCollider`/`SphereCollider` warnings, and verify the player stands solidly on the Story Mode floor.

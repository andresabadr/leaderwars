using UnityEngine;
using Fighter.Characters;

namespace Fighter.Stages
{
    /// <summary>
    /// TRUE Non-Duplicate 6-Layer 2.5D Parallax HD-2D Stage Controller:
    ///   - Layer 0 (Z=14.0): Pure Sky Backdrop (slowest parallax)
    ///   - Layer 1 (Z=11.5): Animated Drifting Clouds / Sweeping Indoor Light Shafts (continuous drift behind rooflines!)
    ///   - Layer 2 (Z=5.8):  Sky-Cutout Iconic Landmark strictly cropped ABOVE floor horizon (ZERO floor duplication!)
    ///   - Layer 3 (Z=2.6):  Stage-Specific Distinct Animated Midground Props (lantern glows, Royal Guards, press, snow, petals)
    ///   - Layer 4 (Z=0.05): WORLD-LOCKED Wide Walkable Combat Floor (Y = -2.35 .. +0.76) -> fighters at Y = 0.0 stand
    ///                       SOLIDLY PLANTED ON THE FLOOR with ZERO floating and ZERO foot-sliding!
    ///   - Layer 5 (Z=-1.8): Rapid Near-Camera Foreground Framing Silhouettes & Bokeh
    /// Supports all 5 iconic global stages: OEA, Washington, Kremlin, Buckingham Palace, and ONU.
    /// </summary>
    public class HD2DStageController : MonoBehaviour
    {
        private Transform _tSkyFar;
        private Transform _tSkyAnimA;
        private Transform _tSkyAnimB;
        private Transform _tLandmark;
        private Transform _tMidProps;
        private Transform _tGroundFloor;
        private Transform _tForeFrame;

        private Transform[] _searchlights;
        private Transform[] _ambientParticles;
        private SpriteRenderer[] _particleRenderers;

        public SpriteRenderer SuperDimRenderer;
        public SpriteRenderer PressFlashRenderer;
        private float _flashBurst;
        private float _cloudSpan = 36f;
        private ParallaxStageLayerSet _stageSet;

        public static HD2DStageController Build(ParallaxStageLayerSet stageSet, Transform parent = null)
        {
            string sName = stageSet != null && !string.IsNullOrEmpty(stageSet.StageDisplayName) ? stageSet.StageDisplayName : "Stage";
            var root = new GameObject($"HD2DStage_Parallax_{sName}");
            if (parent != null) root.transform.SetParent(parent, false);
            var ctrl = root.AddComponent<HD2DStageController>();
            ctrl._stageSet = stageSet;

            Sprite solid = BuildSolidSprite();
            Sprite glow = BuildRadialGlowSprite(64);

            if (stageSet != null)
            {
                // Layer 0: Pure Sky Backdrop (Z = 14.0, slowest parallax)
                ctrl._tSkyFar = SpawnSizedLayer(root.transform, "Layer0_Sky", stageSet.Layer0Sky, 46.0f, 25.0f, new Vector3(0f, 5.5f, 14.0f), -50);

                // Layer 1: Seamlessly scrolling animated clouds / indoor spotlights (Z = 11.5)
                ctrl._tSkyAnimA = SpawnSizedLayer(root.transform, "Layer1_SkyAnimA", stageSet.Layer1SkyAnim, 36.0f, 18.0f, new Vector3(0f, 5.2f, 11.5f), -45);
                ctrl._tSkyAnimB = SpawnSizedLayer(root.transform, "Layer1_SkyAnimB", stageSet.Layer1SkyAnim, 36.0f, 18.0f, new Vector3(36.0f, 5.2f, 11.5f), -45);

                // Subtle sweeping atmospheric searchlight cones behind architecture (Z = 8.5)
                ctrl._searchlights = new Transform[3];
                Color beamCol = stageSet.IsOutdoor
                    ? new Color(1.0f, 0.92f, 0.72f, 0.11f)
                    : new Color(0.32f, 0.92f, 0.96f, 0.14f);
                for (int i = 0; i < 3; i++)
                {
                    var beamGo = new GameObject($"AtmosphereBeam_{i}");
                    beamGo.transform.SetParent(root.transform, false);
                    beamGo.transform.position = new Vector3(-7.5f + i * 7.5f, 0.5f, 8.5f);
                    beamGo.transform.localScale = new Vector3(2.4f, 18f, 1f);
                    var bsr = beamGo.AddComponent<SpriteRenderer>();
                    bsr.sprite = solid;
                    bsr.color = beamCol;
                    bsr.sortingOrder = -40;
                    ctrl._searchlights[i] = beamGo.transform;
                }

                // Layer 2: Cutout Iconic Landmark (Z = 5.8) — bottom edge rests CLEANLY on the floor horizon (Y = +0.58)!
                float lmH = 10.6f;
                float lmW = stageSet.Layer2Landmark != null
                    ? lmH * (stageSet.Layer2Landmark.bounds.size.x / Mathf.Max(0.01f, stageSet.Layer2Landmark.bounds.size.y))
                    : 26.0f;
                lmW = Mathf.Max(lmW, 25.5f);
                ctrl._tLandmark = SpawnSizedLayer(root.transform, "Layer2_Landmark", stageSet.Layer2Landmark, lmW, lmH, new Vector3(0f, 0.58f + lmH * 0.5f, 5.8f), -30);

                // Layer 3: Distinct Stage-Specific Midground Props (Z = 2.6, resting on horizon!)
                float midH = 10.0f;
                ctrl._tMidProps = SpawnSizedLayer(root.transform, "Layer3_MidProps", stageSet.Layer3MidProps, 25.0f, midH, new Vector3(0f, 0.45f + midH * 0.34f, 2.6f), -18);

                // Layer 4: WORLD-LOCKED WALKABLE COMBAT FLOOR (Z = 0.05)!!
                // Spans Y = -2.35 (bottom) up to Y = +0.76 (horizon curb) so fighters standing at World Y = 0.0
                // have their feet & contact shadows PLANTED DEAD-CENTER ON THE FLOOR — ZERO FLOATING!!
                float floorW = 36.0f;
                float floorH = 3.11f;
                float floorCenterY = -2.35f + floorH * 0.5f; // = -0.795 -> top edge = +0.76, bottom = -2.35!
                ctrl._tGroundFloor = SpawnSizedLayer(root.transform, "Layer4_CombatGroundFloor", stageSet.Layer4GroundFloor, floorW, floorH, new Vector3(0f, floorCenterY, 0.05f), -6);

                // Layer 5: Rapid Near-Camera Foreground Framing Silhouettes (Z = -1.8)
                ctrl._tForeFrame = SpawnSizedLayer(root.transform, "Layer5_ForeFrame", stageSet.Layer5ForeFrame, 24.5f, 13.5f, new Vector3(0f, 2.1f, -1.8f), 28);
            }

            // Stage-authentic animated ambient particles (Snow for Kremlin, Cherry Petals for Washington, Golden Dust/Flashes for OEA/Buckingham/ONU)
            int pCount = 22;
            ctrl._ambientParticles = new Transform[pCount];
            ctrl._particleRenderers = new SpriteRenderer[pCount];
            bool snow = stageSet != null && stageSet.HasFallingSnow;
            bool petals = stageSet != null && stageSet.HasCherryPetals;

            for (int i = 0; i < pCount; i++)
            {
                var pGo = new GameObject($"StageParticle_{i}");
                pGo.transform.SetParent(root.transform, false);
                var sr = pGo.AddComponent<SpriteRenderer>();
                sr.sprite = glow;
                if (snow)
                {
                    sr.color = new Color(0.92f, 0.96f, 1.0f, 0.72f);
                    pGo.transform.localScale = Vector3.one * (0.12f + (i % 3) * 0.05f);
                }
                else if (petals)
                {
                    sr.color = new Color(1.0f, 0.72f, 0.84f, 0.82f);
                    pGo.transform.localScale = new Vector3(0.22f, 0.11f, 1f);
                }
                else
                {
                    sr.color = (stageSet != null && !stageSet.IsOutdoor)
                        ? new Color(0.45f, 0.96f, 0.92f, 0.34f)
                        : new Color(1.0f, 0.90f, 0.58f, 0.32f);
                    pGo.transform.localScale = Vector3.one * (0.14f + (i % 3) * 0.06f);
                }
                sr.sortingOrder = (i % 3 == 0) ? 20 : -4;
                ctrl._ambientParticles[i] = pGo.transform;
                ctrl._particleRenderers[i] = sr;
            }

            // Super Freeze dramatic dark overlay behind fighters (sortingOrder = -2, in front of floor & landmark)
            var dimGo = new GameObject("SuperDimOverlay");
            dimGo.transform.SetParent(root.transform, false);
            dimGo.transform.position = new Vector3(0f, 2.5f, 0.02f);
            dimGo.transform.localScale = new Vector3(50f, 30f, 1f);
            ctrl.SuperDimRenderer = dimGo.AddComponent<SpriteRenderer>();
            ctrl.SuperDimRenderer.sprite = solid;
            ctrl.SuperDimRenderer.color = new Color(0.02f, 0.03f, 0.09f, 0f);
            ctrl.SuperDimRenderer.sortingOrder = -2;

            // Impact Flash overlay
            var flGo = new GameObject("ImpactFlashOverlay");
            flGo.transform.SetParent(root.transform, false);
            flGo.transform.position = new Vector3(0f, 2.5f, 0.01f);
            flGo.transform.localScale = new Vector3(50f, 30f, 1f);
            ctrl.PressFlashRenderer = flGo.AddComponent<SpriteRenderer>();
            ctrl.PressFlashRenderer.sprite = solid;
            ctrl.PressFlashRenderer.color = new Color(1f, 0.97f, 0.90f, 0f);
            ctrl.PressFlashRenderer.sortingOrder = -1;

            return ctrl;
        }

        private static Transform SpawnSizedLayer(Transform parent, string name, Sprite spr, float w, float h, Vector3 pos, int sortOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingOrder = sortOrder;
            if (spr != null)
            {
                float sx = w / Mathf.Max(0.01f, spr.bounds.size.x);
                float sy = h / Mathf.Max(0.01f, spr.bounds.size.y);
                go.transform.localScale = new Vector3(sx, sy, 1f);
            }
            return go.transform;
        }

        public void TriggerImpactFlash(float strength = 0.35f)
        {
            _flashBurst = Mathf.Max(_flashBurst, strength);
        }

        public void SyncStage(float camX, bool superFreeze)
        {
            float t = Time.time;

            // TRUE PROGRESSIVE DEPTH PARALLAX (Distinct Non-Duplicated Layers):
            // 1. Far Sky (Z=14): tracks camera 0.86x (moves slowest relative to viewport!)
            if (_tSkyFar != null)
                _tSkyFar.position = new Vector3(camX * 0.86f, 5.5f, 14.0f);

            // 2. Drifting Clouds / Indoor Light Shafts (Z=11.5): continuous smooth horizontal drift behind rooflines!
            if (_tSkyAnimA != null && _tSkyAnimB != null)
            {
                float speed = (_stageSet != null && _stageSet.IsOutdoor) ? 0.55f : 0.22f;
                float drift = (t * speed) % _cloudSpan;
                float baseX = camX * 0.78f - drift;
                float bob = Mathf.Sin(t * 0.45f) * 0.12f;
                _tSkyAnimA.position = new Vector3(baseX, 5.2f + bob, 11.5f);
                _tSkyAnimB.position = new Vector3(baseX + _cloudSpan, 5.2f + bob, 11.5f);
            }

            // 3. Sweeping Atmosphere Searchlights (Z=8.5)
            if (_searchlights != null)
            {
                for (int i = 0; i < _searchlights.Length; i++)
                {
                    if (_searchlights[i] == null) continue;
                    float sway = Mathf.Sin(t * (0.50f + i * 0.18f) + i * 2.1f) * 24f;
                    _searchlights[i].position = new Vector3(camX * 0.65f + (-7.5f + i * 7.5f), 0.5f, 8.5f);
                    _searchlights[i].localRotation = Quaternion.Euler(0f, 0f, sway);
                }
            }

            // 4. Cutout Iconic Landmark (Z=5.8): authentic mid-distance parallax (0.48x)!
            if (_tLandmark != null)
            {
                var p = _tLandmark.position;
                _tLandmark.position = new Vector3(camX * 0.48f, p.y, 5.8f);
            }

            // 5. Distinct Stage-Specific Midground Props (Z=2.6): closer parallax (0.25x) + subtle living breathing sway!
            if (_tMidProps != null)
            {
                var p = _tMidProps.position;
                float swayX = Mathf.Sin(t * 1.4f) * 0.05f;
                float swayY = Mathf.Abs(Mathf.Sin(t * 2.2f)) * 0.03f;
                _tMidProps.position = new Vector3(camX * 0.25f + swayX, 3.85f + swayY, 2.6f);
            }

            // 6. WORLD-LOCKED COMBAT FLOOR (Z=0.05): X = 0.0 ALWAYS (1:1 world locked to fighters' feet — ZERO sliding!)
            // (Transform stays anchored at world X=0 so pavement/cobblestones match fighter movement 1:1!)

            // 7. Near-Camera Foreground Framing Silhouettes (Z=-1.8): fast inverse parallax (-0.34x)!
            if (_tForeFrame != null)
                _tForeFrame.position = new Vector3(-camX * 0.34f, 2.1f, -1.8f);

            // 8. Stage-Authentic Ambient Weather & Particles (Falling Snow / Cherry Petals / Dust Motes)
            if (_ambientParticles != null)
            {
                bool snow = _stageSet != null && _stageSet.HasFallingSnow;
                bool petals = _stageSet != null && _stageSet.HasCherryPetals;
                for (int i = 0; i < _ambientParticles.Length; i++)
                {
                    if (_ambientParticles[i] == null) continue;
                    if (snow || petals)
                    {
                        float fallSpd = snow ? (1.1f + (i % 4) * 0.35f) : (0.75f + (i % 3) * 0.25f);
                        float py = 6.2f - ((t * fallSpd + i * 0.73f) % 7.2f);
                        float px = camX * 0.4f + (-10.5f + ((i * 1.95f + t * (petals ? 0.9f : 0.35f)) % 21f)) + Mathf.Sin(t * 2.2f + i) * 0.45f;
                        _ambientParticles[i].position = new Vector3(px, py, (i % 3 == 0) ? -0.6f : 1.4f);
                        if (petals) _ambientParticles[i].localRotation = Quaternion.Euler(0f, 0f, t * 90f + i * 35f);
                    }
                    else
                    {
                        float px = camX * 0.28f + (-9.5f + ((i * 1.35f + t * 0.22f) % 19f));
                        float py = 0.5f + (i % 6) * 0.82f + Mathf.Sin(t * 1.3f + i) * 0.16f;
                        _ambientParticles[i].position = new Vector3(px, py, 1.2f);
                    }
                }
            }

            if (SuperDimRenderer != null)
            {
                SuperDimRenderer.transform.position = new Vector3(camX, 2.5f, 0.02f);
                var c = SuperDimRenderer.color;
                c.a = Mathf.Lerp(c.a, superFreeze ? 0.72f : 0f, Time.unscaledDeltaTime * 16f);
                SuperDimRenderer.color = c;
            }

            if (PressFlashRenderer != null)
            {
                PressFlashRenderer.transform.position = new Vector3(camX, 2.5f, 0.01f);
                _flashBurst = Mathf.MoveTowards(_flashBurst, 0f, Time.unscaledDeltaTime * 2.4f);
                var c = PressFlashRenderer.color;
                c.a = _flashBurst;
                PressFlashRenderer.color = c;
            }
        }

        private static Sprite BuildSolidSprite()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        }

        private static Sprite BuildRadialGlowSprite(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float h = sz * 0.5f;
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - h) / h, dy = (y - h) / h;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.4f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        }
    }
}

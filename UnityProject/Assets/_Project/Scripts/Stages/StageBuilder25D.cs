using System.Collections.Generic;
using UnityEngine;
using Fighter.Core;
using Fighter.Characters;

namespace Fighter.Stages
{
    /// <summary>
    /// Animates living 2.5D stage props: sweeping searchlights, waving flags, cheering crowd silhouettes,
    /// patrolling helicopter/clouds, rotating Earth, flickering jumbotron hype panels, and Level 3 Super alarm reactions!
    /// </summary>
    public class LivingStageAnimator : MonoBehaviour
    {
        public readonly List<Transform> WavingFlags = new List<Transform>();
        public readonly List<Transform> CheeringCrowd = new List<Transform>();
        public readonly List<Transform> Searchlights = new List<Transform>();
        public readonly List<Transform> DriftingProps = new List<Transform>();
        public readonly List<Renderer> JumbotronRenderers = new List<Renderer>();
        public Transform RotatingPlanet;

        private float _hypePulse;
        private float _alertFlash;
        private Color _baseHypeColor = new Color(0.18f, 0.72f, 1.0f);

        public void TriggerCrowdHype(float strength, Color accent)
        {
            _hypePulse = Mathf.Max(_hypePulse, strength);
            _baseHypeColor = accent;
        }

        public void TriggerSuperStageReaction(float duration = 1.2f)
        {
            _alertFlash = Mathf.Max(_alertFlash, duration);
            _hypePulse = 1.5f;
        }

        private void Update()
        {
            float t = Time.time;
            _hypePulse = Mathf.MoveTowards(_hypePulse, 0f, Time.deltaTime * 1.4f);
            _alertFlash = Mathf.MoveTowards(_alertFlash, 0f, Time.deltaTime);

            for (int i = 0; i < WavingFlags.Count; i++)
            {
                if (WavingFlags[i] == null) continue;
                float wave = Mathf.Sin(t * 3.8f + i * 0.9f) * (10f + _hypePulse * 12f);
                WavingFlags[i].localRotation = Quaternion.Euler(0f, wave, wave * 0.4f);
            }

            for (int i = 0; i < CheeringCrowd.Count; i++)
            {
                if (CheeringCrowd[i] == null) continue;
                float bounce = Mathf.Abs(Mathf.Sin(t * (4.2f + _hypePulse * 5f) + i * 0.65f)) * (0.14f + _hypePulse * 0.25f);
                var p = CheeringCrowd[i].localPosition;
                p.y = 0.85f + bounce;
                CheeringCrowd[i].localPosition = p;
            }

            for (int i = 0; i < Searchlights.Count; i++)
            {
                if (Searchlights[i] == null) continue;
                float sweep = Mathf.Sin(t * (0.85f + i * 0.22f) + i * 1.7f) * 28f;
                Searchlights[i].localRotation = Quaternion.Euler(0f, 0f, sweep);
            }

            for (int i = 0; i < DriftingProps.Count; i++)
            {
                if (DriftingProps[i] == null) continue;
                var p = DriftingProps[i].localPosition;
                p.x += (1.1f + (i % 3) * 0.45f) * Time.deltaTime;
                if (p.x > 19f) p.x = -19f;
                p.y += Mathf.Sin(t * 1.5f + i) * 0.004f;
                DriftingProps[i].localPosition = p;
            }

            if (RotatingPlanet != null)
                RotatingPlanet.Rotate(0f, 6.5f * Time.deltaTime, 0f, Space.Self);

            for (int i = 0; i < JumbotronRenderers.Count; i++)
            {
                var r = JumbotronRenderers[i];
                if (r == null) continue;
                float flicker = 0.72f + 0.28f * Mathf.Sin(t * (6f + _hypePulse * 14f) + i);
                Color col = _alertFlash > 0f
                    ? Color.Lerp(new Color(1f, 0.16f, 0.20f), Color.yellow, Mathf.PingPong(t * 12f, 1f))
                    : _baseHypeColor * flicker;
                if (r.material.HasProperty("_EmissionColor"))
                    r.material.SetColor("_EmissionColor", col * (1.2f + _hypePulse));
                else if (r.material.HasProperty("_BaseColor"))
                    r.material.SetColor("_BaseColor", col);
            }
        }
    }

    /// <summary>
    /// Procedurally builds both selectable living 2.5D stages in URP 3D:
    /// 0: Global Summit Neon Plaza (skyline, giant jumbotrons, waving flags, cheering crowd, searchlights, chopper)
    /// 1: Orbital Space Station (rotating Earth vista, glowing sci-fi deck, plasma reactors, orbiting rings)
    /// </summary>
    public static class StageBuilder25D
    {
        public static LivingStageAnimator BuildStage(StageKind25D kind, Transform parent = null)
        {
            var root = new GameObject($"Stage25D_{kind}");
            if (parent != null) root.transform.SetParent(parent, false);
            var anim = root.AddComponent<LivingStageAnimator>();

            if (kind == StageKind25D.OEA || kind == StageKind25D.Washington || kind == StageKind25D.Buckingham)
                BuildGlobalSummitPlaza(root.transform, anim);
            else
                BuildOrbitalSpaceStation(root.transform, anim);

            return anim;
        }

        private static void BuildGlobalSummitPlaza(Transform root, LivingStageAnimator anim)
        {
            var matFloor = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.18f, 0.14f, 0.16f), new Color(0.55f, 0.45f, 0.35f), 0.35f);
            var matCarpet = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.62f, 0.10f, 0.14f), new Color(1f, 0.78f, 0.22f), 0.6f);
            var matGold = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.95f, 0.74f, 0.18f), Color.yellow, 1.1f, new Color(0.25f, 0.16f, 0f));
            var matMarble = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.24f, 0.26f, 0.34f), new Color(0.42f, 0.56f, 0.78f), 0.55f);
            var matSky = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.06f, 0.08f, 0.18f), new Color(0.20f, 0.30f, 0.55f), 0.4f);
            var matCrowd = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.08f, 0.10f, 0.16f), new Color(0.32f, 0.68f, 1f), 0.85f);

            // Battle Floor + Red Carpet Runway + Gold Stage Boundary Rails
            MakeCube(root, "FloorBase", new Vector3(0f, -0.5f, 0.5f), new Vector3(28f, 1f, 10f), matFloor);
            MakeCube(root, "RedCarpet", new Vector3(0f, 0.01f, 0f), new Vector3(20f, 0.04f, 2.8f), matCarpet);
            MakeCube(root, "GoldTrimF", new Vector3(0f, 0.03f, -1.42f), new Vector3(20f, 0.05f, 0.14f), matGold);
            MakeCube(root, "GoldTrimB", new Vector3(0f, 0.03f, 1.42f), new Vector3(20f, 0.05f, 0.14f), matGold);

            // Architectural Summit Columns
            for (int i = -3; i <= 3; i++)
            {
                if (i == 0) continue;
                MakeCube(root, $"Column_{i}", new Vector3(i * 3.6f, 3.6f, 5.2f), new Vector3(0.85f, 7.6f, 0.85f), matMarble);
                MakeCube(root, $"ColCap_{i}", new Vector3(i * 3.6f, 7.5f, 5.2f), new Vector3(1.2f, 0.35f, 1.2f), matGold);
            }

            // Giant Animated Jumbotron Screens in background
            for (int i = -1; i <= 1; i++)
            {
                float w = i == 0 ? 6.2f : 3.4f;
                float h = i == 0 ? 3.4f : 2.5f;
                MakeCube(root, $"JumboFrame_{i}", new Vector3(i * 5.2f, 4.1f, 6.4f), new Vector3(w + 0.3f, h + 0.3f, 0.3f), matMarble);
                var screen = MakeCube(root, $"JumboScreen_{i}", new Vector3(i * 5.2f, 4.1f, 6.2f), new Vector3(w, h, 0.1f),
                    ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.10f, 0.45f, 0.85f), Color.cyan, 1.4f, new Color(0.18f, 0.65f, 1.0f)));
                anim.JumbotronRenderers.Add(screen.GetComponent<Renderer>());
            }

            // 6 Waving Summit Flags
            Color[] flagCols = { new Color(0.95f, 0.78f, 0.12f), new Color(0.88f, 0.18f, 0.22f), new Color(0.16f, 0.56f, 0.92f), new Color(0.18f, 0.76f, 0.38f), new Color(0.88f, 0.34f, 0.78f), new Color(0.98f, 0.52f, 0.14f) };
            for (int i = 0; i < 6; i++)
            {
                float fx = -10.5f + i * 4.2f;
                MakeCube(root, $"Pole_{i}", new Vector3(fx, 4.0f, 4.4f), new Vector3(0.08f, 8.0f, 0.08f), matGold);
                var flag = MakeCube(root, $"Flag_{i}", new Vector3(fx + 0.55f, 6.6f, 4.4f), new Vector3(1.1f, 1.8f, 0.06f),
                    ArticulatedFighterBuilder.CreateToonMaterial(flagCols[i], Color.white, 0.8f));
                anim.WavingFlags.Add(flag.transform);
            }

            // Cheering Press & Crowd Silhouettes behind velvet barrier
            for (int i = 0; i < 18; i++)
            {
                float cx = -11.5f + i * 1.35f;
                var person = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.Destroy(person.GetComponent<Collider>());
                person.name = $"Crowd_{i}";
                person.transform.SetParent(root, false);
                person.transform.localPosition = new Vector3(cx, 0.85f, 3.0f + (i % 2) * 0.45f);
                person.transform.localScale = new Vector3(0.46f, 0.78f + (i % 3) * 0.08f, 0.42f);
                person.GetComponent<Renderer>().sharedMaterial = matCrowd;
                anim.CheeringCrowd.Add(person.transform);
            }

            // Distant Neon Skyline & Sweeping Searchlights
            for (int i = 0; i < 14; i++)
            {
                float bx = -18f + i * 2.8f;
                float bh = 7f + (i * 3 % 9);
                MakeCube(root, $"Skyscraper_{i}", new Vector3(bx, bh * 0.5f - 0.5f, 13.5f + (i % 3) * 2.2f), new Vector3(2.2f, bh, 2.2f), matSky);
            }

            var matBeam = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.55f, 0.82f, 1f), Color.cyan, 2.0f, new Color(0.45f, 0.72f, 1f));
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject($"Searchlight_{i}").transform;
                pivot.SetParent(root, false);
                pivot.localPosition = new Vector3(-9f + i * 6f, 0.5f, 10.5f);
                MakeCube(pivot, "Beam", new Vector3(0f, 8f, 0f), new Vector3(0.42f, 16f, 0.12f), matBeam);
                anim.Searchlights.Add(pivot);
            }

            // Drifting Clouds & Patrolling Neon Helicopter
            var matCloud = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.28f, 0.34f, 0.54f), new Color(1f, 0.75f, 0.42f), 0.7f);
            for (int i = 0; i < 4; i++)
            {
                var cl = MakeCube(root, $"Cloud_{i}", new Vector3(-14f + i * 9f, 9.2f + (i % 2) * 1.4f, 12f), new Vector3(4.5f, 0.9f, 1.4f), matCloud);
                anim.DriftingProps.Add(cl.transform);
            }

            var heli = new GameObject("NewsHelicopter").transform;
            heli.SetParent(root, false);
            heli.localPosition = new Vector3(-12f, 7.6f, 9.5f);
            MakeCube(heli, "Body", Vector3.zero, new Vector3(1.6f, 0.65f, 0.65f), matGold);
            MakeCube(heli, "Tail", new Vector3(-1.2f, 0.12f, 0f), new Vector3(1.1f, 0.22f, 0.18f), matMarble);
            MakeCube(heli, "Rotor", new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.06f, 0.22f), matBeam);
            anim.DriftingProps.Add(heli);
        }

        private static void BuildOrbitalSpaceStation(Transform root, LivingStageAnimator anim)
        {
            var matDeck = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.11f, 0.15f, 0.24f), Color.cyan, 0.6f);
            var matGrid = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.08f, 0.72f, 0.96f), Color.cyan, 1.8f, new Color(0.10f, 0.68f, 1.0f));
            var matHull = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.22f, 0.26f, 0.36f), new Color(0.45f, 0.75f, 1f), 0.8f);
            var matEarth = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.12f, 0.44f, 0.88f), new Color(0.35f, 0.88f, 1f), 1.6f, new Color(0.06f, 0.20f, 0.42f));
            var matLand = ArticulatedFighterBuilder.CreateToonMaterial(new Color(0.24f, 0.76f, 0.42f), Color.white, 0.6f);

            // High-Tech Docking Deck + Glowing Cyan Laser Strips
            MakeCube(root, "SpaceDeck", new Vector3(0f, -0.5f, 0.5f), new Vector3(28f, 1f, 10f), matDeck);
            MakeCube(root, "LaserStripF", new Vector3(0f, 0.02f, -1.35f), new Vector3(20f, 0.05f, 0.16f), matGrid);
            MakeCube(root, "LaserStripB", new Vector3(0f, 0.02f, 1.35f), new Vector3(20f, 0.05f, 0.16f), matGrid);

            // Panoramic Orbital Window Struts + Pulsing Plasma Reactors
            for (int i = -2; i <= 2; i++)
            {
                MakeCube(root, $"Strut_{i}", new Vector3(i * 5.2f, 4.5f, 5.2f), new Vector3(0.65f, 9.5f, 0.65f), matHull);
                var reactor = MakeCube(root, $"PlasmaCore_{i}", new Vector3(i * 5.2f, 3.2f, 4.85f), new Vector3(0.28f, 4.2f, 0.16f),
                    ArticulatedFighterBuilder.CreateToonMaterial(Color.cyan, Color.white, 2.0f, new Color(0.15f, 0.82f, 1.0f)));
                anim.JumbotronRenderers.Add(reactor.GetComponent<Renderer>());
            }

            // Massive Rotating Stylized Earth Vista outside the Glass Bay!
            var earth = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(earth.GetComponent<Collider>());
            earth.name = "StylizedEarth";
            earth.transform.SetParent(root, false);
            earth.transform.localPosition = new Vector3(0f, 4.4f, 14.5f);
            earth.transform.localScale = Vector3.one * 8.5f;
            earth.GetComponent<Renderer>().sharedMaterial = matEarth;
            // Stylized geometric continents attached to Earth
            MakeCube(earth.transform, "ContinentA", new Vector3(0.28f, 0.16f, -0.38f), new Vector3(0.32f, 0.28f, 0.12f), matLand);
            MakeCube(earth.transform, "ContinentB", new Vector3(-0.32f, 0.08f, -0.36f), new Vector3(0.28f, 0.34f, 0.12f), matLand);
            anim.RotatingPlanet = earth.transform;

            // Drifting Orbital Drones & Satellites
            for (int i = 0; i < 5; i++)
            {
                var sat = MakeCube(root, $"Satellite_{i}", new Vector3(-15f + i * 7.5f, 7.2f + (i % 2) * 1.6f, 9.5f), new Vector3(1.6f, 0.32f, 0.45f), matGrid);
                anim.DriftingProps.Add(sat.transform);
            }
        }

        private static GameObject MakeCube(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}

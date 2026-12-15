using UnityEngine;
using Fighter.Simulation.Core;

namespace Fighter.Presentation
{
    public class FighterVisualRig : MonoBehaviour
    {
        public SpriteRenderer BodyRenderer;
        public SpriteRenderer ShadowRenderer;
        public SpriteRenderer HitboxOverlay;
        public SpriteRenderer HurtboxOverlay;

        private Sprite[] _donPoses;
        private Sprite[] _tsarPoses;
        private float _afterimageCooldown;
        private const float BaseScale = 0.68f; // Maps 640px (6.4 units) sprite cleanly to ~3.4 world units tall

        public void Initialize(Sprite[] donPoses, Sprite[] tsarPoses, Sprite pixelSprite, int sortingOrder)
        {
            _donPoses = donPoses;
            _tsarPoses = tsarPoses;

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(transform, false);
            BodyRenderer = bodyGo.AddComponent<SpriteRenderer>();
            BodyRenderer.sortingOrder = sortingOrder;

            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
            ShadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
            ShadowRenderer.sprite = BuildShadowSprite(64);
            ShadowRenderer.color = new Color(0f, 0f, 0f, 0.45f);
            ShadowRenderer.sortingOrder = 5;
            shadowGo.transform.localScale = new Vector3(2.4f, 0.55f, 1f);

            HurtboxOverlay = CreateDebugBox("HurtboxDebug", pixelSprite, new Color(0.15f, 0.95f, 0.35f, 0.28f), 40);
            HitboxOverlay = CreateDebugBox("HitboxDebug", pixelSprite, new Color(1.00f, 0.15f, 0.15f, 0.42f), 41);
        }

        private SpriteRenderer CreateDebugBox(string name, Sprite pixel, Color col, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = pixel;
            sr.color = col;
            sr.sortingOrder = order;
            go.SetActive(false);
            return sr;
        }

        public void Sync(in FighterMemberState state, bool factorViralActive, bool showDebugBoxes, FighterVfxPool vfx, bool visible = true)
        {
            gameObject.SetActive(visible);
            if (!visible) return;

            float wx = state.Position.X.ToFloat();
            float wy = state.Position.Y.ToFloat() - 2.35f; // Align feet onto Global Summit red-carpet floor
            transform.position = new Vector3(wx, wy, 0f);

            // Ground shadow stays on floor regardless of jump height
            ShadowRenderer.transform.position = new Vector3(wx, -2.42f, 0f);
            float airFactor = Mathf.Clamp01(1f - state.Position.Y.ToFloat() * 0.12f);
            ShadowRenderer.transform.localScale = new Vector3(2.5f * airFactor, 0.52f * airFactor, 1f);

            Sprite[] poseSet = state.CharacterId == FighterRosterCatalog.IdTheDon ? _donPoses : _tsarPoses;
            int poseIdx = Mathf.Clamp((int)state.VisualPose, 0, poseSet != null ? poseSet.Length - 1 : 0);
            if (poseSet != null && poseSet.Length > 0 && poseSet[poseIdx] != null)
                BodyRenderer.sprite = poseSet[poseIdx];

            // Subtle arcade breathing / attack squash-and-stretch polish
            float breathe = state.ActionState == FighterActionState.Idle
                ? 1f + Mathf.Sin(Time.time * 6.5f) * 0.025f
                : (state.ActionState == FighterActionState.Crouch ? 0.80f : 1f);
            float stretchX = state.ActionState == FighterActionState.Attack ? 1.07f : 1f;
            float signX = state.FacingSign >= 0 ? 1f : -1f;

            BodyRenderer.transform.localScale = new Vector3(signX * BaseScale * stretchX, BaseScale * breathe, 1f);

            // Palette tint + hitflash / Factor Viral crimson-gold glow
            Color baseTint = GameSessionConfig.PaletteTints[state.PaletteIndex % GameSessionConfig.PaletteTints.Length];
            if (state.FlashFrames > 0)
                BodyRenderer.color = Color.Lerp(baseTint, new Color(1f, 0.35f, 0.35f, 1f), 0.75f);
            else if (factorViralActive)
                BodyRenderer.color = Color.Lerp(baseTint, new Color(1f, 0.55f, 0.25f, 1f), 0.35f + 0.15f * Mathf.Sin(Time.time * 18f));
            else
                BodyRenderer.color = baseTint;

            // Spawn classic SFA3/MvC3 blue/gold afterimages during Dash, Hyper, or Factor Viral
            bool trailActive = factorViralActive ||
                               state.ActionState == FighterActionState.DashForward ||
                               state.ActionState == FighterActionState.DashBack ||
                               state.ActiveMoveKind == MoveKind.HyperLv1A ||
                               state.ActiveMoveKind == MoveKind.HyperLv3;
            _afterimageCooldown -= Time.deltaTime;
            if (trailActive && _afterimageCooldown <= 0f && vfx != null)
            {
                _afterimageCooldown = 0.045f;
                Color ghostCol = factorViralActive ? new Color(1f, 0.25f, 0.15f, 0.45f) : new Color(0.2f, 0.65f, 1f, 0.45f);
                vfx.SpawnAfterimage(BodyRenderer.sprite, BodyRenderer.transform.position, BodyRenderer.transform.lossyScale, ghostCol);
            }

            // Training Mode Hitbox/Hurtbox visualizer
            HurtboxOverlay.gameObject.SetActive(showDebugBoxes);
            HitboxOverlay.gameObject.SetActive(false);
            if (showDebugBoxes)
            {
                FxRect hurt = state.GetWorldHurtbox();
                PositionBox(HurtboxOverlay, hurt, -2.35f);

                if (state.ActionState == FighterActionState.Attack || state.ActionState == FighterActionState.AssistActive)
                {
                    ref readonly var spec = ref FighterRosterCatalog.Get(state.CharacterId);
                    if (spec.TryGetMove(state.ActiveMoveKind, out SimMoveSpec move) && move.IsActiveAt(state.StateFrame))
                    {
                        FxRect loc = move.LocalHitbox;
                        FxRect worldHit = state.FacingSign >= 0
                            ? new FxRect(state.Position.X + loc.MinX, state.Position.Y + loc.MinY, state.Position.X + loc.MaxX, state.Position.Y + loc.MaxY)
                            : new FxRect(state.Position.X - loc.MaxX, state.Position.Y + loc.MinY, state.Position.X - loc.MinX, state.Position.Y + loc.MaxY);
                        HitboxOverlay.gameObject.SetActive(true);
                        PositionBox(HitboxOverlay, worldHit, -2.35f);
                    }
                }
            }
        }

        private static void PositionBox(SpriteRenderer sr, in FxRect worldRect, float floorOffset)
        {
            float cx = (worldRect.MinX.ToFloat() + worldRect.MaxX.ToFloat()) * 0.5f;
            float cy = (worldRect.MinY.ToFloat() + worldRect.MaxY.ToFloat()) * 0.5f + floorOffset;
            float w = Mathf.Max(0.05f, worldRect.MaxX.ToFloat() - worldRect.MinX.ToFloat());
            float h = Mathf.Max(0.05f, worldRect.MaxY.ToFloat() - worldRect.MinY.ToFloat());
            sr.transform.position = new Vector3(cx, cy, -0.3f);
            sr.transform.localScale = new Vector3(w, h, 1f);
        }

        private static Sprite BuildShadowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = dx * dx + dy * dy;
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, a * a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }
    }
}

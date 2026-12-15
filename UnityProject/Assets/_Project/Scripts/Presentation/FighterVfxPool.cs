using System.Collections.Generic;
using UnityEngine;

namespace Fighter.Presentation
{
    public class FighterVfxPool : MonoBehaviour
    {
        private struct ActiveBurst
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public float Age;
            public float Lifetime;
            public float StartScale;
            public float EndScale;
            public Color BaseColor;
            public float SpinSpeed;
        }

        private readonly List<ActiveBurst> _bursts = new List<ActiveBurst>(32);
        private Sprite _sparkSprite;
        private Sprite _ringSprite;
        private Sprite _pixelSprite;
        private float _shakeTimer;
        private float _shakeIntensity;
        private Camera _mainCam;
        private Vector3 _baseCamPos;

        public Sprite PixelSprite
        {
            get
            {
                if (_pixelSprite == null) _pixelSprite = BuildSolidSprite();
                return _pixelSprite;
            }
        }

        private void Awake()
        {
            if (_sparkSprite == null) _sparkSprite = BuildProceduralSparkSprite(128);
            if (_ringSprite == null) _ringSprite = BuildProceduralRingSprite(128);
            if (_pixelSprite == null) _pixelSprite = BuildSolidSprite();
        }

        public void BindCamera(Camera cam)
        {
            _mainCam = cam;
            if (cam != null) _baseCamPos = cam.transform.position;
        }

        public void AddScreenShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void SpawnHitspark(Vector3 pos, bool heavy)
        {
            Color col = heavy ? new Color(1f, 0.45f, 0.08f, 1f) : new Color(1f, 0.92f, 0.35f, 1f);
            SpawnSpriteBurst(pos, _sparkSprite, col, heavy ? 0.5f : 0.35f, heavy ? 2.4f : 1.4f, heavy ? 0.22f : 0.14f, 420f);
            SpawnSpriteBurst(pos, _ringSprite, Color.white, 0.25f, heavy ? 2.1f : 1.2f, 0.16f, -180f);
            AddScreenShake(heavy ? 0.28f : 0.10f, heavy ? 0.18f : 0.08f);
        }

        public void SpawnBlockspark(Vector3 pos)
        {
            SpawnSpriteBurst(pos, _ringSprite, new Color(0.25f, 0.78f, 1f, 1f), 0.35f, 1.85f, 0.18f, 90f);
            AddScreenShake(0.08f, 0.07f);
        }

        public void SpawnSuperFlash(Vector3 pos, Color teamColor)
        {
            SpawnSpriteBurst(pos + Vector3.up * 1.4f, _sparkSprite, teamColor, 0.6f, 5.2f, 0.42f, 320f);
            SpawnSpriteBurst(pos + Vector3.up * 1.4f, _ringSprite, Color.white, 0.5f, 6.0f, 0.38f, -240f);
            AddScreenShake(0.35f, 0.32f);
        }

        public void SpawnAfterimage(Sprite sprite, Vector3 pos, Vector3 scale, Color tint)
        {
            if (sprite == null) return;
            var go = new GameObject("VFX_Afterimage");
            go.transform.position = pos + new Vector3(0f, 0f, 0.05f);
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 14;
            sr.color = tint;
            _bursts.Add(new ActiveBurst
            {
                Go = go,
                Sr = sr,
                Age = 0f,
                Lifetime = 0.20f,
                StartScale = scale.y,
                EndScale = scale.y,
                BaseColor = tint,
                SpinSpeed = 0f
            });
        }

        private void SpawnSpriteBurst(Vector3 pos, Sprite sprite, Color color, float startScale, float endScale, float lifetime, float spin)
        {
            var go = new GameObject("VFX_Burst");
            go.transform.position = pos + new Vector3(0f, 0f, -0.2f);
            go.transform.localScale = Vector3.one * startScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 30;
            sr.color = color;

            _bursts.Add(new ActiveBurst
            {
                Go = go,
                Sr = sr,
                Age = 0f,
                Lifetime = lifetime,
                StartScale = startScale,
                EndScale = endScale,
                BaseColor = color,
                SpinSpeed = spin
            });
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _bursts.Count - 1; i >= 0; i--)
            {
                var b = _bursts[i];
                b.Age += dt;
                float t = Mathf.Clamp01(b.Age / b.Lifetime);
                if (b.Go != null)
                {
                    if (!Mathf.Approximately(b.StartScale, b.EndScale))
                    {
                        float s = Mathf.Lerp(b.StartScale, b.EndScale, 1f - (1f - t) * (1f - t));
                        b.Go.transform.localScale = Vector3.one * s;
                    }
                    if (b.SpinSpeed != 0f)
                        b.Go.transform.Rotate(0f, 0f, b.SpinSpeed * dt);
                    var c = b.BaseColor;
                    c.a = b.BaseColor.a * (1f - t);
                    b.Sr.color = c;
                }

                if (t >= 1f)
                {
                    if (b.Go != null) Destroy(b.Go);
                    _bursts.RemoveAt(i);
                }
                else
                {
                    _bursts[i] = b;
                }
            }

            if (_mainCam != null && _shakeTimer > 0f)
            {
                _shakeTimer -= dt;
                Vector2 jitter = Random.insideUnitCircle * _shakeIntensity;
                _mainCam.transform.position = _baseCamPos + new Vector3(jitter.x, jitter.y, 0f);
                if (_shakeTimer <= 0f)
                {
                    _shakeIntensity = 0f;
                    _mainCam.transform.position = _baseCamPos;
                }
            }
        }

        public void UpdateDynamicCamera(Vector3 p1Pos, Vector3 p2Pos, bool superFreeze)
        {
            if (_mainCam == null) return;
            float midX = Mathf.Clamp((p1Pos.x + p2Pos.x) * 0.5f, -3.2f, 3.2f);
            float maxY = Mathf.Max(p1Pos.y, p2Pos.y);
            float targetY = 1.6f + Mathf.Clamp(maxY * 0.35f, 0f, 2.0f);
            float dist = Mathf.Abs(p1Pos.x - p2Pos.x);
            float targetOrtho = superFreeze ? 4.35f : Mathf.Clamp(4.9f + (dist - 5.5f) * 0.14f, 4.7f, 5.75f);

            _baseCamPos = Vector3.Lerp(_baseCamPos, new Vector3(midX, targetY, -10f), Time.deltaTime * 8f);
            if (_shakeTimer <= 0f)
                _mainCam.transform.position = _baseCamPos;

            _mainCam.orthographicSize = Mathf.Lerp(_mainCam.orthographicSize, targetOrtho, Time.deltaTime * 7f);
        }

        private static Sprite BuildSolidSprite()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        private static Sprite BuildProceduralSparkSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float rays = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 4f)), 4f);
                    float intensity = Mathf.Clamp01((1f - r) * (0.45f + 0.9f * rays));
                    if (r < 0.22f) intensity = 1f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, intensity * intensity));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }

        private static Sprite BuildProceduralRingSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.72f) * 9f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, ring));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }
    }
}

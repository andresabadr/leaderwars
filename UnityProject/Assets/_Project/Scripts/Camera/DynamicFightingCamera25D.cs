using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fighter.CameraSystem
{
    /// <summary>
    /// Dynamic 2.5D Fighting Camera + URP Post-Processing Impact Controller.
    /// Tracks midpoint of both point fighters, smoothly zooms in/out for footsies & aerial combos,
    /// clamps to stage boundaries, and fires directional screen-shake + Chromatic Aberration impulses on heavy hits.
    /// </summary>
    public class DynamicFightingCamera25D : MonoBehaviour
    {
        public Camera TargetCamera;
        public Volume PostProcessVolume;

        [Header("Framing & Bounds (Grounded Y=0 Stage Floor Alignment)")]
        public float MinZ = -8.2f;
        public float MaxZ = -12.6f;
        public float BaseY = 1.92f;
        public float StageClampX = 4.6f;

        private Vector3 _smoothPos;
        private float _shakeTime;
        private float _shakeMagnitude;
        private float _chromaticPulse;
        private ChromaticAberration _chromatic;
        private Vignette _vignette;

        private void Awake()
        {
            if (TargetCamera == null) TargetCamera = GetComponent<Camera>();
            if (TargetCamera == null) TargetCamera = Camera.main;
            _smoothPos = transform.position;
            BindVolumeOverrides();
        }

        public void BindVolumeOverrides()
        {
            if (PostProcessVolume == null) PostProcessVolume = FindAnyObjectByType<Volume>();
            if (PostProcessVolume != null && PostProcessVolume.profile != null)
            {
                PostProcessVolume.profile.TryGet(out _chromatic);
                PostProcessVolume.profile.TryGet(out _vignette);
            }
        }

        public void TriggerImpactImpulse(float shakeMag, float shakeDur, float chromaticStrength = 0.45f)
        {
            _shakeMagnitude = Mathf.Max(_shakeMagnitude, shakeMag);
            _shakeTime = Mathf.Max(_shakeTime, shakeDur);
            _chromaticPulse = Mathf.Max(_chromaticPulse, chromaticStrength);
        }

        public void UpdateTracking(Vector3 p1Pos, Vector3 p2Pos, bool superFreeze, int superCasterSign = 1)
        {
            float midX = Mathf.Clamp((p1Pos.x + p2Pos.x) * 0.5f, -StageClampX, StageClampX);
            float dist = Mathf.Abs(p1Pos.x - p2Pos.x);
            float highY = Mathf.Max(p1Pos.y, p2Pos.y);

            float targetZ = superFreeze
                ? MinZ + 1.25f
                : Mathf.Clamp(-7.8f - dist * 0.56f - highY * 0.42f, MaxZ, MinZ);
            float targetY = BaseY + Mathf.Clamp(highY * 0.42f, 0f, 2.8f);

            Vector3 desired = new Vector3(midX, targetY, targetZ);
            _smoothPos = Vector3.Lerp(_smoothPos, desired, Time.unscaledDeltaTime * (superFreeze ? 11f : 7.5f));

            Vector3 finalPos = _smoothPos;
            if (_shakeTime > 0f)
            {
                _shakeTime -= Time.unscaledDeltaTime;
                Vector2 jitter = Random.insideUnitCircle * _shakeMagnitude;
                finalPos += new Vector3(jitter.x, jitter.y, 0f);
                if (_shakeTime <= 0f) _shakeMagnitude = 0f;
            }

            transform.position = finalPos;

            float targetRoll = superFreeze ? (superCasterSign * 3.2f) : 0f;
            Quaternion targetRot = Quaternion.Euler(2.2f, 0f, targetRoll);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.unscaledDeltaTime * 9f);

            // Live URP Post-Processing Chromatic Aberration & Super Vignette pulse
            if (_chromatic != null)
            {
                _chromaticPulse = Mathf.MoveTowards(_chromaticPulse, 0f, Time.unscaledDeltaTime * 2.4f);
                _chromatic.intensity.value = _chromaticPulse;
            }
            if (_vignette != null)
            {
                float targetVig = superFreeze ? 0.44f : 0.24f;
                _vignette.intensity.value = Mathf.Lerp(_vignette.intensity.value, targetVig, Time.unscaledDeltaTime * 10f);
            }
        }
    }
}

using UnityEngine;

namespace Fighter.Core
{
    /// <summary>
    /// High-precision Cubic-Bezier, Hermite, and Spring easing library for fluid 2.5D character
    /// animation interpolation and AAA arcade UI tweening (zero allocations, WebGL/60Hz safe).
    /// </summary>
    public static class CurveTween
    {
        public static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float EaseInExpo(float t)
        {
            t = Mathf.Clamp01(t);
            return t <= 0f ? 0f : Mathf.Pow(2f, 10f * (t - 1f));
        }

        public static float EaseOutExpo(float t)
        {
            t = Mathf.Clamp01(t);
            return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
        }

        public static float EaseOutBack(float t, float overshoot = 1.70158f)
        {
            t = Mathf.Clamp01(t);
            float c3 = overshoot + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + overshoot * x * x;
        }

        public static float EaseOutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = (2f * Mathf.PI) / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        public static float SmoothHermite(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public static float CubicBezier(float t, float p1, float p2)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t;
        }

        public static Vector3 SpringDamp(Vector3 current, Vector3 target, ref Vector3 velocity, float stiffness, float damping, float dt)
        {
            Vector3 force = (target - current) * stiffness;
            velocity = (velocity + force * dt) * Mathf.Clamp01(1f - damping * dt);
            return current + velocity * dt;
        }

        public static float SpringDamp(float current, float target, ref float velocity, float stiffness, float damping, float dt)
        {
            float force = (target - current) * stiffness;
            velocity = (velocity + force * dt) * Mathf.Clamp01(1f - damping * dt);
            return current + velocity * dt;
        }
    }
}

using System;

namespace Fighter.Simulation.Core
{
    /// <summary>
    /// Deterministic Q16.16 fixed-point number (no floating point nondeterminism across Steam/WebGL).
    /// </summary>
    [Serializable]
    public readonly struct Fx32 : IEquatable<Fx32>, IComparable<Fx32>
    {
        public const int Shift = 16;
        public const int OneRaw = 1 << Shift;

        public readonly int Raw;

        public static readonly Fx32 Zero = new Fx32(0);
        public static readonly Fx32 One = new Fx32(OneRaw);

        public Fx32(int raw) => Raw = raw;

        public static Fx32 FromInt(int value) => new Fx32(value << Shift);
        public static Fx32 FromMilli(int thousandths) => new Fx32((int)(((long)thousandths << Shift) / 1000L));
        public float ToFloat() => Raw / (float)OneRaw;
        public int ToIntTrunc() => Raw >> Shift;

        public static Fx32 operator +(Fx32 a, Fx32 b) => new Fx32(a.Raw + b.Raw);
        public static Fx32 operator -(Fx32 a, Fx32 b) => new Fx32(a.Raw - b.Raw);
        public static Fx32 operator -(Fx32 a) => new Fx32(-a.Raw);
        public static Fx32 operator *(Fx32 a, Fx32 b) => new Fx32((int)(((long)a.Raw * b.Raw) >> Shift));
        public static Fx32 operator /(Fx32 a, Fx32 b) => new Fx32((int)(((long)a.Raw << Shift) / b.Raw));

        public static bool operator ==(Fx32 a, Fx32 b) => a.Raw == b.Raw;
        public static bool operator !=(Fx32 a, Fx32 b) => a.Raw != b.Raw;
        public static bool operator <(Fx32 a, Fx32 b) => a.Raw < b.Raw;
        public static bool operator >(Fx32 a, Fx32 b) => a.Raw > b.Raw;
        public static bool operator <=(Fx32 a, Fx32 b) => a.Raw <= b.Raw;
        public static bool operator >=(Fx32 a, Fx32 b) => a.Raw >= b.Raw;

        public static Fx32 Clamp(Fx32 v, Fx32 min, Fx32 max) => v < min ? min : (v > max ? max : v);
        public static Fx32 Abs(Fx32 v) => v.Raw < 0 ? new Fx32(-v.Raw) : v;

        public bool Equals(Fx32 other) => Raw == other.Raw;
        public override bool Equals(object obj) => obj is Fx32 other && Equals(other);
        public override int GetHashCode() => Raw;
        public int CompareTo(Fx32 other) => Raw.CompareTo(other.Raw);
        public override string ToString() => ToFloat().ToString("F3");
    }

    [Serializable]
    public struct FxVec2
    {
        public Fx32 X;
        public Fx32 Y;

        public static readonly FxVec2 Zero = new FxVec2(Fx32.Zero, Fx32.Zero);

        public FxVec2(Fx32 x, Fx32 y)
        {
            X = x;
            Y = y;
        }

        public static FxVec2 operator +(FxVec2 a, FxVec2 b) => new FxVec2(a.X + b.X, a.Y + b.Y);
        public static FxVec2 operator -(FxVec2 a, FxVec2 b) => new FxVec2(a.X - b.X, a.Y - b.Y);
    }

    [Serializable]
    public struct FxRect
    {
        public Fx32 MinX;
        public Fx32 MinY;
        public Fx32 MaxX;
        public Fx32 MaxY;

        public FxRect(Fx32 minX, Fx32 minY, Fx32 maxX, Fx32 maxY)
        {
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
        }

        public bool Overlaps(in FxRect other) =>
            MinX < other.MaxX && MaxX > other.MinX &&
            MinY < other.MaxY && MaxY > other.MinY;
    }
}

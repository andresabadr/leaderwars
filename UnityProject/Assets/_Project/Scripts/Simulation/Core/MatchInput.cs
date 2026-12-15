using System;

namespace Fighter.Simulation.Core
{
    [Flags]
    public enum InputButtons : ushort
    {
        None  = 0,
        Up    = 1 << 0,
        Down  = 1 << 1,
        Left  = 1 << 2,
        Right = 1 << 3,
        L     = 1 << 4, // Light
        M     = 1 << 5, // Medium
        H     = 1 << 6, // Heavy
        S     = 1 << 7, // Special / Launcher
        A1    = 1 << 8, // Assist 1 / Tag Slot 2
        A2    = 1 << 9, // Assist 2 / Tag Slot 3
        Taunt = 1 << 10,
        Roll  = 1 << 11 // Evasive Dodge Roll (KOF / CVS2 style)
    }

    public enum MotionCommand : byte
    {
        None = 0,
        Qcf236 = 1, // Quarter-Circle Forward
        Qcb214 = 2, // Quarter-Circle Back
        Dp623  = 3, // Dragon Punch
        DownDown22 = 4
    }

    [Serializable]
    public struct PlayerFrameInput
    {
        public int Frame;
        public InputButtons Buttons;

        public bool Has(InputButtons flag) => (Buttons & flag) == flag;

        /// <summary>
        /// Converts directional bits into standard numpad notation (1-9) relative to facing direction.
        /// </summary>
        public byte ToNumpad(int facingSign)
        {
            int x = 0;
            if (Has(InputButtons.Right)) x += 1;
            if (Has(InputButtons.Left)) x -= 1;
            x *= facingSign; // +1 = forward, -1 = back

            int y = 0;
            if (Has(InputButtons.Up)) y += 1;
            if (Has(InputButtons.Down)) y += 1;

            // Correction: Down is -1, Up is +1
            y = (Has(InputButtons.Up) ? 1 : 0) - (Has(InputButtons.Down) ? 1 : 0);
            return (byte)((y + 1) * 3 + (x + 2));
        }
    }

    public sealed class InputRingBuffer
    {
        private const int Capacity = 20;
        private readonly byte[] _directions = new byte[Capacity];
        private int _head;
        private int _count;

        public void Push(byte numpadDir)
        {
            _directions[_head] = numpadDir;
            _head = (_head + 1) % Capacity;
            if (_count < Capacity) _count++;
        }

        public byte GetLatest(int framesAgo = 0)
        {
            if (_count == 0 || framesAgo < 0 || framesAgo >= _count) return 5;
            int idx = (_head - 1 - framesAgo + Capacity) % Capacity;
            return _directions[idx];
        }

        /// <summary>
        /// Matches a directional sequence and returns how many frames ago the final element occurred (or -1 if not matched).
        /// Tighter window prevents stale walk-forward inputs from triggering DP over QCF.
        /// </summary>
        public bool MatchSequence(ReadOnlySpan<byte> expected, int windowFrames = 14)
        {
            int searchLen = Math.Min(_count, windowFrames);
            int targetIdx = expected.Length - 1;

            for (int i = 0; i < searchLen && targetIdx >= 0; i++)
            {
                int idx = (_head - 1 - i + Capacity) % Capacity;
                if (_directions[idx] == expected[targetIdx])
                    targetIdx--;
            }

            return targetIdx < 0;
        }

        /// <summary>
        /// Capcom-style DP check (6 -> 2 -> 3): requires ending on down-forward (3) within the last 2 frames
        /// so walking forward into a clean 2 -> 3 -> 6 fireball NEVER gets stolen by DP.
        /// </summary>
        public bool MatchStrictDp(int windowFrames = 10)
        {
            byte latest = GetLatest(0);
            byte prev = GetLatest(1);
            if (latest != 3 && !(latest == 6 && prev == 3 && GetLatest(2) == 2 && GetLatest(3) == 6))
                return false;
            return MatchSequence(new byte[] { 6, 2, 3 }, windowFrames);
        }

        public void CopyFrom(InputRingBuffer other)
        {
            Array.Copy(other._directions, _directions, Capacity);
            _head = other._head;
            _count = other._count;
        }
    }
}

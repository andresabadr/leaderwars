using System;
using Fighter.Simulation.Core;

namespace Fighter.Netcode
{
    /// <summary>
    /// GGPO-style deterministic Rollback Netcode manager for 60 FPS Steam + WebGL Crossplay.
    /// Stores full MatchSnapshot + InputRingBuffer history per frame for bit-exact resimulation.
    /// </summary>
    public sealed class RollbackManager
    {
        public const int MaxRollbackFrames = 16;
        private const int BufferSize = 64;

        private readonly SimulationRunner _sim;
        private readonly IRollbackTransport _transport;
        private readonly int _localPlayerIndex; // 0 = Team1, 1 = Team2
        private readonly int _inputDelayFrames;

        private readonly MatchSnapshot[] _snapshots = new MatchSnapshot[BufferSize];
        private readonly InputRingBuffer[] _histP1 = new InputRingBuffer[BufferSize];
        private readonly InputRingBuffer[] _histP2 = new InputRingBuffer[BufferSize];
        private readonly PlayerFrameInput[] _localInputs = new PlayerFrameInput[BufferSize];
        private readonly PlayerFrameInput[] _remoteInputs = new PlayerFrameInput[BufferSize];
        private readonly int[] _remoteConfirmedFrame = new int[BufferSize];

        public int CurrentFrame { get; private set; }
        public int LastConfirmedRemoteFrame { get; private set; } = -1;
        public int RollbackCount { get; private set; }
        public int MaxRollbackDepthObserved { get; private set; }
        public bool DesyncDetected { get; private set; }

        public RollbackManager(SimulationRunner sim, IRollbackTransport transport, int localPlayerIndex, int inputDelayFrames = 1)
        {
            _sim = sim;
            _transport = transport;
            _localPlayerIndex = localPlayerIndex;
            _inputDelayFrames = Math.Max(0, Math.Min(4, inputDelayFrames));

            for (int i = 0; i < BufferSize; i++)
            {
                _histP1[i] = new InputRingBuffer();
                _histP2[i] = new InputRingBuffer();
                _remoteConfirmedFrame[i] = -1;
            }

            SaveSlot(0);
        }

        private void SaveSlot(int frame)
        {
            int slot = frame % BufferSize;
            _snapshots[slot] = _sim.SaveState();
            _histP1[slot].CopyFrom(_sim.InputHistoryP1);
            _histP2[slot].CopyFrom(_sim.InputHistoryP2);
        }

        private void RestoreSlot(int frame)
        {
            int slot = frame % BufferSize;
            _sim.LoadState(_snapshots[slot]);
            _sim.InputHistoryP1.CopyFrom(_histP1[slot]);
            _sim.InputHistoryP2.CopyFrom(_histP2[slot]);
        }

        public void AdvanceFrame(InputButtons rawLocalButtons)
        {
            // 1. Poll incoming remote packets & detect mispredictions
            int earliestMispredictFrame = -1;
            _transport?.Poll();

            while (_transport != null && _transport.TryReceiveRemoteInput(out PlayerFrameInput remoteIn, out ulong remoteChecksum))
            {
                int f = remoteIn.Frame;
                if (f <= 0 || f > CurrentFrame + MaxRollbackFrames) continue;

                int slot = f % BufferSize;
                bool wasPredicted = f <= CurrentFrame && _remoteConfirmedFrame[slot] != f;
                bool differed = wasPredicted && _remoteInputs[slot].Buttons != remoteIn.Buttons;

                _remoteInputs[slot] = remoteIn;
                _remoteConfirmedFrame[slot] = f;
                if (f > LastConfirmedRemoteFrame) LastConfirmedRemoteFrame = f;

                if (differed && (earliestMispredictFrame == -1 || f < earliestMispredictFrame))
                    earliestMispredictFrame = f;

                if (remoteChecksum != 0 && f <= CurrentFrame && !differed && earliestMispredictFrame == -1)
                {
                    ulong localHash = _snapshots[slot].ComputeChecksum();
                    if (localHash != remoteChecksum)
                        DesyncDetected = true;
                }
            }

            // 2. Rollback & Resimulate if remote input differed from prediction
            if (earliestMispredictFrame > 0 && earliestMispredictFrame <= CurrentFrame)
            {
                int rollbackDepth = CurrentFrame - earliestMispredictFrame + 1;
                if (rollbackDepth <= MaxRollbackFrames)
                {
                    RollbackCount++;
                    if (rollbackDepth > MaxRollbackDepthObserved)
                        MaxRollbackDepthObserved = rollbackDepth;

                    // Re-propagate predictions for unconfirmed frames after the misprediction
                    InputButtons lastKnown = _remoteInputs[earliestMispredictFrame % BufferSize].Buttons;
                    for (int f = earliestMispredictFrame + 1; f <= CurrentFrame; f++)
                    {
                        int s = f % BufferSize;
                        if (_remoteConfirmedFrame[s] == f)
                            lastKnown = _remoteInputs[s].Buttons;
                        else
                            _remoteInputs[s] = new PlayerFrameInput { Frame = f, Buttons = lastKnown };
                    }

                    RestoreSlot(earliestMispredictFrame - 1);

                    for (int f = earliestMispredictFrame; f <= CurrentFrame; f++)
                    {
                        StepSingleDeterministicFrame(f);
                    }
                }
            }

            // 3. Record local input (with configured input delay) and transmit
            int targetFrame = CurrentFrame + 1;
            int delayedFrame = targetFrame + _inputDelayFrames;
            var localInput = new PlayerFrameInput { Frame = delayedFrame, Buttons = rawLocalButtons };
            _localInputs[delayedFrame % BufferSize] = localInput;

            // Predict remote input if not yet confirmed for this exact frame
            int targetSlot = targetFrame % BufferSize;
            if (_remoteConfirmedFrame[targetSlot] != targetFrame)
            {
                int prevSlot = (targetFrame - 1) % BufferSize;
                _remoteInputs[targetSlot] = new PlayerFrameInput
                {
                    Frame = targetFrame,
                    Buttons = targetFrame > 1 ? _remoteInputs[prevSlot].Buttons : InputButtons.None
                };
            }

            // 4. Advance simulation by 1 frame and store full snapshot
            StepSingleDeterministicFrame(targetFrame);
            CurrentFrame = targetFrame;

            ulong checksum = _snapshots[targetSlot].ComputeChecksum();
            _transport?.SendLocalInput(localInput, checksum);
        }

        private void StepSingleDeterministicFrame(int frame)
        {
            int slot = frame % BufferSize;
            PlayerFrameInput p1 = _localPlayerIndex == 0 ? _localInputs[slot] : _remoteInputs[slot];
            PlayerFrameInput p2 = _localPlayerIndex == 0 ? _remoteInputs[slot] : _localInputs[slot];

            _sim.StepFrame(p1, p2);
            SaveSlot(frame);
        }
    }
}

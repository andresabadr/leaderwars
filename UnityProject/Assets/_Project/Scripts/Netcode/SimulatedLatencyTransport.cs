using System.Collections.Generic;
using Fighter.Simulation.Core;

namespace Fighter.Netcode
{
    /// <summary>
    /// Deterministic loopback transport with configurable artificial latency (in frames)
    /// used to test and verify Rollback Netcode offline and in automated CI tests.
    /// </summary>
    public sealed class SimulatedLatencyTransport : IRollbackTransport
    {
        private struct QueuedPacket
        {
            public int DeliverAtTick;
            public PlayerFrameInput Input;
            public ulong Checksum;
        }

        private readonly Queue<QueuedPacket> _inbox = new Queue<QueuedPacket>();
        private SimulatedLatencyTransport _peer;
        private readonly int _oneWayDelayTicks;
        private int _tick;

        public NetConnectionState ConnectionState => NetConnectionState.Connected;
        public int EstimatedPingMs => (_oneWayDelayTicks * 2 * 1000) / SimulationRunner.FixedFps;

        public SimulatedLatencyTransport(int oneWayDelayTicks) => _oneWayDelayTicks = oneWayDelayTicks;

        public static (SimulatedLatencyTransport a, SimulatedLatencyTransport b) CreatePair(int oneWayDelayTicks = 3)
        {
            var a = new SimulatedLatencyTransport(oneWayDelayTicks);
            var b = new SimulatedLatencyTransport(oneWayDelayTicks);
            a._peer = b;
            b._peer = a;
            return (a, b);
        }

        public void SendLocalInput(in PlayerFrameInput input, ulong stateChecksum)
        {
            _peer?._inbox.Enqueue(new QueuedPacket
            {
                DeliverAtTick = _tick + _oneWayDelayTicks,
                Input = input,
                Checksum = stateChecksum
            });
        }

        public bool TryReceiveRemoteInput(out PlayerFrameInput remoteInput, out ulong remoteChecksum)
        {
            if (_inbox.Count > 0 && _inbox.Peek().DeliverAtTick <= _tick)
            {
                var pkt = _inbox.Dequeue();
                remoteInput = pkt.Input;
                remoteChecksum = pkt.Checksum;
                return true;
            }
            remoteInput = default;
            remoteChecksum = 0;
            return false;
        }

        public void Poll() => _tick++;
    }
}

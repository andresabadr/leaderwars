using Fighter.Simulation.Core;

namespace Fighter.Netcode
{
    public enum NetConnectionState : byte
    {
        Disconnected = 0,
        Signaling,
        Connected,
        Desynced
    }

    /// <summary>
    /// Transport-agnostic rollback contract.
    /// Implement over WebRTC DataChannels (WebGL/Crossplay), Steam Networking Sockets, or Photon Quantum.
    /// </summary>
    public interface IRollbackTransport
    {
        NetConnectionState ConnectionState { get; }
        int EstimatedPingMs { get; }
        void SendLocalInput(in PlayerFrameInput input, ulong stateChecksum);
        bool TryReceiveRemoteInput(out PlayerFrameInput remoteInput, out ulong remoteChecksum);
        void Poll();
    }
}

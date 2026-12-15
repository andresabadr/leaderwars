/**
 * Lightweight WebRTC Signaling & Matchmaking Server for Steam <-> WebGL Crossplay.
 * Handles 6-char room codes, SDP offer/answer exchange, ICE candidates, and optional input relay fallback.
 * Run: npm install && npm start (defaults to ws://0.0.0.0:8787)
 */
const WebSocket = require("ws");

const PORT = process.env.PORT || 8787;
const wss = new WebSocket.Server({ port: PORT });

/** @type {Map<string, Set<WebSocket>>} */
const rooms = new Map();

function broadcastPeer(roomCode, sender, payload) {
  const peers = rooms.get(roomCode);
  if (!peers) return;
  const raw = JSON.stringify(payload);
  for (const client of peers) {
    if (client !== sender && client.readyState === WebSocket.OPEN) {
      client.send(raw);
    }
  }
}

wss.on("connection", (ws) => {
  let currentRoom = null;

  ws.on("message", (msg) => {
    let data;
    try {
      data = JSON.parse(msg.toString());
    } catch {
      return;
    }

    if (data.type === "join" && typeof data.room === "string") {
      const code = data.room.trim().toUpperCase().slice(0, 16);
      if (!rooms.has(code)) rooms.set(code, new Set());
      const peers = rooms.get(code);

      if (peers.size >= 2) {
        ws.send(JSON.stringify({ type: "error", reason: "room_full" }));
        return;
      }

      currentRoom = code;
      const playerIndex = peers.size; // 0 = Host/P1, 1 = Guest/P2
      peers.add(ws);

      ws.send(JSON.stringify({ type: "joined", room: code, playerIndex }));
      if (peers.size === 2) {
        broadcastPeer(code, null, { type: "ready", room: code });
        ws.send(JSON.stringify({ type: "ready", room: code }));
      }
      return;
    }

    // Forward WebRTC SDP, ICE candidates, or relay rollback frames between the 2 peers
    if (currentRoom && (data.type === "sdp" || data.type === "ice" || data.type === "input_frame")) {
      broadcastPeer(currentRoom, ws, data);
    }
  });

  ws.on("close", () => {
    if (!currentRoom) return;
    const peers = rooms.get(currentRoom);
    if (peers) {
      peers.delete(ws);
      broadcastPeer(currentRoom, ws, { type: "peer_disconnected" });
      if (peers.size === 0) rooms.delete(currentRoom);
    }
  });
});

console.log(`[ClashOfPowers Signaling] Listening on ws://0.0.0.0:${PORT}`);

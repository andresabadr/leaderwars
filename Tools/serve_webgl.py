"""
Lightweight local HTTP server for Unity 6 WebGL builds (Clash of Powers: 3v3 Hyper Edition).
Serves Builds/WebGL_Browser with proper MIME types and no-cache headers for rapid iteration.
"""

import argparse
import http.server
import socketserver
from pathlib import Path

DEFAULT_DIR = Path(__file__).resolve().parent.parent / "Builds" / "WebGL_Browser"


class UnityWebGLHandler(http.server.SimpleHTTPRequestHandler):
    def end_headers(self):
        path = self.path.split("?", 1)[0].lower()
        if path.endswith(".br"):
            self.send_header("Content-Encoding", "br")
        elif path.endswith(".gz"):
            self.send_header("Content-Encoding", "gzip")
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

    def guess_type(self, path):
        low = path.lower()
        if low.endswith(".wasm") or low.endswith(".wasm.br") or low.endswith(".wasm.gz"):
            return "application/wasm"
        if low.endswith(".js.br") or low.endswith(".js.gz"):
            return "application/javascript"
        if low.endswith(".unityweb"):
            return "application/octet-stream"
        return super().guess_type(path)


class ReusableTCPServer(socketserver.ThreadingTCPServer):
    allow_reuse_address = True


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--port", type=int, default=8088)
    parser.add_argument("--dir", type=Path, default=DEFAULT_DIR)
    args = parser.parse_args()

    def handler(*h_args, **h_kwargs):
        return UnityWebGLHandler(*h_args, directory=str(args.dir), **h_kwargs)

    with ReusableTCPServer(("127.0.0.1", args.port), handler) as httpd:
        print(f"Serving Unity WebGL from {args.dir} at http://127.0.0.1:{args.port}/", flush=True)
        httpd.serve_forever()


if __name__ == "__main__":
    main()

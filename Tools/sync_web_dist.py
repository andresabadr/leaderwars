"""
Syncs the Unity 6 WebGL output (Builds/WebGL_Browser) into the clean repo root `dist/`
folder ready for GitHub + Vercel static deployment, with a responsive 16:9 arcade wrapper.
"""

import shutil
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parent.parent
SRC_DIR = REPO_ROOT / "Builds" / "WebGL_Browser"
DIST_DIR = REPO_ROOT / "dist"

INDEX_HTML = """<!DOCTYPE html>
<html lang="es">
  <head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0, user-scalable=no" />
    <title>Leader World Wars — 3v3 Hyper Edition</title>
    <link rel="shortcut icon" href="TemplateData/favicon.ico" />
    <style>
      * { box-sizing: border-box; margin: 0; padding: 0; }
      html, body {
        width: 100%; height: 100%; overflow: hidden;
        background: radial-gradient(circle at center, #0e172a 0%, #050811 100%);
        color: #f8fafc; font-family: system-ui, -apple-system, Segoe UI, Roboto, sans-serif;
        display: flex; flex-direction: column; align-items: center; justify-content: center;
      }
      #stage-wrap {
        position: relative; width: min(100vw, calc((100vh - 44px) * 16 / 9));
        aspect-ratio: 16 / 9; background: #04060d;
        box-shadow: 0 18px 60px rgba(0, 0, 0, 0.75), 0 0 0 2px rgba(245, 197, 24, 0.35);
        border-radius: 6px; overflow: hidden;
      }
      #unity-canvas { width: 100%; height: 100%; display: block; background: #04060d; }
      #loading-overlay {
        position: absolute; inset: 0; display: flex; flex-direction: column;
        align-items: center; justify-content: center; gap: 14px;
        background: linear-gradient(135deg, #070b18 0%, #101935 100%);
        z-index: 10; transition: opacity 0.35s ease;
      }
      #loading-title {
        font-size: clamp(20px, 3vw, 34px); font-weight: 900; letter-spacing: 0.08em;
        color: #facc15; text-shadow: 0 3px 16px rgba(250, 204, 21, 0.45);
      }
      #loading-sub { font-size: 13px; color: #38bdf8; letter-spacing: 0.14em; }
      #bar-bg {
        width: min(440px, 78%); height: 14px; border-radius: 999px;
        background: rgba(255, 255, 255, 0.12); overflow: hidden;
        border: 1px solid rgba(250, 204, 21, 0.45);
      }
      #bar-fill {
        width: 0%; height: 100%;
        background: linear-gradient(90deg, #ef4444, #facc15, #38bdf8);
        transition: width 0.12s linear;
      }
      #bar-pct { font-size: 13px; font-weight: 700; color: #e2e8f0; }
      #unity-warning {
        position: absolute; top: 8px; left: 50%; transform: translateX(-50%);
        z-index: 20; font-size: 13px; max-width: 90%;
      }
      #footer-bar {
        width: min(100vw, calc((100vh - 44px) * 16 / 9)); height: 40px;
        display: flex; align-items: center; justify-content: space-between;
        padding: 0 10px; font-size: 12px; color: #cbd5e1;
      }
      #footer-bar strong { color: #facc15; }
      #btn-fullscreen {
        background: linear-gradient(135deg, #f59e0b, #dc2626); color: #fff;
        border: none; border-radius: 4px; padding: 5px 12px; font-weight: 800;
        font-size: 12px; cursor: pointer; letter-spacing: 0.05em;
      }
      #btn-fullscreen:hover { filter: brightness(1.12); }
    </style>
  </head>
  <body>
    <div id="stage-wrap">
      <canvas id="unity-canvas" width="1280" height="720" tabindex="-1"></canvas>
      <div id="loading-overlay">
        <div id="loading-title">LEADER WORLD WARS</div>
        <div id="loading-sub">3v3 HYPER EDITION  •  13 WORLD LEADERS  •  HD-2D</div>
        <div id="bar-bg"><div id="bar-fill"></div></div>
        <div id="bar-pct">Cargando motor WebGL... 0%</div>
      </div>
      <div id="unity-warning"></div>
    </div>
    <div id="footer-bar">
      <div><strong>1P:</strong> WASD Mover · U/I/O/J (Z/X/C/V) Ataques · K/L (Q/E) Assist/Tag · Shift Roll · <strong>ESC:</strong> Opciones y Combos</div>
      <button id="btn-fullscreen" type="button">PANTALLA COMPLETA</button>
    </div>

    <script>
      const canvas = document.querySelector("#unity-canvas");
      const stageWrap = document.querySelector("#stage-wrap");
      const loadingOverlay = document.querySelector("#loading-overlay");
      const barFill = document.querySelector("#bar-fill");
      const barPct = document.querySelector("#bar-pct");

      function unityShowBanner(msg, type) {
        const warningBanner = document.querySelector("#unity-warning");
        const div = document.createElement("div");
        div.textContent = msg;
        div.style.padding = "8px 12px";
        div.style.borderRadius = "4px";
        div.style.marginBottom = "4px";
        div.style.background = type === "error" ? "#dc2626" : "#ca8a04";
        warningBanner.appendChild(div);
        if (type !== "error") setTimeout(() => div.remove(), 5000);
      }

      const buildUrl = "Build";
      const config = {
        arguments: [],
        dataUrl: buildUrl + "/__DATA_FILE__",
        frameworkUrl: buildUrl + "/__FRAMEWORK_FILE__",
        codeUrl: buildUrl + "/__WASM_FILE__",
        streamingAssetsUrl: "StreamingAssets",
        companyName: "GlobalClashStudios",
        productName: "LeaderWorldWars",
        productVersion: "1.0",
        showBanner: unityShowBanner,
      };

      const script = document.createElement("script");
      script.src = buildUrl + "/__LOADER_FILE__";
      script.onload = () => {
        createUnityInstance(canvas, config, (progress) => {
          const pct = Math.round(progress * 100);
          barFill.style.width = pct + "%";
          barPct.textContent = "Cargando motor WebGL... " + pct + "%";
        })
          .then((unityInstance) => {
            loadingOverlay.style.opacity = "0";
            setTimeout(() => (loadingOverlay.style.display = "none"), 360);
            document.querySelector("#btn-fullscreen").onclick = () => {
              if (stageWrap.requestFullscreen) stageWrap.requestFullscreen();
              else unityInstance.SetFullscreen(1);
            };
          })
          .catch((err) => {
            barPct.textContent = "Error al iniciar WebGL: " + err;
          });
      };
      document.body.appendChild(script);
    </script>
  </body>
</html>
"""


def main() -> None:
    if not SRC_DIR.exists():
        raise FileNotFoundError(f"Missing Unity WebGL build directory: {SRC_DIR}")

    if DIST_DIR.exists():
        shutil.rmtree(DIST_DIR)
    shutil.copytree(SRC_DIR, DIST_DIR)

    build_dir = DIST_DIR / "Build"
    files = [f.name for f in build_dir.iterdir() if f.is_file()]
    loader = next(n for n in files if n.endswith(".loader.js"))
    data = next(n for n in files if ".data" in n)
    framework = next(n for n in files if ".framework.js" in n)
    wasm = next(n for n in files if ".wasm" in n)

    html = (
        INDEX_HTML
        .replace("__LOADER_FILE__", loader)
        .replace("__DATA_FILE__", data)
        .replace("__FRAMEWORK_FILE__", framework)
        .replace("__WASM_FILE__", wasm)
    )
    (DIST_DIR / "index.html").write_text(html, encoding="utf-8")

    total_mb = sum(f.stat().st_size for f in DIST_DIR.rglob("*") if f.is_file()) / (1024 * 1024)
    print(f"Synced WebGL dist -> {DIST_DIR} ({total_mb:.2f} MB) [{data}, {wasm}, {framework}]")


if __name__ == "__main__":
    main()

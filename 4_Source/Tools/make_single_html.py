#!/usr/bin/env python3
"""Packs the plain Unity WebGL build (Builds/WebGL) into ONE self-contained HTML file.

The result opens with a double-click (no web server), shows the game in a portrait frame on a
computer and full screen on a phone. Not a playable ad: ad files come from Luna.

Usage (from the project folder, after Crowd Cannon's WebGL build):
    python3 Tools/make_single_html.py [build_dir] [out_file]
Defaults: Builds/WebGL -> Builds/MobControl.html

The build must be uncompressed (CrowdTestBuild sets Compression Format = Disabled). The script
gzips the big files itself and the page unpacks them with the browser's DecompressionStream
(Chrome 80+, Safari 16.4+, Firefox 113+).
"""
import base64
import gzip
import pathlib
import sys

build = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else "Builds/WebGL")
out = pathlib.Path(sys.argv[2] if len(sys.argv) > 2 else "Builds/MobControl.html")
b = build / "Build"
name = next(b.glob("*.loader.js")).name[: -len(".loader.js")]

loader = (b / f"{name}.loader.js").read_text(encoding="utf-8")
parts = {
    "framework": (b / f"{name}.framework.js", "application/javascript"),
    "code": (b / f"{name}.wasm", "application/wasm"),
    "data": (b / f"{name}.data", "application/octet-stream"),
}

blobs = []
for key, (path, mime) in parts.items():
    raw = path.read_bytes()
    packed = base64.b64encode(gzip.compress(raw, 9, mtime=0)).decode("ascii")
    blobs.append(f'<script type="application/octet-stream" id="pack-{key}" data-mime="{mime}">{packed}</script>')
    print(f"{path.name}: {len(raw) / 1e6:.1f} MB -> {len(packed) / 1e6:.1f} MB packed")

# "</script" inside the loader would end the inline script early.
loader = loader.replace("</script", "<\\/script")

page = f"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, height=device-height, initial-scale=1, maximum-scale=1, user-scalable=no, viewport-fit=cover">
<title>Mob Control</title>
<style>
  html, body {{ margin: 0; height: 100%; background: #10233a; overflow: hidden; touch-action: none;
    -webkit-user-select: none; user-select: none; -webkit-tap-highlight-color: transparent; }}
  #game {{ display: block; margin: 0 auto; height: 100vh; height: 100dvh;
    width: min(100vw, calc(100vh * 0.5625)); width: min(100vw, calc(100dvh * 0.5625)); background: #000; }}
  #game:focus {{ outline: none; }}
  #loading {{ position: fixed; inset: 0; display: flex; flex-direction: column; align-items: center;
    justify-content: center; gap: 14px; color: #fff; font: 600 18px/1.2 -apple-system, Segoe UI, Roboto, sans-serif; }}
  #bar {{ width: 220px; height: 10px; border-radius: 5px; background: rgba(255,255,255,.2); overflow: hidden; }}
  #fill {{ width: 0; height: 100%; background: #7ed957; transition: width .15s; }}
  #error {{ display: none; max-width: 320px; text-align: center; font-weight: 400; font-size: 15px; }}
</style>
</head>
<body>
<canvas id="game" tabindex="-1"></canvas>
<div id="loading"><div>Loading…</div><div id="bar"><div id="fill"></div></div><div id="error"></div></div>
{chr(10).join(blobs)}
<script>{loader}</script>
<script>
(async function () {{
  const fill = document.getElementById('fill');
  const loading = document.getElementById('loading');
  function fail(msg) {{
    const e = document.getElementById('error');
    e.textContent = msg; e.style.display = 'block';
  }}
  if (typeof DecompressionStream === 'undefined') {{
    fail('This browser is too old to open this file. Please use a recent Chrome, Safari, Edge or Firefox.');
    return;
  }}
  async function unpack(key) {{
    const el = document.getElementById('pack-' + key);
    const bin = atob(el.textContent);
    const bytes = new Uint8Array(bin.length);
    for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
    el.textContent = '';
    const stream = new Blob([bytes]).stream().pipeThrough(new DecompressionStream('gzip'));
    const blob = await new Response(stream).blob();
    return URL.createObjectURL(new Blob([blob], {{ type: el.dataset.mime }}));
  }}
  try {{
    fill.style.width = '5%';
    const frameworkUrl = await unpack('framework'); fill.style.width = '10%';
    const codeUrl = await unpack('code');           fill.style.width = '25%';
    const dataUrl = await unpack('data');           fill.style.width = '35%';
    const canvas = document.getElementById('game');
    const instance = await createUnityInstance(canvas, {{
      dataUrl, frameworkUrl, codeUrl,
      companyName: 'DefaultCompany', productName: 'Mob Control', productVersion: '1.0',
      devicePixelRatio: Math.min(window.devicePixelRatio || 1, 2),
      showBanner: function (msg, type) {{ if (type === 'error') fail(msg); }},
    }}, function (p) {{ fill.style.width = (35 + 65 * p) + '%'; }});
    loading.style.display = 'none';
    canvas.focus();
  }} catch (err) {{
    fail('Could not start the game: ' + err);
  }}
}})();
</script>
</body>
</html>
"""
out.parent.mkdir(parents=True, exist_ok=True)
out.write_text(page, encoding="utf-8")
print(f"Wrote {out} ({out.stat().st_size / 1e6:.1f} MB)")

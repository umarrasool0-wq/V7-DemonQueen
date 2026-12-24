#!/usr/bin/env python3
"""Make the 9 ad-network files of each creative from Luna's Unity Ads export.

Luna's free plan exports Unity Ads only. The game inside every network file is the same; only the
small "network adapter" at the end of the page differs (how the ad starts, how the store opens,
how the end is reported). This script takes the Unity Ads HTML, removes its adapter and Luna's
debug-only helpers, and writes one file per network with that network's own adapter.

Usage (from the project folder):
    python3 Tools/make_network_exports.py <unityads.html> <out_folder> <base_name>
    python3 Tools/make_network_exports.py --all Deliverables/3_Exports/V1

With --all, every *_unityads.html under the folder is converted next to itself.

Output per creative (<base> is e.g. V1_R2_win_or_fail):
    <base>_unityads.html    single HTML, MRAID 3.0, mraid.open      (Luna's own file, unchanged)
    <base>_applovin.html    single HTML, MRAID 2.0, mraid.open
    <base>_ironsource.html  single HTML, MRAID 2.0 (mraid.js tag), mraid.open
    <base>_moloco.html      single HTML, MRAID 2.0, mraid.open
    <base>_snapchat.html    single HTML, MRAID 2.0, mraid.open
    <base>_meta.html        single HTML, FbPlayableAd.onCTAClick(), no MRAID (Meta cap: 2 MB)
    <base>_google.zip       index.html, ad.orientation tag, exitapi.js, ExitApi.exit(), no localStorage
    <base>_tiktok.zip       index.html + config.json, TikTok Playable SDK, window.openAppStore()
    <base>_mintegral.zip    <base>_mintegral/<base>_mintegral.html, gameReady/gameStart/gameEnd/gameClose, window.install()
"""
import io
import json
import os
import re
import sys
import zipfile

LIMIT = 5 * 1024 * 1024
META_LIMIT = 2 * 1024 * 1024

GOOGLE_EXITAPI = "https://tpc.googlesyndication.com/pagead/gadgets/html5/api/exitapi.js"
TIKTOK_SDK = "https://sf16-muse-va.ibytedtos.com/obj/union-fe-nc-i18n/Playable/sdk/Playable-sdk.js"

# Luna's debug-only helpers: they only run with ?debug / ?startup / ?spector, but they hold outside
# URLs (console.re, jsdelivr, github) and localStorage, which some networks' validators reject.
DEBUG_MARKERS = ["insertYourRemoteDebuggingTokenHere", "spectorjs", "Luna.LogDebugInfo",
                 'indexOf("startup")']
# Unity Ads' adapter scripts.
MRAID_START_MARKER = "mraid.isViewable()"
INSTALL_MARKER = "Luna.Unity.Playable.InstallFullGame=function"
MRAID_ADDATA_MARKERS = ["pi.injectAdData=function", "pi.originalLogEvent=window.pi.logEvent"]

MRAID_START = None  # filled from the source file (Luna's own MRAID start/pause/mute script)

INSTALL_MRAID = ('<script>window.addEventListener("luna:build",(function(){Bridge.ready((function(){'
                 'Luna.Unity.Playable.InstallFullGame=function(n,i){window.pi.logCta(),'
                 'n=n||window.$environment.packageConfig.iosLink,i=i||window.$environment.packageConfig.androidLink;'
                 'const o=/iphone|ipad|ipod|macintosh/i.test(window.navigator.userAgent.toLowerCase())?n:i;'
                 '"undefined"!=typeof mraid?mraid.open(o):(console.warn("Mraid is not defined"),window.open(o,"_blank"))}}))}))'
                 '</script>')


def non_mraid_adapter(open_js, end_js="", ready_js="", extra=""):
    """Starts at once (no MRAID), opens the store with open_js, reports the end with end_js."""
    return ('<script>!function(){'
            'function storeUrl(){var c=window.$environment.packageConfig;'
            'return /iphone|ipad|ipod|macintosh/i.test(navigator.userAgent.toLowerCase())?c.iosLink:c.androidLink}'
            'window.addEventListener("luna:build",function(){'
            'window.pi&&window.pi.logLoaded&&window.pi.logLoaded();'
            'Bridge.ready(function(){'
            'Luna.Unity.Playable.InstallFullGame=function(){try{window.pi&&window.pi.logCta()}catch(e){}'
            + open_js + '};'
            'var g=Luna.Unity.LifeCycle.GameEnded;'
            'Luna.Unity.LifeCycle.GameEnded=function(){try{g&&g.apply(this,arguments)}catch(e){}' + end_js + '}'
            '});'
            'window.dispatchEvent(new Event("luna:start"))});'
            'window.addEventListener("luna:started",function(){' + ready_js + '});'
            + extra +
            '}()</script>')


ADAPTERS = {
    "meta": non_mraid_adapter(
        'if(typeof FbPlayableAd!=="undefined"){FbPlayableAd.onCTAClick()}else{window.open(storeUrl(),"_blank")}'),
    "google": non_mraid_adapter(
        'if(typeof ExitApi!=="undefined"){ExitApi.exit()}else{window.open(storeUrl(),"_blank")}'),
    "tiktok": non_mraid_adapter(
        'if(typeof window.openAppStore==="function"){window.openAppStore()}else{window.open(storeUrl(),"_blank")}'),
    "mintegral": non_mraid_adapter(
        'if(typeof window.install==="function"){window.install()}else{window.open(storeUrl(),"_blank")}',
        end_js='window.gameEnd&&window.gameEnd();',
        ready_js='window.gameReady&&window.gameReady();',
        extra=('window.gameStart=function(){window.dispatchEvent(new Event("luna:start"));'
               'window.dispatchEvent(new Event("luna:unsafe:resume"))};'
               'window.gameClose=function(){window.dispatchEvent(new Event("luna:unsafe:pause"))};')),
}
MRAID_NETWORKS = ["applovin", "ironsource", "moloco", "snapchat"]


def split_scripts(html):
    return [(m.start(), m.end()) for m in re.finditer(r"<script[^>]*>.*?</script>", html, re.S)]


def strip(html, keep_mraid):
    """Removes Luna's debug helpers and Unity Ads' adapter. Returns (html, mraid_start_script)."""
    out, last, mraid_start = [], 0, None
    for a, b in split_scripts(html):
        body = html[a:b]
        if b - a < 30000:  # the game/asset scripts are big; adapters and helpers are small
            drop = any(k in body for k in DEBUG_MARKERS) or INSTALL_MARKER in body or "window.uads" in body
            if MRAID_START_MARKER in body:
                mraid_start, drop = body, True
            if not keep_mraid and any(k in body for k in MRAID_ADDATA_MARKERS):
                drop = True
            if drop:
                out.append(html[last:a])
                last = b
                continue
    out.append(html[last:])
    html = "".join(out)
    # Luna's export ends with stray closing tags; networks' validators want one clean </body></html>.
    i = html.rfind("</body>")
    html = html[:i] + "</body></html>"
    if not html.lstrip().lower().startswith("<!doctype html>"):
        html = "<!DOCTYPE html>" + html
    return html, mraid_start


def add_head(html, tags):
    i = html.find("</head>")
    return html[:i] + tags + html[i:]


def add_body_end(html, tags):
    i = html.rfind("</body>")
    return html[:i] + tags + html[i:]


def add_body_start(html, tags):
    m = re.search(r"<body[^>]*>", html)
    return html[:m.end()] + tags + html[m.end():]


def build(src_html, network):
    keep_mraid = network in MRAID_NETWORKS
    html, mraid_start = strip(src_html, keep_mraid)
    if keep_mraid:
        if mraid_start is None:
            raise SystemExit("no MRAID start script found in the Unity Ads file")
        html = add_body_end(html, mraid_start + INSTALL_MRAID)
        if network == "ironsource":
            html = add_head(html, '<script src="mraid.js"></script>')
    else:
        html = add_body_end(html, ADAPTERS[network])
        if network == "google":
            html = add_head(html, '<meta name="ad.orientation" content="portrait,landscape">'
                                  '<script type="text/javascript" src="' + GOOGLE_EXITAPI + '"></script>')
            html = html.replace("playerPrefs:!0", "playerPrefs:!1")  # Google: no localStorage
        if network == "tiktok":
            html = add_body_start(html, '<script src="' + TIKTOK_SDK + '"></script>')
    if "mraid" in html.lower() and not keep_mraid:
        # Only harmless guarded references may stay (inside Luna's runtime); no mraid.js and no mraid calls.
        assert "mraid.open" not in html and 'src="mraid.js"' not in html
    return html


def zip_bytes(files):
    buf = io.BytesIO()
    with zipfile.ZipFile(buf, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for name, data in files:
            z.writestr(name, data)
    return buf.getvalue()


def convert(src, out_dir, base):
    with open(src, encoding="utf-8") as f:
        src_html = f.read()
    os.makedirs(out_dir, exist_ok=True)
    report = []

    def write(name, data, limit=LIMIT):
        path = os.path.join(out_dir, name)
        with open(path, "wb") as f:
            f.write(data)
        report.append((name, len(data), len(data) <= limit))

    if os.path.abspath(src) != os.path.abspath(os.path.join(out_dir, base + "_unityads.html")):
        write(base + "_unityads.html", src_html.encode("utf-8"))
    else:
        report.append((base + "_unityads.html", len(src_html.encode("utf-8")), True))
    for net in MRAID_NETWORKS:
        write(base + "_" + net + ".html", build(src_html, net).encode("utf-8"))
    write(base + "_meta.html", build(src_html, "meta").encode("utf-8"), META_LIMIT)
    write(base + "_google.zip", zip_bytes([("index.html", build(src_html, "google"))]))
    write(base + "_tiktok.zip", zip_bytes([
        ("index.html", build(src_html, "tiktok")),
        ("config.json", json.dumps({"playable_orientation": 0, "playable_languages": ["en"]}))]))
    # Mintegral: the zip, the folder inside it and the HTML share one name (letters, digits, _).
    mname = re.sub(r"[^A-Za-z0-9_]", "_", base + "_mintegral")
    write(mname + ".zip", zip_bytes([(mname + "/" + mname + ".html", build(src_html, "mintegral"))]))
    return report


def main(argv):
    if len(argv) >= 2 and argv[0] == "--all":
        root = argv[1]
        ok = True
        for d, _, files in sorted(os.walk(root)):
            for fn in sorted(files):
                if fn.endswith("_unityads.html"):
                    base = fn[: -len("_unityads.html")]
                    for name, size, fits in convert(os.path.join(d, fn), d, base):
                        ok &= fits
                        print("%-48s %7.2f MB %s" % (name, size / 1048576.0, "ok" if fits else "TOO BIG"))
        return 0 if ok else 1
    if len(argv) != 3:
        print(__doc__)
        return 2
    for name, size, fits in convert(argv[0], argv[1], argv[2]):
        print("%-48s %7.2f MB %s" % (name, size / 1048576.0, "ok" if fits else "TOO BIG"))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))

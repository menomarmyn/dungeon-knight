"""Builds StorePage.pdf from listing.md.
Run from Docs/Store:  python src/build.py
Reads listing.md, checks the Google Play limits, writes src/store_page.html and prints it to PDF
with headless Edge. Screenshots are taken from screenshots/01.png ... 06.png if they exist."""
import html, os, re, subprocess

HERE = os.path.dirname(os.path.abspath(__file__))
STORE = os.path.dirname(HERE)
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"

md = open(os.path.join(STORE, "listing.md"), encoding="utf-8").read()
fields = dict(re.findall(r"^\| ([^|]+?) \| ([^|]+?) \| [^|]+ \|$", md, re.M))
desc = md.split("## Full description")[1].split("\n", 1)[1].split("## Screenshots")[0].strip()
shots = re.findall(r"^\d\. (.+)$", md.split("## Screenshots")[1], re.M)

name, short = fields["App name"], fields["Short description"]
limits = [("App name", name, 30), ("Short description", short, 80), ("Full description", desc, 4000)]
for label, text, lim in limits:
    print(f"{label}: {len(text)} / {lim}")
    assert len(text) <= lim, f"{label} is too long"

def esc(s): return html.escape(s)
rows = "".join(f"<tr><th>{esc(k)}</th><td>{'<span class=todo>' + esc(v) + '</span>' if v.startswith('TODO') else esc(v)}</td></tr>"
               for k, v in fields.items() if k not in ("Field",))
def para(p):
    if p.startswith("•"): return f"<p class=b>{esc(p)}</p>"
    if p.isupper(): return f"<p><b>{esc(p)}</b></p>"   # section titles like WHAT YOU DO
    return f"<p>{esc(p)}</p>"
desc_html = "".join(para(p) for p in desc.split("\n") if p.strip())
shot_html = ""
for i, cap in enumerate(shots, 1):
    f = f"screenshots/{i:02d}.png"
    inner = f'<img src="../{f}">' if os.path.exists(os.path.join(STORE, f)) else '<div class=ph>phone screenshot<br>1920 × 1080</div>'
    shot_html += f"<figure>{inner}<figcaption>{i}. {esc(cap)}</figcaption></figure>"

page = f"""<!DOCTYPE html><html><head><meta charset="utf-8"><title>Store page</title><style>
@font-face {{ font-family: P2P; src: url("../../../Assets/Midterm/Fonts/PressStart2P.ttf"); }}
@page {{ size: A4; margin: 14mm; }}
body {{ font-family: "Segoe UI", Arial, sans-serif; color: #1d1a2b; font-size: 10.5pt; margin: 0; }}
h1 {{ font-family: P2P; font-size: 15pt; margin: 0 0 4px; }}
h2 {{ font-size: 12pt; border-bottom: 2px solid #fee761; padding-bottom: 3px; margin: 18px 0 8px; }}
.sub {{ color: #666; margin-bottom: 12px; }}
.head {{ display: flex; gap: 16px; align-items: center; }}
.head img {{ width: 96px; height: 96px; border-radius: 20px; image-rendering: pixelated; }}
.banner {{ width: 100%; image-rendering: pixelated; border-radius: 6px; }}
table {{ border-collapse: collapse; width: 100%; }}
th, td {{ text-align: left; padding: 4px 8px; border-bottom: 1px solid #e4e2ec; vertical-align: top; }}
th {{ width: 32%; color: #555; font-weight: 600; }}
.todo {{ background: #fff3b0; padding: 0 4px; }}
.desc p {{ margin: 0 0 5px; }} .desc p.b {{ margin-left: 10px; }}
.count {{ color: #666; font-size: 9pt; }}
.shots {{ display: grid; grid-template-columns: 1fr 1fr; gap: 10px; }}
figure {{ margin: 0; }} figure img, .ph {{ width: 100%; aspect-ratio: 16/9; border-radius: 6px; object-fit: cover; }}
.ph {{ background: #ecebf2; border: 2px dashed #b9b6c9; display: flex; align-items: center; justify-content: center;
       text-align: center; color: #888; box-sizing: border-box; }}
figcaption {{ font-size: 9pt; color: #444; margin-top: 3px; }}
.break {{ page-break-before: always; }}
</style></head><body>
<div class=head><img src="../icon_512.png"><div>
<h1>{esc(name)}</h1><div>Chivaiba Studio · {esc(fields['Category'])}</div>
<div class=sub>Google Play store listing — draft</div></div></div>
<h2>Feature graphic (1024 × 500)</h2><img class=banner src="../feature_1024x500.png">
<h2>Store details</h2><table>{rows}</table>
<h2>Text limits</h2><table>{''.join(f'<tr><th>{l}</th><td>{len(t)} / {m}</td></tr>' for l, t, m in limits)}</table>
<h2>Full description</h2><div class=desc>{desc_html}</div>
<h2>Graphics</h2><table>
<tr><th>App icon</th><td>icon_512.png — 512 × 512 PNG (from the game's AppIcon, pixel-scaled ×2)</td></tr>
<tr><th>Feature graphic</th><td>feature_1024x500.png — 1024 × 500 PNG, made from the game sprites (src/art.html)</td></tr></table>
<h2 class=break>Phone screenshots (landscape)</h2><div class=shots>{shot_html}</div>
</body></html>"""
out_html = os.path.join(HERE, "store_page.html")
open(out_html, "w", encoding="utf-8").write(page)
pdf = os.path.join(STORE, "StorePage.pdf")
subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--allow-file-access-from-files",
                "--no-pdf-header-footer", "--virtual-time-budget=4000",
                f"--print-to-pdf={pdf}", "file:///" + out_html.replace("\\", "/")],
               stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
print("wrote", pdf)

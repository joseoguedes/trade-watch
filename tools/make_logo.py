"""Draws the Tradewatch logo (a small blue pocket watch tilted to the right, green hands, black
background) and writes every icon both apps use, from this one drawing:

  Tradewatch.Mobile/Resources/AppIcon/appicon.svg    Android icon background (black)
  Tradewatch.Mobile/Resources/AppIcon/appiconfg.svg  Android icon foreground (the watch)
  Tradewatch.Mobile/Resources/Splash/splash.svg      the watch shown while the app starts
  docs/logo.svg, docs/logo.png                       the full logo (README, website)
  Tradewatch/app.ico                                 Windows exe/installer icon, 16-256 px

Usage (from the repo root):  python tools/make_logo.py
Needs Pillow and Google Chrome (used headless to turn the SVG into pixels).
"""
import io
import os
import subprocess
import tempfile

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"

BLUE, BLUE_DARK, BLUE_LIGHT = "#2F80ED", "#1B4F9C", "#8FBFFF"
GREEN, BLACK = "#0aff9d", "#000000"
TILT = 18  # degrees clockwise


def watch(scale=1.0):
    """The pocket watch on a 512 x 512 canvas, centred, tilted right. scale shrinks it about the centre."""
    cx, cy = 256, 290  # face centre (the bow and crown sit above it)
    ticks = "".join(
        f'<rect x="{cx - 4}" y="{cy - 112 if h % 3 == 0 else cy - 106}" width="8" height="{26 if h % 3 == 0 else 14}" '
        f'rx="4" fill="{BLUE_LIGHT}" transform="rotate({h * 30} {cx} {cy})"/>'
        for h in range(12))
    chain = "".join(
        f'<ellipse cx="{x}" cy="{y}" rx="13" ry="8" fill="none" stroke="{BLUE_DARK}" stroke-width="7" '
        f'transform="rotate({r} {x} {y})"/>'
        for x, y, r in ((214, 52, -20), (184, 66, -35), (160, 88, -55), (146, 116, -70)))
    return f'''<g transform="translate(256 256) scale({scale}) translate(-256 -256) rotate({TILT} 256 256)">
  <!-- chain, bow and crown -->
  {chain}
  <circle cx="{cx}" cy="70" r="30" fill="none" stroke="{BLUE}" stroke-width="14"/>
  <rect x="{cx - 14}" y="96" width="28" height="30" fill="{BLUE_DARK}"/>
  <rect x="{cx - 26}" y="112" width="52" height="30" rx="8" fill="{BLUE}"/>
  <!-- case, bezel and face -->
  <circle cx="{cx}" cy="{cy}" r="152" fill="{BLUE}"/>
  <circle cx="{cx}" cy="{cy}" r="138" fill="none" stroke="{BLUE_DARK}" stroke-width="6"/>
  <circle cx="{cx}" cy="{cy}" r="126" fill="{BLACK}"/>
  {ticks}
  <!-- hands: about ten past ten -->
  <line x1="{cx}" y1="{cy}" x2="{cx}" y2="{cy - 70}" stroke="{GREEN}" stroke-width="18" stroke-linecap="round"
        transform="rotate(-60 {cx} {cy})"/>
  <line x1="{cx}" y1="{cy}" x2="{cx}" y2="{cy - 98}" stroke="{GREEN}" stroke-width="12" stroke-linecap="round"
        transform="rotate(60 {cx} {cy})"/>
  <circle cx="{cx}" cy="{cy}" r="16" fill="{GREEN}"/>
</g>'''


def svg(body, background=True, rounded=True):
    bg = f'<rect width="512" height="512" rx="{96 if rounded else 0}" fill="{BLACK}"/>' if background else ""
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="512" height="512" viewBox="0 0 512 512">{bg}{body}</svg>\n'


def render(svg_text, size):
    """SVG -> PIL image with transparency, via headless Chrome."""
    with tempfile.TemporaryDirectory() as tmp:
        src, out = os.path.join(tmp, "logo.html"), os.path.join(tmp, "logo.png")
        with open(src, "w", encoding="utf-8") as f:
            f.write('<html><body style="margin:0;background:transparent">'
                    + svg_text.replace('width="512" height="512"', f'width="{size}" height="{size}"', 1)
                    + "</body></html>")
        subprocess.run([CHROME, "--headless", "--disable-gpu", "--hide-scrollbars",
                        "--default-background-color=00000000", f"--window-size={size},{size}",
                        f"--screenshot={out}", "file:///" + src.replace("\\", "/")],
                       check=True, capture_output=True)
        return Image.open(out).convert("RGBA").copy()


def write(rel, text):
    path = os.path.join(ROOT, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    print("wrote", rel)


def main():
    full = svg(watch(0.92))
    write("docs/logo.svg", full)
    # Android masks the icon to a circle/squircle and only the middle ~66% is always visible,
    # so the foreground watch is drawn smaller; the background layer is plain black.
    write("Tradewatch.Mobile/Resources/AppIcon/appicon.svg", svg("", rounded=False))
    write("Tradewatch.Mobile/Resources/AppIcon/appiconfg.svg", svg(watch(0.62), background=False))
    write("Tradewatch.Mobile/Resources/Splash/splash.svg", svg(watch(0.92), background=False))

    big = render(full, 512)
    big.save(os.path.join(ROOT, "docs", "logo.png"))
    print("wrote docs/logo.png")
    big.resize((256, 256), Image.LANCZOS).save(
        os.path.join(ROOT, "Tradewatch", "app.ico"), sizes=[(s, s) for s in (16, 24, 32, 48, 64, 128, 256)])
    print("wrote Tradewatch/app.ico")


if __name__ == "__main__":
    main()

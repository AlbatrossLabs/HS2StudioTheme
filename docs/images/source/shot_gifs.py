# Renders the README GIFs from anim.html: each scene is stepped frame by frame (setT), shot at 2x,
# and encoded with ffmpeg at 1x size. Usage: python shot_gifs.py [out_dir] [fps]
import pathlib, subprocess, sys, tempfile
from playwright.sync_api import sync_playwright
here = pathlib.Path(__file__).parent.resolve()
out = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else here.parent
fps = int(sys.argv[2]) if len(sys.argv) > 2 else 15
scenes = {'picker': 'gif-picker.gif', 'workspace': 'gif-workspace.gif', 'toolbar': 'gif-toolbar.gif', 'cameras': 'gif-cameras.gif'}
only = sys.argv[3].split(',') if len(sys.argv) > 3 else list(scenes)
with sync_playwright() as p:
    chrome = pathlib.Path('/usr/bin/google-chrome')
    b = p.chromium.launch(executable_path=str(chrome)) if chrome.exists() else p.chromium.launch()
    for name in only:
        file = scenes[name]
        pg = b.new_page(viewport={'width': 900, 'height': 520}, device_scale_factor=2)
        pg.goto(f'file://{here}/anim.html?scene={name}')
        pg.wait_for_timeout(700)
        length = pg.evaluate('window.LEN')
        w, h = pg.evaluate('window.SIZE')
        with tempfile.TemporaryDirectory() as tmp:
            n = int(round(length * fps))
            for i in range(n):
                pg.evaluate(f'window.setT({i / fps})')
                pg.screenshot(path=f'{tmp}/f{i:04d}.png', clip={'x': 0, 'y': 0, 'width': w, 'height': h})
            vf = (f'scale={w}:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=160:stats_mode=diff[p];'
                  '[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle')
            subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', str(fps), '-i', f'{tmp}/f%04d.png',
                            '-vf', vf, '-loop', '0', str(out / file)], check=True)
        print(name, n, 'frames')
    b.close()

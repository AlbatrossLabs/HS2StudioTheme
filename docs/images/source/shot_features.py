# Renders the four itch feature images (1280 x 720, at 2x) from features.html into docs/images.
import pathlib, sys
from playwright.sync_api import sync_playwright
here = pathlib.Path(__file__).parent.resolve()
out = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else here.parent
shots = {'menu': 'feature-menus.png', 'workspace': 'feature-workspace.png', 'cameras': 'feature-cameras.png', 'buttons': 'feature-buttons.png'}
with sync_playwright() as p:
    chrome = pathlib.Path('/usr/bin/google-chrome')
    b = p.chromium.launch(executable_path=str(chrome)) if chrome.exists() else p.chromium.launch()
    for name, file in shots.items():
        pg = b.new_page(viewport={'width': 1280, 'height': 720}, device_scale_factor=2)
        pg.goto(f'file://{here}/features.html?shot={name}')
        pg.wait_for_timeout(600)
        pg.locator('.stage').screenshot(path=str(out / file))
    b.close()

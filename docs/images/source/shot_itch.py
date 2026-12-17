import pathlib, sys
from playwright.sync_api import sync_playwright
here = pathlib.Path(__file__).parent.resolve()
out = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else here.parent
sizes = {'cover': (630, 500, 'itch-cover.png'), 'itchbanner': (1200, 300, 'itch-banner.png')}
with sync_playwright() as p:
    chrome = pathlib.Path('/usr/bin/google-chrome')
    b = p.chromium.launch(executable_path=str(chrome)) if chrome.exists() else p.chromium.launch()
    for name, (w, h, file) in sizes.items():
        pg = b.new_page(viewport={'width': w, 'height': h}, device_scale_factor=2)
        pg.goto(f'file://{here}/banner.html?layout={name}')
        pg.wait_for_timeout(600)
        pg.locator('.stage').screenshot(path=str(out / file))
    b.close()

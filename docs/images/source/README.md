# Banner source

- `banner.html` lays out three images: `?layout=banner` (1600 x 400, the README banner), `?layout=social` (1280 x 640, GitHub's social preview) and `?layout=social32` (1200 x 800, a 3:2 post for Discord, itch and the like).
- `bunny-theme.png` is the character cut out of a Camera Sweep render (`render.jpg`). The glass panels and the right-click menu are drawn in HTML, using the labels the plugin really shows.
- `shot.py` renders them at 2x into `docs/images` (needs Python with Playwright and Chrome). Resize `social-preview.png` to 1280 x 640 afterwards, since GitHub takes up to 1 MB.
- `shot_itch.py` renders the itch.io images from the same file at 2x: `?layout=cover` (630 x 500, the itch cover) and `?layout=itchbanner` (1200 x 300, the page banner).
- `features.html` draws four 1280 x 720 feature images (`?shot=menu | workspace | cameras | buttons`); `shot_features.py` renders them at 2x as `feature-*.png`.
- `anim.html` animates four README clips (`?scene=picker | workspace | toolbar | cameras`); `shot_gifs.py` steps through them frame by frame and encodes `gif-*.gif` with ffmpeg.

#!/usr/bin/env python3
"""HCG Mail wordmark: the supplied artwork, cropped to its visible extent, for the app (reproducible; Pillow, numpy).

  python3 make-wordmark.py        (run from this folder)

Input:  hcg-mail-wordmark-source.webp   the official wordmark as supplied (2000 x 667, RGBA: letters nearly opaque,
                                        the blue light as partial transparency). Never edited.
Output: hcg-mail-wordmark.png           master: the source cropped to every pixel with alpha > 2 plus a 12 px margin.
                                        Pixels and transparency are the source's own; nothing is scaled or recoloured.
        ../../src/HCG.Mail.Presentation/Assets/Branding/hcg-mail-wordmark.png
                                        in-app copy: the master scaled uniformly (Lanczos) to 960 px wide, about 4.6 x
                                        its display width in the sidebar (208 px) for sharp rendering up to 200 % and beyond.
The aspect ratio is printed and checked: master and in-app copy must agree within half a pixel.
"""
import os
import numpy as np
from PIL import Image

here = os.path.dirname(os.path.abspath(__file__))
src = Image.open(os.path.join(here, "hcg-mail-wordmark-source.webp")).convert("RGBA")
alpha = np.asarray(src)[..., 3]
ys, xs = np.where(alpha > 2)
m = 12
box = (max(int(xs.min()) - m, 0), max(int(ys.min()) - m, 0), min(int(xs.max()) + 1 + m, src.width), min(int(ys.max()) + 1 + m, src.height))
master = src.crop(box)
master.save(os.path.join(here, "hcg-mail-wordmark.png"), optimize=True)

width = 960
height = round(master.height * width / master.width)
app = master.resize((width, height), Image.LANCZOS)
app.save(os.path.join(here, "..", "..", "src", "HCG.Mail.Presentation", "Assets", "Branding", "hcg-mail-wordmark.png"), optimize=True)

ratio_master, ratio_app = master.width / master.height, width / height
assert abs(master.height * width / master.width - height) <= 0.5, "aspect ratio changed"
# Where the letters start inside the image (alpha > 128), so text below can line up with them.
ys2, xs2 = np.where(np.asarray(master)[..., 3] > 128)
print(f"crop {box} -> master {master.size} (ratio {ratio_master:.4f}); app {app.size} (ratio {ratio_app:.4f}); "
      f"letters start at x={xs2.min()} ({xs2.min() / master.width:.4f} of the width), end at x={xs2.max()} "
      f"({xs2.max() / master.width:.4f}), top y={ys2.min()} bottom y={ys2.max()}")

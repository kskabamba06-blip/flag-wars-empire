"""Finds jungle, forest and desert in the picture of the Earth, for the fighting in the game.

    python make_land.py <folder Assets/Resources/Earth>      (needs numpy, and ffmpeg on the PATH)

It writes land.bytes: 720 x 360 places, from the south pole up, one byte each:
the high half is how much forest there is (0 to 15), the low half how much desert.
"""
import subprocess
import sys

import numpy as np

folder = sys.argv[1]
W, H = 720, 360
raw = subprocess.run(["ffmpeg", "-v", "error", "-i", folder + "/sharp.jpg", "-vf", f"scale={W}:{H}:flags=area",
                      "-pix_fmt", "rgb24", "-f", "rawvideo", "-"], stdout=subprocess.PIPE, check=True).stdout
r, g, b = np.frombuffer(raw, np.uint8).reshape(H, W, 3).astype(float).transpose(2, 0, 1)
lon = (np.arange(W) + 0.5) / W * 360 - 180
lat = 90 - (np.arange(H)[:, None] + 0.5) / H * 180

forest = np.clip((g - r - 8) / 7, 0, 1) * np.clip((66 - g) / 14, 0, 1) * (g > b + 8)
desert = np.maximum(np.clip((r - 112) / 35, 0, 1), np.clip((r - g - 24) / 8, 0, 1) * (r > 85)) * (b < 0.84 * r)
desert = np.where((lon > 25) & (lon < 44.5) & (lat > 36.8) & (lat < 42.5), desert * 0.2, desert)  # dry, but Anatolia is no desert
desert = np.where((lon > -10) & (lon < 20) & (lat > 36) & (lat < 60), desert * 0.3, desert)         # and neither is Spain

land = (np.round(forest * 15).astype(np.uint8) << 4) | np.round(desert * 15).astype(np.uint8)
land[::-1].tofile(folder + "/land.bytes")
if len(sys.argv) > 2:  # a picture to check it
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-i", "-", sys.argv[2]],
                   input=np.dstack([desert * 255, forest * 255, desert * 90]).astype(np.uint8).tobytes(), check=True)

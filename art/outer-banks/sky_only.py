"""Paints only the sky again, without the rest of the launch site. art/on-mini.sh art/outer-banks/sky_only.py"""
import re
import numpy as np
exec(open(ROOT + 'art/outer-banks/scene.py').read())
SITE = ROOT + 'game/Assets/Art/'
exec(re.search(r'def save_floats\(.*?\n(?=\S)', open(ROOT + 'art/outer-banks/coast.py').read(), re.S).group())
exec(open(ROOT + 'art/outer-banks/sky.py').read())

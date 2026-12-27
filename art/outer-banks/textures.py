"""The noise every surface uses, and Blender's film look, saved for Unity. Needs s, the scene, and SITE, the folder to save in."""
import numpy as np

def tiled(size, cells, seed):
    """Smooth noise that repeats every `cells` lumps, on a cube of `size` points."""
    g = np.random.default_rng(seed).normal(size=(cells, cells, cells, 3)); g /= np.linalg.norm(g, axis=-1, keepdims=True)
    p = np.arange(size) * cells / size; i = p.astype(int); f = p - i; u = f * f * f * (f * (f * 6 - 15) + 10); total = 0
    for dz in (0, 1):
        for dy in (0, 1):
            for dx in (0, 1):
                corner = g[np.ix_((i + dz) % cells, (i + dy) % cells, (i + dx) % cells)]
                dot = corner[..., 0] * (f - dx)[None, None, :] + corner[..., 1] * (f - dy)[None, :, None] + corner[..., 2] * (f - dz)[:, None, None]
                w = [u if d else 1 - u for d in (dz, dy, dx)]; total = total + dot * w[0][:, None, None] * w[1][None, :, None] * w[2][None, None, :]
    return total

def save(name, pixels):
    """pixels is height x width, top row first, in gray or with three colors."""
    h, w = pixels.shape[:2]; im = bpy.data.images.new(name, w, h); im.colorspace_settings.name = 'Non-Color'
    rgba = np.ones((h, w, 4)); rgba[..., :3] = pixels[::-1].reshape(h, w, -1)  # Blender multiplies the colors by it when it saves.
    im.pixels.foreach_set(rgba.astype(np.float32).ravel()); im.filepath_raw = SITE + name; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)

N3 = 128; v = sum(tiled(N3, 8 * 2 ** k, 40 + k) * .5 ** k for k in range(4)); v = np.clip(.5 + (v - v.mean()) / v.std() * .11, 0, 1)
save('Noise.png', np.concatenate([np.concatenate(list(v[r * 16:r * 16 + 16]), 1) for r in range(8)], 0))

# Every color from very dark to very bright, put through Blender's film look.
L = 48; c = np.linspace(0, 1, L); light = .18 * 2 ** (-12.47393 + c * 16.5)
strip = np.ones((L, L * L, 4), np.float32)
for b in range(L): strip[:, b * L:(b + 1) * L, 0] = light[None, :]; strip[:, b * L:(b + 1) * L, 1] = light[:, None]; strip[:, b * L:(b + 1) * L, 2] = light[b]
im = bpy.data.images.new('Film', L * L, L, float_buffer=True); im.colorspace_settings.name = 'Linear Rec.709'; im.pixels.foreach_set(strip.ravel())
f = s.render.image_settings; f.file_format, f.color_mode, f.color_depth = 'PNG', 'RGB', '16'; im.save_render(SITE + 'Film.png', scene=s); f.color_depth = '8'; bpy.data.images.remove(im)

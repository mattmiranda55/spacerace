"""The crew capsule's parachutes: two drogues that open first, and three mains. Set ROOT first.
SET="SHOW = 'mains,drogues'; WIDE = 1000; SAMPLES = 32" art/on-mini.sh art/parachutes/build.py art/shoot.py"""
HERE = ROOT + 'art/crew-cabin/'; PICTURES = 'out/parachutes/'
def step(folder, name): exec(compile(open(ROOT + f'art/{folder}/{name}.py').read(), name + '.py', 'exec'), globals()); print(name, 'built', flush=True)
for name in ('kit', 'shell', 'outside', 'docking'): step('crew-cabin', name)
for name in ('canopy', 'look'): step('parachutes', name)

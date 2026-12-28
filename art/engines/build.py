"""The engines, each hanging from the joint it swings on. Set ROOT first. FINE = 1 is for a close look."""
exec(open(ROOT + 'art/outer-banks/common.py').read()); PICTURES = 'out/engines/'
inside = mat('Inside a bell', '#15110F', .8)
for step in ('kit', 'big', 'ribbed', 'vacuum', 'look'): exec(compile(open(ROOT + f'art/engines/{step}.py').read(), step + '.py', 'exec'), globals())

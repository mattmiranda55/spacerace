"""Scenes and cameras for the mid-size rocket."""
TOP = BOOSTER + UPPER
def whole(name, crewed):
    """A finished rocket as one library, so other scenes can show it too."""
    c = library(name); stand_booster(UP)
    if crewed: copy(upper, T((0, 0, BOOSTER))); copy(crew, T((0, 0, TOP)))
    else: head(T((0, 0, BOOSTER)))
    return c
cargo_rocket, crew_rocket = whole('cargo rocket', False), whole('crew rocket', True)
piece('lineup'); copy(land, UP)
for x, rocket in ((-8.5, cargo_rocket), (8.5, crew_rocket)): copy(stand, T((x, 0, 0))); copy(rocket, T((x, 0, 0)))
piece('landed'); copy(land, UP); at = T((0, 0, GROUND - FOOT)); stand_booster(at, True); head(at @ T((0, 0, BOOSTER)))
OUT = 9.0  # How far the upper stage has come out of the jaws.
piece('leaving'); at = T((0, 0, -TOP)); stand_booster(at); head(at @ T((0, 0, BOOSTER)), 1.); copy(upper, T((0, 0, OUT - UPPER))); copy(cargo, T((0, 0, OUT)))
piece('open'); at = T((0, 0, -TOP)); stand_booster(at); head(at @ T((0, 0, BOOSTER)), 1.); copy(upper, T((0, 0, -UPPER))); copy(cargo, UP)

VIEWS = {
    'lineup': (camera('lineup', (13, -104, -3.6), (0, 0, 28.0), 47), 'lineup', (1400, 1800), None),
    'crew top': (camera('crew top', (21, -21, 47), (8.5, 0, 57.2), 42), 'lineup', (1920, 1080), None),
    'base': (camera('base', (-3.4, -13.5, -3.4), (-8.3, 0, 4.0), 26), 'lineup', (1920, 1080), None),
    'landed': (camera('landed', (22, -58, -4.0), (0, 0, 27.5), 29), 'landed', (1400, 1800), None),
    'legs': (camera('legs', (11.5, -20.0, -4.6), (0, 0, .8), 25), 'landed', (1920, 1080), None),
    'open': (camera('open', (9.0, -29.0, 17.0), (0, 0, 4.4), 29), 'open', (1920, 1080), (10, (.45, .40, .80))),
    'leaving': (camera('leaving', (14.0, -34.0, 25.0), (0, 0, 6.6), 29), 'leaving', (1920, 1080), (12, (.45, .45, .77))),
    'engines': (camera('engines', (4.6, -6.6, -TOP - 7.4), (0, 0, -TOP + .8), 34), 'open', (1920, 1080), (8, (.40, .15, .90))),
}

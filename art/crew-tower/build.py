"""Builds the crew tower in Blender, in a scene of its own: the red tower with its lift, and the walkway to the capsule. Set ROOT first.
z = 0 is the walkway's floor. The rocket stands on x = 0, y = 0, and the tower on +x."""
import bpy, time
CABIN, ROCKETS = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/'
def run_all(steps):
    for step in steps: began = time.time(); exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built', round(time.time() - began, 1))
SCENE, KIND, STEPS = 'Crew cabin', 'Cabin ', ['kit', 'shell', 'outside', 'docking', 'trunk']; run_all([CABIN + 'build'])  # The hood is shaped to the capsule's skin.
SCENE, KIND, PICTURES = 'Crew tower', 'Crewway ', 'out/crew-tower/'; HERE = ROOT + 'art/crew-tower/'
R, GROUND = 2.30, -59.6  # In the game the walkway's floor is this high above the pad. CrewTower.cs has it too.
DAYLIGHT = (.50, -.80, .36)  # Where the sun is.
HIGHER = .30  # The walkway's floor is this far above the capsule's, a small step below its hatch.
POD, POD_R, ROOM_R = 4.75, 2.05, 1.72  # The round room beside the capsule: its middle, and how wide it is outside and in.
HALL0, HALL1, BAYS = 6.85, 15.20, 4  # The hall's ends, and how many windows it has on a side.
TRUSS0, TRUSSES = 5.4, 7  # Where the truss under it starts, and how many stretches it has.
DOOR_AT = 180  # Where the way to the capsule is in the round room, in degrees from the hall. The rest of the room's places are in degrees too.
ROOM = dict(ports=(-128, -52, 52, 128), gaps=((28, 152), (-152, -28)), benches=((32, 71), (109, 148), (-71, -32), (-148, -109)), board=90, gear=-90, stripes=((37, 157), (-157, -37)), marks=(-90, 90))
def skin_x(y, z):
    """How far out from the rocket's middle the capsule's skin is, at a spot across and up."""
    r = math.hypot(*out(0, min(max(z + HIGHER, -.3), 3.4)).translation.xy); return math.sqrt(max(r * r - y * y, .01))
TOWER, HALF, BAY = 19.20, 3.0, 5.96  # Ten of these from the ground to the walkway.
run_all([CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ROCKETS + 'common', ROCKETS + 'large/steel', ROCKETS + 'ground', ROOT + 'art/tower/steelwork', HERE + 'paint', HERE + 'hall', HERE + 'pod', HERE + 'lift', HERE + 'tower', HERE + 'look'])

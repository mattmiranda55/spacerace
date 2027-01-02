# Status

**Now:** `0.6.0-alpha.48`, with a station players build from parts they launch and dock, can float through, and can leave through its airlock, and a robot arm that docks parts and carries people (2027-01-01). Spacewalk helmets light up what's ahead. **Next:** Matt picks, from the full vision in DESIGN.md and what was already planned: a finished hall, more parts, and real recordings for the engines, crashes and stages parting. Matt hasn't walked around or flown a catch yet.

**Test machine:** M5 MacBook Pro (120 Hz screen) or M5 MacBook Air (60 Hz screen, no fan), both 16 GB, until told otherwise. The target is 60 fps, so a frame is too slow above 17.5 ms. Results saved before 2026-12-26 counted from 11.1 ms. The M4 Mac mini is in use elsewhere (since 2026-12-22), so don't wait for it: use the M5 stand-in target in DESIGN.md and list the version below.

**Still to time on the M4:** `0.2.0-alpha.1`, `0.2.0-alpha`, `0.3.0-alpha.1`, `0.3.0-alpha`, `0.4.0-alpha`, `0.4.1-alpha`, `0.5.0-alpha.1`, `0.5.0-alpha.2`, `0.5.1-alpha`, `0.6.0-alpha.1`, `0.6.0-alpha.2`, `0.6.0-alpha.3`, `0.6.0-alpha.4`, `0.6.0-alpha.5`, `0.6.0-alpha.6`, `0.6.0-alpha.7`, `0.6.0-alpha.8`, `0.6.0-alpha.9`, `0.6.0-alpha.10`, `0.6.0-alpha.11` and `0.6.0-alpha.12`.

## The VAB

Matt asked for building like Kerbal Space Program: a VAB you go into, in 3D, with no set places for parts. This is a first try to react to. Get there from Sandbox on the title, or from the base.

- Building works: pick parts from a list, join them end to end or stick them anywhere, turn them, place copies by symmetry, slide and turn placed parts with handles, copy, undo, save and open. What's standing in the VAB is still there next time.
- The rocket button takes what's standing there to the pad. X fires each stage, in the VAB's order. It says so if there's nothing to launch, no engine, or it's too heavy to lift off.
- The satellite launcher and the hopper, built from parts, weigh, balance and fly like the stock ones. Tests also cover rockets that aren't balanced, side boosters, engines on the sides stopping a roll, and pieces left standing on the pad.
- **An assist keeps built rockets from flipping.** It's on by default and H turns it off. It lets the nose go no further from the airflow than the rocket can come back from, going by its own shape, weight and engines. Six different rockets with full stick or random keys never went past 45 degrees with it on, and every one tumbled with it off.
- Told to stop its engine in thick air, a rocket with the assist on waits until it can stay straight without it. That can take a minute or more low down, and a weak rocket held at low throttle can sink into the ground while it waits. More throttle calls it off, and H stops the engine at once.
- Without the assist, four fins on the satellite launcher's lowest tank help. Swung 40 degrees over at 20 s after lift-off, it's still 23 degrees off after 20 s without fins, and within 0.1 with them. Later and harder swings still go wrong: 60 degrees at 40 s ends 19 degrees off.
- Fins don't replace steering. A small rocket with nothing to steer it tumbles within 5 s, climbs straight to 3.5 km with four fins, and stays straight all the way with six. The balance point sinks below the fins as the tank drains.
- **Ordinary stages move apart before the upper engine lights,** in the VAB, Practice and contracts. One press stops the engines, pushes the two apart at 2 m/s, and lights the upper engine by itself 3 s later. Until then nothing the player presses lights it or fires the next stage. Electron waits about 7 s. The 3 s and the 2 m/s are guesses. In air thick enough to turn it over, on the pad, or while other liquid engines on the same rocket still burn, it lights at once. In the first test in Unity the wait flipped the stage over at 43 km, so it checks for that now.
- **Hot staging works with the new ring (1.6 m).** One press lights the upper engine inside the ring and drops the booster to its landing engines at low throttle. After 1 s the ring lets go, and the exhaust pushes the booster off. The push fades as they move apart. How fast exhaust spreads is a guess.
- An engine in the ring adds no push until it lets go, because its exhaust pushes the shield down as hard as it pushes the engine up. The ring takes no damage however long that goes on.
- Solid boosters come in two lengths. Each burns its own propellant flat out from the moment it lights: 36 s for the short one, 42 s for the long one. The throttle and the off switch only work on the other engines, and a booster let go early flies on by itself.
- Solid boosters light in the first stage and the middle engine in the next one, unless the player moves them together.
- A solid booster's weights, push and prices come from the old game. How much its flared skirt drags is a guess.
- A fin or leg stuck on a booster's skirt sinks into it, because the VAB treats the booster as a plain tube.
- The three new noses drag less than the blunt one, and the curved one least. Those numbers come from the old game too.
- A blue dot in the VAB shows where the air pushes when the rocket leans. Below the yellow balance dot, the rocket flies straight on its own. It's for the whole rocket with full tanks, so it doesn't show how the balance moves as they drain.
- There's one size of fin, 2.4 m along the rocket and 1.2 m out. It doesn't steer.
- Built rockets are for practice. Contracts still use the stock ones.
- Fairings vanish when they open, and pieces that come off fly through each other.
- Tab swaps to any dropped piece with something to steer it. One with legs and propellant lands itself when the player isn't with it, and the rocket carries on to a 100 km orbit by itself. It won't fire stages or let the satellite go, so those wait for the player.
- Boosters that come home together land 115 m apart, going north. The first two get a pad each, and any others come down on the sand.
- Boosters let go with a lot of propellant are too heavy for the few engines they land on. They brake on all of them first and hand over close to the ground. In tests with 19 to 31% left, both launchers' boosters landed within 3 m by themselves and 15 m by a pretend player.
- Matt picked the layout from drawings: parts on the left edge, stages on the right, almost no text, and both staging views with a button to switch.
- Stages can be put in any order. In the split view a number can only swap with another one. Putting two parts in one stage needs the picture view.
- The VAB test puts side couplers, boosters and fins on with its pretend mouse, and the flight test flies and drops them. No person has tried it yet.
- In the split view, boosters come off to the left and right. With three or more, some still stand behind each other.
- The push for its weight isn't shown anymore, and neither is what a part weighs or costs on its own.
- The hall is made of plain boxes in code. It gets modeled in Blender once Matt likes how it works.
- Parts come in three widths, 1.6 m, 4.6 m and 9.6 m. Two adapters join them since `0.6.0-alpha.39`, 4.6 to 1.6 m and 9.6 to 4.6 m, under Couplers. They work either way up, and the air pushes on them by their shape. Parachutes for rockets built here are still to come.
- **P flies a rocket from the VAB to orbit** since `0.6.0-alpha.39` (`ClimbPlan`, `ClimbPilot`). The whole launch is worked out in the background first, for that rocket. If it can't get there, it stays on the pad and says why: no engine, nothing to steer it, too heavy to lift off, too weak, out of fuel, or it would tip over. Boosters that can land keep the least propellant that gets them home, tried in steps. P on the way up takes over from there.
- The four rockets that come with the game, a three stage one and one with an adapter all reach orbit that way in the unit tests. In Unity, a rocket with both adapters went from the VAB to a 220 by 221 km orbit, and one that was too heavy stayed on the pad and said so.
- Rockets that only their engine keeps straight have to leave it on low until the air is thin, so they end up higher than the 100 km the autopilot aims for. An overpowered one went to 2,470 km in the simulation, which takes about an hour of flying.
- Not checked by a person: how the mouse feels, and scrolling on a trackpad.
- A test builds a rocket with a pretend mouse and checks every step. Looking round the satellite launcher and holding legs against it ran near 120 fps, with the slowest 1% of frames at 9.3 ms. Three of seven runs went over the 11.1 ms limit, up to 17 ms. The Unity editor was busy during at least one of those, but it isn't proven to be the cause.

## Launch pad

Matt asked for a deluge and picked the Falcon 9 way of doing it from launch photos. Matt drew the water's path on a side view of the pad, and approved the result from pictures.

- Space, X in a rocket from the VAB, or the autopilot starts the countdown. Ctrl stops it.
- Water runs until 2 s after the engines are 90 m up or gone.
- The engines light at zero. A real Falcon 9 lights them a few seconds earlier and is held down, so its trench cloud is already big at lift-off.
- Boosters and the hopper use the landing zones, which are 150 and 265 m north. Each is 52 m across, in 88 m of gravel, with a compass rose that points north. Matt picked it from three, and the other two are in the commit "Sketch three paints for bigger landing zones".
- `art/outer-banks/landing.py` can also make a zone with no paint. The idea is plain concrete first, then paint, then a second pad, once the game loop has upgrades. Matt hasn't said yes or no to those steps yet.
- Landings leave no scorch marks on the pads, and the flood lamps and water cannons don't do anything yet.
- The mark the player steers for is still a white ring.
- The water doesn't make the pad look wet, and it goes straight through side boosters.
- The water's sound is made in code, like the others. Matt hasn't said anything about it.

## On foot

Explore on the title puts the player on the road by the first pad, in the launch suit, seen through their own eyes. WASD walks, Shift runs, Space jumps, Esc pauses, R goes back to the start and B leaves.

- Walking is 1.7 m/s, running 4.8, and a jump is 0.46 m high. These are first guesses for Matt to try.
- Looking down shows the body. The hips stay put until the head turns more than 55 degrees.
- The run's hands stay just out of sight, so in first person the arms swing higher as they come forward. From outside, the run is the one Matt approved.
- The ground, buildings, pads, rockets and pine trunks are solid. Grass isn't. The stairs up the raised pad can be climbed, to the deck beside the heavy lifter.
- The player stops at the edge of the sea and 800 m from the first pad.
- The grass grows around the camera, up to 190 m away, from a map that `art/outer-banks/grass.py` makes: how much grows at each spot, and how high the ground is. Far away there are fewer tufts with fewer, wider blades. It sways in the wind and bends away from the player's feet.
- Grass only grows on the modeled site, 425 m each way. Past that the ground is flat and bare to walk on.
- Sand, dead grass, tarmac and concrete get their fine detail in `Grain.hlsl`, up to 70 m away. The sea's waves, foam and wet sand are in `Shore.hlsl`. The waves are painted on: the water itself is flat.
- Unity can draw the game without a window, with `-batchmode` and a camera that draws into a picture. That's how the ground was checked while the screen was locked, because macOS gives a locked screen no frames. It can't time anything.
- The red tower can't be climbed. Its stairs start 20 m up.
- The camera sees twice as far as the horizon plus 20 km, here and in flights. When it always saw 2,000 km, Unity got the shadows wrong: on foot nearby things had none, and in flights they were spread out and smeared. Seeing only just past the horizon is too little, because the sky then covers the planet's edge. Unity looks for things to draw and for shadows only 20 to 100 km away, though, because at some heights rounding made it leave out every shadow. The planet is always drawn.
- Not checked by a person: how the mouse and the speeds feel, and the footstep sounds.
- `-walk -measure` walks, runs, jumps, climbs the stairs and tries the walls, in about 70 s.

## Crew launch

Explore starts beside a rocket with a crew capsule on the first pad. Matt approved the look of the capsule on 2026-12-24 and the tower on 2026-12-27, both from pictures. Matt hasn't tried any of it in the game yet.

- **The way up:** walk into the lift at the foot of the red tower and press E. It takes 17 s to go 60 m. Cross the walkway to the hatch and press E again to climb into a seat. The hatch shuts and the launch loads. E beside the shaft calls the lift.
- **The flight** is a normal launch, seen from the seat. The mouse looks around, and V switches between inside and outside. Leaving goes back to the pad. It's also in Practice, under Whole launch, and starts outside there.
- **The arm swings away during the countdown,** which takes 14.5 s for a crew instead of 8. The hood folds back first. Stopping the countdown brings the arm back. With any other rocket on the pad the arm is already out of the way.
- **The rocket** is the medium launcher with the capsule in place of the satellite. It has grid fins, because there are no jaws. Its booster lands within 7 m in the tests. The capsule's weight and price are guesses.
- **Missing:** the other three seats are empty. Climbing in is a glide, without an animation. The masks, telephone and board in the round room are only there to look at.
- `src/SpaceRace.Flight/World/CrewTower.cs` and `Walking/Lift.cs` hold the arm's and lift's movements, with tests.
- `art/crew-tower/build.py` and `art/crew-cabin/build.py` make them in Blender. `export.py` beside each makes the version for the game and bakes the lamps' light, on the Mac mini: `art/on-mini.sh art/crew-tower/export.py`. Then pick Space Race > Build art in Unity.
- `-crew -measure` rides up and takes a seat. `-crewflight -measure` launches in the seat, up to 30 km in about a minute, or to orbit with `-orbit`.

The models:

- **The tower:** a cream car with an orange and navy stripe on a red girder, a round room with an orange saucer roof, and a taller version of the pad's older tower. The walkway's floor is 59.6 m above the pad. The hall is 8.4 m long, 1.96 m wide and 2.3 m high, and the lift 1.9 m square inside. No real marks.
- **The capsule:** 4.6 m across and 9.3 m tall with its trunk. The seats fit a 1.78 m astronaut, and `fit.py` lists every place where the crew, seats, screens or walls cross. Strapped in, only the middle two reach the screens and the abort handle.
- `art/crew-tower/people.py` saves the two astronauts that show the scale in the Blender pictures.

## Spacewalks

From the large ship since `0.6.0-alpha.41`, and from the small capsule since `0.6.0-alpha.42`.

- **Change suits** with E: at the lockers under the large ship's deck, or by the side hatch in the capsule. The way out only opens for the spacewalk suit, and the seats need the launch suit.
- **The large ship has an airlock** (`Airlock`) between the cabin and the cargo bay. E lets the air out or back in. Air pushes both hatches shut, so neither opens until the pressure on its two sides is nearly the same, and only one is ever open. In the launch suit nobody gets past it, so the bay can't be visited in that suit anymore.
- **The capsule is too small for an airlock** (`NoseHatch`), so the whole cabin lets its air out. C opens the nose, and then the hatch under it drops and swings aside. The nose has to be shut before the capsule flies home, drops its trunk or fires its engines.
- **How long the air takes is worked out** (`AirRoom`) from the size of the room and of the valve, and it slows down as the pressure drops. The sizes of the valves are my guesses.
- **Two jet packs hang in the bay** right under the airlock. E gets you into one and hangs it back. Each pushes with 90 N and has 12 kg of cold nitrogen, which leaves at 670 m/s, worked out from the gas's own numbers. The push, the weights and the size of the tanks are my guesses. A pack only fills up on its hanger.
- **The suit has small jets of its own** for the capsule, whose hatch is too narrow for the big pack. They push with 14 N and have 1.4 kg of gas, so they take their time.
- **Outside you're on an orbit of your own** (`Spacewalker`). Gravity pulls on you where you are, so without jets you slowly drift away from the ship or toward it, the way orbits do. You bump into the ship's real shape and bounce off a little.
- **The assist** stops you next to the ship when you let go of the keys, and H turns it off. Then you keep going until you push the other way.
- V shows you from behind. The left corner shows your speed past the ship, how far it is to the way in, and the gas that's left. Going faster does nothing while someone is outside.
- **Missing:** the pack's tanks don't come off yet. Matt likes that they look like they could. No tether, and satellites that have left can't be touched. In the middle of the large cabin there's nothing to hold, so you drift until you reach a wall.
- Turning costs no gas, and bumping into the ship doesn't push it.
- The rim of the hatch in the cabin floor shows a few small black triangles, where two surfaces nearly touch.
- `-cargo -spacewalk -measure` goes out of the large ship and `-crewout -measure` out of the capsule. On 2026-12-29 both made it out and back to the seat at a steady 60 fps on the MacBook Air. The airlock took 23 s to empty and 8 s to fill, and the capsule 31 s to open and 33 s to shut. The big pack used 6.5 of its 12 kg to get out, round to the windows and 23 m away. The suit's jets used 0.8 of 1.4 kg to get from the nose to the side hatch. `-cargo` checks that the airlock keeps out anyone in the launch suit. Not tried in the game: going outside with the assist off, running out of gas, bumping into the hull, and swapping to the booster meanwhile. The first three have unit tests.
- `art/ship-bay/airlock.py`, `art/crew-cabin/way_out.py`, `art/astronaut/spacewalk/jetpack.py` and `small_jets.py` make the models. `airlock_export.py`, `export.py` and `jet_export.py` make them light enough for the game.

## Docking and the station

The small capsule docks since `0.6.0-alpha.43`, and station parts from the VAB since `0.6.0-alpha.44`.

- **Orbit starts empty.** The first station part that's let go in orbit is the station. It's saved in `station.json` next to the career (`SavedStation`), and every launch starts with it 20 degrees behind the pad, 110 km up. Gyros keep it level.
- **Ten parts** in `data/parts.json`, with their ports, sizes and weights. The weights are my guesses. `art/station/pieces.py` makes the models and `export.py` makes them light enough for the game. The window, wing, radiator and arm ride upside down, so their port is on top.
- **The wide station stand** goes under a part in place of the release ring. The wide guidance unit has small jets now, 4 kN, which is a guess.
- **P in orbit goes to the station**, and after the capsule's visit P flies home. Drop the trunk first to skip the visit. `StationPilot` tries leaving a minute later each time and picks the cheapest way over, so it's different after every launch. T goes 50 times faster while there's nothing to see to.
- **Within 1 km the keys move the ship** instead of turning it: W and S along the nose, A and D sideways, Space and Ctrl up and down. The camera sits behind it there. With the assist, the closer it gets the slower it goes, and it stops and stays put when the keys are let go. H turns that off.
- **E steps to the next free port, and F turns a station part a quarter.** X lets go of the last stage once the part is docked. The stage flies itself away and burns up, at 53 km in a unit test.
- **The dial in the right corner** shows where the port is as seen along the nose. Dot in the ring means it lines up. It turns from mustard to cream when it's close enough and straight enough to be caught.
- **Catching works like the real standard for docking ports:** within 0.12 m and 5 degrees, a ring on springs takes hold, pulls the visitor in and the hooks shut. Anything else bounces off. Hard enough breaks the port, and harder destroys the visitor. How hard is a guess.
- **Parts open by themselves** once the stage is gone: a wing's boxes swing out and its cells unroll, a radiator unfolds, and a soft room swells up.
- **The capsule's nose cap folds back 150 degrees**, up from 104, so it clears the widest part of a station.
- In unit tests all ten parts get to orbit on the medium rocket, the long lab with 854 kg left in the last stage and the others with 2 to 4 t. A second part docked by autopilot in 34 minutes with 201 kg, and the capsule in 26.
- `-station -measure` launches a node, then docks a wing to it by hand and watches it open. `-crewdock -measure` starts the capsule 70 m from a station with every room, moves by hand, docks with P, floats through all six rooms and back to the seat, and undocks. On 2027-01-01 both passed at a steady 60 fps on the MacBook Air, and so did the rooms. The wing used 50 kg to get in from 53 m. Both runs put the ship in orbit by themselves, so the whole way there has only been flown in unit tests.
- After turning to a port on another side, a ship on the medium rocket's last stage takes about 45 seconds to settle. Then it stays within about 2 cm.
- **Crews float into the station** since `0.6.0-alpha.45`. Once the capsule is docked, E gets them out of the seat and C opens the capsule's hatch. Every room has an inside: the node, both labs, the living room, the window and the side room, which is an airlock with two spacewalk suits and two jet packs.
- **The station's hatches open by themselves** from 1.35 m away, and shut again behind them (`Doorway`). The airlock's swing instead of slide, so they start at 2.4 m. A hatch stays shut when there's no room behind it. Each room has its own up, and people roll over to it on their way in.
- **Only the rooms that show are drawn** (`StationModel`): the one they're in, the next ones, and on through open hatches. From outside the insides aren't drawn at all.
- **The insides** come from `art/station/inside.py`, with the racks and gear in `fittings.py`. `inside_export.py` makes them light enough and bakes their lamps into one picture for all six rooms, and Blender's denoiser takes the grain out. It stops if the hatches aren't where `data/parts.json` says. Both labs look the same inside.
- **The side room is a working airlock** since `0.6.0-alpha.46` (`StationAirlock`). E takes a suit or a jet pack when you're next to one, and lets the air out or in anywhere else in the room. The air only moves once the ways into the other rooms are shut, and the hatch in the floor slides open by itself when the air is gone. Two valves of 16 cm empty the 25 m³, which is my guess for the room. Nobody fits through the ports with a jet pack on. Once everyone is in another room the air goes back in, and an airlock lets its air out for someone who comes up to it from outside.
- **Outside the station your hands work too** (`Afloat`, `StationRooms`). Within 0.85 m of any hull you hold on and pull yourself along at up to 1.1 m/s without gas. Past 0.95 m you let go and the suit's jets take over. With a jet pack on you always fly. This is only for the station, not for the two ships.
- `-stationwalk -measure` goes out of the station's airlock by hand, on the suit's jets and on a jet pack, and back to the seat. On 2027-01-01 it passed at a steady 60 fps on the MacBook Air. The air and the hatch took 28 s to let someone out and 7 s to fill again. Pulling along the hull used no gas. Not tried in the game: two airlocks on one station, coming in through another one than you left from, and running out of gas.
- **The robot arm** is in the game since `0.6.0-alpha.47` (`RobotArm`, `ArmJoints`, `ArmPlan`, `ArmRoom`). Two 5.2 m booms, seven joints and a hand at both ends, so it can stand on either one. Every part has posts for it in `data/parts.json`.
- By itself it picks a post to stand on, walks there, catches the part by its post, and brings it to the port, where the dock takes over. In unit tests it did that with four parts, both labs too, in 8 to 11 minutes each. The station turned half a degree at most. It walked to every post of a station of six parts.
- How fast it goes depends on what it carries: its joints turn as hard as the real Canadarm2's, and it has to be able to stop within 0.6 m. Empty it does about 0.25 m/s by hand. The arm's own weight is a guess.
- **From the ship** (`ArmControls`, `VabFlight`): Tab goes to the arm once it can reach what the rocket brings. The docking keys move the hand, X grabs, E picks the port, F turns the part and P does the whole job. T goes 20 times as fast while it works by itself.
- **From the big window** (`StationRooms`, `ArmScreens`): E takes hold of the controls. The three screens are live: the station with the arm, and what the hand's and the elbow's cameras see. They take turns, 30 pictures a second in all. The flight dials hide, because they'd cover them. The arm is below the sill while it's close to the station, so up to now it's only been seen on the screens, not through the glass.
- **Riding it** (`ArmRide`, `FootPlate`): outside by the airlock P brings the arm and E gets on. The foot plate hangs next to the hatch when nobody uses it. The rider keeps their way up, stays clear of the station and can look 125 degrees to each side. It can't be done with a jet pack on.
- Folded up, the joints can hardly move the hand, so by hand it opens its elbow first. The search for where to stand is spread over many steps. All at once it took up to 89 ms in one.
- Three runs, all passed on 2027-01-01 at a steady 60 fps on the MacBook Air: `-arm` (a solar wing caught and docked in 353 s, without a bump), `-armroom` and `-armride` (the arm came in 58 s). Not tried in the game: two arms on one station, docking a lab with it, and running it by hand all the way to the port.
- **Missing:** a way to start a new station. Turning uses no gas, a crash doesn't damage the station beyond its port, and you can't go on a spacewalk within 1 km of it. The large ship can't dock. From the seat only the dial and the sign show the port, because no window faces ahead. No person has docked by hand yet.

## Astronaut

One person, two suits, the same skeleton. The player wears the launch suit on foot. The spacewalk suit is for going outside, see [Spacewalks](#spacewalks).

- `art/astronaut/build.py` makes the launch suit and `art/astronaut/spacewalk/build.py` the spacewalk suit. Matt approved the look on 2026-12-26.
- Each has a `light.py` that makes the version for the game: about 21,000 triangles for the launch suit and 25,000 for the spacewalk suit, with two farther levels each. It saves an FBX with the poses, and textures, in `game/Assets/Art/Astronaut/`. Then pick Space Race > Build astronauts in Unity.
- In the spacewalk suit the head turns inside a fixed helmet. It can tilt back about 18 degrees before the cap touches the helmet.
- `AstronautModel` puts one in a scene, sets its pose and opens the visor. `AstronautMover` makes it walk, run, jump and look around. `FloatingBody` uses the moves for floating and for flying a jet pack.
- On the M5 MacBook Air, eight of them up close at 1920 × 1080 keep a steady 60 fps. The graphics chip takes 13.1 ms a frame, 9.7 ms with nobody there. Run `-astronauts -measure` to repeat it.
- In the surface textures red is metal, green is shade, blue is what glows and alpha is smoothness. Only the helmet lights glow, and outside they shine too (`HelmetLamps`). Matt dropped the working chest screen for now, since nobody sees it in single player, so it stays a painted detail.

## Kei truck

Parked beside the road where Explore starts. Matt approved the look on 2026-12-27, from pictures. Matt hasn't driven it yet, so how it feels and sounds is a first guess.

- E at a door gets in, and E again stops the truck and gets out. W and S are the pedals, A and D steer, Space is the hand brake. The mouse looks around the cab. R puts it back on its wheels, or back where it was parked if it's already standing.
- The driving is plain C# in `src/SpaceRace.Flight/Driving`: springs, tyres that slip, four gears and bumps, with 18 tests. It gets to 57 km/h on the road in 6 s and 52 on sand. It stops at the sea and 800 m out, like someone on foot.
- The rocket, towers, tanks and pine trunks stop it. Bumping into things does no damage. The rocket doesn't mind either.
- The driver sits in the launch suit with both hands on the wheel, and they follow it. Getting in is a glide of about a second: the door swings, but there's no climbing animation.
- The wheel, speed and revs, beacon and brake lamps work. The mirrors only mirror the sky. The headlights, radio and bed sides do nothing yet, and nothing can be loaded on the bed.
- In flights it stands at its parking spot. It isn't kept anywhere else: each Explore starts with it parked.
- `art/kei-truck/build.py` makes it in Blender, from Matt's three pictures. It takes ideas from 1990s kei trucks, with our own nose, lamps, stripe and mark, and no real badge. It's 3.6 m long, 1.5 m wide and 1.96 m tall with its beacon, with the driver on the right.
- `art/kei-truck/export.py` makes the lighter version for the game: 91,000 triangles up close and 24,000 from farther away, down from 220,000. It also saves how little sky each corner sees, so the cab is darker than outside.
- `-drive -measure` gets in, drives on the road, sand and a landing pad, hits the rocket, stops at the sea and gets out, in about 70 s.

## Satellites

Matt approved the look of four satellites on 2026-12-24. They're in `art/satellites/`. Run `build.py` from Blender to make them. `FOLD` sets how far the wings are open.

Rough room each needs in a fairing, packed:

| Satellite | Width | Height |
|---|---|---|
| Earth observation | 1.6 m | 3.1 m |
| Slabs round a column | 3.2 m | 3.7 m |
| Flat stack | 3.3 m | 2.8 m |
| Internet | 3.6 m | under 1 m |

- The fairing in the game is 1.6 m across. Matt is fine with redesigning it.
- The Earth observation one and the flat stack are in the large ship's cargo bay since `0.6.0-alpha.38`. The other two are in Blender only, and contracts still use the old parts.

## Rockets in Blender

Matt's lineup, decided on 2026-12-24: small like Electron, mid-size a cross of Falcon 9 and Neutron, and a large one of our own. The first large one looked too much like Starship, so Matt dropped it: models take ideas from real rockets but must not read as a copy of one. The files live in `art/rockets/`, one folder each, with shared tools beside them. Build the crew cabin and the satellites first, then `mid/build.py`, `small/build.py` and `large/build.py`.

- **Mid-size:** look approved. 4.6 m wide, about 69 m tall with the satellite nose and 64 m with the capsule. The nose is 5.9 m wide and stays on the booster, so the booster lands heavier and taller than one that drops its fairing. It's in the game, see below.
- **Small:** look approved. 1.6 m wide like the parts in the game now, about 26 m tall. Landing legs stay a part you add in the VAB.
- **Large:** look approved. The heavy lifter is about 98 m tall, with sixteen engines and a 9.6 m wide ship. On 2026-12-27 Matt picked wings and nose fins for the ship, to fall belly first, and asked for sixteen engines, two catch pins, two windows and steering jets sunk into the skin. Matt wants to keep the sixteen, and wants the ship's wings, the catch pins and two of the booster's fins in line from above, so they all sit at 0 and 180 degrees. A hot staging ring, an open lattice over a blast shield, joins the two, because Matt wants the ship to light its engines before it lets go. The game can hot stage since `0.6.0-alpha.13`, but its ring came in the small size until `0.6.0-alpha.15` put this rocket in the game. The tower's fuel arm moved to its other side, where it swings clear of the wings. `large/pictures.py` renders the rocket by itself, and `large/open.py` saves it as a Blender file. It has no legs: the tower catches the booster by two pins near its top, and four brake panels open on the way down. The game has no catching yet.
- **Large crew capsule: in the game** since `0.6.0-alpha.37`, look approved by Matt from pictures on 2026-12-28. See "The large ship's crew".
- **The capsule flies home** since `0.6.0-alpha.30`, on the crew launcher. P (`CapsulePilot`) finds the pass, drops the trunk 75 seconds before the burn, burns, and aims for a spot in the sea 8 km east of the pad. By hand, X drops the trunk, F turns the shield to the wind and WASD points its lift. With the keys let go, the assist heads for the spot.
- **How it falls:** the air pushes square to the rounded shield, so all of that push goes through the middle of the ball the shield is a piece of, high above its balance. That holds it shield first with nothing steering. With its weight 8 cm to one side it hangs at 18 degrees, with lift 0.3 times its drag. In the test flight: 2.2 g at most, glow 0.91 out of 1, 1.1 km from the spot, 60 fps with no slow frames, from outside and from the seat. That run put the capsule in orbit instead of flying the climb.
- **Parachutes** since `0.6.0-alpha.31`, look approved by Matt from pictures on 2026-12-28 (`art/parachutes/`). Two drogues go out at 5.5 km and three mains at 1.6 km, held half shut for 7 seconds first. The autopilot and the assist open them, or G does. They don't open above 250 m/s, where the air is too thin, or for the mains above 90 m/s.
- **How they work:** `ChuteSpec` in `parts.json` has the sizes and times. They pull at the knot of the straps, so the capsule swings and hangs 10 degrees tilted by itself. In the test flight: 3.5 g at most, 8.2 m/s at the water, 542 m from the spot, 60 fps with no slow frames. Afterwards it floats (`Floating`). `CanopyMesh` and `Cloth.shader` draw them from the same opening numbers.
- **Still simple about them:** they're always whole, there's no wind to drift in, they cast no shadow, and only the sea east of the pad counts as sea. Anywhere else the capsule stands still where it came down.
- Called on the first lap it's home in about 35 minutes. Later it can wait up to 6.5 hours for a pass it has the propellant for, about 8 minutes at 50 times speed.
- The trunk is a part of its own, `crew_trunk_46`. Rockets saved in the VAB with the old capsule come up without one. A capsule from the VAB can't fly home yet.
- **Reentry plasma: look approved** by Matt on 2026-12-28, in since `0.6.0-alpha.28`. `Reentry` gives the heating at the front (Sutton and Graves) and how brightly the air shines. Speeds count √10 times as much, as if our Earth had its real size, so coming back from orbit peaks at 0.8 to 1.6 MW/m², about what real capsules get. Rockets heat up as much on the way up, so the glow also needs speed: none below 4.75 km/s on that scale, which every normal launch and falling booster stays under while the air is thick. A rocket that stages far too early and stays low does glow. Heat doesn't damage anything yet. The large ship is light and slows down high up, so it only gets about 0.4 MW/m². Since `0.6.0-alpha.29` the glow levels off with heat instead of growing in step with it, or the ship would hardly shine.
- **How the glow is drawn:** `Plasma` makes a 256 point picture of the thing as the wind sees it, up to ten times a second. The shock off one point opens up behind it like a parabola, so the whole shock is the foremost of the parabolas off every spot, for any rocket at any angle. The shader then looks through that air in up to 44 steps. Sharp edges get hotter than round ones by the square root of the radius, as in the heating formula, so fin edges turn white first. The colors follow Matt's video: pink in the thinnest air, then violet, then orange as it slows. How thick and bright each layer is was matched by eye. On the M5 Air it holds 60 fps at the hottest point, with 14 ms of graphics time from the hull and 12 from outside. From the capsule's seat the windows glow a deep red and nothing leaks into the cabin, at 60 fps too (`-crewdown`). It's faint there, because the upper stage is still on and meets the wind first.
- **Fixed after `0.6.0-alpha.28`:** letting go of the booster while its engines still burned crashed the drawing for a moment. The upper stage kept nine dying flames for one engine. It came in with the new engines.
- **The sky no longer covers the sea near the horizon** for the cameras in the cabin and on the hull. It did from a few tens of km up, since the cabin came in.
- **Engines swing: approved** by Matt on 2026-12-28, with the real angles. Since `0.6.0-alpha.26` the bells and their exhaust turn by the angle the flight really steers with, up to 6 degrees, all engines of a cluster together. `EngineSwing` holds the bells to 28 degrees a second, with hard starts and stops and no going past. Gas keeps the direction it left with, so the exhaust bends a little behind a bell that's turning. On the pad the engines try their steering from 8 to 3 seconds before lift-off (`SteeringCheck`): each side, then once round. At full swing the closest part is still 25 cm from the heavy lifter's skirt and 4 cm from the small cluster's. The large ship's four stay 59 cm from their bay's ribs. Only the solid boosters don't show it, because their bells are part of the model.
- **Engine looks: approved** by Matt on 2026-12-28, in `art/engines`. A smooth black one for the heavy lifter's booster, which has to stay the biggest because it's the strongest; a ribbed one for the other boosters and the hopper; and smooth bells for engines made for space. `art/outer-banks/engine_parts.py` makes the light copies, and `joint`, `mouthUp`, `mouth` and `rings` in `data/parts.json` say where they hang.
- **The large ship's engines: approved** by Matt on 2026-12-28 and in since `0.6.0-alpha.27`. They're the smooth space engine, 14% bigger. Their bay is 35 cm deeper to fit them.
- The medium upper stage is as long as before although its engine is about 2 m shorter, because the crew walkway stands at a fixed height. The engine hangs higher inside it instead.
- **Many more parts for the sandbox: wanted, later.** There are 58 now, 9 of them engines, mostly what our own rockets need.
- **Catch tower:** look approved. `art/tower/build.py` makes the red gantry and the raised pad, and needs the large rocket built first. A catch goes in this order: arms open, brake panels fold, arms close, the booster settles on its pins, the carriage lowers it. The arms can't stack the ship yet. It has had pins to lift by since `0.6.0-alpha.32`.
- The mid-size rocket and the heavy lifter have been cut down for the game.

## The large ship's crew

The heavy lifter's ship has a real inside, and Explore has a way up to it from the raised pad, 260 m south of the first one.

- **The way up:** climb the few steps to the lift at the side of the red tower and press E. It goes 91.5 m up to a landing. A 21 m walkway leads to a round room at the ship's door, which slides open as the lift gets there.
- **Inside:** a round main floor, 8.8 m across, with a worktop, table, equipment racks, four beds, suit lockers and a washroom, and a half-moon deck 2.7 m up with four seats at three large windows. E at the ladder climbs it, up or down. E behind the left middle seat sits down. Then both doors shut and the flight loads.
- **The flight** is the heavy lifter's own, seen from the seat, with the same keys as from the VAB. V switches between inside and outside. Any rocket from the VAB with a heavy crew deck has the seat too, and starts outside.
- **The walkway swings away during the countdown,** 120 degrees round, which takes 23 s. Space or X starts the countdown, and nothing else lights the engines on the pad. The walkway only comes to a rocket whose crew deck is right at its end and turned the right way. For any other it's already out of the way.
- **The ship stands with its heat shield toward the tower** on the raised pad (`LaunchPad.HeadingAt`), so its door is on the walkway's side.
- **Missing:** only the player's seat can be used.
- `art/ship-cabin/export.py` and `art/tower/export_walkway.py` make both for the game, on the Mac mini, and the ship's outside with its windows and door is in `art/outer-banks/heavy_parts.py`. `Solid` in the cabin's file is what people bump into, and is never drawn. `fit.py` and `walkway_fit.py` list what crosses.
- `CrewTower` holds the numbers of both ways up, `CrewWay` makes one solid on the site, and `CrewDeckModel` has the cabin, its doors and its windows.
- `-crewship -measure` goes all the way up, sits down and lifts off. On 2026-12-29 it passed on the MacBook Air at a steady 60 fps at the tower, in the cabin and in the seat, with the graphics chip busy for about 13.5 ms a frame.

## Screens, hands and your own body

In both cockpits since `0.6.0-alpha.40`. Matt approved the painted screens and asked for them as they were, changed only where the game needs it.

- **The screens** show the flight itself: which way you point and how fast you turn, the orbit over a turning Earth, the next burn, a checklist that ticks itself off, the seats, and today's plan on the tablet. `CrewReadout`, `Route` and `Bearing` work out what they say, with unit tests, and the sheets in `Flying/Screens` draw it over the approved pictures.
- **What changed from the pictures:** thruster gas is propellant, and power and water are the heat shield and the hull, because the game doesn't have the others. The signal bars are gone. "Seats back" is "Through the heat". The way up has its own checklist. A number nobody can know yet is a dash. The speed is over the ground, like on the flight screen.
- **Only for show:** pressure, oxygen and warmth stay at 101 kPa, 21 % and 21 °C. The buttons drawn on the screens can't be clicked.
- **Hands in the seat:** the right one holds the stick, which leans the way you steer. The left one reaches for the panel when you part stages, open parachutes, use the cargo door or hand over to the autopilot. There are no new keys.
- **On the ladder** hands hold the rails and feet stand on the steps. **Afloat** your body trails behind your eyes and keeps its legs out of things, and your hands take hold of whatever you pull yourself along by.
- The cabins' lamps light the suit now (`AstronautModel.InRoom`). Before, it was nearly black indoors.
- **Known:** in the large ship the buttons are at the end of the arm's reach, so the sleeve hides most of the glove while it presses.
- `Limbs` bends the arms and legs for all of this and for the kei truck. `-cargo -hands -film -measure` films it, and `-crewship -measure` has pictures of the ladder and of the capsule's seat. The large ship's seat, its cabin, the bay and the tower held a steady 60 fps on the MacBook Air on 2026-12-29, with the graphics chip busy for up to 13 ms a frame. The capsule wasn't timed.

## The large ship's cargo bay

Look approved by Matt on 2026-12-29, in the game since `0.6.0-alpha.38`.

- **The door** is two halves that pop out and slide apart round the ship, on arms that run in slots recessed in the hull. C opens and shuts it, and that takes 14 s. It only opens in orbit with the engines off, and shuts by itself 90 s before the ship falls into the air or when it heads home.
- **Three trays** slide out one at a time with X, and X again lets go of what's on the one that's out. The top and bottom ones carry a stack of ten flat satellites each, which leave one after another, and the middle one carries two survey satellites that go one at a time. They unfold their panels 25 to 45 s later and fly on by themselves. What has left no longer weighs the ship down.
- **Floating:** E in orbit gets you out of the seat. WASD, Space and Ctrl move you through the cabin, down the ladder's shaft and into the bay, and E at the seat sits you down again. Lighting the engines puts you back in the seat.
- **Missing:** the load is always the same one.
- `CargoBay` has the door, trays and satellites as times, so nothing is stored per frame. `Floater` moves a person without weight. `art/ship-bay/export.py` makes the bay and satellites for the game on the Mac mini, and `art/outer-banks/heavy_parts.py` has the outside of the door.
- `-cargo -measure` opens the door, lets go of eleven satellites, floats down into the bay and back, sits down and shuts the door. On 2026-12-29 it passed on the MacBook Air at a steady 60 fps, with the graphics chip busy for 12 ms a frame in the bay and 7 ms outside.

## Flickering

- Matt saw things flicker where parts of the rocket meet, on 2026-12-29. The shading in corners (ambient occlusion) used a noise that Unity changes every frame, which only works with a blur over time that we don't have. It now uses a pattern that stands still. With a still camera the rocket and its tower hardly change from one frame to the next now. What does is mostly the grass and the sea (`-flicker -measure`).
- Three places also had two surfaces in the same spot: the steering jets' covers on the large ship's nose, the ring between the small rocket's stages, and the end of the large ship's walkway.
- **Still there:** very thin things far away, like the towers' struts and the trees, shimmer a little while the camera moves.

## Heavy lifter

The large rocket is in the game as a stock design, `OR-3`: 101.6 m tall, 581 t, in fourteen kinds of parts that the VAB offers too.

- Fly it from Practice (Whole launch, then Heavy lifter), or open it in the VAB. It isn't under Booster landing yet, so a catch starts with a whole launch.
- X lights the sixteen engines. The second X lights the ship inside its ring while the booster's middle six burn low, and a second later the ship lets go.
- On autopilot, staged with a quarter of the booster's propellant left, it reaches a 100 km orbit.
- **The tower catches the booster.** It burns back, falls engines first on its brake panels, folds them, and comes down between the open arms at 2 m/s. They close, it settles on its two pins and swings a little, and the carriage lowers it onto its clamps. That works on autopilot, and by hand with the landing assist after a swap (Tab).
- The booster needs about a quarter of its propellant left when the stages part. In the tests the autopilot was caught with 25 to 45% left and simulated key presses with 27 to 45%. With 23% or less it ran dry on the way.
- **By hand the catch is easy to miss.** The arms only close on a booster that's within 2.5 m sideways and 4 m toward the tower in the last seconds. Simulated players who held the steering keys down all the way missed in about a third of 27 slightly different flights, and ones who tapped them and let go for the last 30 m were caught in all 27.
- The arms take up to 4 m/s down, 1.5 m/s sideways, 5 degrees of lean and 10 of turn, within 2.5 m to the east or west and 4 m to the north or south. A booster outside that falls past them and crashes.
- Closer than 40 m to the middle, the assist lines the booster up by itself while the steering keys are let go. Matt hasn't tried it yet. With the assist off, nobody has flown a catch.
- **It has its own raised pad and red tower,** 260 m south of the first pad on a new road. Water sprays in under the engines for the last 3 seconds of the countdown, and the fire comes out of both ends of the tunnel. Eight clamps let go and the fuel arm swings away as the engines light.
- The fuel arm only starts to move at ignition. A real one lets go before that.
- After a catch the booster just stands there. It can't be fueled or flown again, and the arms can't stack a ship on it.
- Falling back onto the pad ends on its deck or its slopes. The camera can go inside the pad.
- The altitude starts at zero on the pad, 12.6 m above the ground, so it jumps by that much when the rocket leaves the space over the pad.
- A 9.6 m rocket without the big engine cluster, or with something beside it that reaches down to the deck, still launches from the first pad and stands on its engines.
- The rudders on the wings and fins don't move.
- **The ship flies home** since `0.6.0-alpha.29`, once the booster is off. P (`HomePilot`) finds the pass and the burn, keeps 11 t for a landing, turns the belly to the wind and steers for where it's going to land. P again hands it over. F turns the belly to the wind by hand, and WASD leans it. With the keys let go, the assist heads for the pad.
- It steers with its wings alone while it falls: they fold back up to 70 degrees, 40 degrees a second. 14 t of propellant stay in the nose and 2 t in the tail, or it would balance too far back for the wings to hold it.
- In the test flight it pulled 1.8 g at most, glowed 0.66 out of 1 and hit the ground 221 m from the spot, at 60 fps with no slow frames. That run put the ship in orbit after staging instead of flying the climb. The climb was only flown in the simulation.
- **It lands** since `0.6.0-alpha.32` (`ShipLanding`). Below 3 km it lines up. At 300 to 450 m, or about 100 m higher for the tower, it lights all four engines at 60%, swings upright in about 4 seconds and comes down at 2 m/s. Its wings stay folded in from there, because spread out they catch as much air as two engines push.
- **What's built decides where.** Without legs it has two catch pins, on the crew deck, and goes to the tower. With legs it goes to a landing pad. `OR-5` is the same rocket with four legs on the ship, in Practice and in the VAB. The leg is the medium launcher's approved one, bent to fit a 9.6 m hull (`folding_leg_96`).
- **It goes round the tower** since `0.6.0-alpha.33`, approved by Matt from the film on 2026-12-28. In `0.6.0-alpha.32` it slid right through it, which Matt saw in the film. Now the flip carries it about 30 m past the spot, above the tower. It stays over the top while it backs up, and only sinks once it's in line with the arms. In the simulation the hull stays 9 m or more from the tower on four different returns, and the booster 10 m. `CatchTower.Room` measures that, and a test checks it.
- **The tower catches both.** Once the ship is under 60 km, a booster that was caught earlier is moved to the landing pad. It's simply put there, nothing drives it. The ship stays hanging on the arms, because it can't stand on that pad.
- **By hand, with the assist:** hold throttle up when the hint says so, or when the altitude reaches the mark on its dial, and keep holding. It flips and lines itself up, and WASD moves it. Let go and the engines stop. Without holding anything it crashes. With the assist off it's all up to the player, and nobody has tried that yet.
- In the test run the tower caught it at 2.0 m/s and 1.2 degrees of lean, and on legs it stood 4.2 m from the middle, both at 60 fps with no slow frames. That run put the ship in orbit after staging instead of flying the climb. In the simulation a whole flight works, with the booster caught first. Returns called on three different laps all landed, with 2.5 t or more left for the tower and 3.2 t on legs.
- **Heat damage** since `0.6.0-alpha.34` (`Damage`). The wind-facing side soaks up heat, worked out with the same formula as the glow. Wrong side to the wind, a ship breaks up between 20 and 60 km. Nose first too. A climb leaves the paint clean.
- **The burns are generated.** Which side, how dark and how even come from the flight's own heat, and the streaks from a number that changes with the smallest difference in how it hit the air. Two flights that are flown exactly alike burn exactly alike, since `0.6.0-alpha.35`. Matt approved the look on 2026-12-28, before each flight had its own pattern.
- **Pieces of the heat shield fly off** (`HeatShield`): 12 weak spots, somewhere else each flight, each wearing away with the heat that gets to it. Four autopilot returns of the large ship lost 1, 3, 4 and 4 in the simulation. The holes are only for looks, which Matt decided on 2026-12-28: they don't let heat in, and don't get worse. How strong the spots are is a guess.
- **Crashes explode** (`Blast`, `Wreckage`). The fireball's size and time come from NASA's measurements of real ones, and the gas is worked out on the graphics chip. Slower than 14 m/s, something tall falls over first. The tower stops what hits it, but its arms aren't solid, and stock rockets still fly through it.
- Nothing breaks from bending or from too much wind yet.
- **Crashes leave craters** since `0.6.0-alpha.35` (`Crater`, `CraterModel`, `Crater.hlsl`). The size comes from weight, speed and width by Holsapple's rule for dry sand, plus the hole that the propellant left in the tanks blows by Kinney and Graham's. A capsule without parachutes leaves about 6 m, a ship with landing fuel 10 to 18 m, and the whole large rocket with full tanks 30 to 45 m. How much of the propellant goes off is a guess. A flat, fast crash digs a long hole and throws more forward.
- No dirt moves and nothing lands in a crater. It's made once, on another thread, and shows a few frames later, behind the fire. The sea and the raised pad keep none. Matt approved the look on 2026-12-28. In the test run the full large rocket went down at 60 fps with no slow frames, 11.8 ms on the graphics chip. A new flight starts with whole ground.
- **Buildings and landing zones are spared** since `0.6.0-alpha.36`, which Matt asked for. The ground under a building or tower stays, and it doesn't get dirty. A hole in concrete is 0.4 times as wide as one in sand, which is a guess, and a hole in the sand stops at a slab's edge. Trees, fences and people standing in a hole are gone until the next flight. A pad that stays broken until it's repaired is an idea for the game loop.
- **Nothing about a crash is drawn by chance** (`Marks`). Matt's rule for the whole game, from 2026-12-28. The hole's outline, the pieces, the fire and the burns get their shapes from a number made out of the flight itself. Two test runs gave the same crater to the last digit. Engine smoke and the sound of footsteps still use ordinary random numbers.
- Called on the first two laps it's home within about an hour. Later the pad has turned away, and it can wait up to 4.7 hours, about 6 minutes at 50 times speed.
- Weights, pushes and prices are our own guesses, picked so that it flies. How much more it could carry hasn't been worked out.
- It holds 60 fps in the VAB, at liftoff and while staging. The first launch after a new build hitched once as the engines lit, 34 ms and 79 ms in two tries. The same build run again didn't, so it's probably the Mac preparing the graphics code.
- The VAB's hall is 126 m high now so it fits, and the camera backs away further.

## Medium launcher

The mid-size rocket is in the game as a stock design, `OR-2`: 68.9 m tall, 86.4 t, with 8 t of satellites.

- Fly it from Practice (Whole launch or Booster landing, then Medium launcher), or open it in the VAB.
- On autopilot it reaches a 99.6 km orbit and lands its booster 1.1 m from the middle of the pad. Forty landings from different starts all worked, with the worst miss at 1.3 m.
- A pretend player with the assist on landed all of 100 tries, 2.5 m off on average and 5.8 m at worst. The small booster lands 2.1 m off on average.
- **Matt hasn't flown it yet.** Weights, pushes and prices are our own guesses at what a rocket this size would have.
- The tower is half as tall as this rocket, and its arms stand back instead of reaching it.
- From the VAB, the nose opens in 0.8 s, a push throws the second stage out at 6 m/s, and it lights about 3.4 s after the press. Nothing the player presses lights it sooner. Those numbers are guesses, and the order comes from Neutron's payload guide.
- Practice and VAB flights part it the same way since `0.6.0-alpha.14`.
- Let go in thick air, its second stage tips over by up to 80 degrees before it lights, because it can't light inside the nose. From about 60 km up it stays within 8.
- The nose only opens when the stage below it lets go. In the VAB there's no way to see it open.
- Contracts still use the small launcher only.
- There's no capsule version yet. The model exists in Blender.
- The VAB hall grew from 80 to 160 m across and from 62 to 92 m high. It's still made of plain boxes.

## Flight screen

Matt asked for as much of the SpaceX webcast overlay as possible: its engines, speed and distance displays, and the half-circle timeline. DESIGN.md says how it works. No person has flown with it yet.

- It replaced all the text in the corners. Dynamic pressure isn't shown anymore, and neither are the kilograms of propellant or a contract's orbit limits.
- The pad and landing signs lost their names. The ring is the pad and the cross is where the booster would land.
- Several names on the timeline are hidden while their dots are close together, such as MECO next to STAGE SEP.
- The practice launch loads about a second longer, because the autopilot flies it first for the timeline.
- Screens narrower than 16:10 haven't been tried. The dials would run into the timeline at 4:3.

## Screens

Matt picked the travel poster look from two rounds of drawings: the title with a typed career slip, settings in a panel at the side, and the first loading and pause screens.

- The game opens on the title, over a live view of the pad. Starting a new career moved there from the base, and it asks first.
- Esc pauses. Leaving a flight says what it costs: nothing on the pad, the rocket once it's flying.
- Settings: sound for everything, engines, wind and buttons, full screen, a frame limit, camera shake, mouse speed, keys, and separate switches for hints and assist. Matt wants to keep working on this screen.
- It now starts in full screen. "Everything" starts at 80%, so the game is about 20% quieter than before.
- Every key is on the Controls page, in the pause menu and in Settings. The list in flight shows only the ones that do something right then, and turning hints off hides it.
- Keys 1, 2, 3 and Esc can't be changed.
- The loading rocket flickered when frames came fast. Matt spotted it. Its shape was redrawn every frame and Unity sometimes showed a half-finished copy. The menu test now looks at every frame of three loads for that.

## The painted game

Every flight and the base screen now use the look Matt picked: a model for each rocket part, the launch site, the coast, the sky and the light. The look test's own scene is gone, because the game shows the same place.

- The launch site moved from Cape Canaveral to Cape Hatteras, 35.25 north and 75.53 west. The ground there turns 8.5 m/s slower in this game, and all the flight tests still pass.
- The pad has a flame pit. Four posts and two tower arms hold the rocket until its engines light, then they get out of the way.
- An arm higher than 4 m below the rocket's tip stays swung away, so rockets under about 20 m are held by one arm.
- The noise in the look test's materials was saved wrong, so its mean was 0.26 instead of 0.5. Surfaces came out flatter than in Blender, with a few pale specks. They now match.

- The rocket parts were modeled again from the shapes in Matt's old Godot game. Every part keeps its size, weight and place, so rockets fly the same.
- The satellite launcher without its legs and fins went from about 34,000 triangles to 62,000.
- Two copies of the same part have the same streaks, so stacked long tanks match if you look closely.

Not finished:

- There are no clouds below you. The painted ones fade out by 3.5 km up. Since `0.6.0-alpha.39` they reach all the way round, without a straight edge.
- The sun follows the camera round the planet, so an orbit has no night.
- Smoke, flames and the text on screen are the old ones with their brightness adjusted.
- Land past about 400 km from the pad isn't on the map and shows as sea. The coast is drawn from about 100 points, so it's rough.

## Matt on `0.4.1-alpha`

Flown and merged. The sound is good in space, but tinny near the ground, like something metallic banging around. The engine sound has since lost its high crackle and most of what's above 300 Hz. Matt hasn't heard the new one yet. Matt hasn't said anything about the camera shake, or whether dust hides too much of the pad while landing.

## Sound recordings, for later

Matt wants real recordings, but graphics come first. The search has only started, nothing is downloaded, and no license has been checked on the file's own page. To look at first:

- NASA's Artemis audio library, https://www.nasa.gov/artemisaudio. Search results say it's free to use if it doesn't look like NASA endorses the game.
- Freesound launch recordings: Atlas V (https://freesound.org/s/244181), Falcon 9 (https://freesound.org/people/CocoaBeachProductions/sounds/248111) and a distant rumble from Canaveral (https://freesound.org/people/felix.blume/sounds/613855). Their licenses didn't show in the search.
- Sonniss GDC bundles, https://sonniss.com/gdc-bundle-license. Reported as free for commercial games. Check for engines and explosions in the file list.
- For a crash, "mechanical explosion" on OpenGameArt, https://opengameart.org/content/mechanical-explosion, listed as CC0.

## Still to hear from Matt about `0.4.0-alpha`

They said it's a good baseline coming together, without going into these:

- Is there a reason to do another contract after the first?
- Do the rocket choices feel like choices, or is there one right answer the autopilot line gives away?
- Is a crash a fair loss of money?

About flying a whole launch by hand, which they skipped in `0.3.0-alpha` because the flight mechanics hadn't changed:

- Is it too guided? They said the booster was, a bit. Is it the hints on screen, the assist doing the pointing and the throttle, or both? H turns both off together, for each half on its own.
- Is it clear when to swap halves, and does swapping ever leave them lost?
- Are the coasts too long, even 5 times faster?

How it plays, from pretend players in the tests: one player can fly every burn of both halves by swapping. The booster burns home from T+103 to 114, the orbit is rounded out from T+243 to 268, and the landing burn starts at T+298. A player who was up to 5 s late with each step, and up to 8 s early or late rounding out the orbit, still made it 30 times out of 30, and 56 of 60 with random steering all the way up. Leaving the booster alone during its landing burn crashes it, even for 1 s. Letting go of the burn home up to 3 s late can still be steered out. Starting the landing burn at 90% of the right height is a crash.

## Open to change

- Prices, pay, the $150,000 to start with, the 90% back for a booster and the 15% of room on orbits are first guesses. With the stock rocket, the first contract makes $37,240 with the booster landed and loses $6,410 without.
- Only the two radar contracts need a changed rocket. The stock one does the other three.
- Guidance: Matt flew `0.3.0-alpha.1` and said it flies good but feels a bit too guided, maybe because it's a test. Hints and the assist now have a switch each in settings, so ask which one Matt turns off.
- Speed: Matt said the hopper may be a little slow but it's hard to judge. It's 15 m/s sideways, 12 up and 10 down with the assist on. The painted launch site gives them something to judge it by, so ask again before changing the numbers.
- Engine cutting and relighting: Matt didn't notice it. It only starts after about 90 s of hovering, so check that a flight that long was flown before calling it settled. The other fix is an engine that goes down to about 15%.
- The jitter test's 0.1 pixel limit. Matt noticed no jitter, but hasn't confirmed the number.

## Works

- Flame, smoke, dust, flame light, sound and camera shake, all from one description of each engine's exhaust. Every engine has its own stream, which spreads and fades as the air thins. Smoke stops near 26 km, and space leaves a dull rumble. Dust shows when an engine is low. A crash makes a cloud. M turns the sound off, and the game remembers. It's also silent while another window is in front.
- **Mach diamonds** are worked out for every engine and every frame in `src/SpaceRace.Flight/Drawing/Plume.cs`, with tests. The first one is at x = 0.67 D √(P0 / P1): the engine's throat, the pressure in its chamber and the air's. Matt asked for that equation. How far apart they are is from Prandtl's and Pack's work on jets. So they push out from the bell when an engine lights, pull in at low throttle, stretch on the way up and are gone by about 26 km. Ripples in the pressure run down the stream and make them tremble. How big those are, how fast they run, and how fast pressure builds are guesses that look right.
- `Stream.shader` draws the streams by looking through each one in 14 steps. `Flame.shader` is only for exhaust that leaves a hot staging ring sideways. `-exhaust -measure` films the heavy lifter's engines from close by, lights them again in the air, and times it, in about a minute.
- Smoke hangs in the air as the planet turns, never goes underground, and never runs out of room in a long burn. Tests check all three.
- The full loop in Unity. A test plays it with a career of its own: it changes the rocket, calls a launch off and gets the money back, flies a contract on autopilot, gets paid, crashes the next one and buys another. The money and the save matched at every step.
- Changed rockets: all five contracts can be done on autopilot with the booster coming home. Pretend players flew six changed rockets by hand, to orbits from 100 to 200 km.
- The build screen's line about the autopilot comes from flying the whole launch in the background.
- Hopper (HP-1): up 150 m, 35 m across, lands on its legs on the mark.
- Hopper by hand, in Unity: keys, mouse, readouts, a flame, and round ground out to the horizon. It takes off, hovers, follows the camera's directions, and lands safely with the assist whether nearly full or nearly empty.
- Booster by hand, in Unity: it starts where it's let go. Pretend key presses with the assist on landed it 2.0 m from the middle of the pad. Legs swing down, grid fins fold out, and one flame of nine burns for landing. A white ring marks the pad and a yellow cross marks where it would land, at the same size from any distance.
- Satellite launcher (OR-1): lifts off, drops its first stage and fairing, reaches a 100 km orbit, releases the satellite.
- Booster on autopilot, in the simulation only: it turns round, burns back, steers on its fins and lands on the pad on one engine. 108 of 108 varied starts landed, all within 1 m of the middle and under 2 degrees of tilt.
- Whole launch by hand, in Unity: one flight from the pad to a satellite in orbit and a booster back on the pad. Tab swaps halves, P hands the current one to the autopilot, X lets a stage go. Pretend key presses flew every burn except the second stage's first, which the autopilot flew while they were with the booster. They reached a 99.8 by 99.9 km orbit and landed 3.2 m from the middle of the pad. The camera turns to face where each half has to go.
- Whole launch, in the simulation: both halves fly at once, on autopilot or with a player on either one. The autopilot can take over anywhere except in the middle of a landing burn that was let go.
- Time warp: a coasting craft moves any length of time in one step.
- A flight can be saved partway and carries on identically.
- Orbits match worked examples from Curtis and Vallado. Thrust, turning, falling, drag and the rocket equation match their formulas.

- No jitter in Unity. OR-1 or its booster was drawn with the camera 30 m away, for 300 uneven frames at each place, and 1,500 for the landing burn so it goes from lighting the engine to standing still. The last two places draw both halves. Flame, smoke and camera shake are left out, because they move on purpose. The pictures show only the three dots, on black, because the painted sky and ground really do move past. Numbers are the most anything on screen moved from one frame to the next that it shouldn't have, in pixels at 1080p. The test fails above 0.1. It also fails if the old game's way shakes less than 0.5, because then it can't see shake. That was 1 until the launch site moved. The old way is half as bad at Cape Hatteras, because 32-bit numbers round to 3 cm there and to 6 cm at Cape Canaveral.

| Place | Engine | From Earth's center | Moving camera | Real pictures | Old game's way |
| --- | --- | --- | --- | --- | --- |
| On the pad | off | 637 km | 0.0006 | 0.0124 | 2.1 |
| Lifting off | on | 637 km | 0.0005 | 0.0124 | 2.2 |
| At 100 km, falling | on | 737 km | 0.0004 | 0.0124 | 3.0 |
| In orbit at 100 km | on | 737 km | 0.0004 | 0.0124 | 3.6 |
| At Moon distance | on | 38,440 km | 0.0004 | 0.0124 | 108 |
| Booster falling at 711 m/s | off | 659 km | 0.0004 | 0.0000 | 2.2 |
| Booster landing burn | on | 638 km | 0.0004 | 0.0000 | 2.1 |
| Halves parting | on | 673 km | 0.0006 | 0.0000 | 2.6 |
| Just swapped to the booster | on | 675 km | 0.0003 | 0.0000 | 2.2 |

- Speed at 1080p in `0.5.1-alpha`, with everything drawn, drawing one frame for each refresh of a 120 Hz screen, as in play. 90 fps allows 11.1 ms. Speeds saved before `0.3.0-alpha` were drawn as fast as possible, which hid missed refreshes, so they don't compare. The numbers are in `results/`, by version.

| Flight | Slowest 1% of frames | Slowest frame | Frames over 11.1 ms |
| --- | --- | --- | --- |
| Hopper, one hop | 9.3 ms | 25.0 ms | 4 of 4,169 |
| Booster, first 12 s | 9.3 ms | 16.8 ms | 6 of 1,438 |
| Booster, last 6 km | 8.4 ms | 62.4 ms | 2 of 5,732 |
| Launch, first 15 s | 9.3 ms | 25.0 ms | 17 of 1,772 |
| Launch, halves parting | 9.3 ms | 17.2 ms | 5 of 1,629 |
| Launch, booster's last 6 km | 8.3 ms | 11.9 ms | 2 of 5,610 |

  The graphics chip was busy for 4.2 to 5.0 ms a frame. All of these ran on battery, one run each. The booster and the launch lost focus partway, because someone was using the computer.

## Not in yet

- Breaking up from wind or bending. The booster hits 22 kPa on the way down and takes no harm.
- Failures that look like failures. Matt asked for them on 2026-12-28. Exploding crashes and craters are in.
- More than five contracts, and anything to spend money on besides rockets.
- Keeping a landed booster to fly again. It turns into money.
- Wind.

## Known limits

- A booster with one long tank, or one long and one medium, can't get home on autopilot. Three long tanks crash or miss the pad by over 200 m, so they aren't offered.
- The ascent assist used to round out orbits too early when they were higher than 100 km. It now waits, and only tests have flown it that way.
- Quitting during a flight loses the rocket.
- The loop test stalled once in about 80 starts, right after the first launch was bought, and the cause isn't known. It didn't come back in 50 more. The test now stops after 15 s and says which scene it was in.
- OR-1 can't be let go in thick air. At 24 km the booster tumbled at 200 degrees a second, so the autopilot now coasts to about 37 km first. A player who separates early will still see that.
- The first stage tumbles if its engine stops above 9 kPa of dynamic pressure, which is about the first 80 s. The assist waits that out, but running out of propellant or turning the assist off doesn't.
- The used second stage disappears once the satellite is let go.
- Turning thrusters never run out of gas. The strengths of the guidance unit's and satellite's (400 and 20 N m) are first guesses, and so are the grid fins' size and grip.
- A rocket with no fins tips over in a long fall if nothing steers it, engines first or not. That's what the air does, but the hopper used to be wrongly steady.
- Sideways air forces are for slender rockets below the speed of sound and are only rough above it.
- Fixed fins don't stall or break, and they push too hard above the speed of sound. No stock rocket has them.
- Identical flights are only proven on the same computer. A Mac and a Linux machine printed the same numbers for the satellite launch, but only to the digits shown. Co-op will need an exact check, including on a PC.
- The landing at the end of a whole launch is over the 11.1 ms limit in some runs. Its slowest 1% took 9.4, 15.9, 16.7 and 16.7 ms in four runs, and 41 ms in a fifth where the window lost focus. The same landing in the booster scene is fine. The halves parting took 9.1, 16.6, 9.3 and 16.7 ms. The cause isn't known. Losing focus doesn't explain it: both 16.7 ms runs kept it. Five runs of `0.4.1-alpha` were the same mix: landing took 16.7, 9.3, 40.0, 8.9 and 9.4 ms, and parting took 16.7, 16.7, 8.9, 8.8 and 16.7 ms. The last three lost focus. `0.5.0-alpha.2` had five runs. Three were fine, with 9.3 to 11.6 ms everywhere. One landing took 43 ms at 45 fps after losing focus, and one whole run took 41 to 50 ms at 47 to 99 fps without losing it. Both slow runs were on battery, but so was a good one, and the graphics chip was busy for under 6 ms in all of them.
- `0.5.1-alpha` has had one run of each flight so far, and none was slow.
- `0.6.0-alpha.3` had two launches, on battery and without losing focus. The parting took 42.5 and 12.5 ms and the landing 41.8 and 41.6 ms. The hopper took 13.3 ms and the booster's landing 32.7 ms. The flight code isn't slower: the same landing tests used 4.4 s of processor time before this version and 4.6 s after, and vary by more than that.
- Lifting off with side boosters took from 9.3 to 16.7 ms in ten runs, and was over 11.1 ms in six. The slow frames are single missed refreshes spread over the whole lift-off. The graphics chip took 6.0 to 7.8 ms in the slow runs and 5.4 to 5.9 ms in the good ones, and why it varies isn't known. Dropping the boosters took 9.2 to 9.4 ms every time.
- `0.6.0-alpha.4` had one run of each flight, on battery, and all of them kept their slowest 1% under 11.1 ms. The VAB run lost focus.
- The new parts don't explain the slow lift-offs with side boosters. That flight was run with `0.6.0-alpha.3` and `0.6.0-alpha.4` in turn, four times each, and both averaged 27 slow frames. Both were slow in all eight runs, from 12.7 to 20.7 ms. In the full set of runs right after, the same app took 9.3 ms, so it depends on something about the computer. A first try at the parts, with 75,000 triangles, looked slightly slower, so they were trimmed.
- The stutter in booster landings hasn't come back since `0.6.0-alpha.6`, which turns on Unity's "Use MetalDisplayLink". Without it, frames sometimes began to take 16 to 42 ms and mostly kept doing so until the flight ended. The game needed about 3 ms of that. The rest was waiting for macOS to take the frame.
- The long stutters all began at about 9 or 39 seconds past the minute, so something outside the game probably sets them off. What that is isn't known. They happened on battery and on mains, with the game started as an app or directly.
- Landing with and without the display link in turn, 3 of 8 runs without it went over 11.1 ms and none of 8 with it. Neither did the two landings in the full set of runs. Those 10 all kept its slowest 1% at 8.3 ms. Only two of them were on battery, where the stutter was most common.
- With the display link, a limit of 60 on a 120 Hz screen draws about 1 frame in 11 a refresh early or late. It was 1 in 220 without. The default limit of 120 is fine. Unity's own 60 fps target was just as uneven, and skipping every second drawing broke the flight's time steps.
- `0.6.0-alpha.6` had one full set of runs, on mains and in focus. Everything timed kept its slowest 1% at 8.3 ms.
- `0.6.0-alpha.7` had one full set of runs, with the game's window behind others and never active. Everything timed kept its slowest 1% at 8.3 ms, except lifting off with side boosters: 20.8 ms, and the same in a run just before. The graphics chip took 9.6 ms a frame there, up from 6.2 in `0.6.0-alpha.6`. That rocket has none of the new parts. Whether being behind other windows makes it slower isn't known.
- `0.6.0-alpha.8` had one full set of runs and a second VAB flight. Everything timed kept its slowest 1% at 8.3 ms, except lifting off with side boosters again: 20.8 ms both times, with 36 and 27 slow frames. `0.6.0-alpha.7` had 17 and 18. The slow frames come 2 to 7 s after the engines light, and the graphics chip takes 11 to 12 ms a frame on average there, against 3 to 4 in the other flights. It was the dust: see the next line.
- `0.6.0-alpha.9` fixed the slow lift-off with side boosters. With the smoke hidden, the graphics chip took about 4 ms there. With it, up to 17. Hiding the flames, their light or the flight screen made no clear difference. In a full set of runs and a second VAB flight, all on battery, the slowest 1% of that lift-off was 8.3 ms both times, with 0 and 3 slow frames. Everything else timed was at 8.3 ms too, except the solid boosters in the second VAB flight: 11.5 ms and 13 slow frames, against 1 in the full set.
- `0.6.0-alpha.10` had one full set of runs, on battery and in the background. Everything timed kept its slowest 1% at 8.3 ms, with the water and the trench cloud drawn. An earlier build of it once took 17.7 ms while the stages parted, with 25 slow frames, while other things ran on the computer. It didn't come back in the two launches after that.
- `0.6.0-alpha.11` had one full set of runs with the small launcher and one each of the medium launcher's VAB, launch and landing, on battery. Everything timed kept its slowest 1% at 8.3 ms. The VAB flight and the medium launch lost focus. The medium launch and landing ran on a build still numbered `0.6.0-alpha.10`, and only the VAB hall, its camera and the number changed after it.
- `0.6.0-alpha.12` was timed on the MacBook Air at 60 Hz, plugged in: the hopper, the booster, the whole launch, the VAB, its flights, landing a VAB booster, and the medium launcher from the VAB. Everything kept its slowest 1% at 16.7 ms, except one lift-off from the VAB: 22.2 ms, with 3 slow frames of 296. The same lift-off had 1 slow frame in a run before it. The VAB, its flights and the booster ran just before the last change, which only hides the engine circle for craft without engines. The menus and the career loop weren't run again.
- `0.6.0-alpha.13` was timed on the MacBook Air at 60 Hz, on battery: both kinds of staging, the VAB, its flights, landing a VAB booster, and the medium launcher from the VAB. None had a slow frame. The hopper, the booster scene, the whole launch, the menus and the career loop weren't run again.
- `0.6.0-alpha.14` was timed on the MacBook Air at 60 Hz, on battery and in front: VAB flights, landing a VAB booster, the medium launcher from the VAB, both special kinds of staging, and the whole launch from Practice. None had a slow frame, except one VAB flight that lost focus and stood still for a second, so that one was run again. The whole launch reached a 99.6 by 99.8 km orbit and landed its booster 2.3 and 3.9 m from the middle of the pad.
- `0.6.0-alpha.16` was timed on the MacBook Air at 60 Hz, on battery: the heavy lifter, the medium launcher from the VAB, staging, the VAB, its flights, landing a VAB booster, and the whole launch from Practice. None had a slow frame. `-heavypad` is a new 15 s run that only takes pictures of the raised pad. The hopper and the booster scene weren't run again.
- `0.6.0-alpha.17` was timed on the MacBook Air at 60 Hz, on battery: the catch (`-catch`, new, about 3 minutes), the heavy lifter, the medium launcher from the VAB, staging, the VAB, its flights, landing a VAB booster, the hopper, the booster scene and the whole launch from Practice. The slowest 1% was 16.7 ms everywhere. The hopper and the VAB had 2 slow frames each, up to 70 ms. A second try at those two ran far too slowly to finish, for a reason nobody has found, and was stopped. The menus run passed, and the career loop wasn't run again.
- `0.6.0-alpha.18` was timed on the MacBook Air at 60 Hz, on battery, with `-walk`: no slow frames while running or looking round, and the graphics chip took 12.9 and 11.4 ms. That run was still numbered `0.6.0-alpha.17`, and only the number changed after it. The hopper had no slow frames either. The launches, the VAB, the menus and the career loop weren't run again.
- `0.6.0-alpha.19` was timed on the MacBook Air at 60 Hz, on battery: walking, the hopper, the booster scene, the whole launch from Practice and the heavy lifter. The only slow frame was one of 34 ms as the heavy lifter lifted off. The graphics chip takes about as long as before. The menus run and the pictures of the raised pad passed too. The VAB ran on a build that differed only in how far the camera sees, with no slow frames. VAB flights, staging, the catch, the medium launcher and the career loop weren't run again.
- `0.6.0-alpha.23` was timed on the MacBook Air at 60 Hz: the way up the crew tower, the crew launch to orbit, walking, driving, the whole launch from Practice, the heavy lifter, the booster scene, the hopper and the VAB. All ran at 60 fps, and the graphics chip took at most 13.6 ms. Four runs had 1 to 4 slow frames, up to 66 ms: the launch while landing, the hopper, the heavy lifter and the crew launch. Two crew launches up to 30 km had none. One crew launch fell to about 6 frames a second near orbit and gave up. The next one, with its window left uncovered, passed. The menus run and the pictures of the raised pad passed too.
- `0.6.0-alpha.24` was timed on the MacBook Air at 60 Hz, on battery: the heavy lifter's engines from close by, the heavy lifter, the booster scene, the VAB's flights, staging, the crew launch and the hopper. All kept 60 fps, with one frame of 33 ms in the heavy lifter's flight, and the graphics chip took at most 13.4 ms. The hopper froze once for 221 ms as its engine lit, probably because the graphics chip was getting the new shader ready. Now each rocket draws one stream too small to see as soon as it appears. That fix is built but hasn't been flown.
- `0.6.0-alpha.27` was timed the same way, only on the large ship from 17 m while it steers: no slow frames, 16.8 ms at worst, and the graphics chip took 11.9 ms. Add `-ship` to `-swing -measure` for that. The heavy lifter went from about 283,000 triangles to 325,000, and hasn't been timed on the pad since.
- `0.6.0-alpha.26` was timed on the MacBook Air at 60 Hz, on battery, only on the heavy lifter from 38 m while it steers: no slow frames, 16.8 ms at worst, and the graphics chip took 12.9 ms. `-swing -measure` repeats it and saves films of the swinging as numbered pictures, in under two minutes.
- Until `0.6.0-alpha.26` the booster's autopilot corrected its drift over the catch tower faster than it can lean, so its engines went round at their full 6 degrees for the last 12 seconds. It corrects half as hard now and comes in nearly still. Steered by hand, the engines still work hard there.
- `0.6.0-alpha.25` wasn't flown or timed: the one run opened covered by other windows and stopped. The unit tests pass, and pictures made in Unity without a window show every rocket put together right. The heavy lifter is about 283,000 triangles.
- A test window that opens fully covered by other windows only gets 3 frames a second from macOS, and the run stops with "Waited 15 s and 45 frames". Run it again.
- On a 60 Hz screen the launch test takes 5 minutes, so give it 480 s.
- The career loop test now takes 106 s, because launches load longer.
- Test windows open behind the others and never take focus or the mouse, because Matt works on the same computer.
- Every flight still has a few frames that miss a refresh, and one hopper run had a single frame of 91 ms.
- Once, the base screen opened with all its text stretched into tall white streaks. 32 more starts didn't repeat it, and the cause isn't known. Matt is happy to leave it, since the fonts and screens will change.
- The text on screen is rewritten ten times a second. Writing it every frame, along with working out the landing in the same frame as the flight step, missed 37 of 1,601 refreshes just after the halves part and 709 of 4,925 while landing.
- Letting the satellite go before it's in orbit loses it, and nothing stops a player pressing X twice.
- Buildings are only solid on foot. A rocket flies straight through them.
- The ground is rebuilt after every 500 m of travel, which takes 3 to 4.5 ms of one frame.
- The jitter test only counts points on screen, which 0.2.0-alpha didn't, so the two versions' moving camera numbers don't compare. Its pictures are coarse: a real 0.1 pixel nudge reads as 0.13.

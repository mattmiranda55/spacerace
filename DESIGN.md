# Design

What's decided. When a decision changes, replace it here instead of adding to it.

## The game

- It's a spaceflight and space exploration simulator: the player joins the space race. Launching, flying and landing rockets come first. Other species and colonies are the reason to go farther.
- It's played in first person, except in flight, while building and on screens like those.
- The space coast is a place to get around in, with a small kei truck to drive. Mission control and the VAB are separate buildings. Ground crew work there, and astronauts come along on missions.
- Boosters land on proper landing zones, which can be upgraded to get more of them, and on droneships at sea.
- Farther out: space stations, satellites for exploration and communications, landings on the Moon and planets, rovers and space planes.
- Around it: contracts with a loose story, a full skill tree, a tutorial, an intro and a sandbox.
- Matt set this out on 2026-12-27 and picks what gets built next. The core mechanics have to be solid before the loop is built on them.
- Solo comes first. Co-op is a bonus after 1.0 and never pays better or holds anything solo players can't get.
- Basic autopilot is there from the start, so one player can land the booster while it flies the other half.
- A failed flight costs money and a quick retry. It never ends a save.
- Pacing is open until there's a full loop to playtest.

## Flight

- Earth is 1/10 size (637.1 km radius) with full gravity, and turns once in 8 hours. Space starts at 70 km.
- Orbits feel one body's gravity at a time.
- A rocket is one rigid body. It turns according to its real weight, balance and thrust.
- Assists are set per player.
- Listed thrust is at the pressure an engine is tuned for. Propellant flow never changes with altitude; thrust does.
- A decoupler leaves with the stage below it, and that stage flies on as a craft of its own.
- Stages part where the air is too thin to turn them over: the engine cuts off, the rocket coasts up nose first, then lets go.
- A launch starts with an 8 second countdown: the engines try their steering, and the last 3 seconds are for the water. The flight stands still for it, so a countdown never changes how a rocket flies.
- The booster lands on its own pad 150 m north of the launch pad, on one engine of its nine. All nine at their lowest would push with about seven times its weight.
- The player can swap between the two halves at any moment. The autopilot flies the other one, and takes over from wherever it was left.
- On the way up, burns start with one press and stop with another. With the assist on, the first stage waits to stop until the air is thin enough, because in thicker air it always tumbles.
- Three launchers come ready made: the satellite launcher, 1.6 m wide, the medium launcher, 4.6 m wide, and the heavy lifter, 9.6 m wide at the ship and 14.3 m at the skirt. The medium one's nose is two halves that swing open, let the second stage out and shut again. It never comes off, so the booster lands with it, and there's no fairing to drop.
- The booster holds still until its nose is shut, or it would hit the stage that's leaving.
- The medium launcher parts the way Neutron does, because Matt didn't think this size needs hot staging: engines off, nose open, a push throws the second stage out, and that lights once its bell is past the hinges.
- Small stages part the way Electron's do: engines off, a push apart, and a few seconds' wait before the upper engine lights by itself. Where the air could turn the stage over, it doesn't wait. Matt picked that after reading its payload guide.
- The heavy lifter flies as a rocket from the VAB, in Practice too, because only those can hot stage. It has no contracts yet.
- Hot staging is for the heavy lifter, and for small rockets with the ring from the VAB. The upper engine lights inside an open ring while the booster still burns low, and a second later its exhaust pushes the booster away. A second press lets go sooner.
- Landing steers by how long the rocket takes to turn. A long booster answers later, so both the autopilot and the assist correct it more slowly and get it slow higher up.
- The pilot chooses when to burn. The assist points the rocket and works the throttle, but a landing burn that starts too late is a crash.
- A booster with pins and no legs goes to the red tower. The arms work by themselves: they close for one that's coming down slowly in their reach, and open again if it strays. They follow it up to 2.5 m to either side, so the last meters don't have to be perfect. The limits are in `CatchTower.cs`.
- Brake panels fold for every burn, because the air on them is stronger than the engines can steer against.
- Landing on legs: up to the legs' own limit downward (10 m/s for fixed lander legs, 8 for folding ones, which have to be down), 3 m/s sideways, 10 degrees of tilt.

## The loop

- Take a contract, change a stock rocket to suit it, launch, bring the booster back, get paid. The game saves itself.
- Rockets are built in the VAB, in 3D, the way Kerbal Space Program does it. Nothing has a set place: a part joins another end to end, or sticks anywhere on its surface, at any height and angle. See "Building" below.
- The rockets we've built are only a starting point. The sandbox gets many more parts than theirs, with several engines and shapes in each size to choose from, like Kerbal Space Program. Players may build things that don't fly, and those crash. Parts for space planes come later, once rockets fly and look right.
- Rockets from the VAB fly as practice, from the pad. Career launches still use the base screen's few choices on a stock rocket: tanks for each stage, and whether the booster has legs and fins.
- The build screen shows what the autopilot would manage with that rocket, by flying it. Nobody has to know rocket equations to find out it's too small.
- The satellite belongs to the customer. The player pays for the rocket and its propellant.
- A contract pays when the satellite is let go in the right orbit, give or take 15% of its height.
- A booster that lands in one piece gives back 90% of its price, wherever it lands.
- Money can go below zero, with no interest, and the player can always launch again.

## Building

- The VAB is a hall you go into. The camera goes round the rocket, up and down, and closer. The rocket hangs in the air while it's built.
- The first part starts the rocket, and every other part holds on to the one it was stuck to. Picking up a part takes everything it holds.
- Parts left in the air stay there, but aren't in the rocket.
- Symmetry places 1, 2, 3, 4, 6 or 8 copies round the part they're on. Whatever goes on one copy goes on the others.
- Snapping rounds angles to 15 degrees and slides to 10 cm. It can be switched off.
- Keys follow Kerbal Space Program where it has one: Q E W S A D turn, Shift for small turns, X symmetry, C snapping, Alt-click copies, scroll goes up and down.
- Parts are on the left edge and stages on the right. Pictures and numbers do the talking: names only show on hover, and there are no descriptions.
- The rocket works out its own stages: lower engines first, then each split with the engine above it, then the fairing, then the satellite. Once the player moves something, their order is kept and saved, and new parts find a place in it.
- Stages have two views with a button to switch: a stack of pictures, and the rocket pulled apart where it splits.
- Three dots show where the rocket balances (yellow), where its engines push (purple) and where the air pushes when it leans (blue). Blue below yellow flies straight on its own.
- The rules for sticking parts together are in the simulation's code, not Unity's, because flying a free-form rocket needs the same places.
- Flight goes by where each part sits: weight and balance, drag, every engine's push, and which tanks feed which engines. Tanks joined end to end drain together, and nothing flows across a decoupler.
- One key fires the next stage. The rest runs by itself: a stage that lets go gets clear before its engine lights, a hot staging ring lights first, and a nose opens first. An engine still covered by a decoupler waits until it's clear.
- The air pushes on each fixed fin by itself, where it sits and at the angle it's turned to. Fins low down keep a rocket pointed into the wind, and crooked ones make it spin.
- A side coupler goes on the side of anything and holds a booster by its side. It stays behind when the booster goes. With snapping on, the booster lines up straight out from it.
- The assist holds a built rocket's nose near enough to the airflow that it can always come back. How near depends on the rocket: fins and strong engines allow more.
- The player can swap to any dropped piece that can be steered. A booster with legs lands itself when nobody flies it, and the rocket goes on to orbit when the player leaves it.
- A rocket needs something aboard to steer it, like a guidance unit. Without one it goes where it points.
- The parts come from Matt's list. Solar panels, batteries, heat shields, capsules and docking gear come in when power, heat, crew and docking do something.

## The station

- Orbit starts empty. The first station part the player launches is the station, and what they launch stays there between flights.
- There are ten parts: a node, a short and a long lab, a side room, a living room, a big window, a truss, a solar wing, a radiator and an arm. Each fits on a rocket, and every port is the same size, so any part goes on any port. Nothing about the shape is set.
- A part rides on the rocket's last stage, and the player steers that in, by hand or with the autopilot.
- The robot arm catches a new part and puts it on a port, and carries people along on spacewalks. The player steers its hand with the docking keys, or the autopilot does the whole job. It's run from the ship, or from controls in the station's window. It has a hand at both ends and walks along the station from post to post. It doesn't move parts that are already joined, and it doesn't catch the crew capsule.
- To ride the arm, someone outside by the airlock calls it over, carries the foot plate from the hull to its hand and straps in. They steer it from there. The plate hangs next to the airlock's hatch when nobody rides, so they get off there too.
- In the window room the arm's three screens are live: the arm from the side, and what its two cameras see.
- It aims for the nearest free port, and a key steps to the next. A part turns in quarters and locks in straight.
- Once docked, the player lets go of the stage. It flies itself away, burns its engine and burns up in the air. The player can still swap to it and fly it.
- Wings, radiators and soft rooms open by themselves once the stage is gone.
- Crews float from the docked capsule through every room. Hatches open by themselves for someone close, as long as there's a room on the other side, and shut behind them. Each room has its own up.
- The side room is the airlock. The whole room lets its air out, and a wide hatch in its floor goes outside, big enough for someone wearing a jet pack. E lets the air out and in, like in the large ship, and it takes about 25 seconds.
- Outside the station people pull themselves along it by hand, which uses no gas, or fly on the suit's jets or a jet pack.
- The lamps on the spacewalk helmet are on whenever someone is outside, and shine where they look. They dim for close work and get stronger and narrower for what's farther away, like good headlamps.
- The living room has a port at each end, so its two windows are in its sides. Two labs of the same size look the same inside. Different kinds can come later.

## Engine and speed

- Unity 6.7 LTS, URP, C#. Stay on 6.7 until Unity 7 settles.
- Target: 60 fps at 1080p on an M4 Mac mini. Every version is timed. While no M4 is free, hold 60 fps at 1080p on the M5 MacBook Pro or Air instead. That's a stand-in, not proof, because the M4 is slower. Speed numbers come from saved results with a date, version and machine.

## Code

- The simulation doesn't know about Unity, so it can be tested on its own. It targets .NET Standard 2.1 and C# 9 because Unity does.
- Flight steps are 0.02 s, always. A slow computer flies the same flight.
- Everything that changes in flight is in `FlightState`. Players and autopilots use the same controls.
- The simulation's world is right-handed with Z north; a rocket's nose is its +Y. Unity is left-handed, so the drawing code converts, in one place.
- Files stay small.

## No jitter

- Real positions are 64-bit. The camera is the zero point for everything drawn, every frame. Subtract in 64-bit first, then convert to 32-bit (`CameraRelative`).
- Rocket parts are placed relative to their rocket.
- One order every frame: flight, then camera, then everything drawn. Smooth between flight steps.
- Everything loads behind the loading screen.
- Model surfaces are never in the same plane: at least 1 cm apart.

## Art

- The look is 1960s space age with realistic light and materials: red lattice towers, saucers and domes, cream and bare metal rockets with orange tips and a black and white check. It should look like a place that could have existed.
- The launch site is a made-up space coast in North Carolina, where the game is made: Outer Banks dunes, sea oats, pines, sand fences, and a lighthouse with a black and white spiral.
- Blender scripts in `art/` make the models, and Unity draws them with one shader that mixes two colors by noise. The sky and the film look are pictures saved from Blender, so Unity does no work for clouds. The scripts are the source: change them and export again, don't edit the exported files.
- Every rocket part has its own model, made to stack with any other. Folded landing legs double as tail fins. A new part in `data/parts.json` needs a model in `art/outer-banks/parts.py`, or the game stops with an error.
- Parts for the 4.6 m rocket live in `art/outer-banks/wide_parts.py`. They're lighter copies of the approved models in `art/rockets/mid`, so a change to the look goes into both.
- It's always late afternoon under the camera, all the way round the planet. The sky, its light and the haze are worked out from the camera's height, so the air turns bluer on the way up and black with stars in space.
- The planet is colored from a small map of the real coast, drawn by hand from latitudes and longitudes. The modeled launch site takes its place for about 400 m round the pad.
- The first launch pad works like a Falcon 9's. Two stacks beside the rocket pour water onto the pad for the last 3 seconds of the countdown, and a trench carries the exhaust out of one side as a white cloud. The trench's and stacks' places are written down twice, in `LaunchPad.cs` and `art/outer-banks/scene.py`, so change both.
- The heavy lifter has a pad of its own, 260 m south of the first, with a sloped base and a red tower. It rests in a hole with its skirt on eight clamps, a ring of nozzles sprays water in under the engines, and a tunnel lets the fire out toward the sea and inland. `art/outer-banks/heavy_pad.py` is a lighter copy of the approved look in `art/tower`, and `LaunchPad.cs` and `HeavyPadModel.cs` have the same sizes, so a change goes into all of them. `CatchTower.cs` has the arms' sizes too.
- A rocket from the VAB uses the raised pad when its base is wider than 10 m and nothing beside it reaches lower than the pad's deck. Everything else uses the first pad.
- The simulation's ground is flat except on the raised pad. A `GroundSite` can have a height, and `LaunchPad.GroundUnder` says how high the ground is under a point. The towers and buildings aren't solid.
- Smoke, flames, water and shake are only for looks. They read the flight and never change it, and smoke is kept in 64-bit numbers like everything else that's drawn. Big puffs in front of each other are the most expensive thing on screen, so use few thick ones.
- Engines, crashes and stages parting will use real recordings, because the ones made in code sound tinny near the ground. Wind stays in code. Code also sets how loud and how muffled everything is, from throttle, distance and air. Each recording needs a license that allows selling the game, and its source and license get written down here in the repo.
- Menus look like a 1960s travel poster: crooked orange signs in script, teal panels with a mustard edge, and round buttons. Fonts are Jost, Yellowtail and Courier Prime, which are free to use in a game that's sold. Their licenses are in `game/Assets/Menus/Fonts` and go out with the app.
- Rocket parts take their shapes from Matt's old Godot game: ribbed tank ends, hatches, clamps, painted words, hooped engine bells. They're modeled again here at this game's sizes and in its colors. The old files aren't used, and neither is any of the old game's code.
- Everything on a rocket is our own design. In the old game the nuclear generator, two dishes and the small thrusters were cut from NASA models, so those get designed from scratch to match the rest. The small thrusters are done.
- Rockets look used. Dirt gathers under seams and runs down in streaks. The model says where the seams are, and the shader does the rest.

## Menus

- Title, loading, settings, keys and pause use the poster look. The VAB uses it too. The base keeps its plain look for now.
- Everything in flight stops while paused, sound too. Each way out of a flight says what it costs.
- Full screen draws 1,080 lines whatever the screen has, because that's the size the speed target is for.
- **Not built yet (Matt, 2027-01-01):** the changing list of keys in the top right corner goes away. Instead a prompt pops up at the thing itself when someone gets close: E to open at a door, E to put on at a jet pack. Still to ask Matt: where the keys go that don't belong to a thing, like moving or flying the arm.
- A setting counts at once. There's no button to apply it.
- A menu shape that moves is drawn once and then moved. Unity can show a half-finished copy of one that's redrawn every frame, and it flickers.
- Two controls never share a key. Picking one that's in use swaps the two.

## Flight screen

- It's laid out like SpaceX's launch webcasts: engines, speed and height in the bottom corners, and a clock under a half-circle timeline between them. The colors and fonts are the game's own.
- The booster is on the left and the second stage on the right. The one the player is flying has its name in mustard. A rocket from the VAB has its highest and lowest point on the right, until a booster comes home on the left.
- Engines are drawn where they are on the rocket, seen from below. Filled means burning, a bright ring means ready. The ring around them all is the propellant left, and the lever beside it is the throttle.
- Mustard is for what the pilot has to act on: the throttle, vertical speed, how high the path goes, how far the booster would miss by, when to start the landing burn, and propellant to leave in.
- The timeline comes from the autopilot flying the same rocket in the background. When the player is late, everything still to come moves back. Nobody knows when the player will fire a VAB rocket's stages, so those wait at even distances.
- Names on the timeline never overlap. The less important one hides.
- Speeds are in km/h, like the webcasts.
- Nothing on it may blink. The hopper test looks at every frame of 16 s of flight for that.

## Versions

Each version is played or checked before the next one starts, and gets an entry with a picture or two in DEVLOG.md.

| Version | What it adds |
| --- | --- |
| `0.1.0-alpha` | Flight simulation, numbers only |
| `0.2.0-alpha.1` | Jitter test: grey rocket and camera on the pad, at 100 km, in orbit, at Moon distance |
| `0.2.0-alpha` | Hopper you can fly, in grey boxes |
| `0.3.0-alpha.1` | Land the booster by hand, starting where it's let go |
| `0.3.0-alpha` | Launch to orbit and booster landing, 60 fps through lift-off |
| `0.4.0-alpha` | Full loop: contract, build, launch, recover, get paid, save |
| `0.4.1-alpha` | Flame, smoke, sound and camera shake |
| `0.5.0-alpha.1` | Look test: the launch site in Unity, standing still, timed |
| `0.5.0-alpha.2` | Painted rockets, launch site, planet and sky in every flight |
| `0.5.1-alpha` | Title, loading, settings, keys and pause screens |
| `0.6.0-alpha.1` | VAB you can go into and build in freely. Its rockets don't fly yet |
| `0.6.0-alpha.2` | New VAB screen with almost no text, and staging in two views |
| `0.6.0-alpha.3` | Rockets from the VAB fly, with stages in the player's order |
| `0.6.0-alpha.4` | Rocket parts modeled again from the old game's shapes, with dirt and streaks |
| `0.6.0-alpha.5` | Fixed fins that steady a rocket, and side couplers for boosters |
| `0.6.0-alpha.6` | Steady frames on Macs, with Unity's Metal display link |
| `0.6.0-alpha.7` | Two solid boosters and three more noses |
| `0.6.0-alpha.8` | Flight screen laid out like a launch webcast, with a timeline |
| `0.6.0-alpha.9` | Smoke that's cheaper to draw |
| `0.6.0-alpha.10` | Water deluge, flame trench, countdown and a landing pad |
| `0.6.0-alpha.11` | A mid-size launcher, 4.6 m wide, with a nose that opens and stays on |
| `0.6.0-alpha.12` | An assist, an air marker and swapping to dropped boosters, for rockets from the VAB |
| `0.6.0-alpha.13` | Hot staging, and a nose that opens before the second stage leaves |
| `0.6.0-alpha.14` | Small stages move apart before the upper engine lights, and Practice parts rockets like the VAB does |
| `0.6.0-alpha.15` | The heavy lifter, 101.6 m tall with sixteen engines, flying and hot staging |
| `0.6.0-alpha.16` | The heavy lifter's raised pad and red tower |
| `0.6.0-alpha.17` | The tower catches the heavy lifter's booster |
| `1.0.0-beta.1` on | All features in; playtesting, pacing, art |
| `1.0.0` | First satellite in orbit, booster landed and reused |
| `1.1.0` | Co-op |
| `2.0.0` | Crew, docking, Moon |

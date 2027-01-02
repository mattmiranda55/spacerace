# Development log

One entry for each version, oldest first, with a picture or two. [STATUS.md](STATUS.md) has the measurements and known problems.

## 0.1.0-alpha: flight simulation (2026-12-22)

Numbers only, so there's nothing to look at. A hopper goes up 150 m, across, and lands on its mark. A launcher drops its first stage and puts a satellite in a 100 km orbit. Both match textbook formulas.

## 0.2.0-alpha.1: jitter test (2026-12-22)

The first pictures. The old game shook when the rocket was far from the middle of its world, by up to 103 pixels at Moon distance. The new math moves less than 0.01 pixels anywhere. The colored dots are what the test tracks.

Matt: "yeah wow the new math looks so much better."

![The launcher on the pad](devlog/0.2.0-alpha.1-pad.jpg)
![The launcher at Moon distance](devlog/0.2.0-alpha.1-moon.jpg)

These were taken one version later, so the launcher already has its grid fins, folding legs and nine flames.

## 0.2.0-alpha: hopper (2026-12-22)

The first rocket you can fly. With the hover assist on, it holds still when you let go of the keys.

Matt: "i didnt think it was bad. its a really good baseline." It may be a little slow, but there was nothing nearby to judge speed by.

![The hopper climbing](devlog/0.2.0-alpha-hopping.jpg)
![The hopper back on the ground](devlog/0.2.0-alpha-landed.jpg)

These were taken one version later too, with the grey buildings that were added to show speed and size.

## 0.3.0-alpha.1: booster landing (2026-12-22)

The launcher's first stage, from the moment it's let go 37 km up. You burn back toward the pad, fall, steer with the grid fins, and land on one engine of nine. A white ring marks the pad and a yellow cross marks where you'd come down.

Matt: "flies good. feels a bit *too* guided though."

![Burning back toward the pad](devlog/0.3.0-alpha.1-burning-back.jpg)
![The landing burn](devlog/0.3.0-alpha.1-landing.jpg)

## 0.3.0-alpha: whole launch (2026-12-22)

Lift-off to orbit, and the booster back on the pad, in one flight. You fly one half while the autopilot flies the other, and Tab swaps between them.

Matt hasn't flown this one yet. Only pretend players have.

![Lifting off on nine engines](devlog/0.3.0-alpha-lifting-off.jpg)
![The booster just after it's let go, with the second stage pulling away](devlog/0.3.0-alpha-parted.jpg)

## 0.4.0-alpha: full loop (2026-12-22)

A reason to launch. You take a contract, change the rocket to suit the satellite, pay for it, fly it and get paid. A booster that lands gives most of its price back, so landing it is where the money is. The base screen flies your rocket on autopilot in the background and tells you how it would go.

Matt's verdict: a good baseline coming together.

![The base after the first contract](devlog/0.4.0-alpha-base.jpg)
![A rocket that's too small for its contract](devlog/0.4.0-alpha-too-small.jpg)

## 0.4.1-alpha: flame, smoke, sound and shake (2026-12-22)

The rocket is still grey boxes, but now it burns. Flames are narrow and bright in thick air, and spread out and fade on the way to space. Smoke trails behind, dust blows across the pad, and the camera shakes with the engines. All the sounds are worked out in code from random numbers.

Matt's verdict: the sound is relatively okay. It's good in space, but near the ground the engines sound tinny, like something metallic banging around.

![Lifting off through smoke and dust](devlog/0.4.1-alpha-lift-off.jpg)
![The second stage lights just after the booster is let go](devlog/0.4.1-alpha-parting.jpg)
![The booster coming down on one engine](devlog/0.4.1-alpha-landing.jpg)

## 0.5.0-alpha.1: look test (2026-12-22)

The first finished-looking place, standing still. Matt picked the look from four Blender mockups: 1960s space age with realistic light. They live in North Carolina, so the launch site is on a made-up space coast there, with dunes, sea oats, pines and a striped lighthouse. The game's own flights still use the grey boxes.

Matt's verdict on the mockup, before the move to North Carolina: "thats it. thats the winner."

![The launch site from the dunes](devlog/0.5.0-alpha.1-postcard.jpg)
![From above, with the sea behind](devlog/0.5.0-alpha.1-from-above.jpg)
![Looking up from the pad](devlog/0.5.0-alpha.1-on-the-pad.jpg)

## 0.5.0-alpha.2: the painted game (2026-12-23)

The grey boxes are gone. Every rocket part has a painted model, and every flight starts from the launch site on the Outer Banks. Two tower arms and four posts hold the rocket, then let go when the engines light. On the way up you see Pamlico Sound and the coast, the sky turns dark, and space has stars and a blue line of air round the planet.

The launch site moved from Cape Canaveral's latitude to Cape Hatteras. Nothing else about how rockets fly has changed.

Matt hasn't flown this one yet.

![The base, with the rocket held by the tower](devlog/0.5.0-alpha.2-base.jpg)
![Climbing past 7 km, with Pamlico Sound below](devlog/0.5.0-alpha.2-climbing.jpg)
![The second stage on its way to orbit](devlog/0.5.0-alpha.2-space.jpg)
![The booster landing by the lighthouse](devlog/0.5.0-alpha.2-landing.jpg)

## 0.5.1-alpha: title, loading, pause and settings (2026-12-23)

The first real screens. They look like a 1960s travel poster, with crooked orange signs and big round buttons. Matt picked them from drawings: "title 2, settings 1, loading and pause kept the same." The game now opens on a title over the launch site, with a typed slip showing how the career is going. Esc pauses a flight, and every key can be changed.

Matt saw the loading screen first and it wasn't good: "it flickers like crazy". The rocket on it was being redrawn every frame and sometimes came out broken. It's drawn once now.

![The title, with a career going](devlog/0.5.1-alpha-title.jpg)
![Loading](devlog/0.5.1-alpha-loading.jpg)
![Paused on the way up](devlog/0.5.1-alpha-pause.jpg)
![Changing keys](devlog/0.5.1-alpha-keys.jpg)

## 0.6.0-alpha.1: the VAB (2026-12-23)

A hall you go into to build rockets in 3D, after Kerbal Space Program. Parts stick end to end or anywhere on another part, at any height and angle, with copies round the rocket. It's a first try: the hall is plain boxes, and rockets built here can't fly yet.

![Side tanks and fins on a rocket, with a loose part in the air](devlog/0.6.0-alpha.1-building.jpg)
![The satellite launcher in the VAB](devlog/0.6.0-alpha.1-launcher.jpg)

## 0.6.0-alpha.2: staging, and a VAB with less text (2026-12-23)

Matt liked the VAB enough to work with, but wanted parts on the left edge, stages on the right, and no more explaining everything. Two ways to show stages were both good, so there's a button to switch between them. Rockets sort themselves into stages, and dragging changes the order.

![Stages as a stack of pictures](devlog/0.6.0-alpha.2-stack.jpg)
![Stages on a rocket pulled apart](devlog/0.6.0-alpha.2-split.jpg)

## 0.6.0-alpha.3: rockets from the VAB fly (2026-12-23)

A rocket button in the VAB takes whatever is standing there to the pad. It balances, burns and drags by where each part sits, and one key fires each stage in the order set in the VAB. Side boosters can light together and drop together. The satellite launcher built from parts flies the same as the stock one, tumbles and all.

It's flown by hand only, with nothing helping. A tall rocket with no fins flips if you swing the nose hard more than about 3 s after lift-off.

![Two side boosters lifting off](devlog/0.6.0-alpha.3-boosters.jpg)
![The boosters let go and the middle engine lit](devlog/0.6.0-alpha.3-parting.jpg)

## 0.6.0-alpha.4: rocket parts from the old game (2026-12-23)

Matt: "the one thing we did right in my godot game is the models." So every rocket part was modeled again from the old game's shapes: ribbed tank ends, hatches, a clamp band on the decoupler, pumps and pipes over the engine bells, and painted words. They got this game's cream, bare steel and black checks, and they look used, with dirt under the seams and streaks down the sides.

Nothing about how they fly changed. The old game's parts cut from NASA models will be designed from scratch when they're needed.

![The second stage's engine in its truss, in Blender](devlog/0.6.0-alpha.4-close.jpg)
![The satellite launcher in the VAB](devlog/0.6.0-alpha.4-vab.jpg)
![Side boosters let go](devlog/0.6.0-alpha.4-parting.jpg)

## 0.6.0-alpha.5: fins and side couplers (2026-12-23)

Two new parts, both from shapes in the old game. A fin steadies a rocket: the air pushes on each one where it sits, so they work in any number and at any angle, and crooked ones make it spin. A side coupler holds a booster by its side and lets go of it with the next stage.

A small rocket with nothing to steer it tumbles 5 s after lift-off. With four fins it climbs straight to 3.5 km before it tips over, and with six it stays straight. The satellite launcher can now be swung hard while it climbs, if it has fins.

![Two boosters with fins on the pad](devlog/0.6.0-alpha.5-pad.jpg)
![Building it in the VAB](devlog/0.6.0-alpha.5-vab.jpg)
![A side coupler up close, in Blender](devlog/0.6.0-alpha.5-coupler.jpg)

## 0.6.0-alpha.6: the landing stutter (2026-12-23)

Booster landings sometimes went from 120 frames a second to about 55 and stayed there until touchdown. The game was only working for 3 ms of each slow frame. The rest was spent waiting for macOS to take it, and the long stutters all started at about 9 or 39 seconds past the minute.

Unity has a setting for pacing frames on Macs that comes switched off. With it on, all ten landings held 120. Nothing looks different, so there's no picture for this one.

## 0.6.0-alpha.7: solid boosters and noses (2026-12-23)

Two solid boosters and three noses, modeled from the old game's shapes in this game's colors. A solid booster is segments pinned together over a flared skirt. Once it's lit it burns flat out until it's empty: no throttle, no off switch. Two long ones on side couplers lift a rocket that can't get off the pad on its own engine.

The noses are a curve, a cone and two cones stacked. They all drag less than the blunt one.

![Two long boosters burning](devlog/0.6.0-alpha.7-burning.jpg)
![Building it in the VAB, with the new noses in the list](devlog/0.6.0-alpha.7-vab.jpg)
![Empty boosters let go](devlog/0.6.0-alpha.7-parting.jpg)
![The boosters and noses in Blender](devlog/0.6.0-alpha.7-blender.jpg)

## 0.6.0-alpha.8: a flight screen like a webcast (2026-12-23)

Matt: "i want to take as much inspiration from the SpaceX webcast overlay as possible." So the lines of text in the corners are gone. Each half of the rocket has its engines, speed, height and propellant in a bottom corner, and between them a clock sits under a half-circle timeline.

The timeline is real. The autopilot flies the same rocket in the background first, and its times become the dots. Fly late and the rest of the dots move back.

![Climbing, with the timeline ahead](devlog/0.6.0-alpha.8-climbing.jpg)
![Both halves flying](devlog/0.6.0-alpha.8-both-halves.jpg)
![The landing burn](devlog/0.6.0-alpha.8-landing.jpg)
![Solid boosters from the VAB](devlog/0.6.0-alpha.8-vab.jpg)

## 0.6.0-alpha.9: the slow lift-off (2026-12-23)

Rockets with liquid side boosters dropped frames for a few seconds after lift-off. Flying the same launch again and again with one thing switched off each time pointed at the dust. This rocket climbs slowly, so it stays low and keeps blowing dust off the pad, until the puffs in front of each other add up to about 80 screens to draw every frame.

Puffs are hexagons now instead of squares, which leaves out their empty corners. There are half as many dust puffs, each one thicker. The worst second went from 11 to 17 ms on the graphics chip to about 5 or 6.

![Dust with half the puffs](devlog/0.6.0-alpha.9-dust.jpg)

## 0.6.0-alpha.10: water on the pad (2026-12-23)

Matt: "i forgot to add that i want to add a deluge system." The first try was seven thin arcs falling on the pad from a ring of nozzles. Matt: "i dont like that deluge at all." The second was a flame trench that blasted out white water, made from photos of Starbase and a model of a Falcon 9 pad. Matt liked the trench, but a Falcon 9's deluge is something else: two stacks beside the rocket that pour water onto the pad.

So now there are both. Press launch and the clock counts down from 3. Thick sheets of water arc out of the stacks and land at the foot of the rocket. Matt drew the arc on a side view of the pad, and the water follows that line. Then the engines light, and a white cloud rolls out of the trench.

A rocket can't land on a pad with a trench and two stacks on it, so boosters got their own pad 150 m to the north.

![The deluge, a moment before the engines light](devlog/0.6.0-alpha.10-deluge.jpg)
![The cloud out of the trench, with liquid side boosters](devlog/0.6.0-alpha.10-trench.jpg)
![A booster on the new landing pad](devlog/0.6.0-alpha.10-landing-pad.jpg)

## Crew capsule, in Blender only (2026-12-24)

Matt wants interiors to be something to be proud of, so the capsule got its look in Blender before any game work. It started from Matt's Crew Dragon photos: four seats, flat displays that swing down on arms, lockers behind the seats and a view of Earth out of the window.

The outside took two tries. The first was made without asking for pictures, and Matt pointed that out: "you didnt even ask me for references." The second follows Matt's Dragon photos: a white cone with engines in scooped pods, a nose cap that opens over the docking port, and a trunk with solar cells on one half. Matt called it done.

The suits will change. The capsule isn't in the game yet.

![Two of the crew in their seats](devlog/crew-capsule-inside.jpg)
![The capsule and its trunk over Earth](devlog/crew-capsule-outside.jpg)

## Satellites, in Blender only (2026-12-24)

Four satellites from Matt's old Godot game, rebuilt with more detail from the old models and Matt's pictures. Matt liked the old ones and asked to improve on them. One watches Earth, one is a big internet satellite, and two kinds are small ones launched by the dozen: slabs round a column, and flat plates in a stack.

Every wing folds, so they can ride inside a fairing. Matt: "Looks good."

They aren't in the game yet. All but the Earth one need a wider fairing than the 1.6 m one we have.

![The Earth observation satellite](devlog/satellites-survey.jpg)
![The internet satellite with its wings open](devlog/satellites-internet.jpg)
![Slab satellites round their column, with one let go](devlog/satellites-slab-ring.jpg)
![The flat stack, with the top one let go](devlog/satellites-flat-stack.jpg)

## Mid-size rocket, in Blender only (2026-12-24)

Matt set the lineup: a small rocket like Rocket Lab's Electron, a mid-size one that crosses Falcon 9 with Rocket Lab's Neutron, and a large one like Starship.

The mid-size one is 4.6 m wide, so the crew capsule doesn't overhang it. The body follows Falcon 9: nine engines, folding legs, grid fins. For satellites the nose follows Neutron's "hungry hippo" fairing. It opens like jaws and stays on the booster while the upper stage slides out. The capsule rides in the open on the same booster. Matt: "yeah thats great."

It isn't in the game yet.

![Both versions, with satellites and with the capsule](devlog/mid-rocket-both.jpg)
![The jaws open in orbit](devlog/mid-rocket-jaws.jpg)
![Landed, with the nose still on](devlog/mid-rocket-landed.jpg)

## Small rocket, in Blender only (2026-12-24)

The small rocket takes after Electron, one of Matt's favorites: a black body 1.6 m wide with white bands, nine small engines, a kick stage and a fairing that splits. It carries our own mark, a ringed planet with a ship on the ring. It has no legs of its own. Those stay a part you add in the VAB. Matt: "the small one looks good."

![On its stand](devlog/small-rocket-pad.jpg)
![Pulled apart into its sections](devlog/small-rocket-apart.jpg)
![Next to the mid-size rocket](devlog/small-rocket-beside-mid.jpg)

## Large rocket, in Blender only (2026-12-24)

The first large rocket followed Starship closely. Matt liked it but dropped it, because it looked too much like the real one to put in a game. From then on, models can take ideas from real rockets but shouldn't read as a copy of one.

Four rough mockups came next. Two were built in detail, a single tapered booster and a cluster of tanks, and Matt kept the single booster. It got the red fins from the space plane mockup and no landing legs, because Matt wants it caught at the tower. It has catch pins near the top, and brake panels that open on the way down. It first had a red pointed nose. Now it carries a round-nosed ship like the cluster had, as wide as the booster's top and 40 m tall.

Catching isn't in the game yet, and the tower still needs a design.

![The four mockups, with the mid-size rocket for scale](devlog/large-rocket-ideas.jpg)
![All the rockets at the same scale](devlog/large-rocket-lineup.jpg)
![The booster on its way down](devlog/large-rocket-lifter.jpg)
![The ship's cargo door](devlog/large-rocket-cargo.jpg)

## Catch tower and raised pad, in Blender only (2026-12-24)

Matt sent pictures of Starbase, and three rough towers of our own came out of them: a red gantry, two tall blades with the pad between them, and a tower bent like a bow. Matt picked the gantry and had the crane on top removed.

The tower is about 116 m tall. A carriage climbs its front and carries two arms that swing shut under the booster's pins. The pad has eight sloped sides, a tunnel for the fire, clamps and a ring of water nozzles.

Matt saw that the booster's open brake panels were in the way of the arms. A check put the gap at 18 cm, so the panels now fold flat while the booster hovers, and then the arms close.

![Ready for launch](devlog/catch-tower-launch.jpg)
![Coming down between the open arms](devlog/catch-tower-coming-down.jpg)
![Panels folded, arms closing](devlog/catch-tower-arms-closing.jpg)
![Held by its pins](devlog/catch-tower-held.jpg)

## 0.6.0-alpha.11: the mid-size rocket flies (2026-12-24)

The mid-size rocket left Blender and went into the game. It has 13 new parts, all 4.6 m wide, and a stock design called the medium launcher. It can be built in the VAB, or picked under Practice for a whole launch or a booster landing.

When the first stage is done, the nose swings open in two halves, the second stage flies out from between them, and the nose shuts again. Then the booster turns round and comes home with it still on.

The booster is much longer than the small one and answers later, so the old landing swayed on the way down and set it down leaning. It now steers more slowly the longer the rocket is. The VAB had to grow too, because the rocket was taller than the hall.

![In the bigger VAB](devlog/0.6.0-alpha.11-vab.jpg)
![Lifting off](devlog/0.6.0-alpha.11-lift-off.jpg)
![The second stage leaves through the open nose](devlog/0.6.0-alpha.11-nose-open.jpg)
![Touching down with the nose shut](devlog/0.6.0-alpha.11-landing.jpg)

## Astronaut, in Unity (2026-12-26)

One astronaut with two suits. The launch suit and the spacewalk suit each started from photos Matt sent. The face took three tries: the first was creepy, the second too cute, and the third stylized but grown up. The helmet moved in closer round the face, too.

Both now have light versions in Unity, with visors that open, helmet lights and a few still poses. Eight of them close up keep a steady 60 fps on the MacBook Air. Nothing in the game shows them yet.

![Both suits by the hopper, near and far](devlog/astronauts-in-game.jpg)
![The launch suit](devlog/astronaut-launch-suit.jpg)
![The spacewalk suit with the sun visor up](devlog/astronaut-spacewalk-suit.jpg)

## 0.6.0-alpha.12: flying what you build (2026-12-26)

Rockets from the VAB used to tumble as soon as someone pulled too hard. Now an assist holds the nose close enough to the airflow that the rocket can always come back, and H turns it off. In the VAB a blue dot shows where the air pushes. When it's below the yellow one, the rocket flies straight on its own.

Let go of a booster and Tab takes you to it, to land it by hand. The rocket flies itself on to orbit in the meantime. Stay with the rocket, and the booster lands itself.

Matt had the propellant bar moved to a ring round the engines. The throttle used to be that ring. Filling the engine circles by how far it's open was no good either, so Matt picked an upright lever beside them from four drawings.

![The blue dot above the yellow one: it won't fly straight without help](devlog/0.6.0-alpha.12-air-dot.jpg)
![Swapped to the booster, with the rocket flying itself on the right](devlog/0.6.0-alpha.12-swapped.jpg)
![Landed by hand](devlog/0.6.0-alpha.12-landed.jpg)

## 0.6.0-alpha.13: two ways to let go of a booster (2026-12-27)

The heavy lifter will hot stage, so the game had to learn how. The upper engine lights while the booster is still attached, fire squirts out between the beams of an open ring, and the exhaust shoves the booster off. NASA's simulation of it gave the shape: the exhaust swells into a bell and trails down round the booster. A small ring is in the VAB to try it with.

Matt didn't want that for the mid-size rocket and pointed to Neutron instead. Its nose used to open, let go and light the engine all in the same instant, with the engine still deep inside. Now it opens first, the second stage gets pushed out, and the engine lights once it's clear.

![Lit inside the ring, with the booster still attached](devlog/0.6.0-alpha.13-hot-staging.jpg)
![Just after the ring lets go](devlog/0.6.0-alpha.13-let-go.jpg)
![Out through the nose, and only then lit](devlog/0.6.0-alpha.13-nose.jpg)

## 0.6.0-alpha.14: small stages part like Electron's (2026-12-27)

Matt flew the last version and said "yeah its good", then sent the payload guides for Electron and Starship. Electron doesn't hot stage: its engines stop, a pusher shoves the stages apart, and the upper engine lights a few seconds later. The small launcher does that now. It used to let go and light in the same instant.

The first try flipped the second stage right over. At 43 km there's still enough air to turn it once its engine is off. So it only waits where the air is thin, and lights at once lower down.

Practice and contracts part their rockets the same way as the VAB now, the medium launcher's nose included.

![Pushed apart, with both engines off](devlog/0.6.0-alpha.14-apart.jpg)
![Lit once it's clear](devlog/0.6.0-alpha.14-lit.jpg)

## 0.6.0-alpha.15: the heavy lifter flies (2026-12-27)

The large rocket Matt approved in Blender is in the game: 101.6 m tall, 581 t, sixteen engines. It's the same shape, paint, fins and wings in a much lighter model, cut into parts that the VAB offers too. The hall had to grow by a third to hold it.

It hot stages through its own ring. The ship lights inside the lattice while the booster's middle six engines burn low, and lets go a second later.

The booster can't come home yet, because the tower that catches it isn't in the game. Its four brake panels already work, though. Opened after staging, they turn it engines first by themselves and it falls straight down.

![In the VAB](devlog/0.6.0-alpha.15-vab.jpg)
![Lit inside its ring](devlog/0.6.0-alpha.15-ring.jpg)
![Brake panels open](devlog/0.6.0-alpha.15-panels.jpg)

## 0.6.0-alpha.16: a pad and tower for the heavy lifter (2026-12-27)

The red tower and sloped pad Matt approved in Blender are in the game, 260 m south of the first pad on a new road. The tower is 116 m tall. It's a lighter model with the same shapes and colors.

The rocket rests in a round hole with eight clamps on its skirt. Water sprays in under the engines during the countdown, then the fire goes down through the hole and out of both ends of a tunnel. The clamps open and the fuel arm swings away as the engines light.

The first smoke came out as small balls that flew off too fast. Fewer, slower and bigger puffs that last longer made a proper cloud.

The two catch arms wait on the tower and don't move yet. Catching the booster comes next.

![On the raised pad](devlog/0.6.0-alpha.16-pad.jpg)
![Water in under the engines](devlog/0.6.0-alpha.16-water.jpg)
![Fire out of both ends of the tunnel](devlog/0.6.0-alpha.16-fire.jpg)

## 0.6.0-alpha.17: the tower catches the booster (2026-12-27)

The heavy lifter's booster comes home. It turns round after staging, burns back, falls engines first on its brake panels and slows to a walk between the open arms. They close under its two pins, it settles and swings a little, and the carriage lowers it into the clamps it left from.

Getting it to within a meter or two took most of the work. The brake panels turned out to be so strong that the engines couldn't steer against them, so they fold for every burn. The forecast of where it will come down was always too hopeful, so the burn home now aims 1.5 km past the tower and the fall makes up the rest. In the first tries it steered so gently on the way down that it was still hundreds of meters off at the arms.

By hand it's the same landing assist as before, with a little help over the last 40 m. It needs about a quarter of the booster's propellant left when the stages part, or it runs dry on the way back.

![Coming down between the open arms](devlog/0.6.0-alpha.17-between.jpg)
![Hanging on its pins](devlog/0.6.0-alpha.17-caught.jpg)
![Back in its clamps](devlog/0.6.0-alpha.17-back.jpg)

## 0.6.0-alpha.18: walking around (2026-12-27)

The first time on foot. Explore on the title puts you on the road by the first pad, in the launch suit. You can walk, run and jump, look down at your own body, and climb the stairs up the raised pad to stand beside the heavy lifter.

The first run looked wrong to Matt, because the head never moved and the body crouched before setting off. The new one stands tall. Matt also asked to see the hands swing while running, so they now come up into view in turn.

Nobody had a shadow at first. The camera could see 2,000 km, as it does in a flight, and that made Unity lose the shadows of everything nearby. On foot it sees 20 km, and now the grass and the rails have shadows, and so do you.

![Your own shadow](devlog/0.6.0-alpha.18-shadow.jpg)
![Running](devlog/0.6.0-alpha.18-running.jpg)
![On the deck beside the heavy lifter](devlog/0.6.0-alpha.18-deck.jpg)

## 0.6.0-alpha.19: sharper shadows (2026-12-27)

Shadows in flights were so smeared that they came loose from what threw them. The camera always saw 2,000 km, and that stretched the shadows Unity draws. Now it only sees as far past the horizon as it needs to, however high it is, and the shadows are drawn with twice the detail in each direction.

The first try saw only just past the horizon, and the sky covered the top of the planet in orbit. All the tests passed, and only the pictures showed it. The old camera did the same thing from higher up, at 400 km, so that's fixed too.

![Before](devlog/0.6.0-alpha.19-before.jpg)
![After](devlog/0.6.0-alpha.19-after.jpg)

## 0.6.0-alpha.20: grass, ground and sea up close (2026-12-27)

The site was made to be seen from a rocket, and on foot it showed. The grass was big single triangles, the ground was a blur, and the sea had pale patches with straight edges.

Now there are clumps of sea oats with seed heads and short dry grass between them. They sway in the wind and bend away from your feet. The sand has ripples, grains and bits of shell, the road has stones, cracks and blown sand, and the concrete has pits. Waves roll in, break, run up the beach and leave wet sand.

It still runs at 60 fps on the Air. On foot the graphics chip takes 13 ms a frame, the same as before.

![The beach before](devlog/0.6.0-alpha.20-beach-before.jpg)
![The beach after](devlog/0.6.0-alpha.20-beach.jpg)
![In the grass](devlog/0.6.0-alpha.20-grass.jpg)
![Running past it](devlog/0.6.0-alpha.20-running.jpg)

## 0.6.0-alpha.21: landing zones (2026-12-27)

Boosters used to land on a small round pad, and a second one had to come down on the sand. Now there are two proper zones: 52 m of concrete each, in a wide ring of packed gravel, with flood lamps and water cannons around them.

Matt sent photos of real landing zones and picked the compass rose from three ideas. Its red point shows north. When two boosters come home together, each gets its own pad.

![Three ideas](devlog/0.6.0-alpha.21-ideas.jpg)
![A booster on the compass](devlog/0.6.0-alpha.21-landed.jpg)
![On foot on the pad](devlog/0.6.0-alpha.21-on-foot.jpg)

## 0.6.0-alpha.22: kei truck (2026-12-27)

A little white truck now waits beside the road. Walk up to a door, press E, and drive it through the driver's eyes, with your hands on the wheel. It leans in turns, slides on sand, and the grass bends under it.

Matt sent photos of kei trucks and approved the look from pictures of the Blender model. The one in the game has less than half as many triangles.

The first drive went straight through the pad at 50 km/h, and the truck climbed over things without its body touching them. Unity only says how deep two shapes are in each other if both are in the same scene, and the site has its own. People on foot had the same problem without anyone noticing.

![Parked by the road](devlog/0.6.0-alpha.22-parked.jpg)
![In the driver's seat](devlog/0.6.0-alpha.22-seat.jpg)
![Over the sand](devlog/0.6.0-alpha.22-sand.jpg)
![Into the rocket](devlog/0.6.0-alpha.22-bump.jpg)

## 0.6.0-alpha.23: crew launch (2026-12-27)

There's a second red tower at the pad now, 71 m tall, and a way to the top. Walk into the lift, ride up, cross the walkway and climb through the hatch into a seat. Then launch, looking out of your own eyes. During the countdown the walkway swings out of the way.

Matt sent pictures of a real crew walkway and approved ours from pictures of the Blender model, first the capsule and then the tower.

Lamps don't light rooms in the game by themselves, so Blender works out their light and saves it as a picture. The first try had black patches all over the round room and the hatch. The simple models for far away stood in the same places, and blocked the lamps while Blender worked.

Then the sun shone straight through the cabin wall, but only on the pad. At some heights Unity left out every shadow. The camera sees very near and very far at once, and rounding got in the way. Out of 120 heights near the ground, 15 failed. The camera still sees to the horizon, but Unity now looks for shadows only in the nearest part. No height has failed since.

![The new tower](devlog/0.6.0-alpha.23-tower.jpg)
![On the walkway](devlog/0.6.0-alpha.23-walkway.jpg)
![In the seat](devlog/0.6.0-alpha.23-seat.jpg)
![The arm swings away](devlog/0.6.0-alpha.23-arm.jpg)

## 0.6.0-alpha.24: mach diamonds (2026-12-27)

Sixteen engines used to make one big flame. Now each has its own stream, with a row of glowing diamonds in it.

They come from pressure. The air squeezes the gas until it bounces off itself in a bright point, spreads out, and gets squeezed again. Matt sent pictures, videos and two pages about it.

The first version looked good but still. Matt saw it wasn't moving like a real one and asked for the equation from Wikipedia. It says how far the first diamond is from the engine: 0.67 times the width of the engine's throat, times the root of the pressure in the chamber over the pressure of the air. For the big engines that comes out at 1.8 bells down, about where it is in Matt's photo.

Now they start at the bell when an engine lights, and push out as the pressure builds. They pull back in when it throttles down, and stretch and fade on the way up.

![Just lit](devlog/0.6.0-alpha.24-lit.jpg)
![Full thrust](devlog/0.6.0-alpha.24-full.jpg)
![From below](devlog/0.6.0-alpha.24-below.jpg)
![At 10 km](devlog/0.6.0-alpha.24-high.jpg)

## 0.6.0-alpha.25: new engines (2026-12-28)

Matt sent pictures of the engines the rockets should have. The heavy lifter now has big, smooth black ones with a few thick pipes. The other boosters and the hopper have ribbed steel bells with hoops round them and busy pumps on top. Engines made for space have a long smooth bell.

The first try at the space engine was bigger than the black one. Matt: "the one all the way on the left should be the biggest because that's the strongest." So it shrank by almost half.

Every engine is now a model of its own, hanging from the joint it swings on. Next, they swing.

![The heavy lifter's sixteen](devlog/0.6.0-alpha.25-sixteen.jpg)
![All three](devlog/0.6.0-alpha.25-engines.jpg)

## 0.6.0-alpha.26: engines that swing (2026-12-28)

The rockets have always steered by swinging their engines, but nothing showed it. Now the bells turn, up to 6 degrees, and the exhaust goes with them. All sixteen of the heavy lifter move together. It's the real steering angle, not an animation, and it uses all 6 degrees more often than expected: at every hard turn, and most of the time while the booster turns round to come home.

Before lift-off the engines try it out: right, left, front, back and once round. The countdown is 8 seconds now, to make room for it.

Seeing it also showed a mistake. Over the catch tower the booster's engines went round and round at full swing, because its autopilot corrected faster than something that heavy can lean. It comes in almost still now.

![The bells swung to one side on the pad](devlog/0.6.0-alpha.26-check.jpg)
![The exhaust leaning while the heavy lifter steers](devlog/0.6.0-alpha.26-steering.jpg)

## 0.6.0-alpha.27: the ship's engines (2026-12-28)

The large ship was the last rocket with the old engines. It has four of the smooth ones made for space now, a little bigger than on the other rockets, and they swing too. Their bay got 35 cm deeper to fit them.

![The ship's four engines, just after leaving the booster](devlog/0.6.0-alpha.27-ship.jpg)

## 0.6.0-alpha.28: coming back glows (2026-12-28)

Air can't get out of the way of something that comes back from orbit, so it piles up in a shock and shines. It starts as a thin pink veil, turns white along the edges with violet sheets trailing off behind, and ends orange as the ship slows down. The heating formula sets how bright it is, and the shape comes from whatever faces the wind, so every rocket gets its own.

For these pictures the ship was put on its way down and held belly first. Nothing flies it home yet, and the heat doesn't break anything yet.

![The large ship at its hottest](devlog/0.6.0-alpha.28-reentry.jpg)
![Looking down past the fins](devlog/0.6.0-alpha.28-reentry-hull.jpg)

## 0.6.0-alpha.29: the ship flies home (2026-12-28)

The large ship can come back from orbit. Press P and it works out when to brake so it comes down at home, waits for that moment, burns, turns its belly to the wind and falls the whole way like that. The wings fold back against the hull to steer it, each pair by a different amount, and what's drawn is what the flight steers with. P again hands it over, and then the keys lean it whichever way you point. Holding T while it waits runs at 50 times speed.

It can't land yet, so it comes down belly first near the landing pad and crashes. In the test flight it hit 221 m from the spot.

Matt, after watching the crash: "I do want them to actually explode."

![Belly first through the hottest part](devlog/0.6.0-alpha.29-glow.jpg)
![Falling toward the coast](devlog/0.6.0-alpha.29-falling.jpg)

## 0.6.0-alpha.30: the capsule flies home (2026-12-28)

The crew capsule comes back too. Press P in orbit. It drops its trunk, burns with the eight engines in its side pods, turns its heat shield to the wind and falls toward a spot in the sea, 8 km east of the launch pad. P again hands it over, and it works from the seat too.

It steers the way real capsules do. Its weight is a little to one side, so it hangs at an angle, and that gives it a bit of lift. Rolling points the lift, so it swings from side to side on the way down.

There are no parachutes yet, so it hits the water at nearly 300 km/h. In the test flight that was 1.1 km from the spot.

![The trunk drifting off](devlog/0.6.0-alpha.30-trunk.jpg)
![Shield first through the hottest part](devlog/0.6.0-alpha.30-shield.jpg)

## 0.6.0-alpha.31: parachutes (2026-12-28)

The capsule comes down softly now. At 5.5 km a cover flies off and two drogues shoot out. At 1.6 km three big parachutes take over. They open half way, wait, and then fill, so they don't pull too hard. The capsule hits the sea at 30 km/h, throws up spray and floats there while they sink next to it.

It all happens by itself, or with G by hand.

Matt asked for "normal big parachutes with orange and white circles on them", and said about the pictures: "Yeah, that's pretty much exactly what I was thinking about."

![Under three parachutes](devlog/0.6.0-alpha.31-mains.jpg)
![Looking up at them](devlog/0.6.0-alpha.31-looking-up.jpg)

## 0.6.0-alpha.32: the ship lands (2026-12-28)

The large ship doesn't crash at the end anymore. It falls belly first until it's about 400 m up, lights all four engines, swings upright and comes down slowly. Then either the red tower catches it by two new pins under its nose fins, or it stands on four legs. Matt wanted both, and what you build decides: legs go to the landing pad, no legs go to the tower.

The tower can catch the booster and then the ship in one flight. The booster gets moved to the landing pad in between.

By hand, hold the throttle up when the hint says so and keep holding it.

![Swinging upright](devlog/0.6.0-alpha.32-flip.jpg)
![Hanging from the tower's arms](devlog/0.6.0-alpha.32-caught.jpg)
![Standing on its legs](devlog/0.6.0-alpha.32-legs.jpg)

## 0.6.0-alpha.33: around the tower, not through it (2026-12-28)

In the last version the ship slid straight through the tower on its way to the arms. Matt: "You gotta do the flip over the tower and then you come backwards a little bit and then sit in the arms."

So it does that now. It flips higher up, gets carried over the top of the tower, backs up, and comes down on the open side into the arms. The hull stays about 12 m away from the tower.

![Backing up above the tower](devlog/0.6.0-alpha.33-over.jpg)
![Coming down beside it](devlog/0.6.0-alpha.33-beside.jpg)

## 0.6.0-alpha.34: heat, holes and explosions (2026-12-28)

Coming home leaves marks now. The side that faces the wind gets soot, rust and char, and on the way down it glows red. How much and where comes from the heat the ship really takes, and every flight has a pattern of its own. Matt: "I want to make sure that the scorching is actually generated."

The heat shield has weak spots, somewhere else each flight. The hotter the way down, the more pieces fly off and burn up behind the ship. That was Matt's idea too. Without the shield to the wind, the ship burns through and breaks up.

A crash is a crash now. The fire and smoke are a gas that the graphics chip works out while you watch, torn pieces of the rocket fly out of it, and a tall one that lands without legs falls over first. The red tower is solid, so flying into it ends the same way.

![Two ways home, two patterns](devlog/0.6.0-alpha.34-scorched.jpg)
![Too fast](devlog/0.6.0-alpha.34-hard.jpg)
![Falling over](devlog/0.6.0-alpha.34-over.jpg)
![Burning up without the shield to the wind](devlog/0.6.0-alpha.34-burned-up.jpg)

## 0.6.0-alpha.35: craters (2026-12-28)

A crash leaves a hole now, as big as the crash was. Matt: "if it's the big booster or something, it's a giant explosion, giant crater." How heavy it was, how fast it came in and how much propellant was left decide the size, and a rocket that comes in low and fast digs a long one. The sand around it is burnt, the grass is gone, and on the landing pad the concrete breaks away. The camera sinks down to look at it once the rocket is gone.

Nothing is drawn by chance or made up ahead of time, which is Matt's rule for the whole game. The same crash always leaves the same hole and throws the same pieces. The smallest difference in how it hits makes another one.

![A capsule, a ship and the whole large rocket, from equally far away](devlog/0.6.0-alpha.35-craters.jpg)
![After the whole large rocket came down](devlog/0.6.0-alpha.35-giant.jpg)
![A capsule through the landing pad](devlog/0.6.0-alpha.35-pad.jpg)

## 0.6.0-alpha.36: craters leave buildings alone (2026-12-28)

Matt likes the craters, but doesn't want them to touch the buildings, and wants the landing zones to take less. So a hole stops short of a building and leaves it clean, and it stops at the edge of a landing pad. A crash right on the concrete makes a hole less than half as wide as the same crash in the sand.

![The hole ends where the landing pad starts](devlog/0.6.0-alpha.36-pad.jpg)

## 0.6.0-alpha.37: into the large ship (2026-12-29)

The large ship has an inside now, and you get there on foot. A lift goes up the side of the red tower, a walkway leads to the ship's door, and a ladder goes from the main floor up to four seats at three big windows. Sit down in the pilot's seat and you fly it from there. The walkway swings away during the countdown, and nothing lights the engines before it's clear.

Matt picked the three windows and the fighter jet style seats, with rounder cushions: "make them a little bit more cushy and I think we should be good."

![The walkway to the ship's door, 91 m up](devlog/0.6.0-alpha.37-landing.jpg)
![The upper deck](devlog/0.6.0-alpha.37-upper.jpg)
![The walkway swinging away during the countdown](devlog/0.6.0-alpha.37-swinging.jpg)

## 0.6.0-alpha.38: the cargo door (2026-12-29)

The large ship's cargo door works in orbit. Its two halves pop out and slide apart round the hull, on arms that run in slots in the ship's skin. Three trays slide out from behind it, two with a stack of ten flat satellites and one with two bigger ones, and they leave and unfold on their own. You can also get out of the seat and float down through the ship into the bay.

Matt chose the sliding halves and had the idea of the recessed rails: "that's pretty much exactly what I was thinking."

Matt also saw things flicker where parts of the rocket meet. The shading in corners was made with noise that changed every frame. It stands still now.

![The door open](devlog/0.6.0-alpha.38-door.jpg)
![Ten satellites leaving](devlog/0.6.0-alpha.38-leaving.jpg)
![Floating in the bay](devlog/0.6.0-alpha.38-bay.jpg)

## 0.6.0-alpha.39: four easy wins (2026-12-29)

Matt picked four small things to finish first: "let's knock these easy wins out just to get some... Easy, Hey, we did something."

Every key is on a Controls page in the pause menu now, so the screen in flight only lists the ones that do something at that moment. The painted clouds used to stop at a straight edge, and now they go all the way round. Two adapters join the three widths of rocket in the VAB.

And P flies whatever you built to orbit. It works the whole launch out for your rocket first. If the rocket can't get there, it stays on the pad and says what's wrong with it.

![The Controls page](devlog/0.6.0-alpha.39-controls.jpg)
![A rocket with both adapters](devlog/0.6.0-alpha.39-adapters.jpg)
![The sky before, on top, and now](devlog/0.6.0-alpha.39-sky.jpg)

## 0.6.0-alpha.40: working screens and your own hands (2026-12-29)

The screens in both cockpits used to be painted pictures. Now they show the real flight: which way you point, your orbit over a turning Earth, the next burn, and a checklist that ticks itself off. Matt liked how they looked: "We don't need to change anything unless the game requires the change." So they look the same, and only things the game doesn't have are gone.

You also have a body now. Your right hand moves the stick, your left one reaches for the panel, you climb the ladder with hands and feet, and when you float you pull yourself along by what's around you.

![The screens in orbit](devlog/0.6.0-alpha.40-screens.jpg)
![On the ladder](devlog/0.6.0-alpha.40-ladder.jpg)
![Floating down to the cargo bay](devlog/0.6.0-alpha.40-floating.jpg)

## 0.6.0-alpha.41: spacewalks (2026-12-29)

Matt picked spacewalks next. You change into the spacewalk suit at the lockers in the cabin, float down through the bay and past the satellites, and go out through the cargo door.

Out there you're on an orbit of your own, and only the jet pack's gas moves you. Let go of the keys and it stops you next to the ship. Turn that off and you keep drifting. From outside you can look in at the cabin through the big windows.

The pack doesn't have a model yet. That waits for Matt's pictures.

![Outside the cargo door](devlog/0.6.0-alpha.41-door.jpg)
![In at the windows](devlog/0.6.0-alpha.41-windows.jpg)
![The ship from 22 m away](devlog/0.6.0-alpha.41-ship.jpg)

## 0.6.0-alpha.42: three ways out (2026-12-29)

Matt wanted a real airlock, a way out of the small capsule that works like Crew Dragon's, and a jet pack of our own, "based off of" the one NASA flew. All three were mocked up in Blender first. Of three jet packs Matt picked the one with the hard shell, because it looks like "you take the tanks off and you gotta replace them."

In the large ship you let the air out of the airlock, wait for the hand on the gauge to drop, and open the lower hatch. Two jet packs hang right under it. You back into one, take the sticks and fly out through the cargo door.

The capsule has no room for an airlock, so the whole cabin lets its air out. Then the nose swings up, the hatch under it drops aside, and you float out on the small jets of the suit itself.

![The jet pack](devlog/0.6.0-alpha.42-jetpack.jpg)
![In the airlock](devlog/0.6.0-alpha.42-airlock.jpg)
![Out through the capsule's nose](devlog/0.6.0-alpha.42-nose.jpg)

## 0.6.0-alpha.43: docking (2026-12-29)

Matt picked docking and a station. The flying comes first, so the station is still a plain white tube with two solar panels. It gets a real look once Matt has sent pictures.

It goes round the planet by itself from the moment you lift off. In orbit, P works out when to leave and takes you there, or you do the last kilometer by hand: the keys push the capsule around with its small thrusters, and a dial shows whether you're lined up. The ring on the port catches you if you come in slowly and straight. If not, you bounce off, or worse.

Then the hatch opens and you float in.

![Coming in](devlog/0.6.0-alpha.43-coming-in.jpg)
![Docked](devlog/0.6.0-alpha.43-docked.jpg)
![Through the hatch](devlog/0.6.0-alpha.43-hatch.jpg)

## 0.6.0-alpha.44: a station you build yourself (2027-01-01)

Matt didn't want one fixed station. Now orbit starts empty, and the first part you launch is the station. There are ten: a node, two labs, a side room, a living room, a big window, a truss, a solar wing, a radiator and an arm. Every port is the same size, so they go together however you like, and what you launch stays up there.

A part rides up on a rocket from the VAB. You steer the last stage in with its small jets, pick a port, turn the part a quarter if you want, and dock by hand, or let P do it. Then you let the stage go. It flies off and burns up by itself, and the wing unrolls.

The plain white stand-in is gone. The insides come next, so the hatch stays shut for now.

![Bringing a solar wing to the node](devlog/0.6.0-alpha.44-coming-in.jpg)
![The wing out](devlog/0.6.0-alpha.44-wing.jpg)
![The capsule about to dock](devlog/0.6.0-alpha.44-capsule.jpg)

## 0.6.0-alpha.45: inside the station (2027-01-01)

The hatch opens now, and you can float from the capsule through the whole station. Every room has an inside: a node with a way out on each side, two labs full of racks, a living room with beds and a table, a window to look down from, and an airlock where the spacewalk suits and jet packs hang.

Hatches open by themselves when you float up to them, as long as there's a room on the other side, and shut behind you. Each room has its own up, so you roll over a little on the way in. However you put the parts together, you can get through them.

![Looking along the long lab](devlog/0.6.0-alpha.45-lab.jpg)
![The living room](devlog/0.6.0-alpha.45-living-room.jpg)
![The airlock](devlog/0.6.0-alpha.45-airlock.jpg)

## 0.6.0-alpha.46: out of the station's airlock (2027-01-01)

The side room works now. Put on a spacewalk suit that hangs there, let the air out with E, and the hatch in the floor slides open. Outside you can pull yourself along the station by hand, which uses no gas, or push off and fly on the suit's jets. For longer trips there are two jet packs on the wall.

The ways into the other rooms stay shut until the air is back. It takes about 25 seconds to let it out, worked out from the size of the room and its valves.

The walls inside are smoother too. The lamps used to leave dark specks and ragged shadow edges on them.

![Holding on outside the airlock](devlog/0.6.0-alpha.46-by-hand.jpg)
![On a jet pack next to the station](devlog/0.6.0-alpha.46-jet-pack.jpg)
![The airlock with its hatch open](devlog/0.6.0-alpha.46-hatch.jpg)

## 0.6.0-alpha.47: the robot arm (2027-01-01)

The station's robot arm works. Launch one, dock it, and the next part doesn't have to dock itself: bring it close, press Tab, and catch it with the arm. Steer the hand yourself, or press P and watch it find a post to stand on, catch the part and put it on its port. It has a hand at both ends, so it can walk along the station from post to post.

In the room with the big window there are controls for it, with a map of the arm and live pictures from its two cameras.

It carries people too. Outside the airlock, call it over, take the foot plate off the hull, put it on the arm's hand and step in. Then you steer it from where you stand.

How fast it goes depends on what it holds. Its joints are as strong as the ones on the real station's arm, and it has to be able to stop in time.

![The arm with a solar wing it has caught](devlog/0.6.0-alpha.47-carrying.jpg)
![The controls by the window](devlog/0.6.0-alpha.47-controls.jpg)
![Riding on the arm](devlog/0.6.0-alpha.47-riding.jpg)

## 0.6.0-alpha.48: helmet lights (2027-01-01)

The lamps on the spacewalk helmet shine now. They're on whenever you're outside and point where you look. They measure how far off things are, so your gloves don't turn white and you can still see the hull a few meters away.

![Light on the station from someone riding the arm](devlog/0.6.0-alpha.48-helmet-lights.jpg)
![The airlock's hatch in the helmet lights](devlog/0.6.0-alpha.48-hatch.jpg)

The Mac app has an icon too, with the Cape Hatteras lighthouse in the style of the menus.

![The app's icon](devlog/0.6.0-alpha.48-icon.png)

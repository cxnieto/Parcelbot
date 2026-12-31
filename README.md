# Parcelbot

A runner about a small delivery robot working the night shift. Low resolution 3D, five districts, and clients who are hard to please.

[**Download for Windows**](https://github.com/cxnieto/Parcelbot/releases/latest): unzip it and open the game, there is nothing to install.

![Old Pincher](Docs/crab.jpg)

It started as a dino runner clone I made for a class. The jump is still the same idea: tap for a hop, hold to go higher.

## Modes

- Shift: 30 deliveries. Three stars each: deliver, pick up enough parcels, and do what the client asked
- Endless: one battery, the city changes every 500 m
- Daily Route: same route, robot and rule for everyone, every day
- Time Trial: a crash costs time, a slide wins some back

Every district ends with a boss chase. Tips buy six robots, paint, decals and longer power ups. There are 30 trophies.

| | |
|---|---|
| ![Menu](Docs/menu.jpg) | ![Rooftops](Docs/rooftops.jpg) |
| ![Pigeon King](Docs/pigeon-king.jpg) | ![The Cuckoo](Docs/cuckoo.jpg) |

## Controls

- Space, W, Up or left click: jump, again in the air for a second jump
- S, Down or right click: duck. On the ground it starts with a slide that breaks crates
- Land on drones to bounce, jump into cables to ride them
- Esc: pause. The options are there too, and you get a count of three before rolling again

Gamepad works too.

## Running it

Unity 6000.3.15f1 (URP). Open `Assets/Parcelbot/Scenes/Main.unity` and press Play.
`Parcelbot > Build Scene` rebuilds the scene and `Parcelbot > Build Windows` makes a build.

The tests play every delivery with a small solver to check that it can be finished and that the client's order is possible.

A game by Christian Xavier Nieto

# PicoFPV — Mixed Reality FPV Simulator for PICO 4

<a href="https://www.youtube.com/watch?v=6AvNAXt_-AE" target="_blank">
  <img width="640" alt="PicoFPV demo" src="media/questfpv-demo.gif" />
</a>

https://www.youtube.com/watch?v=6AvNAXt_-AE

An FPV drone simulator and racer in mixed reality and virtual worlds for the PICO 4. Line of sight, a
borderless screen and stereo FPV in one app — with a direct, Liftoff-style flight feel, Acro mode and
real RC transmitters. This is the PICO 4 port of [QuestFPV](https://github.com/Riegelknight/QuestFPV).

## Installation

*Note: The PICO needs an internet connection **once, on the very first launch** of a newly installed app
(a system check); after that single-player stays completely offline. Developer mode is only needed to
turn off the guardian (see below); installing and playing work without it.*

1. Download the APK in the Pico Browser, or copy it into the headset's **Download** folder: <https://github.com/Riegelknight/PicoFPV/releases/latest>
2. Install it from **File Manager → Download → `PicoFPV-*.apk`**.
3. The game appears in your library under **Unknown Sources**.

APKs and logs can be copied over USB with the PICO's file manager or `adb`; no extra app is needed.

### Disabling the Guardian

Flying through your room is much better without the boundary popping up.

1. Unlock developer mode: **Pico Settings → General → About** → click **7 times** on the **Software Version**.
2. Then go to **Pico Settings → Developer** → turn off **Boundary (Guardian)**.

<img width="640" alt="5-inch drone" src="media/drone-5inch.jpg" />

## Views

One button on the right controller cycles **LOS → 2D screen → 3D screen → FPV** (in virtual worlds
only **LOS ↔ FPV**).

- **LOS** — passthrough or a virtual world, flown line of sight (12× giant in virtual worlds).
- **Screen** — borderless 2D or stereo feed of the drone camera, placed where you look.
- **FPV** — stereo from the drone camera with free head look and camera uptilt.

## Controls

No arm button: the quad goes live once the throttle has been at zero, and stays live until it crashes.

| PICO controller | |
|---|---|
| Left stick / right stick | throttle & yaw / pitch & roll |
| A / B | restart / switch view |
| Menu button | menu / pause · hold 2 s to quit (B held 2 s also quits) |
| Y / X (hold) | camera up / down |
| Right trigger | shot (hold to charge a rocket) |
| Right stick click | recenter (virtual worlds: back to the start) |

In the virtual worlds, while not armed, the right stick (or the right hand-tracking pad) moves you: forward / back flies where you
look, left / right turns the world around you.

**Building tracks**

| Button | |
|---|---|
| Left trigger | place / delete gate (in flight: a gate around the quad, or delete the one it is in) |
| Right grip / left grip | grab gate / grab gate, kept upright |

**Combat & touchdown** (multiplayer)

| Button | |
|---|---|
| Right trigger | tap = fast shot (3–4 hits) · hold 2 s = slow rocket (one hit, breaks walls, can be shot down) |
| Left trigger (hold) | shoot a growing neon net · release = it hardens into a wall · held too long = it dissolves |
| A | respawn any time (back after 3 s with full health) |

**Hand tracking:** thumb + middle finger = menu · thumb + index = place/grab a gate (unarmed) or
reset (armed) · pinch a held gate with the other hand = delete · both palms up for 0.5 s = recenter
the stick pads. Hand tracking needs a PICO firmware with XR Hands support; the controllers work
regardless.

**Other input**, detected automatically: hand-tracking stick pads, Bluetooth gamepad and RC
transmitters over USB-C OTG or Bluetooth. Sticks are taught in eight short steps; every button and
switch is assignable, including the in-flight gate button. Gates added or removed in flight end the
run - nothing counts until the next reset; a finished course locks the button.

<img width="640" alt="Whoop drone" src="media/drone-whoop.jpg" />

## Race & Room

Gates are built right where you fly, in any world. Fly every gate, then back through the first, and
the lap becomes an endless course with a ghost of your best run. Tracks save and load from the menu
and remember their world.

In mixed reality the drone flies through your room over video see-through. The PICO 4 has no depth
sensor, so there is no live scan: without a saved room an endless floor reaches the horizon, and a
voxel room comes from a saved track or from a Quest host in multiplayer.

## Multiplayer

Up to 12 players racing, 8 in combat and touchdown (4 v 4), peer to peer without any server; set your player name on the multiplayer page. On the same Wi-Fi games show up by themselves; over
the internet the host shares an IPv6 address (the router must let UDP 47777 in). PICO and Quest
players can fly together.
**Race:** the host shares the track that is open (in a room with its voxels); joiners download it and
keep it afterwards. Everyone flies with their own physics, the others fly along, best times at the side. **Combat:** everyone against everyone with shots, charged rockets and barrier walls (left trigger; a charged rocket breaks them) in the host's world (timed if its track is finished).
**Touchdown:** team red against team blue (newcomers join the smaller team), one flag in the middle of a virtual world, bring it into the other team's base (touchdown); the first team to 5 touchdowns wins and the flag is gone - host again for a new game. After every spawn you are untouchable and see-through for 2 s (shots pass through) but can already shoot. In combat the first to 10 kills wins. Once a game is won you can still shoot for fun, but it harms nobody else and no walls can be placed.

## Build

**Unity 2022.3.62f3** · URP · PICO Unity Integration SDK 3.0 · minSdk 29 · ARM64 · IL2CPP

The game code is shared with QuestFPV: `python3 Tools/sync_from_quest.py` copies
`QuestFPV/Assets/FPVSim` into `Assets/FPVSim` (QuestFPV itself is never changed) and adapts it to
Unity 2022 and the PICO. Do not edit `Assets/FPVSim` by hand; PICO-only code lives in
`Assets/PicoPort`.

Start `BUILD_WAECHTER.bat` and write `push` to `_agent/build.request`; each build bumps the version
code and lands as `Builds/PicoFPV-fpvN.apk` (with a USB-connected PICO it is also copied to its
Download folder). In the editor: **FPV › 1. Projekt einrichten (PICO 4)** once, then
**FPV › 2. APK bauen**. Check the PICO SDK path in `Packages/manifest.json` (release 3.0.0,
<https://github.com/Pico-Developer/PICO-Unity-Integration-SDK>).

Passthrough and hand tracking come from the PICO OpenXR loader. The debug log is written to
`Android/media/com.fpvsim.pico/logs/questfpv_log.txt`.

## Credits

The PICO port of [QuestFPV](https://github.com/Riegelknight/QuestFPV). Built with the help of an AI coding agent.

**Libraries** (Unity packages, under their own licenses; not part of this repository's code):
- PICO Unity Integration SDK – passthrough, guardian, controllers and hand tracking.
- Unity OpenXR, XR Hands, XR Interaction Toolkit, AR Foundation, Input System, URP.
- TextMesh Pro with the Liberation Sans font (SIL Open Font License).

## License

**GPL-3.0** — see [`LICENSE`](LICENSE).

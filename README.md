# Survivalist

Survivalist is a first-person zombie survival game with 50 missions across five districts. A supply run through Hollow Market can turn into a horde fight when you open a cache. In The Overgrowth, a pouncer can ambush you while you escort two survivors to safety.

## District screenshots

### Hollow Market

![Zombies approaching the shuttered Hollow Market entrance](docs/screenshots/hollow-market.jpg)

### Ashline Foundry

![Zombies in a service lane between the foundry buildings and overhead pipes](docs/screenshots/ashline-foundry.jpg)

### Dead Mile

![Infected on an abandoned highway lined with wrecked cars](docs/screenshots/dead-mile.jpg)

### Floodlight Stadium

![Zombies crossing the football pitch at Floodlight Stadium](docs/screenshots/floodlight-stadium.jpg)

### The Overgrowth

![A pouncer and other infected emerging on a foggy trail in The Overgrowth](docs/screenshots/the-overgrowth.jpg)

## Play in Unity

1. Open the repository folder in Unity Hub with **Unity 6000.6.3f1**. Let Unity install the packages on the first launch.
2. Open **Assets/Survivalist/Survivalist.unity** and press **Play**.
3. Pick a district, choose a mission, and press **Deploy**. All 50 missions are available in the Editor and development builds for playtesting. To try campaign progression, stop Play mode and clear **Unlock All Missions For Testing** on the **Survivalist campaign** object.

Desktop controls use **WASD** to move, the **mouse** to aim, **left click** to fire, **R** to reload, **E** to interact, and **Q** to throw a decoy. Hold **Shift** to sprint, press **Space** to jump, and use **Esc** to pause. On Android, drag on the left to move, drag on the right to aim, and use the on-screen action buttons.

## Campaign

- Hollow Market, Ashline Foundry, Dead Mile, Floodlight Stadium, and The Overgrowth each host ten missions. The same locations take on different routes and objectives as the campaign progresses.
- Missions include route clearance, supply transport, shelter defense, restoring power, extraction, and hostage rescue. Both hostages and the player must reach safety in a rescue.
- Runners close distance quickly, brutes absorb frontal hits with armor, and pouncers lunge from cover. Headshots earn **80 points** and other zombie hits earn **10**. The mission results show the final score.
- Maps, surface textures, zombie models, and sound effects are generated in Unity. The Android version targets 30 FPS and uses a pool of up to eight active zombies.

## Notices

The rendering configuration uses Unity’s Universal 3D template. [Unity template notice](Notices/Unity-URP-template.md)

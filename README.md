# FPS Microgame (WebGL / Three.js Port)

A playable WebGL port of the Unity FPS Microgame built with React, TypeScript, Tailwind CSS, and Three.js.

## Features Ported
- **3-Section Modular Sci-Fi Arena**: Observatory overlook, central courtyard with tactical cover, blue chevron ramps, elevated east/west catwalks, and north balcony.
- **First-Person Movement & Jetpack**: WASD movement, sprint, crouch, jump, and an unlockable Jetpack pickup (double-tap and hold `Space` in mid-air to thrust with automatic fuel recharge).
- **3 Weapons**:
  1. **Pulse Blaster** — automatic energy blaster with zoom aim and recharging core.
  2. **Scatter Shotgun** — unlockable close-range 6-pellet spread weapon.
  3. **Disc Launcher** — unlockable charge-to-fire explosive plasma disc launcher with radial splash damage.
- **Enemy AI**: Patrolling **HoverBots** (patrol, detect, chase, strafe, shoot, explode) and stationary **Turrets** (scan, alert delay, gimbal tracking, rapid fire).
- **HUD & Game Flow**: Intro arena flyover, compass bar with enemy/pickup blips, objective tracker, notification toasts, dynamic crosshairs with hitmarkers, pause menu with sensitivity/audio controls, and victory/defeat screens.
- **Procedural Audio & PBR Textures**: Web Audio API synthesized sound effects and procedural canvas textures with zero external asset dependencies.

## Running Locally
```bash
npm install
npm run dev
```

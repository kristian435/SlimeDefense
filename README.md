# SlimeDefense

**SlimeDefense** is a Unity tower defense game where you stop slime enemies using land towers and ships. You can place towers on the ground or snap them onto a ship's deck to boost their stats.

## Features

* **Two Ways to Build:** Place towers and ships by dragging (`TowerDrag`) or clicking twice (`TowerPlacer`).
* **Ships & Deck Buffs:** Ships (`ShipDeckBuff`) must be placed in water (5 tiles wide) and have deck spots (`SnapSpot`) that make mounted towers stronger and faster.
* **Shooting & Sound Effects:** Towers target enemies (`Tower`), fire projectiles (`Projectile`), and play shooting sounds (`TowerShootingAudio`).
* **Main Menu & Audio Settings:** Includes a main menu (`MainMenu`) with a working volume slider.

## Main Scripts

* `TowerDrag.cs` — Handles drag-and-drop building.
* `TowerPlacer.cs` — Handles two-click building and placement previews.
* `ShipDeckBuff.cs` — Checks water space for ships and buffs towers placed on deck.
* `Tower.cs` — Handles enemy targeting, shooting, upgrades, and selling.
* `Projectile.cs` — Moves bullets to targets and deals damage.
* `TowerShootingAudio.cs` — Plays tower shooting sounds.
* `MainMenu.cs` — Controls the main menu and volume settings.

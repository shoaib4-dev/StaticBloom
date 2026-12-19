# Static Bloom

A 2D top-down tactical puzzle-stealth game built in **Unity 2022.3.45f1** (2D URP, C#).

You have **no weapon**. You are Agent Ghost, a field engineer inside a research lab where a virus has taken control of the machines. Your hacking device turns infected machines into your allies for 30 seconds. Reach the Power Core in the final sector and shut it down.

## Download (Windows)

Download `StaticBloom_Windows_Build.zip` from the [Releases page](../../releases/tag/v1.0), unzip it and run `Static Bloom.exe`.

## How to play

- **Health** drops when machines attack you. At 0 the game is over.
- **Battery** is spent on every hack and recharges slowly.
- **Infection** rises with every hack and slowly falls when you stop. At 100% the game is over.
- Hacked machines fight for you for 30 seconds.
- **Secret Files** (6 in total) give +250 score each and reveal what happened in the lab.
- Each level gives up to 3 stars: finish the level, lose little health, finish quickly.
- 6 sectors. The last one ends with the Power Core shutdown.

## Controls

| Action | Keys |
|---|---|
| Move | WASD or Arrow keys |
| Dash | Left Shift |
| Hack | Hold Space (nearest machine) or hold mouse button |
| Interact | E or F |
| Pause | Esc or P |

Menus work with the mouse, and with Up/Down arrows plus Enter.

## Run from source

1. Install Unity **2022.3.45f1**.
2. Open this folder as a Unity project.
3. Open `Assets/Scenes/MainMenu.unity` and press Play.

## Project structure

- `Assets/Scripts/Core` - game manager, events, state machine, audio, input
- `Assets/Scripts/Data` - ScriptableObject definitions (machines, rooms, player config)
- `Assets/Scripts/Player` - movement, hacking device, health, battery, infection
- `Assets/Scripts/Machines` - turrets, drones, doors, machine states, factory
- `Assets/Scripts/UI` - HUD, menus, loading, level complete, victory and game over screens
- `Assets/Scripts/World` - rooms, pickups, camera, screen shake, effects
- `Assets/ScriptableObjects` - balancing data for machines and the 6 rooms

## Design and programming concepts used

- Composition over inheritance (small components such as Health, Targeting, WeaponController)
- Interfaces: IState, IDamageable, IHackable, IInteractable
- Observer pattern through a static GameEvents hub
- Finite state machines for machines and the player
- Factory plus data-driven design with ScriptableObjects
- Game feel: screen shake, hit pause, particles, dynamic music and sound

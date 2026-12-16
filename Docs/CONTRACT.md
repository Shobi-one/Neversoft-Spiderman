# Nightline: team contract

Original third-person rooftop action game. Hero: **Kestrel**, a courier-turned-vigilante with a wrist tether.
City: Port Vesper, at night. Enemies: the Blackout Crew. Level 1, "Dead Air": cross the harbour rooftops,
free 3 captive radio engineers, defeat their guards, reach the broadcast tower.

Nothing may copy an existing game or franchise: no names, characters, costumes, levels, UI art or music from one.
Do not open, import or reference anything in `Assets/Assets/`.

| Branch | Owns (only edit here) |
|---|---|
| feature/gameplay | `Assets/Game/Gameplay/` |
| feature/characters | `Assets/Game/Characters/` |
| feature/level | `Assets/Game/Level/`, `Assets/Game/Scenes/` |
| feature/ui | `Assets/Game/UI/` |

- `Assets/Game/Core/Contracts.cs` is the only shared surface. Don't edit it; report what is missing instead.
- Don't reference another area's classes. Use `Factory` and `GameEvents`, and tolerate a null factory.
- Unity 6000.6.4f1, URP, new Input System only (`Keyboard.current`, `Mouse.current`, `Gamepad.current`).
- One assembly (no asmdefs). Namespace `Nightline.<Area>`. Editor code goes in an `Editor/` folder.
- Build everything from code: no hand-written `.unity`, `.prefab`, `.mat` or `.meta` files. Don't launch Unity.
- Level spawns actors via `Factory`. It counts rescues by watching the captive GameObjects it spawned become
  inactive, and raises `Rescues`, `Objective` and `Completed`.
- A rescued captive: Gameplay plays a short reaction, then calls `gameObject.SetActive(false)`.
- A defeated thug stays active, in `AnimState.Down`, with `IDamageable.IsAlive == false`.
- Gameplay raises `Health`, `Tether`, `Prompt`, `Died`. UI owns pause (Esc / Start) using `Time.timeScale`,
  and restart by reloading the active scene. Static event subscribers must unsubscribe in `OnDestroy`.

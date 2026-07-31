# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Blumenkranz is a 2D platformer game built with **Unity 2022.3.62t12** on the **Tuanjie (团结) engine 1.10.0** — a China-region Unity variant. Uses **Universal Render Pipeline 14.2.0-t1** with the **2D Renderer** (via `Renderer2D.asset`).

## Build & Development

- Open `Blumenkranz.sln` in an IDE or open the project folder in the Unity/Tuanjie Editor
- The default scene is `Assets/Scenes/SampleScene.unity`
- Platform targets: Standalone (Windows/Mac/Linux), Android, iOS, and OpenHarmony
- Code editor: Visual Studio with the `Microsoft.VisualStudio.Workload.ManagedGame` workload
- All C# source compiles into a single `Assembly-CSharp` project (no asmdef files present)
- No CI/CD pipeline is configured

## Architecture

All gameplay code lives under `Assets/Platformer Template/Scripts/` in the `Platformer` namespace.

### Singleton Managers
`GameManager`, `UIManager`, and `CameraManager` use a singleton pattern — each has a static `Instance` reference initialized in `Awake()`. They persist per-scene (no `DontDestroyOnLoad`).

### Core Interfaces
- **`IController`** — defines `Move()`, `Rotation()`, `Attack()`, `Animation()`, `Death()` for any controllable entity. Implemented by `PlayerController` and `EnemyController`.
- **`ICombat`** — defines `HitDetected()`, `AttackForce()`, `RangeAttack()`, `MeleeAttack()`. Implemented by `PlayerCombat` and `EnemyCombat`.

### Entity Architecture
- **`Stats`** component holds HP (`StatsData` struct) and fires a `DeathEvent` delegate when HP ≤ 0. Attached to both player and enemy GameObjects.
- **`Combat`** (base class) handles hit detection via a child `CombatTrigger` collider, spawns ranged weapon prefabs, and delegates melee damage. `PlayerCombat` and `EnemyCombat` inherit from it and implement `ICombat`.
- **`AnimatorController`** is a thin wrapper around Unity's `Animator` that all entities use for animation state changes.

### Player (`PlayerController`)
Located on a GameObject tagged `"Player"`. Input is read through `InputManager` (a `[Serializable]` class, not a MonoBehaviour), which uses conditional compilation:
- **Standalone**: reads `Input.GetAxis` for movement and `InputConfig` ScriptableObject keybindings for actions
- **Mobile (Android/iOS)**: reads from `VirtualJoystick.joystickMoveDir` and `MobileController.action` dictionary

Movement is `transform.Translate`-based in `FixedUpdate`. Jump/roll apply forces via `Rigidbody2D.velocity`. Attack uses an animation-driven combo system with a time window for chaining.

### Enemy AI (`EnemyController`)
Supports three states managed via coroutines: **patrolling** (sinusoidal movement within a radius), **following** (triggered by `EnemyEyesTrigger` when player enters detection zone), and **returning** to start position when player escapes or is unreachable. `EnemyConfig` is a ScriptableObject defining HP and damage range per enemy type.

### Combat Flow
1. `CombatTrigger` (child collider) detects `OnTriggerEnter2D`
2. Fires `OnHit` delegate → `Combat.HitDetected()`
3. Overridden in subclass (`PlayerCombat`/`EnemyCombat`) to check the other entity's tag and apply damage via `Stats.GetDamage()`
4. `HitEffect` temporarily swaps the victim's material for a flash effect; `CameraShakeEffect` triggers on hit

### Items
`PickUpItem` is a base class with a `PickUpEvent` delegate. `HealthBottle` inherits it and restores player HP.

### Code Style Notes
- Extensive use of C# delegate events for decoupling (death, hit detection, pickup)
- Custom utility types: `DoubleFloat` (min/max range with `Random()`), `DoubleInt`
- Heavy use of `[HideInInspector]` for inspector-exposed fields set at runtime
- No unit tests exist despite `com.unity.test-framework` being in the package manifest
- Package `cn.tuanjie.codely.bridge` is a Tuanjie-specific integration with the Codely service

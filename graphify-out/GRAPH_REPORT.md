# Graph Report - FPS  (2026-12-25)

## Corpus Check
- 38 files · ~23,574 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 319 file(s) not represented in the graph (top: .meta 199, .asset 36, .prefab 33)
- WARNING: 319 of 384 files seen (83%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 987 nodes · 1898 edges · 96 communities (42 shown, 54 thin omitted)
- Extraction: 96% EXTRACTED · 4% INFERRED · 0% AMBIGUOUS · INFERRED: 75 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `1e755b40`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- @PlayerInput
- EnemyAI
- com.unity.modules.audio@1.0.0
- EnemyHealth
- com.unity.render-pipelines.core
- com.unity.modules.jsonserialize@1.0.0
- com.unity.burst@1.8.17
- Transform
- MatchManager
- com.unity.modules.physics@1.0.0
- com.unity.test-framework@1.1.31
- Bullet.HandleHit
- packages-lock.json
- WeaponManager
- manifest.json
- dependencies
- com.unity.modules.imgui@1.0.0
- com.unity.nuget.mono-cecil@1.11.5
- GrenadeNade
- com.unity.modules.imageconversion@1.0.0
- dependencies
- SwapBossToSwat.Run
- com.unity.modules.screencapture@1.0.0
- PlayerHealth
- OnfootActions
- PlayerMovement
- IOnfootActions
- com.unity.modules.uielements@1.0.0
- CrosshairUI
- dependencies
- com.unity.modules.physicscore2d@1.0.0
- AIState
- com.termway.ide.antigravity
- com.unity.modules.director
- com.unity.collab-proxy
- com.unity.ide.rider
- ReadmeEditor
- SmokeCloud
- dependencies
- com.unity.modules.particlesystem
- Difficulty
- com.unity.modules.umbra
- com.unity.ai.assistant@2.22.0-pre.1
- com.unity.ai.inference@2.6.1
- com.unity.ai.navigation@2.0.17
- com.unity.cloud.gltfast@6.21.0
- com.unity.collab-proxy@2.14.0
- com.unity.ide.rider@3.1.0
- com.unity.ide.visualstudio@2.0.28
- com.unity.inputsystem@1.20.1
- com.unity.modules.accessibility@1.0.0
- com.unity.modules.animation@1.0.0
- com.unity.modules.assetbundle@1.0.0
- com.unity.modules.audio@1.0.0
- com.unity.modules.cloth@1.0.0
- com.unity.modules.imageconversion@1.0.0
- com.unity.modules.imgui@1.0.0
- com.unity.modules.jsonserialize@1.0.0
- com.unity.modules.particlesystem@1.0.0
- com.unity.modules.physics@1.0.0
- com.unity.modules.physics2d@1.0.0
- com.unity.modules.screencapture@1.0.0
- com.unity.modules.terrain@1.0.0
- com.unity.modules.terrainphysics@1.0.0
- com.unity.modules.tilemap@1.0.0
- com.unity.modules.ui@1.0.0
- com.unity.modules.umbra@1.0.0
- com.unity.modules.unityanalytics@1.0.0
- com.unity.modules.unitywebrequest@1.0.0
- com.unity.modules.unitywebrequestassetbundle@1.0.0
- com.unity.modules.unitywebrequesttexture@1.0.0
- com.unity.modules.unitywebrequestwww@1.0.0
- com.unity.modules.vectorgraphics@1.0.0
- com.unity.modules.vehicles@1.0.0
- com.unity.modules.video@1.0.0
- com.unity.modules.wind@1.0.0
- com.unity.pipeline@1.0.1
- com.unity.render-pipelines.universal@17.6.0
- com.unity.ugui@2.6.0
- Readme
- com.unity.modules.tetgen
- com.unity.modules.assetbundle
- com.unity.modules.unitywebrequest@1.0.0
- com.unity.modules.unitywebrequestassetbundle
- com.unity.modules.unitywebrequestaudio
- com.unity.modules.unityanalytics
- com.unity.modules.imageconversion@1.0.0
- dependencies
- com.unity.modules.video
- DestroyAfterTime

## God Nodes (most connected - your core abstractions)
1. `MatchManager` - 65 edges
2. `EnemyAI` - 49 edges
3. `WeaponShopUI` - 31 edges
4. `@PlayerInput` - 29 edges
5. `WeaponManager` - 28 edges
6. `Gun` - 26 edges
7. `PlayerHealthHUD` - 24 edges
8. `BossController` - 22 edges
9. `EnemyHealth` - 22 edges
10. `OnfootActions` - 21 edges

## Surprising Connections (you probably didn't know these)
- `3. Input System & Gameplay Coupling Rules (DO NOT BREAK)` --references--> `PlayerShooting`  [INFERRED]
  AGENTS.md → Assets/Script/PlayerShooting.cs
- `3. Input System & Gameplay Coupling Rules (DO NOT BREAK)` --references--> `PlayerShooting`  [INFERRED]
  .antigravity/rules/unity-fps.md → Assets/Script/PlayerShooting.cs
- `EnemyAI` --references--> `EnemyHealth`  [EXTRACTED]
  Assets/Script/AI/EnemyAI.cs → Assets/Script/AI/EnemyHealth.cs
- `MatchManager` --references--> `EnemyHealth`  [EXTRACTED]
  Assets/Script/MatchManager.cs → Assets/Script/AI/EnemyHealth.cs
- `PlayerHealthHUD` --references--> `PlayerHealth`  [EXTRACTED]
  Assets/Script/UI/PlayerHealthHUD.cs → Assets/Script/AI/PlayerHealth.cs

## Import Cycles
- None detected.

## Communities (96 total, 54 thin omitted)

### Community 0 - "@PlayerInput"
Cohesion: 0.11
Nodes (6): @PlayerInput, asset, bindingMask, bindings, controlSchemes, devices

### Community 1 - "EnemyAI"
Cohesion: 0.08
Nodes (3): BossController, EnemyAI, EnemyWeapon

### Community 3 - "com.unity.modules.audio@1.0.0"
Cohesion: 0.33
Nodes (6): dependencies, depth, source, version, com.unity.modules.audio@1.0.0, com.unity.modules.audio

### Community 4 - "EnemyHealth"
Cohesion: 0.22
Nodes (3): EnemyHealth, IsDead, Hitbox

### Community 5 - "com.unity.render-pipelines.core"
Cohesion: 0.06
Nodes (35): dependencies, depth, source, version, depth, source, version, dependencies (+27 more)

### Community 6 - "com.unity.modules.jsonserialize@1.0.0"
Cohesion: 0.08
Nodes (27): dependencies, depth, source, version, dependencies, depth, source, version (+19 more)

### Community 7 - "com.unity.burst@1.8.17"
Cohesion: 0.09
Nodes (24): dependencies, depth, source, url, version, dependencies, depth, source (+16 more)

### Community 9 - "MatchManager"
Cohesion: 0.07
Nodes (9): MatchManager, BuyTimeRemaining, CurrentMoney, Instance, IsBuyPhaseActive, IsInMenu, WeaponShopUI, ClosedByEscThisFrame (+1 more)

### Community 10 - "com.unity.modules.physics@1.0.0"
Cohesion: 0.12
Nodes (16): dependencies, depth, source, version, dependencies, depth, source, version (+8 more)

### Community 11 - "com.unity.test-framework@1.1.31"
Cohesion: 0.12
Nodes (18): dependencies, dependencies, depth, source, url, version, depth, dependencies (+10 more)

### Community 13 - "packages-lock.json"
Cohesion: 0.10
Nodes (19): dependencies, depth, source, url, version, dependencies, depth, source (+11 more)

### Community 14 - "WeaponManager"
Cohesion: 0.05
Nodes (25): 1. Project Overview & Directory Structure, 2. File & Metadata Integrity (CRITICAL), 3. Input System & Gameplay Coupling Rules (DO NOT BREAK), 4. Unity 6 Coding & MCP Workflow, AGENTS.md - Unity 6 FPS Project Architecture & Rules, 1. Project Overview & Directory Structure, 2. File & Metadata Integrity (CRITICAL), 3. Input System & Gameplay Coupling Rules (DO NOT BREAK) (+17 more)

### Community 15 - "manifest.json"
Cohesion: 0.15
Nodes (12): com.unity.modules.adaptiveperformance@1.0.0, com.unity.modules.ai@1.0.0, com.unity.modules.androidjni@1.0.0, com.unity.modules.director@1.0.0, com.unity.modules.tetgen@1.0.0, com.unity.modules.xr@1.0.0, com.unity.modules.ai, com.unity.modules.androidjni (+4 more)

### Community 16 - "dependencies"
Cohesion: 0.15
Nodes (13): dependencies, com.coplaydev.unity-mcp@https://github.com/CoplayDev/unity-mc..., com.termway.ide.antigravity@https://github.com/TermWay/unity-ide-..., com.unity.modules.physicscore2d@1.0.0, com.unity.modules.timelinefoundation@1.0.0, com.unity.modules.uielements@1.0.0, com.unity.modules.unitywebrequestaudio@1.0.0, com.unity.modules.physicscore2d (+5 more)

### Community 17 - "com.unity.modules.imgui@1.0.0"
Cohesion: 0.11
Nodes (18): dependencies, depth, source, version, dependencies, depth, source, version (+10 more)

### Community 18 - "com.unity.nuget.mono-cecil@1.11.5"
Cohesion: 0.15
Nodes (13): dependencies, depth, source, url, version, dependencies, depth, source (+5 more)

### Community 20 - "com.unity.modules.imageconversion@1.0.0"
Cohesion: 0.15
Nodes (13): dependencies, depth, hash, source, version, dependencies, depth, source (+5 more)

### Community 21 - "dependencies"
Cohesion: 0.11
Nodes (18): dependencies, depth, source, version, dependencies, depth, source, url (+10 more)

### Community 23 - "com.unity.modules.screencapture@1.0.0"
Cohesion: 0.11
Nodes (19): dependencies, depth, source, url, version, dependencies, depth, source (+11 more)

### Community 24 - "PlayerHealth"
Cohesion: 0.25
Nodes (3): PlayerHealth, CurrentHealth, IsDead

### Community 25 - "OnfootActions"
Cohesion: 0.15
Nodes (11): @Onfoot, OnfootActions, @Drop, enabled, @Jump, @Look, @Movement, @PickUp (+3 more)

### Community 28 - "com.unity.modules.uielements@1.0.0"
Cohesion: 0.18
Nodes (11): dependencies, depth, source, url, version, depth, source, version (+3 more)

### Community 31 - "dependencies"
Cohesion: 0.11
Nodes (19): dependencies, depth, source, version, dependencies, depth, source, version (+11 more)

### Community 33 - "com.unity.modules.physicscore2d@1.0.0"
Cohesion: 0.12
Nodes (17): dependencies, depth, source, version, dependencies, depth, source, version (+9 more)

### Community 34 - "AIState"
Cohesion: 0.33
Nodes (6): AIState, Attack, Chase, Dead, Patrol, Search

### Community 35 - "com.termway.ide.antigravity"
Cohesion: 0.33
Nodes (6): dependencies, depth, hash, source, version, com.termway.ide.antigravity

### Community 36 - "com.unity.modules.director"
Cohesion: 0.40
Nodes (5): dependencies, depth, source, version, com.unity.modules.director

### Community 37 - "com.unity.collab-proxy"
Cohesion: 0.33
Nodes (6): dependencies, depth, source, url, version, com.unity.collab-proxy

### Community 39 - "com.unity.ide.rider"
Cohesion: 0.33
Nodes (6): dependencies, depth, source, url, version, com.unity.ide.rider

### Community 42 - "dependencies"
Cohesion: 0.10
Nodes (22): dependencies, depth, source, version, dependencies, depth, source, version (+14 more)

### Community 43 - "com.unity.modules.particlesystem"
Cohesion: 0.40
Nodes (5): dependencies, depth, source, version, com.unity.modules.particlesystem

### Community 45 - "Difficulty"
Cohesion: 0.29
Nodes (5): GameMatchConfig, Difficulty, Easy, Hard, Medium

### Community 46 - "com.unity.modules.umbra"
Cohesion: 0.40
Nodes (5): dependencies, depth, source, version, com.unity.modules.umbra

### Community 85 - "com.unity.modules.tetgen"
Cohesion: 0.40
Nodes (5): dependencies, depth, source, version, com.unity.modules.tetgen

### Community 86 - "com.unity.modules.assetbundle"
Cohesion: 0.33
Nodes (6): dependencies, depth, source, version, com.unity.modules.assetbundle, com.unity.modules.assetbundle

### Community 87 - "com.unity.modules.unitywebrequest@1.0.0"
Cohesion: 0.33
Nodes (6): dependencies, depth, source, version, com.unity.modules.unitywebrequest@1.0.0, com.unity.modules.unitywebrequest

### Community 88 - "com.unity.modules.unitywebrequestassetbundle"
Cohesion: 0.33
Nodes (6): dependencies, depth, source, version, com.unity.modules.unitywebrequestassetbundle, com.unity.modules.unitywebrequestassetbundle

### Community 89 - "com.unity.modules.unitywebrequestaudio"
Cohesion: 0.33
Nodes (6): dependencies, depth, source, version, com.unity.modules.unitywebrequestaudio, com.unity.modules.unitywebrequestaudio

### Community 90 - "com.unity.modules.unityanalytics"
Cohesion: 0.40
Nodes (5): dependencies, depth, source, version, com.unity.modules.unityanalytics

### Community 91 - "com.unity.modules.imageconversion@1.0.0"
Cohesion: 0.12
Nodes (16): dependencies, depth, source, version, dependencies, depth, source, version (+8 more)

### Community 92 - "dependencies"
Cohesion: 0.40
Nodes (5): dependencies, depth, source, version, com.unity.modules.unitywebrequestwww

### Community 93 - "com.unity.modules.video"
Cohesion: 0.40
Nodes (5): dependencies, depth, source, version, com.unity.modules.video

## Knowledge Gaps
- **39 isolated node(s):** `Patrol`, `Chase`, `Attack`, `Dead`, `Search` (+34 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 357 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **54 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `dependencies` connect `dependencies` to `com.unity.modules.audio@1.0.0`, `com.unity.render-pipelines.core`, `com.unity.modules.jsonserialize@1.0.0`, `com.unity.burst@1.8.17`, `com.unity.modules.physics@1.0.0`, `com.unity.test-framework@1.1.31`, `packages-lock.json`, `com.unity.modules.imgui@1.0.0`, `com.unity.nuget.mono-cecil@1.11.5`, `com.unity.modules.imageconversion@1.0.0`, `dependencies`, `com.unity.modules.screencapture@1.0.0`, `com.unity.modules.uielements@1.0.0`, `dependencies`, `com.unity.modules.physicscore2d@1.0.0`, `com.termway.ide.antigravity`, `com.unity.modules.director`, `com.unity.collab-proxy`, `com.unity.ide.rider`, `com.unity.modules.particlesystem`, `com.unity.modules.umbra`, `com.unity.modules.tetgen`, `com.unity.modules.assetbundle`, `com.unity.modules.unitywebrequest@1.0.0`, `com.unity.modules.unitywebrequestassetbundle`, `com.unity.modules.unitywebrequestaudio`, `com.unity.modules.unityanalytics`, `com.unity.modules.imageconversion@1.0.0`, `dependencies`, `com.unity.modules.video`?**
  _High betweenness centrality (0.135) - this node is a cross-community bridge._
- **What connects `Patrol`, `Chase`, `Attack` to the rest of the system?**
  _39 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `@PlayerInput` be split into smaller, more focused modules?**
  _Cohesion score 0.10822510822510822 - nodes in this community are weakly interconnected._
- **Why does `MatchManager` connect `MatchManager` to `EnemyAI`, `EnemyHealth`, `MatchManager.cs`, `Transform`, `SmokeCloud`, `Bullet.HandleHit`, `WeaponManager`, `GrenadeNade`?**
  _High betweenness centrality (0.071) - this node is a cross-community bridge._
- **Should `EnemyAI` be split into smaller, more focused modules?**
  _Cohesion score 0.0777928539122569 - nodes in this community are weakly interconnected._
- **Why does `@PlayerInput` connect `@PlayerInput` to `SmokeCloud`, `system_collections`, `OnfootActions`, `IOnfootActions`, `IEnumerator`?**
  _High betweenness centrality (0.050) - this node is a cross-community bridge._
- **Should `com.unity.render-pipelines.core` be split into smaller, more focused modules?**
  _Cohesion score 0.06050420168067227 - nodes in this community are weakly interconnected._
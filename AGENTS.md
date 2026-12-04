# AGENTS.md - Unity 6 FPS Project Architecture & Rules
[TOKEN SAVING RULES]
1. Tuyệt đối KHÔNG đọc trực tiếp nội dung thô của các file `.unity`, `.prefab`, `.meta`, `.fbx`, `.asset` hoặc thư mục `Library/` — chỉ dùng `unityMCP` để truy vấn Hierarchy/Component khi cần.
2. Khi đọc code C#, chỉ đọc đúng file liên quan tới nhiệm vụ; nếu file dài, chỉ đọc phần hàm cần sửa.
3. Trả lời cực kỳ ngắn gọn bằng gạch đầu dòng: nêu file đã sửa, thay đổi chính và kết quả kiểm tra Console. Không giải thích lý thuyết dài dòng, không lặp lại toàn bộ nội dung file code.
4. Gom nhiều thao tác `unityMCP` vào ít lượt gọi nhất có thể và luôn lưu Scene/Prefab sau khi chỉnh xong.
## 1. Project Overview & Directory Structure
- **Engine:** Unity 6 (`6000.6`) with Universal Render Pipeline (URP).
- **Main Scene:** `Assets/Scenes/GameScene.unity`.
- **Strict Folder Conventions:**
  - `Assets/Script/` (Singular — NEVER create `Assets/Scripts/`): Contains all C# gameplay scripts (`Bullet.cs`, `DestroyAfterTime.cs`, `Gun.cs`, `PickUp.cs`, `PlayerLook.cs`, `PlayerMovement.cs`, `PlayerShooting.cs`) and `Assets/Script/AI/` (`PlayerHealth.cs`, `EnemyHealth.cs`, `Hitbox.cs`, `EnemyWeapon.cs`, `EnemyAI.cs`, `BossController.cs`).
  - `Assets/input/`: Contains `PlayerInput.inputactions`.
  - `Assets/Prefabs/`:
    - Held weapons: `AK47.prefab`, `Glock.prefab`, `M4A1.prefab`, `Knife_01.prefab`.
    - Dropped weapons: `AK47(Dropped).prefab`, `Glock(Dropped).prefab`, `M4A1(Dropped).prefab`.
    - Projectiles & VFX: `BulletLite_01.prefab`, `RiffleBullet.prefab`, `WeaponFlash.prefab`.
  - `Assets/Materials/` & `Assets/Models/`: Custom materials and models.
  - **Read-Only / Protected Folders:** NEVER modify or delete files inside `Assets/LowPolyWeapons_LITE/`, `ProjectSettings/`, or `Packages/` unless explicitly instructed.

## 2. File & Metadata Integrity (CRITICAL)
- **NEVER touch `.meta` files:** Do not create, edit, rename, move, or delete `.meta` files directly. Always let Unity Editor or Unity MCP handle asset creation and renaming so GUIDs remain intact.
- **Preserve Serialized Inspector Fields:** Do NOT rename, remove, or change the data types of existing `public` or `[SerializeField]` fields across any script, as all weapon prefabs and `Player` rely on these serialized bindings:
  - `PlayerMovement.cs`: `moveSpeed`, `jumpForce`, `groundCheck`, `groundDistance`, `groundMask` (Layer 6: `Ground`).
  - `PlayerLook.cs`: `mouseSensitivity`, `cam`, `recoilSnappiness`, `recoilReturnSpeed`, `recoveryDelay`, `maxVerticalRecoil`.
  - `PlayerShooting.cs`: `gun`, `gunHolder`.
  - `Gun.cs`: `reloadTime`, `fireRate`, `magSize`, `bullet`, `bulletSpawnPoint`, `weaponFlash`, `playerLook`, `droppedWeapon`, `recoilDistance`, `recoilKickUp`, `recoilSpeed`, `cameraVerticalRecoil`, `cameraHorizontalRecoil`.
  - `PickUp.cs`: `highlightMaterial`, `weaponPrefab`, `lookRange`.
  - `Bullet.cs`: `speed`, `lifeTime`, `damage`, `isEnemyBullet`.
  - `DestroyAfterTime.cs`: `time`.
  - `PlayerHealth.cs`: `maxHealth`.
  - `EnemyHealth.cs`: `maxHealth`, `damageReduction`.
  - `Hitbox.cs`: `enemyHealth`, `damageMultiplier`.
  - `EnemyWeapon.cs`: `fireRate`, `damage`, `spreadAngle`, `firePoint`, `bulletPrefab`, `weaponFlash`.
  - `EnemyAI.cs`: `detectionRange`, `attackRange`, `viewAngle`, `rotationSpeed`, `eyePoint`, `obstacleMask`, `patrolRadius`, `patrolWaitTime`, `waypoints`.
  - `BossController.cs`: `burstCount`, `burstInterval`, `burstCooldown`, `strafeSpeed`, `strafeChangeInterval`, `armorDamageReduction`.

## 3. Input System & Gameplay Coupling Rules (DO NOT BREAK)
- **New Input System (`SendMessages` Behavior):**
  - The project uses `UnityEngine.InputSystem` with `PlayerInput` set to **Send Messages** using Action Map `Onfoot`.
  - **NEVER rename** the action names in `PlayerInput.inputactions` or their corresponding C# callback methods: `OnMovement`, `OnJump`, `OnLook`, `OnShoot`, `OnShootRelease`, `OnReload`, `OnPickUp`, `OnDrop`.
- **Two-Way Weapon Prefab Linking:**
  - Every held weapon prefab (`<Weapon>.prefab` with `Gun.cs`) must have its `droppedWeapon` field assigned to `<Weapon>(Dropped).prefab`.
  - Every dropped weapon prefab (`<Weapon>(Dropped).prefab` with `PickUp.cs` + `PlayerInput`) must have its `weaponPrefab` field assigned back to `<Weapon>.prefab` and `highlightMaterial` assigned.
  - When adding a new weapon, ALWAYS configure both prefabs via Unity MCP and verify all Inspector references are non-null.
- **Projectile Orientation & Collision (`Bullet.cs`):**
  - `Bullet.cs` uses Unity 6 `rb.linearVelocity = transform.forward * speed` BEFORE calling `transform.Rotate(0f, 90f, 0f)` to visually align the bullet mesh. **DO NOT** reorder or remove `transform.Rotate(0f, 90f, 0f)` or bullets will fly sideways.
  - `Bullet.cs` ignores collisions via `CompareTag("Player")`. Ensure `Player` in `GameScene` keeps/uses the `"Player"` tag if bullet self-collision occurs.
- **Single Player Assumption:** `PickUp.cs` locates the player via `FindFirstObjectByType<PlayerShooting>()`. Never place duplicate `PlayerShooting` components in `GameScene`.

## 4. Unity 6 Coding & MCP Workflow
- **Unity 6 APIs:** Always use modern Unity 6 APIs (`rb.linearVelocity`, `FindFirstObjectByType<T>()`). Never use deprecated APIs (`rb.velocity`, `FindObjectOfType<T>()`) or legacy `UnityEngine.Input`.
- **Minimal, Surgical Edits:** Modify only the methods directly related to the user's request. Do not refactor, rename, or reformat unrelated working scripts.
- **Verification Loop via Unity MCP:**
  1. Inspect target GameObjects/Components via MCP before making scene or prefab edits.
  2. After any C# edit, wait for Unity compilation and check Unity Console logs for compiler errors (`CSxxxx`).
  3. Run a brief Play Mode check when modifying gameplay mechanics, verify zero `NullReferenceException` logs, stop Play Mode, and save `GameScene`.
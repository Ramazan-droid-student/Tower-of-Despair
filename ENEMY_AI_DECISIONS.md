## Enemies + AI (YepAndTeam — Branch `Enemy-AI`, PR #1)

### 1. What I asked AI
I asked AI to generate the enemy movement along map waypoints (`RoutePath.cs`, `BossWalker.cs`), the boss ability state machine (`BossAbilityController.cs`), and the enemy/boss HP bar HUD (`BossIdentityHud.cs`) for three worlds (Madara, Doflamingo, Aizen).

### 2. Concrete Bug Found
- **Bug 1 (Boss ability trigger & movement lock):** In the initial generated code, the boss ability triggered even when HP reached `0` (dead boss briefly entered `Warning/Casting`), and Aizen's boss wave could end before his two decoys (`AizenDecoy.cs`) were destroyed.
- **Bug 2 (Boss escape condition):** Bosses were treated like regular mobs when reaching the end of `RoutePath`, only subtracting normal life points instead of immediately causing a defeat.

### 3. Verified Fix
- Added a strict guard in `BossAbilityController.cs` so the `Moving → Warning → Casting → Active` transition only triggers once while `HP > 0` and `HP <= 50%`, locking movement during `Warning` and `Casting`.
- Updated `PrototypeGame.cs` / `BossWalker.cs` so a boss reaching the base sets `BossEscaped = true` and immediately triggers `CampaignState.Defeat` regardless of remaining lives, and waves wait until all active enemies and Aizen decoys are resolved.
- Tested all 3 worlds (levels 1.3, 2.3, 3.3) in Unity Editor and on an Android device to verify HP bars, phase transitions, and defeat conditions.

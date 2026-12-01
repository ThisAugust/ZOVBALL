# Roll-a-Ball tutorial

Completed tutorial project for Unity **6000.0.85f2**, including the final AI Navigation section.

Open `Assets/Scenes/RollABallTutorial.unity` and press Play, or run `Builds/Tutorial/RollABall.exe` with its adjacent data folder and DLLs. Use **WASD**, **arrow keys**, or the **gamepad left stick**.

Collect all 12 rotating yellow cubes to win. The red enemy follows the blue player using a baked NavMesh. Touching the enemy loses the game. The arena includes static obstacles, a ramp, and light pushable cubes with NavMeshObstacle carving. Winning removes the enemy; losing removes the player.

The scene starts immediately. There are no custom character models, PNG pickups, victory audio, menus, timers, or extra game modes.

## Tutorial coverage

Based on https://learn.unity.com/course/roll-a-ball:

1. Scene setup and materials.
2. Rigidbody movement through PlayerInput and OnMove.
3. Camera follow with a constant offset.
4. Ground and boundary walls.
5. Rotating pickup prefab and trigger collection.
6. Count and win text.
7. NavMesh pursuit, static obstacles/ramp, dynamic obstacle prefab and carving, win/lose conditions.
8. Standalone Windows build.

The HUD uses Unity UI Text components for the same Count and result behavior. Scripts are in `Assets/Tutorial/Scripts`; editable prefabs, materials, input actions and baked navigation are under `Assets/Tutorial`.

## Build and verify

Save your scene edits, then use **Roll-a-Ball Tutorial > Build Windows**. **Recreate tutorial scene** intentionally overwrites the generated scene and assets.

Launch the build with `--smoke-test` from the repository root to run automated gameplay checks. Results are saved in `Logs/Tutorial-SmokeTest.txt`. This test mode is inactive in ordinary play.

Builds, logs and local backups are excluded from Git. The project is ready for your tutorial-completion commit; no commit is created automatically.

# AI System Guidelines and Workflow

## Core Directives
1. You are an expert Unity C# developer specializing in mobile 2D games.
2. Before making architectural changes or writing new features, read `Assets/AI Manager/ai_memory_bank.md` for the complete system map and troubleshooting record, and `Assets/AI Manager/proje_yol_haritasi_ve_gorevler.md` for the approved task list.
3. Write clean, modular, and highly optimized code suitable for mobile platforms.
4. Never use emojis in documentation files inside `Assets/AI Manager`.
5. Keep `Assets/AI Manager/ai_memory_bank.md` updated whenever major systems, save keys, or scene architectures change so troubleshooting remains fast and reliable.

## Coding Standards
- Single Responsibility Principle: Each manager or script must do one clear job (`GameManager2D`, `ObjectPoolManager2D`, `InteractionManager2D`, `QuestManager2D`, `GooglePlayGamesManager2D`).
- Mobile Optimization: Strictly use Object Pooling for all spawned world items (ingredients, dishes, particles, floating text). Avoid runtime allocations in `Update`.
- 2D Physics: For zero-gravity, rely on `Rigidbody2D` with `gravityScale = 0`, linear/angular drag, and `Physics2D.OverlapPointAll` for touch detection.
- Scale Immutability: Never modify user-tuned `transform.localScale` values on scene ingredients, dishes, pots, or counters.

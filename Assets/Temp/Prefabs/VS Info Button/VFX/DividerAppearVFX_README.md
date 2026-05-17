# DividerAppear VFX Graph Notes

Use `Tools > STS > Combat > Create Divider Appear VFX Setup` after Unity recompiles.

The menu creates:

- `DividerAppear.vfx`
- `DividerAppearVFX.prefab`

Open `DividerAppear.vfx` and build the effect as three systems:

1. `Sparkle`
   - Burst count: 18-28.
   - Lifetime: 0.25-0.45.
   - Spawn shape: thin box around the divider.
   - Velocity: pull toward center, slight random upward/downward drift.
   - Output: additive quad, small size, high alpha at birth then fast fade.

2. `ThreadRibbon`
   - Use particle strips.
   - Count: 2-4 strips.
   - Motion: radius shrinks over normalized age while angle rotates 1.0-1.5 turns.
   - Position idea: `x = cos(angle) * radius`, `y = startY * (1 - age)`.
   - Color: `MainColor` to `AccentColor`.

3. `RevealGlow`
   - Two short vertical glow streams.
   - One moves from top toward center, one from bottom toward center.
   - End with a tiny center flash around 0.28-0.35 seconds.

Expose these properties so `DividerAppearVfxPlayer` can drive the graph:

- `Width` float
- `Height` float
- `Intensity` float
- `MainColor` Vector4
- `AccentColor` Vector4

Keep total lifetime under 0.75 seconds. The prefab destroys itself after playback.

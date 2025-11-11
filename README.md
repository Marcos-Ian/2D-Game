# 2D Sprite Animation Game

A 2D side-scrolling game built with OpenTK featuring sprite-based character animations, camera systems, and dynamic backgrounds.

## New Movements Implemented

The game features a comprehensive movement system with multiple animation states:
- **Walk**: Basic horizontal movement using arrow keys or A/D keys, with smooth left/right directional changes
- **Run**: Enhanced speed movement activated by holding Shift while moving, with a 1.8x speed multiplier
- **Jump**: Vertical jump animation triggered by the Space bar with non-looping animation that transitions back to idle
- **Attack**: Combat animation triggered by F key or left mouse button, featuring a non-interruptible animation sequence
- **Idle**: Default standing animation that plays when no input is detected

All movements respect screen boundaries, keeping the character within the visible viewport. The character sprite automatically flips horizontally based on movement direction, maintaining proper visual orientation.

## State Machine Architecture

The animation state machine is implemented through the `AnimationController` class, which manages transitions between five distinct states: Idle, Walk, Run, Jump, and Attack. The system uses a validation-based approach where state transitions are checked for validity before execution. For example, jumping is only permitted when the character is grounded (`isGrounded = true`) and not climbing a ladder (`isOnLadder = false`).

The controller tracks the current animation state, frame timing, and playback progress. Each animation state is registered with specific properties including frame count, frame duration, and whether it loops. Non-looping animations (Jump and Attack) automatically transition back to Idle when complete through the `OnAnimationComplete()` callback. The state machine prevents interruption of critical animations - for instance, an attack animation must complete its full sequence before accepting new input, creating a deliberate action-commit gameplay mechanic.

Frame advancement uses delta-time accumulation, ensuring smooth animation regardless of framerate. When `currentFrameTime` exceeds `FrameDuration`, the system advances to the next frame, either looping back to frame 0 for repeating animations or stopping at the final frame for one-shot animations.

## Challenges and Solutions

**Challenge 1: Background Rendering Issues**
Initially, the background renderer was being called before initialization, causing `NullReferenceException` errors. This occurred because `SetupCurrentScenario()` was invoked in the game window constructor before OpenGL context was available. The solution was to restructure the initialization order in `OnLoad()`, ensuring `BackgroundRenderer` was instantiated and initialized before any scenario setup that might attempt to use it.

**Challenge 2: Character Positioning and Ground Alignment**
The character appeared to float above the ground due to improper Y-coordinate positioning. The spawn point was set too high (Y=300), making the character appear disconnected from the scene. This was resolved by adjusting the spawn position to `Y=60`, placing the character's feet at the appropriate ground level relative to the background image. Fine-tuning this value required visual testing to match the perspective of the background artwork.

**Challenge 3: Camera Boundary Constraints**
The camera bounds were initially too restrictive, creating invisible "barriers" that prevented smooth movement. The camera would stop at world boundaries while the player could still input movement, causing a jarring disconnect. Two solutions were implemented: First, camera bounds were expanded beyond world size (`-1000` to `WorldSize + 1000`) to allow free movement. Second, player position clamping was adjusted to use screen-space boundaries rather than world-space, ensuring the character stays visible within the viewport while allowing the camera to follow naturally.

**Challenge 4: Background Scaling and Aspect Ratio**
The background image wasn't filling the screen properly and appeared cropped or distorted. The initial implementation used a "cover" scaling mode which would crop parts of the image to fill the screen. This was solved by implementing a "stretch" scaling mode that scales the background to exactly match the viewport dimensions. While this can cause some distortion if aspect ratios don't match, it ensures the entire background is visible and fills the screen completely. An alternative "contain" mode was also implemented (commented out) for users who prefer letterboxing over stretching.

## Project Structure

```
SpriteGameOpenTk/
├── Animation/          # Animation state machine and data structures
├── Rendering/          # Sprite, background, and camera rendering systems
├── Core/              # Main game loop and program entry point
├── World/             # Scenario management and level data
├── Backgrounds/       # Background image assets
└── Wanderer Magican/  # Character sprite sheets
```

## Controls

- **A/D or Arrow Keys**: Move left/right
- **Shift**: Hold to run
- **Space**: Jump
- **F or Left Click**: Attack
- **N**: Next scenario
- **P**: Previous scenario
- **Escape**: Exit game

## Technical Features

- OpenGL-based rendering with custom shaders
- Delta-time frame-independent animation
- State machine with transition validation
- Dynamic camera system with smooth following
- Multi-scenario support with different backgrounds
- Sprite flipping for directional movement
- Configurable player scale (currently 2x size)

## Requirements

- .NET 6.0 or higher
- OpenTK 4.x
- SixLabors.ImageSharp (for texture loading)


## Assets

- Wizard : https://craftpix.net/freebies/free-wizard-sprite-sheets-pixel-art/
- Fountain background : https://craftpix.net/freebies/free-castle-interior-pixel-game-backgrounds/

using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using System;

namespace OpenTK_Sprite_Animation
{
    public class SpriteAnimationGame : GameWindow
    {
        private int shaderProgram;
        private int vao;
        private int vbo;
        private int ebo;
        private AnimationController animController;
        private SpriteRenderer spriteRenderer;
        private BackgroundRenderer backgroundRenderer;
        private Camera camera;
        private ScenarioManager scenarioManager;

        private Vector2 playerPosition;
        private float playerSpeed = 200f;
        private float runMultiplier = 1.8f;
        private bool facingRight = true;
        private float playerScale = 2.0f; // Scale factor for player sprite (1.0 = normal size)

        public SpriteAnimationGame()
            : base(GameWindowSettings.Default,
                   new NativeWindowSettings()
                   {
                       Title = "2D Animation Controller",
                       ClientSize = new Vector2i(800, 600),
                       WindowBorder = WindowBorder.Fixed,
                       StartVisible = false,
                       StartFocused = true,
                       API = ContextAPI.OpenGL,
                       Profile = ContextProfile.Core,
                       APIVersion = new Version(3, 3)
                   })
        {
            // Initialize scenario manager
            scenarioManager = new ScenarioManager();

            // Set player spawn position at ground level (bottom of screen)
            // Adjusted to align with ground in background image
            playerPosition = new Vector2(scenarioManager.CurrentScenario.SpawnPoint.X, 300);
        }

        protected override void OnLoad()
        {
            base.OnLoad();

            IsVisible = true;

            // Set background color from current scenario
            var bgColor = scenarioManager.CurrentScenario.BackgroundColor;
            GL.ClearColor(bgColor.R, bgColor.G, bgColor.B, bgColor.A);

            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

            // Initialize camera
            camera = new Camera(ClientSize.X, ClientSize.Y);

            // Set camera to not follow player (static camera)
            camera.SetSmoothSpeed(0f); ;

            // Initialize background renderer BEFORE setting up scenario
            backgroundRenderer = new BackgroundRenderer();
            backgroundRenderer.Initialize();

            // Now safe to setup scenario (which uses backgroundRenderer)
            SetupCurrentScenario();

            // Initialize animation controller
            animController = new AnimationController();

            // Base path for all assets
            string assetPath = "Wanderer Magican/";

            // Register animations with correct paths
            // Image 1: Idle animation (8 frames)
            animController.RegisterAnimation(AnimationState.Idle,
                new AnimationData(assetPath + "Idle.png", 8, 0.1f, true));

            // Image 2: Jump animation (8 frames)
            animController.RegisterAnimation(AnimationState.Jump,
                new AnimationData(assetPath + "Jump.png", 8, 0.08f, false));

            // Image 3: Run animation (8 frames)
            animController.RegisterAnimation(AnimationState.Run,
                new AnimationData(assetPath + "Run.png", 8, 0.06f, true));

            // Walk animation - 7 frames (896px width ÷ 128px height = 7 frames)
            animController.RegisterAnimation(AnimationState.Walk,
                new AnimationData(assetPath + "Walk.png", 7, 0.12f, true));

            // Attack animation - adjust frame count if needed (non-looping)
            animController.RegisterAnimation(AnimationState.Attack,
                new AnimationData(assetPath + "Attack_1.png", 7, 0.12f, false));

            // Set initial state
            animController.TrySetState(AnimationState.Idle);

            // Initialize sprite renderer
            spriteRenderer = new SpriteRenderer();
            spriteRenderer.Initialize();

            // Load initial texture
            LoadCurrentTexture();
        }

        private void SetupCurrentScenario()
        {
            var scenario = scenarioManager.CurrentScenario;

            Console.WriteLine($"[SetupCurrentScenario] Setting up: {scenario.Name}");
            Console.WriteLine($"[SetupCurrentScenario] Has background: {scenario.HasBackground}");
            Console.WriteLine($"[SetupCurrentScenario] Background path: {scenario.BackgroundPath}");

            // Set camera bounds to scenario world size
            // Using larger bounds to allow more freedom of movement
            camera.SetBounds(-1000, scenario.WorldSize.X + 1000, -1000, scenario.WorldSize.Y + 1000);

            // Spawn player at bottom of the screen (ground level)
            // Adjusted to align with ground in background image
            playerPosition = new Vector2(scenario.SpawnPoint.X, 60);

            // Snap camera to player immediately
            camera.SetTarget(playerPosition);
            camera.SnapToTarget();

            // Update background color
            GL.ClearColor(scenario.BackgroundColor.R, scenario.BackgroundColor.G,
                         scenario.BackgroundColor.B, scenario.BackgroundColor.A);

            // Load background image if available
            if (scenario.HasBackground)
            {
                Console.WriteLine($"[SetupCurrentScenario] Calling LoadTexture...");
                backgroundRenderer.LoadTexture(scenario.BackgroundPath);
            }
            else
            {
                Console.WriteLine($"[SetupCurrentScenario] No background to load");
            }

            Console.WriteLine($"Loaded scenario: {scenario.Name} (World: {scenario.WorldSize})");
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);

            var input = KeyboardState;
            float deltaTime = (float)args.Time;
            bool isMoving = false;
            bool isRunning = false;
            bool wantsToJump = false;
            bool wantsToAttack = false;

            // Check for running (shift key)
            if (input.IsKeyDown(Keys.LeftShift) || input.IsKeyDown(Keys.RightShift))
            {
                isRunning = true;
            }

            // Horizontal movement (single lane)
            if (input.IsKeyDown(Keys.A) || input.IsKeyDown(Keys.Left))
            {
                isMoving = true;
                float speed = isRunning ? playerSpeed * runMultiplier : playerSpeed;
                playerPosition.X -= speed * deltaTime;
                facingRight = false;
            }
            else if (input.IsKeyDown(Keys.D) || input.IsKeyDown(Keys.Right))
            {
                isMoving = true;
                float speed = isRunning ? playerSpeed * runMultiplier : playerSpeed;
                playerPosition.X += speed * deltaTime;
                facingRight = true;
            }

            // Clamp player to screen boundaries (visible area)
            float screenLeft = camera.Position.X - (camera.ViewportWidth / 2);
            float screenRight = camera.Position.X + (camera.ViewportWidth / 2);
            float screenBottom = camera.Position.Y - (camera.ViewportHeight / 2);
            float screenTop = camera.Position.Y + (camera.ViewportHeight / 2);

            // Keep player within screen bounds (with small margin for sprite size)
            playerPosition.X = MathHelper.Clamp(playerPosition.X, screenLeft + 10, screenRight - 10);
            playerPosition.Y = MathHelper.Clamp(playerPosition.Y, screenBottom + 450, screenTop - 450);

            // Jump input
            if (input.IsKeyDown(Keys.Space))
            {
                wantsToJump = true;
            }

            // Attack input (F key or left mouse button)
            if (input.IsKeyDown(Keys.F) || MouseState.IsButtonDown(MouseButton.Left))
            {
                wantsToAttack = true;
                Console.WriteLine("Attack input detected!");
            }

            // Update animation state based on input
            UpdateAnimationState(isMoving, isRunning, wantsToJump, wantsToAttack);

            // Update animation controller
            animController.Update(deltaTime);

            // Update camera to follow player (set smoothSpeed to 0 in OnLoad for no follow)
            camera.SetTarget(playerPosition);
            camera.Update(deltaTime);

            // Scenario switching (N for next, P for previous)
            if (input.IsKeyPressed(Keys.N))
            {
                scenarioManager.NextScenario();
                SetupCurrentScenario();
            }
            if (input.IsKeyPressed(Keys.P))
            {
                scenarioManager.PreviousScenario();
                SetupCurrentScenario();
            }

            // Exit on escape
            if (input.IsKeyDown(Keys.Escape))
            {
                Close();
            }
        }

        private void UpdateAnimationState(bool isMoving, bool isRunning, bool wantsToJump, bool wantsToAttack)
        {
            AnimationState previousState = animController.CurrentState;

            // Don't interrupt attack animation if it's playing
            if (animController.CurrentState == AnimationState.Attack)
            {
                // Let the attack animation finish (AnimationController handles this)
                Console.WriteLine("Attack animation is playing, not interrupting");
                return;
            }

            // Priority: Attack > Jumping > Running > Walking > Idle
            if (wantsToAttack)
            {
                Console.WriteLine("Attempting to start attack animation");
                if (animController.TrySetState(AnimationState.Attack))
                {
                    Console.WriteLine("Attack animation started!");
                }
                else
                {
                    Console.WriteLine("Failed to start attack animation");
                }
            }
            else if (wantsToJump)
            {
                if (animController.TrySetState(AnimationState.Jump))
                {
                    // Jump initiated, simulate air time
                    animController.SetGrounded(false);

                    // In a real game, you'd have physics here
                    // For demo, we'll return to ground after animation
                }
            }
            else if (isMoving)
            {
                // Ensure grounded for movement
                animController.SetGrounded(true);

                if (isRunning)
                {
                    animController.TrySetState(AnimationState.Run);
                }
                else
                {
                    animController.TrySetState(AnimationState.Walk);
                }
            }
            else
            {
                // No input, return to idle
                animController.SetGrounded(true);
                animController.TrySetState(AnimationState.Idle);
            }

            // Reload texture if state changed
            if (previousState != animController.CurrentState)
            {
                LoadCurrentTexture();
            }
        }

        private void LoadCurrentTexture()
        {
            var currentAnim = animController.CurrentAnimation;
            spriteRenderer.LoadTexture(currentAnim.SpritesheetPath, currentAnim.FrameCount);
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            GL.Clear(ClearBufferMask.ColorBufferBit);

            // Get camera projection matrix
            Matrix4 projectionMatrix = camera.GetProjectionMatrix();

            // Render background first (if available) - fills the viewport
            Vector2 viewportSize = new Vector2(ClientSize.X, ClientSize.Y);
            backgroundRenderer.Render(camera.Position, viewportSize, projectionMatrix);

            // Render current animation frame on top
            int frame = animController.GetCurrentFrame();
            bool shouldFlip = !facingRight;
            spriteRenderer.Render(playerPosition, frame, projectionMatrix, playerScale, flipX: shouldFlip);

            SwapBuffers();
        }

        protected override void OnResize(ResizeEventArgs e)
        {
            base.OnResize(e);
            GL.Viewport(0, 0, e.Width, e.Height);

            // Update camera viewport size
            if (camera != null)
            {
                camera.UpdateViewportSize(e.Width, e.Height);
            }
        }

        protected override void OnUnload()
        {
            base.OnUnload();
            spriteRenderer?.Cleanup();
            backgroundRenderer?.Cleanup();
        }
    }
}
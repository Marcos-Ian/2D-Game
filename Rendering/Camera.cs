using OpenTK.Mathematics;

namespace OpenTK_Sprite_Animation
{
    /// <summary>
    /// Camera system with smooth follow and world boundaries
    /// </summary>
    public class Camera
    {
        private Vector2 position;
        private Vector2 targetPosition;
        private float smoothSpeed = 5f;

        // World boundaries
        private float minX;
        private float maxX;
        private float minY;
        private float maxY;

        // Viewport size
        private float viewportWidth;
        private float viewportHeight;

        public Vector2 Position => position;
        public float ViewportWidth => viewportWidth;
        public float ViewportHeight => viewportHeight;

        public Camera(float viewportWidth, float viewportHeight)
        {
            this.viewportWidth = viewportWidth;
            this.viewportHeight = viewportHeight;
            position = new Vector2(viewportWidth / 2, viewportHeight / 2);
            targetPosition = position;

            // Default: no boundaries (infinite world)
            minX = float.MinValue;
            maxX = float.MaxValue;
            minY = float.MinValue;
            maxY = float.MaxValue;
        }

        /// <summary>
        /// Set world boundaries to constrain camera movement
        /// </summary>
        public void SetBounds(float minX, float maxX, float minY, float maxY)
        {
            this.minX = minX;
            this.maxX = maxX;
            this.minY = minY;
            this.maxY = maxY;
        }

        /// <summary>
        /// Set the target position for the camera to follow
        /// </summary>
        public void SetTarget(Vector2 target)
        {
            targetPosition = target;
        }

        /// <summary>
        /// Update camera position with smooth following
        /// </summary>
        public void Update(float deltaTime)
        {
            // Smooth lerp towards target
            position = Vector2.Lerp(position, targetPosition, smoothSpeed * deltaTime);

            // Clamp camera to world bounds
            float halfWidth = viewportWidth / 2;
            float halfHeight = viewportHeight / 2;

            position.X = MathHelper.Clamp(position.X, minX + halfWidth, maxX - halfWidth);
            position.Y = MathHelper.Clamp(position.Y, minY + halfHeight, maxY - halfHeight);
        }

        /// <summary>
        /// Get the projection matrix for rendering
        /// </summary>
        public Matrix4 GetProjectionMatrix()
        {
            float left = position.X - viewportWidth / 2;
            float right = position.X + viewportWidth / 2;
            float bottom = position.Y + viewportHeight / 2;
            float top = position.Y - viewportHeight / 2;

            return Matrix4.CreateOrthographicOffCenter(left, right, bottom, top, -1, 1);
        }

        /// <summary>
        /// Update viewport size (call when window resizes)
        /// </summary>
        public void UpdateViewportSize(float width, float height)
        {
            viewportWidth = width;
            viewportHeight = height;
        }

        /// <summary>
        /// Set camera smoothing speed
        /// </summary>
        public void SetSmoothSpeed(float speed)
        {
            smoothSpeed = speed;
        }

        /// <summary>
        /// Instantly snap camera to target (no smoothing)
        /// </summary>
        public void SnapToTarget()
        {
            position = targetPosition;
        }
    }
}
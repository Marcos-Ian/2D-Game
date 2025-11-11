using System.Collections.Generic;

namespace OpenTK_Sprite_Animation
{
    /// <summary>
    /// Controls animation state transitions and playback logic
    /// </summary>
    public class AnimationController
    {
        private Dictionary<AnimationState, AnimationData> animations;
        private AnimationState currentState;
        private AnimationState previousState;
        private float currentFrameTime;
        private int currentFrame;
        private bool isGrounded;
        private bool isOnLadder;

        public AnimationState CurrentState => currentState;
        public int CurrentFrame => currentFrame;
        public AnimationData CurrentAnimation => animations[currentState];

        public AnimationController()
        {
            animations = new Dictionary<AnimationState, AnimationData>();
            currentState = AnimationState.Idle;
            previousState = AnimationState.Idle;
            currentFrameTime = 0f;
            currentFrame = 0;
            isGrounded = true;
            isOnLadder = false;
        }

        /// <summary>
        /// Register an animation for a specific state
        /// </summary>
        public void RegisterAnimation(AnimationState state, AnimationData data)
        {
            animations[state] = data;
        }

        /// <summary>
        /// Set grounded status (affects jump transitions)
        /// </summary>
        public void SetGrounded(bool grounded)
        {
            isGrounded = grounded;
        }

        /// <summary>
        /// Set ladder status (affects climb transitions)
        /// </summary>
        public void SetOnLadder(bool onLadder)
        {
            isOnLadder = onLadder;
        }

        /// <summary>
        /// Request a state transition with validation
        /// </summary>
        public bool TrySetState(AnimationState newState)
        {
            // Validate state transition
            if (!CanTransitionTo(newState))
                return false;

            // If state actually changed, reset animation
            if (newState != currentState)
            {
                previousState = currentState;
                currentState = newState;
                currentFrame = 0;
                currentFrameTime = 0f;
            }

            return true;
        }

        /// <summary>
        /// Check if transition to a new state is valid
        /// </summary>
        private bool CanTransitionTo(AnimationState newState)
        {
            // Always allow transition to same state
            if (newState == currentState)
                return true;

            switch (newState)
            {
                case AnimationState.Jump:
                    // Can only jump if grounded and not climbing
                    return isGrounded && !isOnLadder;

                case AnimationState.Walk:
                case AnimationState.Run:
                    // Can walk/run if grounded and not climbing
                    return isGrounded && !isOnLadder;

                case AnimationState.Idle:
                    // Can always return to idle (except while jumping)
                    return currentState != AnimationState.Jump || isGrounded;

                default:
                    return true;
            }
        }

        /// <summary>
        /// Update animation frame based on delta time
        /// </summary>
        public void Update(float deltaTime)
        {
            if (!animations.ContainsKey(currentState))
                return;

            var anim = animations[currentState];
            currentFrameTime += deltaTime;

            // Check if we should advance to next frame
            if (currentFrameTime >= anim.FrameDuration)
            {
                currentFrameTime -= anim.FrameDuration;

                if (anim.Loop)
                {
                    // Loop animation
                    currentFrame = (currentFrame + 1) % anim.FrameCount;
                }
                else
                {
                    // Stop on last frame if not looping
                    if (currentFrame < anim.FrameCount - 1)
                    {
                        currentFrame++;
                    }
                    else
                    {
                        // Animation finished, could trigger callback or auto-transition
                        OnAnimationComplete();
                    }
                }
            }
        }

        /// <summary>
        /// Called when a non-looping animation completes
        /// </summary>
        private void OnAnimationComplete()
        {
            // Handle animation completion (e.g., jump landing, attack finishing)
            if (currentState == AnimationState.Jump && isGrounded)
            {
                TrySetState(AnimationState.Idle);
            }
            else if (currentState == AnimationState.Attack)
            {
                // Attack finished, return to idle
                TrySetState(AnimationState.Idle);
            }
        }

        /// <summary>
        /// Get the current frame index for rendering
        /// </summary>
        public int GetCurrentFrame()
        {
            return currentFrame;
        }

        /// <summary>
        /// Reset the current animation to first frame
        /// </summary>
        public void ResetCurrentAnimation()
        {
            currentFrame = 0;
            currentFrameTime = 0f;
        }
    }
}
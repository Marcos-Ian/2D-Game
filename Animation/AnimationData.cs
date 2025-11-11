namespace OpenTK_Sprite_Animation
{
    /// <summary>
    /// Contains data for a single animation sequence
    /// </summary>
    public class AnimationData
    {
        public string SpritesheetPath { get; set; }
        public int FrameCount { get; set; }
        public float FrameDuration { get; set; }
        public bool Loop { get; set; }

        public AnimationData(string path, int frameCount, float frameDuration, bool loop = true)
        {
            SpritesheetPath = path;
            FrameCount = frameCount;
            FrameDuration = frameDuration;
            Loop = loop;
        }
    }
}
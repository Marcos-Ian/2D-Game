using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System;

namespace OpenTK_Sprite_Animation
{
    /// <summary>
    /// Renders scrolling/parallax backgrounds for scenarios
    /// </summary>
    public class BackgroundRenderer
    {
        private int shaderProgram;
        private int vao;
        private int vbo;
        private int ebo;
        private int texture;
        private int backgroundWidth;
        private int backgroundHeight;
        private bool hasTexture;

        private const string vertexShaderSource = @"
            #version 330 core
            layout (location = 0) in vec3 aPosition;
            layout (location = 1) in vec2 aTexCoord;
            
            out vec2 TexCoord;
            
            uniform mat4 projection;
            uniform mat4 model;
            
            void main()
            {
                gl_Position = projection * model * vec4(aPosition, 1.0);
                TexCoord = aTexCoord;
            }";

        private const string fragmentShaderSource = @"
            #version 330 core
            in vec2 TexCoord;
            out vec4 FragColor;
            
            uniform sampler2D texture0;
            uniform float alpha;
            
            void main()
            {
                vec4 texColor = texture(texture0, TexCoord);
                FragColor = vec4(texColor.rgb, texColor.a * alpha);
            }";

        public void Initialize()
        {
            // Create and compile shaders
            int vertexShader = GL.CreateShader(ShaderType.VertexShader);
            GL.ShaderSource(vertexShader, vertexShaderSource);
            GL.CompileShader(vertexShader);
            CheckShaderCompilation(vertexShader);

            int fragmentShader = GL.CreateShader(ShaderType.FragmentShader);
            GL.ShaderSource(fragmentShader, fragmentShaderSource);
            GL.CompileShader(fragmentShader);
            CheckShaderCompilation(fragmentShader);

            shaderProgram = GL.CreateProgram();
            GL.AttachShader(shaderProgram, vertexShader);
            GL.AttachShader(shaderProgram, fragmentShader);
            GL.LinkProgram(shaderProgram);
            CheckProgramLinking(shaderProgram);

            GL.DeleteShader(vertexShader);
            GL.DeleteShader(fragmentShader);

            // Vertex data for a quad
            float[] vertices = {
                // positions        // texture coords
                 0.5f,  0.5f, 0.0f,  1.0f, 0.0f,  // top right
                 0.5f, -0.5f, 0.0f,  1.0f, 1.0f,  // bottom right
                -0.5f, -0.5f, 0.0f,  0.0f, 1.0f,  // bottom left
                -0.5f,  0.5f, 0.0f,  0.0f, 0.0f   // top left
            };

            uint[] indices = {
                0, 1, 3,
                1, 2, 3
            };

            vao = GL.GenVertexArray();
            vbo = GL.GenBuffer();
            ebo = GL.GenBuffer();

            GL.BindVertexArray(vao);

            GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
            GL.BufferData(BufferTarget.ArrayBuffer, vertices.Length * sizeof(float), vertices, BufferUsageHint.StaticDraw);

            GL.BindBuffer(BufferTarget.ElementArrayBuffer, ebo);
            GL.BufferData(BufferTarget.ElementArrayBuffer, indices.Length * sizeof(uint), indices, BufferUsageHint.StaticDraw);

            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), 0);
            GL.EnableVertexAttribArray(0);

            GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), 3 * sizeof(float));
            GL.EnableVertexAttribArray(1);

            GL.BindVertexArray(0);
        }

        public void LoadTexture(string path)
        {
            Console.WriteLine($"[BackgroundRenderer] Attempting to load: {path}");

            // Delete old texture if exists
            if (texture != 0)
            {
                GL.DeleteTexture(texture);
            }

            hasTexture = false;

            if (string.IsNullOrEmpty(path))
            {
                Console.WriteLine("[BackgroundRenderer] No background texture specified");
                return;
            }

            // Check if file exists
            if (!System.IO.File.Exists(path))
            {
                Console.WriteLine($"[BackgroundRenderer] ERROR: File not found at: {path}");
                Console.WriteLine($"[BackgroundRenderer] Current directory: {System.IO.Directory.GetCurrentDirectory()}");
                return;
            }

            texture = GL.GenTexture();
            GL.BindTexture(TextureTarget.Texture2D, texture);

            try
            {
                using (var image = Image.Load<Rgba32>(path))
                {
                    image.Mutate(x => x.Flip(FlipMode.Vertical));

                    var pixels = new byte[4 * image.Width * image.Height];
                    image.CopyPixelDataTo(pixels);

                    backgroundWidth = image.Width;
                    backgroundHeight = image.Height;

                    GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba,
                                  image.Width, image.Height, 0,
                                  PixelFormat.Rgba, PixelType.UnsignedByte, pixels);
                }

                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);

                hasTexture = true;
                Console.WriteLine($"[BackgroundRenderer] SUCCESS: Loaded background {path} ({backgroundWidth}x{backgroundHeight})");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[BackgroundRenderer] ERROR: Failed to load background texture {path}: {ex.Message}");
                hasTexture = false;
            }
        }

        /// <summary>
        /// Render background to fill the camera viewport (new method)
        /// </summary>
        public void Render(Vector2 cameraPosition, Vector2 viewportSize, Matrix4 projectionMatrix, float alpha = 1.0f)
        {
            if (!hasTexture)
                return;

            GL.UseProgram(shaderProgram);
            GL.BindVertexArray(vao);
            GL.BindTexture(TextureTarget.Texture2D, texture);

            // Set alpha uniform
            int alphaLoc = GL.GetUniformLocation(shaderProgram, "alpha");
            GL.Uniform1(alphaLoc, alpha);

            // Projection matrix
            int projectionLoc = GL.GetUniformLocation(shaderProgram, "projection");
            var proj = projectionMatrix;
            GL.UniformMatrix4(projectionLoc, false, ref proj);

            // OPTION 1: Stretch to fit (fills entire screen, may distort)
            float scaleX = viewportSize.X;
            float scaleY = viewportSize.Y;

            // OPTION 2: Fit to screen maintaining aspect ratio (letterbox/pillarbox)
            // Uncomment these lines and comment out the lines above to use this mode
            /*
            float bgAspect = (float)backgroundWidth / backgroundHeight;
            float viewAspect = viewportSize.X / viewportSize.Y;
            
            if (viewAspect > bgAspect)
            {
                // Viewport is wider - fit to height
                scaleY = viewportSize.Y;
                scaleX = viewportSize.Y * bgAspect;
            }
            else
            {
                // Viewport is taller - fit to width
                scaleX = viewportSize.X;
                scaleY = viewportSize.X / bgAspect;
            }
            */

            // Position background centered on camera
            var model = Matrix4.CreateScale(scaleX, scaleY, 1.0f) *
                       Matrix4.CreateTranslation(cameraPosition.X, cameraPosition.Y, 0);
            int modelLoc = GL.GetUniformLocation(shaderProgram, "model");
            GL.UniformMatrix4(modelLoc, false, ref model);

            GL.DrawElements(PrimitiveType.Triangles, 6, DrawElementsType.UnsignedInt, 0);
        }

        /// <summary>
        /// Render background to fill world size (alternative rendering mode)
        /// </summary>
        public void RenderToWorldSize(Vector2 worldSize, Matrix4 projectionMatrix, float alpha = 1.0f)
        {
            if (!hasTexture)
                return;

            GL.UseProgram(shaderProgram);
            GL.BindVertexArray(vao);
            GL.BindTexture(TextureTarget.Texture2D, texture);

            // Set alpha uniform
            int alphaLoc = GL.GetUniformLocation(shaderProgram, "alpha");
            GL.Uniform1(alphaLoc, alpha);

            // Projection matrix
            int projectionLoc = GL.GetUniformLocation(shaderProgram, "projection");
            var proj = projectionMatrix;
            GL.UniformMatrix4(projectionLoc, false, ref proj);

            // Model matrix - scale to fill the world size
            var model = Matrix4.CreateScale(worldSize.X, worldSize.Y, 1.0f) *
                       Matrix4.CreateTranslation(worldSize.X / 2, worldSize.Y / 2, 0);
            int modelLoc = GL.GetUniformLocation(shaderProgram, "model");
            GL.UniformMatrix4(modelLoc, false, ref model);

            GL.DrawElements(PrimitiveType.Triangles, 6, DrawElementsType.UnsignedInt, 0);
        }

        public void Cleanup()
        {
            GL.DeleteVertexArray(vao);
            GL.DeleteBuffer(vbo);
            GL.DeleteBuffer(ebo);
            if (texture != 0)
                GL.DeleteTexture(texture);
            GL.DeleteProgram(shaderProgram);
        }

        private void CheckShaderCompilation(int shader)
        {
            GL.GetShader(shader, ShaderParameter.CompileStatus, out int success);
            if (success == 0)
            {
                string infoLog = GL.GetShaderInfoLog(shader);
                Console.WriteLine($"Shader compilation error: {infoLog}");
            }
        }

        private void CheckProgramLinking(int program)
        {
            GL.GetProgram(program, GetProgramParameterName.LinkStatus, out int success);
            if (success == 0)
            {
                string infoLog = GL.GetProgramInfoLog(program);
                Console.WriteLine($"Program linking error: {infoLog}");
            }
        }
    }
}
using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System;

namespace OpenTK_Sprite_Animation
{
    public class SpriteRenderer
    {
        private int shaderProgram;
        private int vao;
        private int vbo;
        private int ebo;
        private int texture;
        private int frameCount;
        private int spriteWidth;
        private int spriteHeight;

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
            uniform float frameOffset;
            uniform float frameWidth;
            uniform float flipHorizontal;
            
            void main()
            {
                // Calculate the texture coordinate within the current frame
                float u = TexCoord.x * frameWidth + frameOffset;
                
                // Apply horizontal flip if needed
                if (flipHorizontal > 0.5) {
                    // Flip within the current frame's bounds
                    u = frameOffset + frameWidth - (TexCoord.x * frameWidth);
                }
                
                vec2 texCoord = vec2(u, TexCoord.y);
                FragColor = texture(texture0, texCoord);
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

            // Use the shader to set default uniform values
            GL.UseProgram(shaderProgram);
            int flipLoc = GL.GetUniformLocation(shaderProgram, "flipHorizontal");
            Console.WriteLine($"flipHorizontal uniform location: {flipLoc}");
            GL.Uniform1(flipLoc, 0.0f);
            GL.UseProgram(0);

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

        public void LoadTexture(string path, int numFrames)
        {
            frameCount = numFrames;

            // Delete old texture if exists
            if (texture != 0)
            {
                GL.DeleteTexture(texture);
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

                    spriteWidth = image.Width / frameCount;
                    spriteHeight = image.Height;

                    GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba,
                                  image.Width, image.Height, 0,
                                  PixelFormat.Rgba, PixelType.UnsignedByte, pixels);
                }

                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to load texture {path}: {ex.Message}");
            }
        }

        public void Render(Vector2 position, int frame, Matrix4 projectionMatrix, float scale = 1.0f, bool flipX = false)
        {
            GL.UseProgram(shaderProgram);
            GL.BindVertexArray(vao);
            GL.BindTexture(TextureTarget.Texture2D, texture);

            // Calculate frame offset in texture coordinates
            float frameWidth = 1.0f / frameCount;
            float frameOffset = frame * frameWidth;

            // Set uniforms
            int frameOffsetLoc = GL.GetUniformLocation(shaderProgram, "frameOffset");
            GL.Uniform1(frameOffsetLoc, frameOffset);

            int frameWidthLoc = GL.GetUniformLocation(shaderProgram, "frameWidth");
            GL.Uniform1(frameWidthLoc, frameWidth);

            int flipLoc = GL.GetUniformLocation(shaderProgram, "flipHorizontal");
            float flipValue = flipX ? 1.0f : 0.0f;
            GL.Uniform1(flipLoc, flipValue);

            // Use provided projection matrix (from camera)
            int projectionLoc = GL.GetUniformLocation(shaderProgram, "projection");
            var proj = projectionMatrix;
            GL.UniformMatrix4(projectionLoc, false, ref proj);

            // Model matrix with scale applied
            var model = Matrix4.CreateScale(spriteWidth * scale, spriteHeight * scale, 1.0f) *
                       Matrix4.CreateTranslation(position.X, position.Y, 0);
            int modelLoc = GL.GetUniformLocation(shaderProgram, "model");
            GL.UniformMatrix4(modelLoc, false, ref model);

            GL.DrawElements(PrimitiveType.Triangles, 6, DrawElementsType.UnsignedInt, 0);
        }

        public void Cleanup()
        {
            GL.DeleteVertexArray(vao);
            GL.DeleteBuffer(vbo);
            GL.DeleteBuffer(ebo);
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
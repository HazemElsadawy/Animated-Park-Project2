
using System;
using System.Collections.Generic;
using Animated_Park_Project.Core;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>
    /// A golden "Compile ON" banner that appears in the sky right after a fireworks
    /// burst, stays for about 15 seconds, then fades out.
    ///
    /// The text is drawn as vector geometry (a small block font built from
    /// rectangles), so no font, texture or extra shader support is needed.
    /// Fade is done by baking alpha into vertex colors, so the existing shader
    /// is used unchanged (it only needs to pass vertex alpha through, and
    /// blending must be on, which Draw() takes care of).
    /// </summary>
    public sealed class SkyWelcomeMessage : IDisposable
    {
        private const string Message = "Compile ON";

        // ---- Timing (seconds) ------------------------------------------------
        // Everything after StartDelay is visible: 0.8 + 13.0 + 1.2 = 15 s.
        private const float StartDelay = 0.6f;       // small pause so it lands "after" the burst
        private const float FadeInDuration = 0.8f;
        private const float HoldDuration = 13.0f;
        private const float FadeOutDuration = 1.2f;
        private const float TotalDuration =
            StartDelay + FadeInDuration + HoldDuration + FadeOutDuration;

        // ---- Look ------------------------------------------------------------
        private const float Cell = 5f;               // size of one "pixel" of the block font, in world units
        private const int AlphaLevels = 20;          // alpha is quantized so meshes can be cached

        // Gradient spans the cap height (7 rows); descenders clamp to the bottom color.
        private const float GradientTop = 3.5f * Cell;
        private const float GradientBottom = -3.5f * Cell;

        private static readonly Color4 GoldLight = new Color4(1.00f, 0.94f, 0.55f, 1f);
        private static readonly Color4 GoldDeep = new Color4(0.93f, 0.62f, 0.04f, 1f);
        private static readonly Color4 Outline = new Color4(0.38f, 0.19f, 0.02f, 1f);
        private static readonly Color4 Glow = new Color4(1.00f, 0.78f, 0.20f, 1f);

        // ---- Block font ------------------------------------------------------
        // '#' = filled cell. Rows run top to bottom; row 0..6 is the cap height,
        // rows 7..8 are descenders. Empty strings are blank rows.
        private readonly record struct Glyph(int Width, string[] Rows);

        private static readonly Dictionary<char, Glyph> Glyphs = new()
        {
            ['C'] = new Glyph(5, new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." }),
            ['O'] = new Glyph(5, new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." }),
            ['N'] = new Glyph(5, new[] { "#...#", "##..#", "#.#.#", "#.#.#", "#..##", "#...#", "#...#" }),
            ['o'] = new Glyph(5, new[] { "", "", ".###.", "#...#", "#...#", "#...#", ".###." }),
            ['m'] = new Glyph(5, new[] { "", "", "##.#.", "#.#.#", "#.#.#", "#.#.#", "#.#.#" }),
            ['p'] = new Glyph(5, new[] { "", "", "####.", "#...#", "#...#", "#...#", "####.", "#....", "#...." }),
            ['i'] = new Glyph(3, new[] { ".#.", "", "##.", ".#.", ".#.", ".#.", "###" }),
            ['l'] = new Glyph(3, new[] { "##.", ".#.", ".#.", ".#.", ".#.", ".#.", "###" }),
            ['e'] = new Glyph(5, new[] { "", "", ".###.", "#...#", "#####", "#....", ".####" }),
            [' '] = new Glyph(3, Array.Empty<string>()),
        };

        // ---- State -----------------------------------------------------------
        private readonly List<(Vector2 Min, Vector2 Max)> _runs = new();
        private readonly Mesh?[] _meshes = new Mesh?[AlphaLevels + 1];

        private float _elapsed;
        private bool _active;
        private bool _played;
        private bool _disposed;

        /// <summary>Center of the text in world coordinates (800 x 600 space, y up).</summary>
        public Vector2 Center { get; set; } = new Vector2(ParkWindow.WorldWidth * 0.5f, 562f);

        /// <summary>
        /// false (default): the message plays once, until Reset() is called.
        /// true: the first burst after the message has finished plays it again.
        /// </summary>
        public bool ReplayOnNextBurst { get; set; }

        public bool IsActive => _active;

        public SkyWelcomeMessage()
        {
            BuildRuns();
        }

        /// <summary>
        /// Hook this to Fireworks.BurstStarted. Safe to call many times: calls while
        /// the message is active are ignored, so repeated bursts never restart the timer.
        /// </summary>
        public void Trigger()
        {
            if (_active) return;
            if (_played && !ReplayOnNextBurst) return;

            _active = true;
            _played = true;
            _elapsed = 0f;
        }

        /// <summary>Call with the same (pause-aware) delta time as the other animations.</summary>
        public void Update(float deltaTime)
        {
            if (!_active) return;

            _elapsed += deltaTime;

            if (_elapsed >= TotalDuration)
            {
                _active = false;
                _elapsed = 0f;
            }
        }

        /// <summary>Hides the message and re-arms it for the next burst (use from Reset / Reset All).</summary>
        public void Reset()
        {
            _active = false;
            _played = false;
            _elapsed = 0f;
        }

        public void Draw(ShaderProgram shader)
        {
            if (!_active) return;

            float visibleTime = _elapsed - StartDelay;
            float alpha = ComputeAlpha(visibleTime);
            if (alpha <= 0.001f) return;

            int level = Math.Clamp((int)MathF.Round(alpha * AlphaLevels), 1, AlphaLevels);
            Mesh mesh = _meshes[level] ??= BuildMesh(level);

            // Gentle pop-in while fading in, plus a slow bob while visible.
            float pop = Smooth(Math.Clamp(visibleTime / FadeInDuration, 0f, 1f));
            float scale = 0.92f + 0.08f * pop;
            float bob = MathF.Sin(_elapsed * 1.6f) * 2.5f;

            shader.SetMatrix4("uModel",
                Matrix4.CreateScale(scale, scale, 1f) *
                Matrix4.CreateTranslation(Center.X, Center.Y + bob, 0f));

            // The text uses vertex alpha, so blending has to be on. Restore it afterwards.
            bool blendWasOn = GL.IsEnabled(EnableCap.Blend);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

            mesh.Draw();

            if (!blendWasOn)
                GL.Disable(EnableCap.Blend);
        }

        // ---------------------------------------------------------------------

        private static float ComputeAlpha(float t)
        {
            if (t <= 0f) return 0f;
            if (t < FadeInDuration) return Smooth(t / FadeInDuration);
            if (t < FadeInDuration + HoldDuration) return 1f;

            float fade = (t - FadeInDuration - HoldDuration) / FadeOutDuration;
            return 1f - Smooth(Math.Clamp(fade, 0f, 1f));
        }

        private static float Smooth(float x) => x * x * (3f - 2f * x);

        /// <summary>
        /// Turns the text into horizontal rectangles ("runs") centered on the origin.
        /// Merging cells into runs keeps the mesh small and avoids seams.
        /// </summary>
        private void BuildRuns()
        {
            float totalCells = -1f; // no gap after the last glyph
            foreach (char ch in Message)
                totalCells += Glyphs[ch].Width + 1;

            float x = -totalCells * Cell * 0.5f;
            float topY = 3.5f * Cell; // cap height (7 rows) is centered on y = 0

            foreach (char ch in Message)
            {
                Glyph glyph = Glyphs[ch];

                for (int row = 0; row < glyph.Rows.Length; row++)
                {
                    string line = glyph.Rows[row];
                    int col = 0;

                    while (col < line.Length)
                    {
                        if (line[col] != '#') { col++; continue; }

                        int start = col;
                        while (col < line.Length && line[col] == '#') col++;

                        _runs.Add((
                            new Vector2(x + start * Cell, topY - (row + 1) * Cell),
                            new Vector2(x + col * Cell, topY - row * Cell)));
                    }
                }

                x += (glyph.Width + 1) * Cell;
            }
        }

        /// <summary>Builds the glow, outline and gold fill layers at one alpha level.</summary>
        private Mesh BuildMesh(int level)
        {
            float a = level / (float)AlphaLevels;
            var geometry = new FerrisWheelGeometry();

            // 1) Soft glow: two wide, very transparent layers.
            AddPadded(geometry, Glow, 0.07f * a, Cell * 1.8f);
            AddPadded(geometry, Glow, 0.12f * a, Cell * 0.9f);

            // 2) Dark outline so the text stays readable on the bright day sky.
            AddPadded(geometry, Outline, a, Cell * 0.45f);

            // 3) Gold fill, vertical gradient continuous across all rows.
            foreach (var (min, max) in _runs)
            {
                geometry.AddGradientRectangle(min, max,
                    GoldAt(min.Y, a), GoldAt(max.Y, a));
            }

            return new Mesh(geometry.ToShapeData());
        }

        private void AddPadded(FerrisWheelGeometry geometry, Color4 baseColor, float alpha, float pad)
        {
            var color = new Color4(baseColor.R, baseColor.G, baseColor.B, alpha);
            var padding = new Vector2(pad);

            foreach (var (min, max) in _runs)
                geometry.AddGradientRectangle(min - padding, max + padding, color, color);
        }

        private static Color4 GoldAt(float y, float alpha)
        {
            float t = Math.Clamp((y - GradientBottom) / (GradientTop - GradientBottom), 0f, 1f);

            return new Color4(
                GoldDeep.R + (GoldLight.R - GoldDeep.R) * t,
                GoldDeep.G + (GoldLight.G - GoldDeep.G) * t,
                GoldDeep.B + (GoldLight.B - GoldDeep.B) * t,
                alpha);
        }

        public void Dispose()
        {
            if (_disposed) return;

            foreach (Mesh? mesh in _meshes)
                mesh?.Dispose();

            _disposed = true;
        }
    }
}


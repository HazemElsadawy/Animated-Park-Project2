


using System;
using System.Collections.Generic;
using Animated_Park_Project.Core;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    public sealed class Fireworks : IDisposable
    {
        private const int SparkCount = 28;
        private const float BurstInterval = 2f;

        private static readonly Color4[] Colors =
        {
            new Color4(1f, 0.1f, 0.1f, 1f),
            new Color4(0.1f, 0.5f, 1f, 1f),
            new Color4(1f, 0.8f, 0.1f, 1f),
            new Color4(0.2f, 1f, 0.3f, 1f)
        };

        private sealed class Spark
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Life;
            public float MaxLife;
            public int ColorIndex;
        }

        // الانفجارات تتناوب بين يمين ويسار السماء، بعيداً عن الحواف
        private static readonly Vector2[] BurstCenters =
        {
            new Vector2(635f, 470f),
            new Vector2(170f, 480f)
        };

        private readonly List<Spark> _sparks = new();
        private int _burstIndex;
        private readonly Mesh[] _sparkMeshes;

        private float _burstTimer;
        private float _time;
        private bool _disposed;
        public event Action? BurstStarted;

        public Fireworks()
        {
            _sparkMeshes = new Mesh[Colors.Length];

            for (int i = 0; i < Colors.Length; i++)
            {
                var geometry = new FerrisWheelGeometry();

                geometry.AddCircle(
                    Vector2.Zero,
                    5f,
                    Colors[i],
                    16
                );

                _sparkMeshes[i] = new Mesh(geometry.ToShapeData());
            }

            SpawnBurst();
        }

        private void SpawnBurst()
        {
            Vector2 center = BurstCenters[_burstIndex];
            _burstIndex = (_burstIndex + 1) % BurstCenters.Length;

            for (int i = 0; i < SparkCount; i++)
            {
                float angle =
                    MathHelper.TwoPi * i / SparkCount;

                float speed = 65f + (i % 4) * 15f;

                Spark spark = new Spark
                {
                    Position = center,
                    Velocity = new Vector2(
                        MathF.Cos(angle) * speed,
                        MathF.Sin(angle) * speed
                    ),
                    Life = 1.4f,
                    MaxLife = 1.4f,
                    ColorIndex = i % Colors.Length
                };

                BurstStarted?.Invoke();

                _sparks.Add(spark);
            }
        }

        public void Update(float deltaTime)
        {
            _time += deltaTime;
            _burstTimer += deltaTime;

            if (_burstTimer >= BurstInterval)
            {
                _burstTimer = 0f;
                SpawnBurst();
            }

            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                Spark spark = _sparks[i];

                spark.Life -= deltaTime;

                spark.Position += spark.Velocity * deltaTime;

                // Gravity pulls the sparks downward
                spark.Velocity.Y -= 90f * deltaTime;

                if (spark.Life <= 0f)
                {
                    _sparks.RemoveAt(i);
                }
            }
        }

        public void Draw(ShaderProgram shader)
        {
            foreach (Spark spark in _sparks)
            {
                float scale = MathF.Max(
                    0.1f,
                    spark.Life / spark.MaxLife
                );

                Matrix4 model =
                    Matrix4.CreateScale(scale, scale, 1f) *
                    Matrix4.CreateTranslation(
                        spark.Position.X,
                        spark.Position.Y,
                        0f
                    );

                shader.SetMatrix4("uModel", model);

                _sparkMeshes[spark.ColorIndex].Draw();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            foreach (Mesh mesh in _sparkMeshes)
                mesh.Dispose();

            _disposed = true;
        }
    }
}

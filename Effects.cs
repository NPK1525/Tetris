using System;
using System.Collections.Generic;
using System.Drawing;

namespace TetrisApp
{
    public class Particle
    {
        public float X, Y;
        public float VX, VY;
        public float Life; // 1.0 to 0.0
        public Color Color;
        public float Size;

        public Particle(float x, float y, float vx, float vy, Color color, float size)
        {
            X = x; Y = y; VX = vx; VY = vy;
            Color = color;
            Size = size;
            Life = 1.0f;
        }

        public bool Update(float dt)
        {
            X += VX;
            Y += VY;
            VY += 0.5f; // Gravity
            Life -= dt;
            return Life > 0;
        }
    }

    public class EffectManager
    {
        public List<Particle> Particles = new();
        public List<(int y, float life)> Flashes = new();
        private Random _rnd = new();

        public void CreateExplosion(int x, int y, Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float vx = (float)(_rnd.NextDouble() * 10 - 5);
                float vy = (float)(_rnd.NextDouble() * -8 - 2);
                float size = (float)(_rnd.NextDouble() * 4 + 2);
                Particles.Add(new Particle(x, y, vx, vy, color, size));
            }
        }

        public void CreateLineBurst(int y, int width, Color color)
        {
            for (int x = 0; x < width; x += 15)
            {
                CreateExplosion(x, y, color, 3);
            }
        }

        public void CreateLineFlash(int y)
        {
            Flashes.Add((y, 1.0f));
        }

        public void Update(float dt)
        {
            for (int i = Particles.Count - 1; i >= 0; i--)
            {
                if (!Particles[i].Update(dt))
                    Particles.RemoveAt(i);
            }

            for (int i = Flashes.Count - 1; i >= 0; i--)
            {
                var f = Flashes[i];
                f.life -= dt * 5; // Flash fades fast
                if (f.life <= 0) Flashes.RemoveAt(i);
                else Flashes[i] = f;
            }
        }
    }
}

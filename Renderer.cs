using System.Drawing;
using System.Drawing.Drawing2D;

namespace TetrisApp
{
    public class Renderer
    {
        private const int BlockSize = 28;
        private const int Padding = 2;

        private static readonly Color BgColor = Color.FromArgb(10, 10, 10);
        private static readonly Color GridColor = Color.FromArgb(28, 28, 28);
        private static readonly Color TextColor = Color.FromArgb(190, 190, 190);
        private static readonly Color DimTextColor = Color.FromArgb(100, 100, 100);
        private static readonly Color PanelBg = Color.FromArgb(18, 18, 18);
        private static readonly Color PanelBorder = Color.FromArgb(40, 40, 40);

        private const int BoardOffsetX = 170;
        private const int BoardOffsetY = 30;

        public void Draw(Graphics g, GameEngine engine, EffectManager effects, int clientWidth, int clientHeight)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            
            int boardW = GameEngine.Width * BlockSize;
            int boardH = GameEngine.VisibleHeight * BlockSize;

            // Board background
            using (var brush = new SolidBrush(Color.FromArgb(5, 5, 5)))
                g.FillRectangle(brush, BoardOffsetX, BoardOffsetY, boardW, boardH);

            // Grid lines
            using (var pen = new Pen(GridColor, 1))
            {
                for (int x = 0; x <= GameEngine.Width; x++)
                    g.DrawLine(pen, BoardOffsetX + x * BlockSize, BoardOffsetY,
                               BoardOffsetX + x * BlockSize, BoardOffsetY + boardH);
                for (int y = 0; y <= GameEngine.VisibleHeight; y++)
                    g.DrawLine(pen, BoardOffsetX, BoardOffsetY + y * BlockSize,
                               BoardOffsetX + boardW, BoardOffsetY + y * BlockSize);
            }

            // Board border
            using (var pen = new Pen(PanelBorder, 2))
                g.DrawRectangle(pen, BoardOffsetX - 1, BoardOffsetY - 1, boardW + 2, boardH + 2);

            // Placed blocks
            for (int x = 0; x < GameEngine.Width; x++)
                for (int y = 2; y < GameEngine.Height; y++)
                    if (engine.Board[x, y] != Color.Transparent)
                        DrawBlock(g, BoardOffsetX + x * BlockSize, BoardOffsetY + (y - 2) * BlockSize, engine.Board[x, y], false);

            // Ghost piece
            if (engine.CurrentPiece != null && !engine.IsGameOver)
            {
                foreach (var p in engine.CurrentPiece.Shape)
                {
                    int gx = p.X + engine.CurrentPiece.Position.X;
                    int gy = p.Y + engine.GhostY - 2;
                    if (gy >= 0)
                        DrawGhostBlock(g, BoardOffsetX + gx * BlockSize, BoardOffsetY + gy * BlockSize, engine.CurrentPiece.Color);
                }
            }

            // Current piece
            if (engine.CurrentPiece != null && !engine.IsGameOver)
            {
                foreach (var p in engine.CurrentPiece.Shape)
                {
                    int px = p.X + engine.CurrentPiece.Position.X;
                    int py = p.Y + engine.CurrentPiece.Position.Y - 2;
                    if (py >= 0)
                        DrawBlock(g, BoardOffsetX + px * BlockSize, BoardOffsetY + py * BlockSize, engine.CurrentPiece.Color, true);
                }
            }

            // Particles
            foreach (var p in effects.Particles)
            {
                using (var brush = new SolidBrush(Color.FromArgb((int)(p.Life * 255), p.Color)))
                {
                    g.FillEllipse(brush, BoardOffsetX + p.X, BoardOffsetY + p.Y, p.Size, p.Size);
                }
            }

            // Flashes
            foreach (var f in effects.Flashes)
            {
                using (var brush = new SolidBrush(Color.FromArgb((int)(f.life * 180), Color.White)))
                {
                    g.FillRectangle(brush, BoardOffsetX, BoardOffsetY + f.y - 14, boardW, 28);
                }
            }

            // Panels
            DrawHoldPanel(g, engine, 15, BoardOffsetY);
            DrawNextPanel(g, engine, BoardOffsetX + boardW + 20, BoardOffsetY);
            DrawScorePanel(g, engine, BoardOffsetX + boardW + 20, BoardOffsetY + 350);
            DrawControls(g, BoardOffsetX + boardW + 20, BoardOffsetY + 500);

            if (engine.IsGameOver)
                DrawGameOver(g, clientWidth, clientHeight);
        }

        private void DrawBlock(Graphics g, int x, int y, Color color, bool isActive)
        {
            Rectangle rect = new(x + Padding, y + Padding, BlockSize - Padding * 2, BlockSize - Padding * 2);
            
            // Subtle gradient
            using (var brush = new LinearGradientBrush(rect, color, Color.FromArgb(150, color), 45f))
            {
                g.FillRectangle(brush, rect);
            }

            // Highlight
            using (var pen = new Pen(Color.FromArgb(100, Color.White), 1))
            {
                g.DrawLine(pen, x + Padding, y + Padding, x + BlockSize - Padding, y + Padding);
                g.DrawLine(pen, x + Padding, y + Padding, x + Padding, y + BlockSize - Padding);
            }

            // Shadow
            using (var pen = new Pen(Color.FromArgb(100, Color.Black), 1))
            {
                g.DrawLine(pen, x + BlockSize - Padding, y + Padding, x + BlockSize - Padding, y + BlockSize - Padding);
                g.DrawLine(pen, x + Padding, y + BlockSize - Padding, x + BlockSize - Padding, y + BlockSize - Padding);
            }

            if (isActive)
            {
                // Active piece glow
                using (var pen = new Pen(Color.FromArgb(120, Color.White), 2))
                    g.DrawRectangle(pen, rect);
            }
        }

        private void DrawGhostBlock(Graphics g, int x, int y, Color color)
        {
            using (var pen = new Pen(Color.FromArgb(80, color), 1))
            {
                g.DrawRectangle(pen, x + Padding + 1, y + Padding + 1, BlockSize - Padding * 2 - 2, BlockSize - Padding * 2 - 2);
            }
        }

        private void DrawPanel(Graphics g, int x, int y, int w, int h, string title)
        {
            using (var brush = new SolidBrush(PanelBg))
                g.FillRectangle(brush, x, y, w, h);
            using (var pen = new Pen(PanelBorder, 1))
                g.DrawRectangle(pen, x, y, w, h);
            using (var font = new Font("Segoe UI", 9, FontStyle.Bold))
            using (var brush = new SolidBrush(DimTextColor))
                g.DrawString(title, font, brush, x + 10, y + 8);
        }

        private void DrawHoldPanel(Graphics g, GameEngine engine, int x, int y)
        {
            DrawPanel(g, x, y, 140, 110, engine.CanHold ? "HOLD" : "HOLD (USED)");
            if (engine.HeldPiece != null)
            {
                var shape = TetrominoData.Shapes[engine.HeldPiece.Type][0];
                int previewSize = 20;
                int offsetX = x + (140 - 4 * previewSize) / 2;
                int offsetY = y + 40;
                foreach (var p in shape)
                    DrawSmallBlock(g, offsetX + p.X * previewSize, offsetY + p.Y * previewSize, previewSize,
                        engine.CanHold ? engine.HeldPiece.Color : Color.FromArgb(60, engine.HeldPiece.Color));
            }
        }

        private void DrawNextPanel(Graphics g, GameEngine engine, int x, int y)
        {
            DrawPanel(g, x, y, 140, 340, "NEXT");
            int previewSize = 18;
            int pieceY = y + 35;
            for (int i = 0; i < Math.Min(5, engine.NextQueue.Count); i++)
            {
                var piece = engine.NextQueue[i];
                var shape = TetrominoData.Shapes[piece.Type][0];
                int offsetX = x + (140 - 4 * previewSize) / 2;
                foreach (var p in shape)
                    DrawSmallBlock(g, offsetX + p.X * previewSize, pieceY + p.Y * previewSize, previewSize, piece.Color);
                pieceY += 60;
            }
        }

        private void DrawSmallBlock(Graphics g, int x, int y, int size, Color color)
        {
            Rectangle rect = new(x + 1, y + 1, size - 2, size - 2);
            using (var brush = new SolidBrush(color))
                g.FillRectangle(brush, rect);
            using (var pen = new Pen(Color.FromArgb(40, Color.White), 1))
                g.DrawRectangle(pen, rect);
        }

        private void DrawScorePanel(Graphics g, GameEngine engine, int x, int y)
        {
            DrawPanel(g, x, y, 140, 140, "STATS");
            using (var labelFont = new Font("Segoe UI", 8))
            using (var valueFont = new Font("Segoe UI", 12, FontStyle.Bold))
            using (var dimBrush = new SolidBrush(DimTextColor))
            using (var textBrush = new SolidBrush(TextColor))
            {
                g.DrawString("SCORE", labelFont, dimBrush, x + 10, y + 30);
                g.DrawString(engine.Score.ToString("N0"), valueFont, textBrush, x + 10, y + 45);
                
                g.DrawString("LEVEL", labelFont, dimBrush, x + 10, y + 75);
                g.DrawString(engine.Level.ToString(), valueFont, textBrush, x + 10, y + 90);
                
                g.DrawString("LINES", labelFont, dimBrush, x + 80, y + 75);
                g.DrawString(engine.LinesCleared.ToString(), valueFont, textBrush, x + 80, y + 90);

                if (engine.B2BActive)
                {
                    using (var b2bFont = new Font("Segoe UI", 9, FontStyle.Bold))
                    using (var b2bBrush = new SolidBrush(Color.Gold))
                        g.DrawString("B2B ACTIVE", b2bFont, b2bBrush, x + 10, y + 115);
                }
            }
        }

        private void DrawControls(Graphics g, int x, int y)
        {
            using (var font = new Font("Segoe UI", 7))
            using (var brush = new SolidBrush(DimTextColor))
            {
                string[] lines = { "←→ Move", "↓ Soft", "Space Hard", "X/↑ CW", "Z CCW", "A 180", "C Hold", "Esc Pause" };
                for (int i = 0; i < lines.Length; i++)
                    g.DrawString(lines[i], font, brush, x + 10, y + i * 15);
            }
        }

        private void DrawGameOver(Graphics g, int width, int height)
        {
            using (var overlay = new SolidBrush(Color.FromArgb(200, 0, 0, 0)))
                g.FillRectangle(overlay, 0, 0, width, height);

            using (var font = new Font("Segoe UI", 28, FontStyle.Bold))
            using (var brush = new SolidBrush(Color.White))
            {
                var sz = g.MeasureString("GAME OVER", font);
                g.DrawString("GAME OVER", font, brush, (width - sz.Width) / 2, (height - sz.Height) / 2 - 40);
            }
        }
    }
}

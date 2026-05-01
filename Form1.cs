using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace TetrisApp
{
    public partial class Form1 : Form
    {
        private GameEngine _engine;
        private Renderer _renderer;
        private SoundManager _sfx;
        private EffectManager _effects;
        
        private System.Windows.Forms.Timer _gravityTimer;
        private System.Windows.Forms.Timer _lockTimer;
        private System.Windows.Forms.Timer _gameLoopTimer;
        private bool _paused;

        private const int DAS = 133;
        private const int ARR = 10;
        private const int SDF = 2;

        private readonly HashSet<Keys> _keysDown = new();
        private long _dasLeftStart, _dasRightStart;
        private long _lastArrLeft, _lastArrRight;
        private long _lastSoftDrop;

        private float _shakeIntensity = 0;
        private Random _rnd = new();
        private string _lastActionText = "";
        private int _actionTextTimer = 0;
        private int _levelUpFlash = 0;

        public Form1()
        {
            InitializeComponent();

            this.Text = "Tetris Perfection";
            this.ClientSize = new Size(640, 720);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;
            this.BackColor = Color.Black;

            _engine = new GameEngine();
            _renderer = new Renderer();
            _sfx = new SoundManager();
            _effects = new EffectManager();

            _gravityTimer = new System.Windows.Forms.Timer { Interval = _engine.GetDropInterval() };
            _gravityTimer.Tick += GravityTick;
            _gravityTimer.Start();

            _lockTimer = new System.Windows.Forms.Timer { Interval = 500 };
            _lockTimer.Tick += LockTick;

            _gameLoopTimer = new System.Windows.Forms.Timer { Interval = 16 };
            _gameLoopTimer.Tick += GameLoopTick;
            _gameLoopTimer.Start();

            this.KeyDown += OnKeyDown;
            this.KeyUp += OnKeyUp;

            _sfx.StartBgm();
        }

        private long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        private void GameLoopTick(object? sender, EventArgs e)
        {
            if (_paused || _engine.IsGameOver) return;
            long now = NowMs;
            bool changed = false;

            _effects.Update(0.016f * 2.5f);

            if (_shakeIntensity > 0) { _shakeIntensity *= 0.85f; if (_shakeIntensity < 0.1f) _shakeIntensity = 0; changed = true; }
            if (_actionTextTimer > 0) { _actionTextTimer -= 16; if (_actionTextTimer <= 0) _lastActionText = ""; changed = true; }
            if (_levelUpFlash > 0) { _levelUpFlash -= 10; changed = true; }

            // DAS/ARR
            if (_keysDown.Contains(Keys.Left) && !_keysDown.Contains(Keys.Right))
            {
                if (now - _dasLeftStart >= DAS && now - _lastArrLeft >= ARR)
                {
                    if (_engine.MovePiece(-1, 0)) changed = true;
                    _lastArrLeft = now;
                }
            }
            if (_keysDown.Contains(Keys.Right) && !_keysDown.Contains(Keys.Left))
            {
                if (now - _dasRightStart >= DAS && now - _lastArrRight >= ARR)
                {
                    if (_engine.MovePiece(1, 0)) changed = true;
                    _lastArrRight = now;
                }
            }

            // Soft Drop
            if (_keysDown.Contains(Keys.Down))
            {
                if (now - _lastSoftDrop >= 30)
                {
                    for (int i = 0; i < SDF; i++)
                    {
                        if (_engine.MovePiece(0, 1)) { _engine.AddSoftDropScore(); changed = true; }
                        else break;
                    }
                    _lastSoftDrop = now;
                }
            }

            if (_effects.Particles.Count > 0 || _effects.Flashes.Count > 0) changed = true;
            if (changed) { CheckLockState(); this.Invalidate(); }
        }

        private void GravityTick(object? sender, EventArgs e)
        {
            if (_paused || _engine.IsGameOver) return;
            if (!_engine.GravityDrop()) { if (!_lockTimer.Enabled) _lockTimer.Start(); }
            else _lockTimer.Stop();
            _gravityTimer.Interval = _engine.GetDropInterval();
            this.Invalidate();
        }

        private void LockTick(object? sender, EventArgs e)
        {
            _lockTimer.Stop();
            if (!_engine.IsGameOver && !_paused)
            {
                var action = _engine.LockPiece();
                HandlePostLock(action);
                _gravityTimer.Interval = _engine.GetDropInterval();
            }
            this.Invalidate();
        }

        private void HandlePostLock(ActionType action)
        {
            if (_engine.IsGameOver) { _sfx.StopBgm(); _sfx.Play("gameover"); return; }

            if (_engine.LastClearedLines.Count > 0)
            {
                foreach (int yIdx in _engine.LastClearedLines)
                {
                    int py = (yIdx - 2) * 28 + 14;
                    _effects.CreateLineBurst(py, 280, Color.White);
                    _effects.CreateLineFlash(py);
                }
            }

            if (action != ActionType.None)
            {
                string text = action.ToString().ToUpper().Replace("TSPIN", "T-SPIN ");
                if (_engine.B2BActive && (action == ActionType.Tetris || text.Contains("T-SPIN"))) text = "B2B " + text;
                
                _lastActionText = text;
                _actionTextTimer = 1500;
                _shakeIntensity = (action == ActionType.Tetris || text.Contains("T-SPIN")) ? 15 : 8;

                if (action == ActionType.PerfectClear)
                {
                    _lastActionText = "PERFECT CLEAR!";
                    _shakeIntensity = 25;
                    for (int i = 0; i < 5; i++) _effects.CreateExplosion(140, 100 + i * 80, Color.Gold, 20);
                }

                if (text.Contains("T-SPIN")) _sfx.PlayLineClear(3);
                else if (action == ActionType.Tetris) _sfx.PlayLineClear(4);
                else _sfx.PlayLineClear(1);

                if (_engine.LevelledUp) { _sfx.Play("levelup"); _levelUpFlash = 255; }
            }
            else _sfx.Play("lock");
        }

        private void CheckLockState()
        {
            if (_engine.IsLocking) { if (!_lockTimer.Enabled) _lockTimer.Start(); else { _lockTimer.Stop(); _lockTimer.Start(); } }
            else _lockTimer.Stop();
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (_engine.IsGameOver)
            {
                if (e.KeyCode == Keys.Enter) { _engine.Reset(); _lockTimer.Stop(); _gravityTimer.Start(); _keysDown.Clear(); _sfx.StartBgm(); }
                this.Invalidate(); return;
            }
            if (e.KeyCode == Keys.Escape) { _paused = !_paused; if (_paused) _sfx.StopBgm(); else _sfx.StartBgm(); this.Invalidate(); return; }
            if (_paused) return;

            if (_keysDown.Contains(e.KeyCode)) return;
            _keysDown.Add(e.KeyCode);

            long now = NowMs;
            bool moved = false;
            switch (e.KeyCode)
            {
                case Keys.Left: moved = _engine.MovePiece(-1, 0); if (moved) { _sfx.Play("move"); _dasLeftStart = now; _lastArrLeft = now; } break;
                case Keys.Right: moved = _engine.MovePiece(1, 0); if (moved) { _sfx.Play("move"); _dasRightStart = now; _lastArrRight = now; } break;
                case Keys.Down: moved = _engine.MovePiece(0, 1); if (moved) { _engine.AddSoftDropScore(); _lastSoftDrop = now; } break;
                case Keys.Up: case Keys.X: if (_engine.RotateCW()) { _sfx.Play("rotate"); moved = true; } break;
                case Keys.Z: if (_engine.RotateCCW()) { _sfx.Play("rotate"); moved = true; } break;
                case Keys.A: if (_engine.Rotate180()) { _sfx.Play("rotate"); moved = true; } break;
                case Keys.Space:
                    _sfx.Play("harddrop");
                    _shakeIntensity = 10;
                    if (_engine.CurrentPiece != null) { 
                        _effects.CreateExplosion(_engine.CurrentPiece.Position.X * 28 + 56, (_engine.GhostY - 2) * 28 + 28, _engine.CurrentPiece.Color, 15);
                    }
                    var action = _engine.HardDrop();
                    _lockTimer.Stop();
                    HandlePostLock(action);
                    break;
                case Keys.C: case Keys.ShiftKey: case Keys.LShiftKey: case Keys.RShiftKey:
                    _engine.Hold(); _sfx.Play("hold"); _lockTimer.Stop(); break;
            }
            CheckLockState();
            this.Invalidate();
        }

        private void OnKeyUp(object? sender, KeyEventArgs e) => _keysDown.Remove(e.KeyCode);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_shakeIntensity > 0)
            {
                e.Graphics.TranslateTransform((float)(_rnd.NextDouble() * 2 - 1) * _shakeIntensity, (float)(_rnd.NextDouble() * 2 - 1) * _shakeIntensity);
            }

            _renderer.Draw(e.Graphics, _engine, _effects, this.ClientSize.Width, this.ClientSize.Height);

            // Level Up Flash
            if (_levelUpFlash > 0)
            {
                using (var brush = new SolidBrush(Color.FromArgb(_levelUpFlash / 2, Color.White)))
                    e.Graphics.FillRectangle(brush, 0, 0, ClientSize.Width, ClientSize.Height);
            }

            if (!string.IsNullOrEmpty(_lastActionText))
            {
                using (var font = new Font("Segoe UI", 26, FontStyle.Bold))
                using (var brush = new SolidBrush(Color.FromArgb((int)(Math.Min(255, _actionTextTimer / 5.0)), 255, 255, 255)))
                {
                    var sz = e.Graphics.MeasureString(_lastActionText, font);
                    e.Graphics.DrawString(_lastActionText, font, brush, 170 + (280 - sz.Width) / 2, 250);
                    if (_engine.ComboCount > 0)
                    {
                        string combo = $"{_engine.ComboCount} COMBO";
                        using (var cFont = new Font("Segoe UI", 18, FontStyle.Bold))
                        {
                            var cSz = e.Graphics.MeasureString(combo, cFont);
                            e.Graphics.DrawString(combo, cFont, brush, 170 + (280 - cSz.Width) / 2, 300);
                        }
                    }
                }
            }

            if (_paused)
            {
                using (var overlay = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
                    e.Graphics.FillRectangle(overlay, 0, 0, ClientSize.Width, ClientSize.Height);
                using (var font = new Font("Segoe UI", 32, FontStyle.Bold))
                using (var brush = new SolidBrush(Color.White))
                {
                    var sz = e.Graphics.MeasureString("PAUSED", font);
                    e.Graphics.DrawString("PAUSED", font, brush, (ClientSize.Width - sz.Width) / 2, (ClientSize.Height - sz.Height) / 2);
                }
            }
        }
    }
}

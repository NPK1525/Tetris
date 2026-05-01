using System;
using System.Collections.Generic;
using System.Drawing;

namespace TetrisApp
{
    public enum ActionType { None, Single, Double, Triple, Tetris, TSpinMini, TSpinSingle, TSpinDouble, TSpinTriple, PerfectClear }

    public class GameEngine
    {
        public const int Width = 10;
        public const int Height = 22;
        public const int VisibleHeight = 20;

        public Color[,] Board { get; private set; }
        public Tetromino? CurrentPiece { get; private set; }
        public Tetromino? HeldPiece { get; private set; }
        public List<Tetromino> NextQueue { get; private set; } = new();

        public int Score { get; private set; }
        public int Level { get; private set; }
        public int LinesCleared { get; private set; }
        public bool IsGameOver { get; private set; }
        public bool CanHold { get; private set; } = true;
        public int GhostY { get; private set; }
        public List<int> LastClearedLines { get; private set; } = new();

        // Advanced Mechanics
        public int ComboCount { get; private set; } = -1; // -1 means no combo active
        public bool B2BActive { get; private set; }
        public ActionType LastAction { get; private set; }
        public bool LevelledUp { get; private set; }
        public bool IsLocking { get; private set; }
        
        private bool _lastActionWasRotate;
        private int _lockResets;
        private const int MaxLockResets = 15;

        private Random _random = new();
        private List<TetrominoType> _bag = new();

        // SRS Wall Kick Data (Y inverted: positive Y = down)
        private static readonly Point[][] JLSTZKicksCW = new Point[][]
        {
            new[] { new Point(0,0), new Point(-1,0), new Point(-1,-1), new Point(0,2), new Point(-1,2) },  // 0→R
            new[] { new Point(0,0), new Point(1,0), new Point(1,1), new Point(0,-2), new Point(1,-2) },    // R→2
            new[] { new Point(0,0), new Point(1,0), new Point(1,-1), new Point(0,2), new Point(1,2) },     // 2→L
            new[] { new Point(0,0), new Point(-1,0), new Point(-1,1), new Point(0,-2), new Point(-1,-2) }, // L→0
        };

        private static readonly Point[][] IKicksCW = new Point[][]
        {
            new[] { new Point(0,0), new Point(-2,0), new Point(1,0), new Point(-2,1), new Point(1,-2) },   // 0→R
            new[] { new Point(0,0), new Point(-1,0), new Point(2,0), new Point(-1,-2), new Point(2,1) },   // R→2
            new[] { new Point(0,0), new Point(2,0), new Point(-1,0), new Point(2,-1), new Point(-1,2) },   // 2→L
            new[] { new Point(0,0), new Point(1,0), new Point(-2,0), new Point(1,2), new Point(-2,-1) },   // L→0
        };

        private static readonly Point[][] JLSTZKicksCCW = new Point[][]
        {
            new[] { new Point(0,0), new Point(1,0), new Point(1,-1), new Point(0,2), new Point(1,2) },     // 0→L
            new[] { new Point(0,0), new Point(1,0), new Point(1,1), new Point(0,-2), new Point(1,-2) },    // R→0
            new[] { new Point(0,0), new Point(-1,0), new Point(-1,-1), new Point(0,2), new Point(-1,2) },  // 2→R
            new[] { new Point(0,0), new Point(-1,0), new Point(-1,1), new Point(0,-2), new Point(-1,-2) }, // L→2
        };

        private static readonly Point[][] IKicksCCW = new Point[][]
        {
            new[] { new Point(0,0), new Point(-1,0), new Point(2,0), new Point(-1,-2), new Point(2,1) },   // 0→L
            new[] { new Point(0,0), new Point(2,0), new Point(-1,0), new Point(2,-1), new Point(-1,2) },   // R→0
            new[] { new Point(0,0), new Point(1,0), new Point(-2,0), new Point(1,2), new Point(-2,-1) },   // 2→R
            new[] { new Point(0,0), new Point(-2,0), new Point(1,0), new Point(-2,1), new Point(1,-2) },   // L→2
        };

        public GameEngine()
        {
            Board = new Color[Width, Height];
            Reset();
        }

        public void Reset()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    Board[x, y] = Color.Transparent;

            Score = 0;
            Level = 1;
            LinesCleared = 0;
            IsGameOver = false;
            HeldPiece = null;
            CanHold = true;
            ComboCount = -1;
            B2BActive = false;
            LastAction = ActionType.None;
            _bag.Clear();
            NextQueue.Clear();

            while (NextQueue.Count < 5)
                NextQueue.Add(new Tetromino(NextFromBag()));

            SpawnPiece();
        }

        private TetrominoType NextFromBag()
        {
            if (_bag.Count == 0)
            {
                _bag.AddRange((TetrominoType[])Enum.GetValues(typeof(TetrominoType)));
                for (int i = _bag.Count - 1; i > 0; i--)
                {
                    int j = _random.Next(i + 1);
                    (_bag[i], _bag[j]) = (_bag[j], _bag[i]);
                }
            }
            var type = _bag[0];
            _bag.RemoveAt(0);
            return type;
        }

        private void SpawnPiece()
        {
            CurrentPiece = NextQueue[0];
            NextQueue.RemoveAt(0);
            NextQueue.Add(new Tetromino(NextFromBag()));

            CurrentPiece.Position = new Point(TetrominoData.GetSpawnX(CurrentPiece.Type), 0);
            CurrentPiece.RotationState = 0;
            CanHold = true;
            IsLocking = false;
            _lockResets = 0;
            _lastActionWasRotate = false;

            if (!IsValidPosition(CurrentPiece.Shape, CurrentPiece.Position))
                IsGameOver = true;

            UpdateGhostY();
        }

        public bool MovePiece(int dx, int dy)
        {
            if (IsGameOver || CurrentPiece == null) return false;

            Point newPos = new Point(CurrentPiece.Position.X + dx, CurrentPiece.Position.Y + dy);
            if (IsValidPosition(CurrentPiece.Shape, newPos))
            {
                CurrentPiece.Position = newPos;
                _lastActionWasRotate = false;
                UpdateGhostY();

                if (IsLocking && _lockResets < MaxLockResets)
                {
                    _lockResets++;
                    IsLocking = false;
                }
                if (!CanMoveDown()) IsLocking = true;
                return true;
            }
            return false;
        }

        private bool CanMoveDown()
        {
            if (CurrentPiece == null) return false;
            return IsValidPosition(CurrentPiece.Shape, new Point(CurrentPiece.Position.X, CurrentPiece.Position.Y + 1));
        }

        public bool GravityDrop()
        {
            if (IsGameOver || CurrentPiece == null) return false;
            if (MovePiece(0, 1)) return true;
            IsLocking = true;
            return false;
        }

        public ActionType LockPiece()
        {
            if (CurrentPiece == null) return ActionType.None;

            // Detect T-Spin before placing
            bool isTSpin = false;
            bool isTSpinMini = false;
            if (CurrentPiece.Type == TetrominoType.T && _lastActionWasRotate)
            {
                int corners = 0;
                Point[] cornersRel = { new(0, 0), new(2, 0), new(0, 2), new(2, 2) };
                foreach (var c in cornersRel)
                {
                    int cx = CurrentPiece.Position.X + c.X;
                    int cy = CurrentPiece.Position.Y + c.Y;
                    if (cx < 0 || cx >= Width || cy >= Height || (cy >= 0 && Board[cx, cy] != Color.Transparent))
                        corners++;
                }
                if (corners >= 3)
                {
                    isTSpin = true;
                    // Simplified Mini detection: if corners in front of T are both occupied, it's a full T-spin. 
                    // Otherwise, if rotation used a specific wall kick, it might be mini. (SRS standard is complex, using simple 3-corner here).
                }
            }

            PlacePiece();
            int lines = ClearLines();
            
            ActionType action = ActionType.None;
            if (lines > 0)
            {
                ComboCount++;
                if (isTSpin)
                {
                    action = lines switch { 1 => ActionType.TSpinSingle, 2 => ActionType.TSpinDouble, 3 => ActionType.TSpinTriple, _ => ActionType.TSpinSingle };
                }
                else
                {
                    action = lines switch { 1 => ActionType.Single, 2 => ActionType.Double, 3 => ActionType.Triple, 4 => ActionType.Tetris, _ => ActionType.None };
                }

                // Check Perfect Clear
                bool empty = true;
                for (int x = 0; x < Width; x++)
                    for (int y = 0; y < Height; y++)
                        if (Board[x, y] != Color.Transparent) { empty = false; break; }
                if (empty) action = ActionType.PerfectClear;

                // Scoring
                int baseScore = CalculateAdvancedScore(action, lines, out bool isDifficult);
                
                // B2B Bonus
                if (isDifficult)
                {
                    if (B2BActive) baseScore = (int)(baseScore * 1.5);
                    B2BActive = true;
                }
                else if (lines > 0)
                {
                    B2BActive = false;
                }

                Score += baseScore * Level;
                Score += ComboCount * 50 * Level;
                
                int oldLevel = Level;
                LinesCleared += lines;
                Level = LinesCleared / 10 + 1;
                LevelledUp = Level > oldLevel;
            }
            else
            {
                ComboCount = -1;
            }

            LastAction = action;
            IsLocking = false;
            SpawnPiece();
            return action;
        }

        private int CalculateAdvancedScore(ActionType action, int lines, out bool isDifficult)
        {
            isDifficult = action == ActionType.Tetris || action.ToString().Contains("TSpin");
            return action switch
            {
                ActionType.Single => 100,
                ActionType.Double => 300,
                ActionType.Triple => 500,
                ActionType.Tetris => 800,
                ActionType.TSpinSingle => 800,
                ActionType.TSpinDouble => 1200,
                ActionType.TSpinTriple => 1600,
                ActionType.PerfectClear => 3500,
                _ => 0
            };
        }

        public ActionType HardDrop()
        {
            if (IsGameOver || CurrentPiece == null) return ActionType.None;
            int dist = 0;
            while (MovePiece(0, 1)) dist++;
            Score += dist * 2;
            return LockPiece();
        }

        public bool RotateCW() => TryRotate(CurrentPiece!.RotationState, (CurrentPiece.RotationState + 1) % 4, true);
        public bool RotateCCW() => TryRotate(CurrentPiece!.RotationState, (CurrentPiece.RotationState + 3) % 4, false);
        public bool Rotate180() { if (RotateCW()) return RotateCW(); return false; }

        private bool TryRotate(int from, int to, bool cw)
        {
            if (IsGameOver || CurrentPiece == null || CurrentPiece.Type == TetrominoType.O) return false;
            var shape = TetrominoData.Shapes[CurrentPiece.Type][to];
            var kicks = cw ? (CurrentPiece.Type == TetrominoType.I ? IKicksCW[from] : JLSTZKicksCW[from]) 
                           : (CurrentPiece.Type == TetrominoType.I ? IKicksCCW[from] : JLSTZKicksCCW[from]);

            foreach (var k in kicks)
            {
                Point pos = new(CurrentPiece.Position.X + k.X, CurrentPiece.Position.Y + k.Y);
                if (IsValidPosition(shape, pos))
                {
                    CurrentPiece.RotationState = to;
                    CurrentPiece.Position = pos;
                    _lastActionWasRotate = true;
                    UpdateGhostY();
                    if (IsLocking && _lockResets < MaxLockResets) { _lockResets++; IsLocking = false; }
                    if (!CanMoveDown()) IsLocking = true;
                    return true;
                }
            }
            return false;
        }

        public void Hold()
        {
            if (!CanHold || IsGameOver || CurrentPiece == null) return;
            CanHold = false;
            var type = CurrentPiece.Type;
            if (HeldPiece != null)
            {
                var hType = HeldPiece.Type;
                HeldPiece = new Tetromino(type);
                CurrentPiece = new Tetromino(hType);
                CurrentPiece.Position = new Point(TetrominoData.GetSpawnX(hType), 0);
            }
            else
            {
                HeldPiece = new Tetromino(type);
                SpawnPiece();
                return;
            }
            UpdateGhostY();
        }

        private void UpdateGhostY()
        {
            if (CurrentPiece == null) return;
            int y = CurrentPiece.Position.Y;
            while (IsValidPosition(CurrentPiece.Shape, new Point(CurrentPiece.Position.X, y + 1))) y++;
            GhostY = y;
        }

        private bool IsValidPosition(Point[] shape, Point pos)
        {
            foreach (var p in shape)
            {
                int x = p.X + pos.X, y = p.Y + pos.Y;
                if (x < 0 || x >= Width || y >= Height) return false;
                if (y >= 0 && Board[x, y] != Color.Transparent) return false;
            }
            return true;
        }

        private void PlacePiece()
        {
            foreach (var p in CurrentPiece!.Shape)
            {
                int x = p.X + CurrentPiece.Position.X, y = p.Y + CurrentPiece.Position.Y;
                if (x >= 0 && x < Width && y >= 0 && y < Height) Board[x, y] = CurrentPiece.Color;
            }
        }

        private int ClearLines()
        {
            int lines = 0;
            LastClearedLines.Clear();
            for (int y = Height - 1; y >= 0; y--)
            {
                bool full = true;
                for (int x = 0; x < Width; x++) if (Board[x, y] == Color.Transparent) { full = false; break; }
                if (full)
                {
                    lines++;
                    LastClearedLines.Add(y);
                    for (int y2 = y; y2 > 0; y2--)
                        for (int x = 0; x < Width; x++) Board[x, y2] = Board[x, y2 - 1];
                    for (int x = 0; x < Width; x++) Board[x, 0] = Color.Transparent;
                    y++;
                }
            }
            return lines;
        }

        public void AddSoftDropScore() => Score += 1;
        public int GetDropInterval() => Math.Max(50, 1000 - (Level - 1) * 80);
    }
}

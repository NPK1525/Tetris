using System.Drawing;

namespace TetrisApp
{
    public enum TetrominoType { I, J, L, O, S, T, Z }

    public static class TetrominoData
    {
        // All 4 rotation states for each piece (SRS standard)
        // Coordinates are relative to bounding box top-left
        public static readonly Dictionary<TetrominoType, Point[][]> Shapes = new()
        {
            [TetrominoType.I] = new Point[][]
            {
                new[] { new Point(0,1), new Point(1,1), new Point(2,1), new Point(3,1) },
                new[] { new Point(2,0), new Point(2,1), new Point(2,2), new Point(2,3) },
                new[] { new Point(0,2), new Point(1,2), new Point(2,2), new Point(3,2) },
                new[] { new Point(1,0), new Point(1,1), new Point(1,2), new Point(1,3) },
            },
            [TetrominoType.O] = new Point[][]
            {
                new[] { new Point(0,0), new Point(1,0), new Point(0,1), new Point(1,1) },
                new[] { new Point(0,0), new Point(1,0), new Point(0,1), new Point(1,1) },
                new[] { new Point(0,0), new Point(1,0), new Point(0,1), new Point(1,1) },
                new[] { new Point(0,0), new Point(1,0), new Point(0,1), new Point(1,1) },
            },
            [TetrominoType.T] = new Point[][]
            {
                new[] { new Point(1,0), new Point(0,1), new Point(1,1), new Point(2,1) },
                new[] { new Point(1,0), new Point(1,1), new Point(2,1), new Point(1,2) },
                new[] { new Point(0,1), new Point(1,1), new Point(2,1), new Point(1,2) },
                new[] { new Point(1,0), new Point(0,1), new Point(1,1), new Point(1,2) },
            },
            [TetrominoType.S] = new Point[][]
            {
                new[] { new Point(1,0), new Point(2,0), new Point(0,1), new Point(1,1) },
                new[] { new Point(1,0), new Point(1,1), new Point(2,1), new Point(2,2) },
                new[] { new Point(1,1), new Point(2,1), new Point(0,2), new Point(1,2) },
                new[] { new Point(0,0), new Point(0,1), new Point(1,1), new Point(1,2) },
            },
            [TetrominoType.Z] = new Point[][]
            {
                new[] { new Point(0,0), new Point(1,0), new Point(1,1), new Point(2,1) },
                new[] { new Point(2,0), new Point(1,1), new Point(2,1), new Point(1,2) },
                new[] { new Point(0,1), new Point(1,1), new Point(1,2), new Point(2,2) },
                new[] { new Point(1,0), new Point(0,1), new Point(1,1), new Point(0,2) },
            },
            [TetrominoType.J] = new Point[][]
            {
                new[] { new Point(0,0), new Point(0,1), new Point(1,1), new Point(2,1) },
                new[] { new Point(1,0), new Point(2,0), new Point(1,1), new Point(1,2) },
                new[] { new Point(0,1), new Point(1,1), new Point(2,1), new Point(2,2) },
                new[] { new Point(1,0), new Point(1,1), new Point(0,2), new Point(1,2) },
            },
            [TetrominoType.L] = new Point[][]
            {
                new[] { new Point(2,0), new Point(0,1), new Point(1,1), new Point(2,1) },
                new[] { new Point(1,0), new Point(1,1), new Point(1,2), new Point(2,2) },
                new[] { new Point(0,1), new Point(1,1), new Point(2,1), new Point(0,2) },
                new[] { new Point(0,0), new Point(1,0), new Point(1,1), new Point(1,2) },
            },
        };

        public static readonly Dictionary<TetrominoType, Color> Colors = new()
        {
            [TetrominoType.I] = Color.FromArgb(0, 183, 235),
            [TetrominoType.J] = Color.FromArgb(70, 130, 180),
            [TetrominoType.L] = Color.FromArgb(205, 127, 50),
            [TetrominoType.O] = Color.FromArgb(204, 172, 0),
            [TetrominoType.S] = Color.FromArgb(46, 139, 87),
            [TetrominoType.T] = Color.FromArgb(128, 0, 128),
            [TetrominoType.Z] = Color.FromArgb(178, 34, 34),
        };

        // Spawn X position (top-left of bounding box)
        public static int GetSpawnX(TetrominoType type) => type switch
        {
            TetrominoType.I => 3,
            TetrominoType.O => 4,
            _ => 3,
        };
    }

    public class Tetromino
    {
        public TetrominoType Type { get; }
        public int RotationState { get; set; }
        public Point Position { get; set; }
        public Color Color => TetrominoData.Colors[Type];

        public Point[] Shape => TetrominoData.Shapes[Type][RotationState];

        public Tetromino(TetrominoType type)
        {
            Type = type;
            RotationState = 0;
        }
    }
}

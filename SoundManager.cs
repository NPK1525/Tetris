using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Media;

namespace TetrisApp
{
    public class SoundManager
    {
        [DllImport("winmm.dll")]
        private static extern long mciSendString(string command, StringBuilder? returnValue, int returnLength, IntPtr winHandle);

        private readonly Dictionary<string, string> _soundFiles = new();
        private string _bgmFile = "";
        private MediaPlayer _bgmPlayer = new();

        public SoundManager()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "TetrisMasterpiece_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            SaveSfx(tempDir, "move", GenerateTone(300, 30, 0.12));
            SaveSfx(tempDir, "rotate", GenerateSweep(400, 600, 50, 0.15));
            SaveSfx(tempDir, "lock", GenerateTone(140, 60, 0.25));
            SaveSfx(tempDir, "harddrop", GenerateTone(100, 80, 0.35));
            SaveSfx(tempDir, "clear1", GenerateSweep(400, 700, 150, 0.4));
            SaveSfx(tempDir, "clear2", GenerateSweep(500, 900, 180, 0.45));
            SaveSfx(tempDir, "clear3", GenerateSweep(500, 1000, 220, 0.5));
            SaveSfx(tempDir, "clear4", GenerateFanfare());
            SaveSfx(tempDir, "hold", GenerateSweep(350, 500, 60, 0.15));
            SaveSfx(tempDir, "gameover", GenerateSweep(400, 80, 600, 0.5));
            SaveSfx(tempDir, "levelup", GenerateSweep(600, 1200, 200, 0.4));

            _bgmFile = Path.Combine(tempDir, "bgm_full.wav");
            File.WriteAllBytes(_bgmFile, GenerateFullBgm());

            foreach (var kvp in _soundFiles)
                mciSendString($"open \"{kvp.Value}\" type waveaudio alias {kvp.Key}", null, 0, IntPtr.Zero);

            _bgmPlayer.Open(new Uri(_bgmFile));
            _bgmPlayer.MediaEnded += (s, e) => { _bgmPlayer.Position = TimeSpan.Zero; _bgmPlayer.Play(); };
            _bgmPlayer.Volume = 0.35;
        }

        private void SaveSfx(string dir, string name, byte[] data)
        {
            string path = Path.Combine(dir, name + ".wav");
            File.WriteAllBytes(path, data);
            _soundFiles[name] = path;
        }

        public void Play(string name) { if (_soundFiles.ContainsKey(name)) mciSendString($"play {name} from 0", null, 0, IntPtr.Zero); }
        public void PlayLineClear(int lines) { string k = lines switch { 1=>"clear1", 2=>"clear2", 3=>"clear3", 4=>"clear4", _=>"clear1" }; Play(k); }
        public void StartBgm() => _bgmPlayer.Play();
        public void StopBgm() => _bgmPlayer.Pause();

        private byte[] GenerateFullBgm()
        {
            double E5=659, B4=494, C5=523, D5=587, A4=440, G4=392, F4=349, E4=330, D4=294, C4=262, B3=247, A3=220, Gs4=415, E3=165, B2=123;
            int Q = 400, H = 200, W = 800;

            // Full Korobeiniki Structure: A-A-B-B-C-C
            (double f, int d)[] melody = {
                // Part A
                (E5,Q),(B4,H),(C5,H),(D5,Q),(C5,H),(B4,H),(A4,Q),(A4,H),(C5,H),(E5,Q),(D5,H),(C5,H),(B4,Q),(B4,H),(C5,H),(D5,Q),(E5,Q),(C5,Q),(A4,Q),(A4,Q),(0,Q),
                // Part A Repeat
                (E5,Q),(B4,H),(C5,H),(D5,Q),(C5,H),(B4,H),(A4,Q),(A4,H),(C5,H),(E5,Q),(D5,H),(C5,H),(B4,Q),(B4,H),(C5,H),(D5,Q),(E5,Q),(C5,Q),(A4,Q),(A4,Q),(0,Q),
                // Part B
                (D5,Q+H),(F4,H),(A4,Q),(G4,H),(F4,H),(E5,Q+H),(C5,H),(E5,Q),(D5,H),(C5,H),(B4,Q),(B4,H),(C5,H),(D5,Q),(E5,Q),(C5,Q),(A4,Q),(A4,Q),(0,Q),
                // Part B Repeat
                (D5,Q+H),(F4,H),(A4,Q),(G4,H),(F4,H),(E5,Q+H),(C5,H),(E5,Q),(D5,H),(C5,H),(B4,Q),(B4,H),(C5,H),(D5,Q),(E5,Q),(C5,Q),(A4,Q),(A4,Q),(0,Q),
                // Part C (Staccato section)
                (E4,W),(C4,W),(D4,W),(B3,W),(C4,W),(A3,W),(B3,W),(E4,W),(E4,W),(C4,W),(D4,W),(B3,W),(C4,Q),(E4,Q),(A4,Q),(A4,Q),(Gs4,W)
            };

            // Simple Bass Line (matching the melody)
            double[] bassMap = { A3, E3, A3, E3, A3, E3, E3, B2, E3, B2, A3, E3, A3, E3 };

            List<short> samples = new();
            int sr = 22050;
            int bassIdx = 0;

            foreach (var note in melody)
            {
                int n = sr * note.d / 1000;
                double bassFreq = bassMap[bassIdx % bassMap.Length];
                if (note.d >= W) bassIdx++; // Shift bass on long notes

                for (int i = 0; i < n; i++)
                {
                    double t = (double)i / sr;
                    double env = Math.Pow(1.0 - (double)i / n, 1.1);
                    
                    // Melody (Square-ish wave for retro feel)
                    double s = Math.Sin(2 * Math.PI * note.f * t) * 0.12;
                    s += (Math.Sin(2 * Math.PI * note.f * 2 * t) * 0.04); // Octave
                    
                    // Bass (Subtle Sine)
                    if (note.f > 0) s += Math.Sin(2 * Math.PI * bassFreq * t) * 0.08;

                    samples.Add((short)(s * env * short.MaxValue));
                }
            }
            return CreateWav(samples.ToArray(), sr);
        }

        private byte[] GenerateTone(int f, int d, double v) {
            int sr = 22050; int n = sr * d / 1000; short[] data = new short[n];
            for (int i = 0; i < n; i++) data[i] = (short)(Math.Sin(2 * Math.PI * f * ((double)i/sr)) * v * Math.Pow(1.0 - (double)i/n, 1.2) * short.MaxValue);
            return CreateWav(data, sr);
        }

        private byte[] GenerateSweep(int fs, int fe, int d, double v) {
            int sr = 22050; int n = sr * d / 1000; short[] data = new short[n]; double ph = 0;
            for (int i = 0; i < n; i++) {
                double p = (double)i / n; ph += 2 * Math.PI * (fs + (fe - fs) * p) / sr;
                data[i] = (short)(Math.Sin(ph) * v * (1.0 - p) * short.MaxValue);
            }
            return CreateWav(data, sr);
        }

        private byte[] GenerateFanfare() {
            int sr = 22050; int n1 = sr * 120 / 1000, n2 = sr * 200 / 1000; short[] data = new short[n1 + n2];
            for (int i = 0; i < n1; i++) data[i] = (short)(Math.Sin(2 * Math.PI * 523 * ((double)i / sr)) * 0.2 * short.MaxValue);
            for (int i = 0; i < n2; i++) data[n1 + i] = (short)(Math.Sin(2 * Math.PI * 659 * ((double)i / sr)) * 0.25 * short.MaxValue);
            return CreateWav(data, sr);
        }

        private byte[] CreateWav(short[] samples, int sr) {
            using var ms = new MemoryStream(); using var bw = new BinaryWriter(ms);
            int ds = samples.Length * 2;
            bw.Write(new char[] { 'R', 'I', 'F', 'F' }); bw.Write(36 + ds); bw.Write(new char[] { 'W', 'A', 'V', 'E' });
            bw.Write(new char[] { 'f', 'm', 't', ' ' }); bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(sr);
            bw.Write(sr * 2); bw.Write((short)2); bw.Write((short)16); bw.Write(new char[] { 'd', 'a', 't', 'a' });
            bw.Write(ds); foreach (var s in samples) bw.Write(s);
            return ms.ToArray();
        }

        ~SoundManager() { mciSendString("close all", null, 0, IntPtr.Zero); }
    }
}

using System;
using System.Windows;
using System.Windows.Media;

namespace User.TeamPace
{
    /// <summary>
    /// The small heart-rate overlay: a heart beating at the driver's rate and the BPM under it,
    /// on a dark pill so it reads over any part of the game. Grey and "—" while the watch has
    /// no valid measure.
    /// </summary>
    internal class HeartView : OverlayCanvas
    {
        public const double W = 78, H = 96;

        private static readonly Brush Rate = B(255, 0xFF, 0x3B, 0x4E), Off = B(255, 0x70, 0x76, 0x80), Shadow = B(200, 0, 0, 0);
        private static readonly Pen HeartEdge = P(B(230, 255, 255, 255), 1.4);
        private static readonly Brush[] Zones = Array.ConvertAll(Heart.ZoneColors, z => Solid(z));
        private static readonly Geometry Shape = Geometry.Parse("M 0,-6 C -4,-14 -16,-12 -16,-2 C -16,6 -6,12 0,18 C 6,12 16,6 16,-2 C 16,-12 4,-14 0,-6 Z");
        private static readonly DateTime Origin = DateTime.UtcNow;

        private double _phase;
        private DateTime _last = DateTime.UtcNow;

        public HeartView() : base(W, H) { }

        protected override void OnRender(DrawingContext dc)
        {
            bool made = Heart.Bpm <= 0 && EditMode;   // made-up values while placing it with no watch
            int bpm = made ? 128 : Heart.Bpm, zone = made ? 3 : Heart.Zone;
            Panel(dc, 0.82, 14);

            // The beat: a quick swell at each heartbeat, then back
            var now = DateTime.UtcNow;
            double dt = Math.Min(0.2, (now - _last).TotalSeconds);
            _last = now;
            if (bpm > 0) _phase = (_phase + dt * bpm / 60.0) % 1.0;
            double beat = bpm > 0 ? 1 + 0.16 * Math.Exp(-_phase * 9) + 0.07 * Math.Exp(-Math.Max(0, _phase - 0.22) * 14) * (_phase > 0.22 ? 1 : 0) : 1;

            dc.PushTransform(new TranslateTransform(W / 2, 30));
            dc.PushTransform(new ScaleTransform(beat * 1.05, beat * 1.05));
            dc.DrawGeometry(bpm > 0 ? Rate : Off, HeartEdge, Shape);
            dc.Pop(); dc.Pop();

            // The rate, then its effort zone: one lit segment per zone reached
            string value = bpm > 0 ? bpm.ToString(Fr) : "—";
            T(dc, value, W / 2 + 1, 79, 32, Shadow, true, 2);
            T(dc, value, W / 2, 78, 32, White, true, 2);
            if (bpm <= 0) { T(dc, Heart.Present ? "mesure…" : "montre ?", W / 2, 90, 13, Muted, false, 2); return; }
            int lit = Math.Max(1, Math.Min(Zones.Length - 1, zone));
            for (int k = 1; k < Zones.Length; k++)
                dc.DrawRoundedRectangle(k <= lit ? Zones[lit] : Track, null, new Rect(11 + (k - 1) * 11.6, 85, 9.6, 4), 2, 2);
        }
    }
}

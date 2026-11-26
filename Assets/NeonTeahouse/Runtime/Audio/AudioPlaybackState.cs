using System;
using System.Collections.Generic;

namespace NeonTeahouse.Audio
{
    /// <summary>Two music slots; interrupted requests settle the current fade before reusing a silent slot.</summary>
    public sealed class MusicCrossfadeState
    {
        private readonly Action<int, string> start;
        private readonly Action<int> stop;
        private readonly string[] ids = new string[2];
        private readonly float[] gains = new float[2];
        private readonly float[] from = new float[2];
        private int target;
        private float elapsed, duration, desiredDuration;
        private string desired;
        public MusicCrossfadeState(Action<int, string> start, Action<int> stop) { this.start = start; this.stop = stop; }
        public bool IsFading { get; private set; }
        public string TargetId => ids[target];
        public string RequestedId => desired;
        public string IdAt(int index) => ids[index];
        public float GainAt(int index) => gains[index];
        public void Seed(string id, bool playing) { ids[0] = id; gains[0] = playing ? 1 : 0; target = 0; desired = id; }
        public void Request(string id, float seconds)
        {
            if (string.IsNullOrEmpty(id)) return;
            desired = id; desiredDuration = Math.Max(.01f, seconds);
            if (IsFading)
            {
                if (ids[target] == id) return;
                if (ids[1 - target] == id) { Begin(1 - target, desiredDuration); return; }
                // Preserve gain continuity and at most two audible tracks. The latest
                // pending request replaces earlier requests; no third AudioSource is made.
                from[0] = gains[0]; from[1] = gains[1]; elapsed = 0; duration = Math.Min(.18f, duration);
                return;
            }
            StartDesired();
        }
        private void StartDesired()
        {
            if (desired == ids[target]) return;
            var next = 1 - target;
            ids[next] = desired; gains[next] = 0; start?.Invoke(next, desired);
            Begin(next, desiredDuration);
        }
        private void Begin(int next, float seconds)
        {
            from[0] = gains[0]; from[1] = gains[1]; target = next; elapsed = 0; duration = seconds; IsFading = true;
        }
        public void Tick(float seconds)
        {
            if (!IsFading || seconds <= 0) return;
            elapsed += seconds;
            var t = Math.Min(1, elapsed / duration); var eased = t * t * (3 - 2 * t);
            for (var index = 0; index < 2; index++) gains[index] = from[index] + ((index == target ? 1 : 0) - from[index]) * eased;
            if (t < 1) return;
            var quiet = 1 - target; stop?.Invoke(quiet); ids[quiet] = null; gains[quiet] = 0; IsFading = false;
            StartDesired();
        }
    }

    public sealed class SfxVoiceBudget
    {
        private readonly string[] cues;
        private readonly double[] until;
        private readonly Dictionary<string, double> last = new Dictionary<string, double>(StringComparer.Ordinal);
        public SfxVoiceBudget(int capacity) { if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity)); cues = new string[capacity]; until = new double[capacity]; }
        public int Capacity => cues.Length;
        public bool TryReserve(string cue, double now, double duration, int maximumSameCue, double minimumInterval, out int slot)
        {
            slot = -1;
            if (string.IsNullOrEmpty(cue) || duration <= 0 || double.IsNaN(duration) || double.IsInfinity(duration) ||
                double.IsNaN(now) || double.IsInfinity(now) || maximumSameCue < 1 || minimumInterval < 0 ||
                double.IsNaN(minimumInterval) || double.IsInfinity(minimumInterval)) return false;
            if (last.TryGetValue(cue, out var previous) && now - previous < minimumInterval) return false;
            var same = 0;
            for (var i = 0; i < cues.Length; i++)
            {
                if (until[i] <= now) { cues[i] = null; if (slot < 0) slot = i; }
                else if (cues[i] == cue) same++;
            }
            if (same >= maximumSameCue || slot < 0) { slot = -1; return false; }
            cues[slot] = cue; until[slot] = now + duration; last[cue] = now;
            return true;
        }
        public void Reset() { Array.Clear(cues, 0, cues.Length); Array.Clear(until, 0, until.Length); last.Clear(); }
    }

    public sealed class AudioDuckingState
    {
        private bool voice, movie;
        public float MusicDb { get; private set; }
        public float AmbienceDb { get; private set; }
        public void SetVoice(bool active) { voice = active; }
        public void SetMovie(bool active) { movie = active; }
        public void Reset() { voice = movie = false; }
        public void Tick(float seconds)
        {
            var targetMusic = movie ? -18f : voice ? -10f : 0f;
            var targetAmbience = movie ? -12f : voice ? -3f : 0f;
            MusicDb = Move(MusicDb, targetMusic, seconds);
            AmbienceDb = Move(AmbienceDb, targetAmbience, seconds);
        }
        private static float Move(float value, float target, float seconds)
        {
            var speed = target < value ? 150f : 35f;
            var step = Math.Max(0, seconds) * speed;
            return value < target ? Math.Min(target, value + step) : Math.Max(target, value - step);
        }
    }
}

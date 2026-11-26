using System;
using System.Collections.Generic;

namespace NeonTeahouse.Reconstruction
{
    /// <summary>
    /// Energy/spectral transition candidates measured from the supplied video.
    /// They are scheduling hints, not identified songs or proven game triggers.
    /// </summary>
    [Serializable]
    public sealed class ReconstructionMusicTransitionCandidate
    {
        public float timeSeconds;
        public float beforeDbfs;
        public float afterDbfs;
        public float deltaDb;
        public float spectralCentroidHz;
        public float lowBandRatio;
    }

    public static class ReconstructionMusicTimeline
    {
        public static IReadOnlyList<ReconstructionMusicTransitionCandidate> CreateVideoCandidates()
        {
            return new[]
            {
                Candidate(8, -120, -22.15f, 97.85f, 1021.2f, .4293f),
                Candidate(39, -21.98f, -11.66f, 10.32f, 1059.5f, .2834f),
                Candidate(89, -57.32f, -19.49f, 37.83f, 1119.9f, .1241f),
                Candidate(108, -42.14f, -17.72f, 24.41f, 969.2f, .3663f),
                Candidate(153, -120, -23.99f, 96.01f, 1062.6f, .219f),
                Candidate(174, -62.98f, -20.47f, 42.5f, 930.5f, .0768f),
                Candidate(269, -41.43f, -14.4f, 27.03f, 1026.8f, .358f),
                Candidate(481, -46.36f, -20.19f, 26.17f, 1064.7f, .2327f),
                Candidate(499, -31.78f, -22.43f, 9.35f, 1232.3f, .1137f),
                Candidate(634, -33.79f, -13.53f, 20.26f, 848.2f, .4343f),
                Candidate(815, -13.57f, -43.06f, -29.49f, 1093f, .099f),
                Candidate(1154, -26.92f, -18.04f, 8.87f, 1283.7f, .0905f),
                Candidate(1309, -14.54f, -55.78f, -41.24f, 909.7f, .2253f),
                Candidate(1372, -21.79f, -12.93f, 8.86f, 1006.1f, .243f),
                Candidate(1464, -18.34f, -13.3f, 5.04f, 914.3f, .3761f),
                Candidate(1652, -35.07f, -13.82f, 21.26f, 1068.2f, .2691f),
                Candidate(1986, -24.66f, -17.59f, 7.07f, 1428.5f, .0754f)
            };
        }

        public static ReconstructionMusicTransitionCandidate Nearest(float timeSeconds)
        {
            var candidates = CreateVideoCandidates();
            var nearest = candidates[0];
            var distance = Math.Abs(nearest.timeSeconds - timeSeconds);
            for (var i = 1; i < candidates.Count; i++)
            {
                var nextDistance = Math.Abs(candidates[i].timeSeconds - timeSeconds);
                if (nextDistance < distance) { nearest = candidates[i]; distance = nextDistance; }
            }
            return nearest;
        }

        private static ReconstructionMusicTransitionCandidate Candidate(float time, float before, float after, float delta, float centroid, float lowBand)
        {
            return new ReconstructionMusicTransitionCandidate
            {
                timeSeconds = time,
                beforeDbfs = before,
                afterDbfs = after,
                deltaDb = delta,
                spectralCentroidHz = centroid,
                lowBandRatio = lowBand
            };
        }
    }
}

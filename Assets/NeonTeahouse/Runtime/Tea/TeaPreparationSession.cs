using System;
using System.Linq;

namespace NeonTeahouse.Tea
{
    public enum TeaPreparationStage
    {
        Preparing = 0,
        WaterAdded = 1,
        Lidded = 2,
        Steeping = 3,
        Ready = 4,
        Served = 5
    }

    /// <summary>Serializable preparation state, separate from the final graded tea.</summary>
    [Serializable]
    public sealed class TeaPreparationData
    {
        public int version;
        public TeaPreparationStage stage;
        public string baseId;
        public string addonId;
        public int temperature;
        public int steepSeconds;
        public float animationSeconds;
        public float elapsedSeconds;

        public bool IsEmpty => version == 0 && stage == TeaPreparationStage.Preparing &&
            string.IsNullOrEmpty(baseId) && string.IsNullOrEmpty(addonId) && temperature == 0 &&
            steepSeconds == 0 && animationSeconds == 0f && elapsedSeconds == 0f;

        public TeaPreparationData Clone() => (TeaPreparationData)MemberwiseClone();
    }

    /// <summary>
    /// Owns the preparation of one cup. The campaign decides when preparation may begin
    /// and applies tea evaluation only after accepting the final serve operation.
    /// </summary>
    public sealed class TeaPreparationSession
    {
        private readonly TeaCatalog catalog;
        private TeaPreparationData data;

        public TeaPreparationSession(TeaCatalog catalog, float animationSeconds = 4f, int temperature = 80)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            if (!ValidTemperature(temperature)) throw new ArgumentOutOfRangeException(nameof(temperature));
            if (!Finite(animationSeconds) || animationSeconds < 2f || animationSeconds > 5f)
                throw new ArgumentOutOfRangeException(nameof(animationSeconds));
            data = new TeaPreparationData
            {
                version = 1,
                addonId = "osmanthus",
                temperature = temperature,
                animationSeconds = animationSeconds
            };
        }

        public TeaPreparationStage Stage => data.stage;
        public string BaseId => data.baseId;
        public string AddonId => data.addonId;
        public int Temperature => data.temperature;
        public int SteepSeconds => data.steepSeconds;
        public float AnimationSeconds => data.animationSeconds;
        public float ElapsedSeconds => data.elapsedSeconds;
        public float Progress => data.elapsedSeconds / data.animationSeconds;
        public bool CanEdit => data.stage == TeaPreparationStage.Preparing;
        public bool CanPour => CanEdit && HasBase(data.baseId) && HasAddon(data.addonId);
        public bool CanServe => data.stage == TeaPreparationStage.Ready;

        public bool SetTemperature(int temperature)
        {
            if (!CanEdit || !ValidTemperature(temperature)) return false;
            data.temperature = temperature;
            return true;
        }

        public bool PlaceBase(string baseId)
        {
            if (!CanEdit || !HasBase(baseId)) return false;
            data.baseId = baseId;
            return true;
        }

        public bool SelectAddon(string addonId)
        {
            if (!CanEdit || !HasAddon(addonId)) return false;
            data.addonId = addonId;
            return true;
        }

        /// <summary>Empties the dry cup, retaining the currently selected water temperature.</summary>
        public bool Reset()
        {
            if (!CanEdit) return false;
            data.baseId = null;
            data.addonId = "osmanthus";
            data.elapsedSeconds = 0f;
            return true;
        }

        public bool PourWater()
        {
            if (!CanPour) return false;
            data.stage = TeaPreparationStage.WaterAdded;
            return true;
        }

        public bool CloseLid()
        {
            if (data.stage != TeaPreparationStage.WaterAdded) return false;
            data.stage = TeaPreparationStage.Lidded;
            return true;
        }

        public bool BeginSteeping()
        {
            if (data.stage != TeaPreparationStage.Lidded) return false;
            data.stage = TeaPreparationStage.Steeping;
            return true;
        }

        /// <summary>The caller supplies active playback time; paused or hidden pages need not advance.</summary>
        public bool Advance(float seconds)
        {
            return AdvanceClock(data, seconds);
        }

        // The flow owns this validated state. A clock tick cannot alter ingredients, stage,
        // or grading; it does not need to reconstruct and validate the entire session.
        internal static bool AdvanceClock(TeaPreparationData state, float seconds)
        {
            if (state == null || state.version != 1 || state.stage != TeaPreparationStage.Steeping ||
                !Finite(seconds) || seconds < 0f) return false;
            state.elapsedSeconds = Math.Min(state.animationSeconds, state.elapsedSeconds + seconds);
            return true;
        }

        /// <summary>Player confirmation stops the short progress bar and determines game-world steeping time.</summary>
        public bool StopSteeping()
        {
            if (data.stage != TeaPreparationStage.Steeping) return false;
            data.steepSeconds = SteepTimeAt(Progress);
            data.stage = TeaPreparationStage.Ready;
            return true;
        }

        public bool TryServe(out TeaSelection selection)
        {
            selection = default;
            if (!CanServe) return false;
            selection = new TeaSelection(data.baseId, data.addonId, data.temperature, data.steepSeconds);
            data.stage = TeaPreparationStage.Served;
            return true;
        }

        public TeaPreparationData Capture() => data.Clone();

        public static TeaPreparationSession Restore(TeaCatalog catalog, TeaPreparationData saved)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (saved == null) throw new ArgumentNullException(nameof(saved));
            if (saved.version != 1 || !Enum.IsDefined(typeof(TeaPreparationStage), saved.stage))
                throw new ArgumentException("Unsupported tea preparation state.", nameof(saved));
            TeaPreparationSession session;
            try
            {
                session = new TeaPreparationSession(catalog, saved.animationSeconds, saved.temperature);
            }
            catch (ArgumentOutOfRangeException)
            {
                throw new ArgumentException("Invalid tea preparation parameters.", nameof(saved));
            }
            if ((saved.baseId != null && !session.HasBase(saved.baseId)) ||
                (saved.addonId != null && !session.HasAddon(saved.addonId)) ||
                !Finite(saved.elapsedSeconds) || saved.elapsedSeconds < 0f || saved.elapsedSeconds > saved.animationSeconds)
                throw new ArgumentException("Invalid saved tea preparation selection or time.", nameof(saved));
            if (saved.stage != TeaPreparationStage.Preparing &&
                (!session.HasBase(saved.baseId) || !session.HasAddon(saved.addonId)))
                throw new ArgumentException("Water cannot be added to an incomplete tea selection.", nameof(saved));
            var noAnimation = saved.stage == TeaPreparationStage.Preparing || saved.stage == TeaPreparationStage.WaterAdded ||
                saved.stage == TeaPreparationStage.Lidded;
            var finished = saved.stage == TeaPreparationStage.Ready || saved.stage == TeaPreparationStage.Served;
            if ((noAnimation && saved.elapsedSeconds != 0f) ||
                (finished && saved.steepSeconds != session.SteepTimeAt(saved.elapsedSeconds / saved.animationSeconds)) ||
                (!finished && saved.steepSeconds != 0))
                throw new ArgumentException("Saved tea preparation stage disagrees with animation progress.", nameof(saved));
            session.data = saved.Clone();
            return session;
        }

        private bool HasBase(string id) => !string.IsNullOrWhiteSpace(id) && catalog.Bases.Any(x => x.Id == id);
        private bool HasAddon(string id) => !string.IsNullOrWhiteSpace(id) && catalog.Addons.Any(x => x.Id == id);
        private bool ValidTemperature(int value) => value >= catalog.TemperaturePoints.Min(x => x.Value) &&
            value <= catalog.TemperaturePoints.Max(x => x.Value);
        private int SteepTimeAt(float progress)
        {
            var min = catalog.SteepPoints.Min(x => x.Value);
            var max = catalog.SteepPoints.Max(x => x.Value);
            return min + (int)Math.Round(progress * (max - min), MidpointRounding.AwayFromZero);
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}

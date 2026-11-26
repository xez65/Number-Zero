using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonTeahouse.Reconstruction
{
    public enum ReconstructionPhase
    {
        Bedroom,
        Phone,
        Bar,
        RecipeBook,
        Mixing,
        Dialogue,
        Delivery,
        Summary
    }

    public enum ReconstructionIngredient
    {
        Adelhyde,
        BronsonExtract,
        PowderedDelta,
        Flanergide,
        Karmotrine
    }

    [Serializable]
    public sealed class ReconstructionRecipe
    {
        public string id;
        public string displayName;
        public int price;
        public int adelhyde;
        public int bronsonExtract;
        public int powderedDelta;
        public int flanergide;
        public int karmotrine;
        public bool requiresIce;
        public bool requiresAging;
        public int mixSeconds = 5;

        public bool Matches(ReconstructionOrder order)
        {
            return order != null &&
                order.Amount(ReconstructionIngredient.Adelhyde) == adelhyde &&
                order.Amount(ReconstructionIngredient.BronsonExtract) == bronsonExtract &&
                order.Amount(ReconstructionIngredient.PowderedDelta) == powderedDelta &&
                order.Amount(ReconstructionIngredient.Flanergide) == flanergide &&
                order.Amount(ReconstructionIngredient.Karmotrine) == karmotrine &&
                order.ice == requiresIce && order.aged == requiresAging;
        }
    }

    public static class ReconstructionRecipeCatalog
    {
        /// <summary>One recipe read clearly from the supplied video at roughly 19:50.</summary>
        public static List<ReconstructionRecipe> CreateVideoReferenceRecipes()
        {
            return new List<ReconstructionRecipe>
            {
                new ReconstructionRecipe
                {
                    id = "fringe-weaver",
                    displayName = "Fringe Weaver",
                    price = 260,
                    adelhyde = 1,
                    karmotrine = 9,
                    requiresAging = true,
                    mixSeconds = 5
                }
            };
        }
    }

    [Serializable]
    public sealed class ReconstructionOrder
    {
        [SerializeField] private int[] amounts = new int[5];
        public bool ice;
        public bool aged;

        public int TotalUnits
        {
            get
            {
                var total = 0;
                for (var i = 0; i < amounts.Length; i++) total += amounts[i];
                return total;
            }
        }

        public void Reset()
        {
            for (var i = 0; i < amounts.Length; i++) amounts[i] = 0;
            ice = false;
            aged = false;
        }

        public void Add(ReconstructionIngredient ingredient, int units = 1)
        {
            var index = (int)ingredient;
            if (index < 0 || index >= amounts.Length) throw new ArgumentOutOfRangeException(nameof(ingredient));
            amounts[index] = Math.Max(0, amounts[index] + units);
        }

        public int Amount(ReconstructionIngredient ingredient)
        {
            var index = (int)ingredient;
            return index >= 0 && index < amounts.Length ? amounts[index] : 0;
        }
    }

    public sealed class ReconstructionBusinessFlow
    {
        private readonly List<ReconstructionRecipe> recipes;
        public ReconstructionPhase Phase { get; private set; }
        public ReconstructionOrder Order { get; } = new ReconstructionOrder();
        public ReconstructionRecipe ServedRecipe { get; private set; }
        public event Action<ReconstructionPhase> PhaseChanged;
        public event Action<ReconstructionRecipe> Served;

        public ReconstructionBusinessFlow(IEnumerable<ReconstructionRecipe> recipes)
        {
            this.recipes = recipes == null ? new List<ReconstructionRecipe>() : new List<ReconstructionRecipe>(recipes);
            Phase = ReconstructionPhase.Bedroom;
        }

        public bool TryEnter(ReconstructionPhase next)
        {
            if (!CanEnter(Phase, next)) return false;
            Phase = next;
            PhaseChanged?.Invoke(Phase);
            return true;
        }

        public bool AddIngredient(ReconstructionIngredient ingredient, int units = 1)
        {
            if (Phase != ReconstructionPhase.Mixing || units <= 0 || Order.TotalUnits >= 20) return false;
            var acceptedUnits = Math.Min(units, 20 - Order.TotalUnits);
            if (acceptedUnits <= 0) return false;
            Order.Add(ingredient, acceptedUnits);
            return true;
        }

        public bool SetIce(bool enabled)
        {
            if (Phase != ReconstructionPhase.Mixing) return false;
            Order.ice = enabled;
            return true;
        }

        public bool SetAging(bool enabled)
        {
            if (Phase != ReconstructionPhase.Mixing) return false;
            Order.aged = enabled;
            return true;
        }

        public bool CompleteMix()
        {
            if (Phase != ReconstructionPhase.Mixing || Order.TotalUnits <= 0) return false;
            ServedRecipe = null;
            for (var i = 0; i < recipes.Count; i++)
            {
                if (recipes[i] != null && recipes[i].Matches(Order))
                {
                    ServedRecipe = recipes[i];
                    break;
                }
            }
            if (!TryEnter(ReconstructionPhase.Delivery)) return false;
            Served?.Invoke(ServedRecipe);
            return true;
        }

        public void ResetOrder()
        {
            Order.Reset();
            ServedRecipe = null;
        }

        public static bool CanEnter(ReconstructionPhase from, ReconstructionPhase to)
        {
            if (from == to) return true;
            if (from == ReconstructionPhase.Bedroom && (to == ReconstructionPhase.Phone || to == ReconstructionPhase.Bar)) return true;
            if (from == ReconstructionPhase.Phone && to == ReconstructionPhase.Bedroom) return true;
            if (from == ReconstructionPhase.Bar && (to == ReconstructionPhase.RecipeBook || to == ReconstructionPhase.Mixing || to == ReconstructionPhase.Dialogue || to == ReconstructionPhase.Bedroom)) return true;
            if (from == ReconstructionPhase.RecipeBook && to == ReconstructionPhase.Bar) return true;
            if (from == ReconstructionPhase.Mixing && to == ReconstructionPhase.Delivery) return true;
            if (from == ReconstructionPhase.Delivery && (to == ReconstructionPhase.Dialogue || to == ReconstructionPhase.Summary)) return true;
            if (from == ReconstructionPhase.Dialogue && (to == ReconstructionPhase.Mixing || to == ReconstructionPhase.Summary || to == ReconstructionPhase.Bar)) return true;
            if (from == ReconstructionPhase.Summary && to == ReconstructionPhase.Bedroom) return true;
            return false;
        }
    }

    public sealed class ReconstructionBusinessController : MonoBehaviour
    {
        [SerializeField] private List<ReconstructionRecipe> recipes = new List<ReconstructionRecipe>();
        public ReconstructionBusinessFlow Flow { get; private set; }
        public event Action<ReconstructionPhase> PhaseChanged;
        public event Action<ReconstructionRecipe> Served;

        private void Awake()
        {
            if (recipes.Count == 0) recipes = ReconstructionRecipeCatalog.CreateVideoReferenceRecipes();
            Flow = new ReconstructionBusinessFlow(recipes);
            Flow.PhaseChanged += phase => PhaseChanged?.Invoke(phase);
            Flow.Served += recipe => Served?.Invoke(recipe);
        }

        public bool Enter(ReconstructionPhase phase) => Flow != null && Flow.TryEnter(phase);
        public bool Add(ReconstructionIngredient ingredient, int units = 1) => Flow != null && Flow.AddIngredient(ingredient, units);
        public bool SetIce(bool enabled) => Flow != null && Flow.SetIce(enabled);
        public bool SetAging(bool enabled) => Flow != null && Flow.SetAging(enabled);
        public bool Serve() => Flow != null && Flow.CompleteMix();
        public void ResetOrder() { if (Flow != null) Flow.ResetOrder(); }
    }
}

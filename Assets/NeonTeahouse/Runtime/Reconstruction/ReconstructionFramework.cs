using System;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTeahouse.Reconstruction
{
    public sealed class ReconstructionFramework : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private RectTransform layoutRoot;
        [SerializeField] private ReconstructionBusinessController business;
        [SerializeField] private ReconstructionMusicSystem music;
        [SerializeField] private ReconstructionLayoutSpec layout;
        public ReconstructionPhoneState Phone { get; } = new ReconstructionPhoneState();
        public ReconstructionLayoutSpec Layout => layout;
        public ReconstructionBusinessController Business => business;

        public event Action<ReconstructionPhase> PhaseChanged;

        private void Awake()
        {
            if (layout == null) layout = ReconstructionReferenceLayout.CreateVideoLayout();
            if (business == null) business = gameObject.AddComponent<ReconstructionBusinessController>();
            if (music == null) music = gameObject.AddComponent<ReconstructionMusicSystem>();
            business.PhaseChanged += HandlePhase;
        }

        public void ApplyReferenceLayout()
        {
            if (canvas != null) ReconstructionLayoutApplier.ApplyReferenceCanvas(canvas.GetComponent<CanvasScaler>(), layout.referenceWidth, layout.referenceHeight);
            if (layoutRoot == null) return;
            if (layout.regions == null) return;
            for (var i = 0; i < layout.regions.Count; i++)
            {
                var spec = layout.regions[i];
                if (spec == null) continue;
                ReconstructionLayoutApplier.EnsureRegion(layoutRoot, spec);
            }
        }

        public void OpenPhone() { Phone.Open(); business.Enter(ReconstructionPhase.Phone); }
        public void ClosePhone() { Phone.Close(); business.Enter(ReconstructionPhase.Bedroom); }
        public void EnterBar() { business.Enter(ReconstructionPhase.Bar); }
        public void OpenRecipeBook() { business.Enter(ReconstructionPhase.RecipeBook); }
        public void BeginMixing() { business.Enter(ReconstructionPhase.Mixing); }
        public bool AddIngredient(ReconstructionIngredient ingredient, int units = 1) { return business.Add(ingredient, units); }
        public bool ServeDrink() { return business.Serve(); }

        private void HandlePhase(ReconstructionPhase phase)
        {
            PhaseChanged?.Invoke(phase);
            if (phase == ReconstructionPhase.Bar && music != null) music.Play("bar");
            if (phase == ReconstructionPhase.Bedroom && music != null) music.Play("bedroom");
        }
    }
}

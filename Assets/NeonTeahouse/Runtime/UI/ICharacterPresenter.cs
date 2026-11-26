namespace NeonTeahouse.UI
{
    public enum CharacterGesture
    {
        Idle,
        Listen,
        Pressure,
        Resolve
    }

    public enum CharacterExpression
    {
        Neutral,
        Concerned,
        Relieved
    }

    public interface ICharacterPresenter
    {
        bool IsReady { get; }

        void Show();

        void Hide();

        void PlayIdle();

        void PlayGesture(CharacterGesture gesture);

        void SetExpression(CharacterExpression expression);

        void SetSpeaking(bool speaking);

        void StopAndReset();
    }
}
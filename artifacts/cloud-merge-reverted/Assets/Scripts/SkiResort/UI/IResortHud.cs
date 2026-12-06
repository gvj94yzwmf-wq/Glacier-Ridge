namespace AlpineResort.UI
{
    /// <summary>
    /// What the game needs from whichever HUD is active, so the uGUI panels and the IMGUI
    /// fallback can be swapped at runtime without touching the gameplay code.
    /// </summary>
    public interface IResortHud
    {
        bool PointerOverUi { get; }
        bool IsTyping { get; }
        bool SkiMode { get; set; }
        bool PhotoMode { get; set; }

        void ResetUi();
        void TogglePauseMenu();
        void ToggleHelp();
        void HandleEscape();
        void TogglePhotoMode();
    }
}

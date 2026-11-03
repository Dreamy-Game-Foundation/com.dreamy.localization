namespace Dreamy.Localization.UI
{
    /// <summary>Authoring setup and an explicit restore path shared by localization components.</summary>
    public interface ILocalizationBindingSetup : ILocalizationBinding
    {
        void Reset();
        void CaptureFallback();
        void ApplyFallback();
    }
}

namespace MediaPlayer.Core.Data
{
    public interface ISettingsRepository
    {
        string? Get(string key);
        string Get(string key, string defaultValue);
        void Set(string key, string value);
    }
}

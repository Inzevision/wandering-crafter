// Заглушки систем которые будут реализованы позже.
// Этот файл устраняет ошибки компиляции — все классы пустые.

using Cysharp.Threading.Tasks;

namespace WanderingCrafter.Systems
{
    public class UpgradeSystem
    {
        // TODO: реализовать
    }

    public class CompanionManager
    {
        // TODO: реализовать
    }

    public class HuntingSystem
    {
        // TODO: реализовать
    }
}

namespace WanderingCrafter.Services
{
    public class AudioService
    {
        public void PlayMusic(string trackId) { }
        public void PlaySFX(string sfxId) { }
        public void StopMusic() { }
    }
}

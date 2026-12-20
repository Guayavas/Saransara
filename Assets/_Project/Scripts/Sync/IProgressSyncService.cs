namespace HablaConmigo.Sync
{
    // Phase-2 contract for profiles and progress metrics only; family photos and audio never leave the device.
    public interface IProgressSyncService
    {
        bool IsEnabled { get; }
        void QueueProgressSync(string profileId, string progressJson);
    }

    public sealed class NoOpSyncService : IProgressSyncService
    {
        public bool IsEnabled => false;

        public void QueueProgressSync(string profileId, string progressJson)
        {
        }
    }
}

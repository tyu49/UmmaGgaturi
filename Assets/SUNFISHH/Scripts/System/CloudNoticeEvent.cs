namespace SUNFISHH.Scripts.System
{
    public class CloudNoticeEvent
    {
        public CloudNoticeEvent(int stage)
        {
            Stage = stage;
        }

        public int Stage { get; private set; }
    }
}

using TYU.Script.Virtual_OS.DownloadPanel;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;

namespace SUNFISHH.Scripts.Install
{
    [RequireComponent(typeof(VirusCheckerBox))]
    public class InstallOption : MonoBehaviour
    {
        [SerializeField] private VirusEnum virusType = VirusEnum.MEMEZ;
        [SerializeField] private float danger = 15f;

        private VirusCheckerBox _box;

        public VirusEnum VirusType => virusType;

        private void Awake() => _box = GetComponent<VirusCheckerBox>();
        
        public float GetDanger() => _box.IsVirusWhenActivate == _box.CurrentState ? danger : 0f;
    }
}

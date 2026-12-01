using TYU.Script.Virtual_OS.DownloadPanel;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;

namespace SUNFISHH.Scripts.Install
{
    [RequireComponent(typeof(VirusCheckerBox))]
    public class InstallOption : MonoBehaviour
    {
        [SerializeField] private bool isRisk;
        [SerializeField] private VirusEnum virusType = VirusEnum.MEMEZ;
        [SerializeField] private float danger = 15f;

        private VirusCheckerBox _box;

        public VirusEnum VirusType => virusType;

        private void Awake() => _box = GetComponent<VirusCheckerBox>();

        // 위험 항목은 체크 시, 일반 항목은 해제 시 +
        public float GetDanger() => isRisk == _box.CurrentState ? danger : 0f;
    }
}

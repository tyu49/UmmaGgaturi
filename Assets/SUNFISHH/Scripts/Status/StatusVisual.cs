using UnityEngine;

namespace SUNFISHH.Scripts.Status
{
    public class StatusVisual : MonoBehaviour
    {
        [SerializeField] private StatusType statusType = StatusType.Shield;
        [SerializeField] private GameObject visual;

        private StatusEffectModule _status;
        
        private void Start()
        {
            _status = GetComponentInParent<StatusEffectModule>();
            Refresh();
            if (_status == null) return;
            _status.OnApplied += HandleChanged;
            _status.OnRemoved += HandleChanged;
        }

        private void OnDestroy()
        {
            if (_status == null) return;
            _status.OnApplied -= HandleChanged;
            _status.OnRemoved -= HandleChanged;
        }

        private void OnEnable() => Refresh();

        private void HandleChanged(StatusType type)
        {
            if (type == statusType) Refresh();
        }

        private void Refresh()
        {
            if (visual != null) visual.SetActive(_status != null && _status.Has(statusType));
        }
    }
}

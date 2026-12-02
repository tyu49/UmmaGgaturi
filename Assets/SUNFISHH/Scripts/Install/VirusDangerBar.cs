using TMPro;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Install
{
    public class VirusDangerBar : MonoBehaviour
    {
        [SerializeField] private VirusEnum dangerSource = VirusEnum.MEMEZ;
        [SerializeField] private float maxDanger = 100f;
        [SerializeField] private Slider bar;
        [SerializeField] private Image fillImage;
        [SerializeField] private TextMeshProUGUI percentText;
        [SerializeField] private Gradient fillColor;
        [SerializeField] private float fillSpeed = 2f;

        private float _shown;
        private VirusManager _manager;

        private void Start()
        {
            _manager = FindAnyObjectByType<VirusManager>();
            Refresh();
        }

        private void Update()
        {
            float target = _manager == null || maxDanger <= 0f
                ? 0f
                : Mathf.Clamp01(_manager.GetVirusDanger(dangerSource) / maxDanger);

            _shown = Mathf.MoveTowards(_shown, target, fillSpeed * Time.unscaledDeltaTime);
            Refresh();
        }

        private void Refresh()
        {
            if (bar != null) bar.value = _shown;
            if (fillImage != null && fillColor != null) fillImage.color = fillColor.Evaluate(_shown);
            if (percentText != null) percentText.SetText($"{Mathf.RoundToInt(_shown * 100f)}%");
        }
    }
}

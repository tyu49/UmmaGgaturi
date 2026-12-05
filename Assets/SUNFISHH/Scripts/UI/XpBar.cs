using SUNFISHH.Scripts.Upgrade;
using TMPro;
using UnityEngine;

namespace SUNFISHH.Scripts.UI
{
    public class XpBar : StatusBar
    {
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private string levelFormat = "정의 v1.{0}";

        private PlayerLevel _level;
        private int _shownLevel = -1;

        protected override float Ratio =>
            _level == null || _level.NeedXp <= 0 ? 0f : Mathf.Clamp01((float)_level.CurXp / _level.NeedXp);

        protected override void Start()
        {
            _level = FindAnyObjectByType<PlayerLevel>();
            base.Start();
        }

        protected override void Update()
        {
            if (_level != null && _level.Level != _shownLevel)
            {
                _shownLevel = _level.Level;
                if (levelText != null) levelText.SetText(string.Format(levelFormat, _shownLevel));
                Snap(); 
            }
            base.Update();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.DownloadPanel
{
    public class CheckerBoxGroup : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Image checkImage;
        
        private bool _currentState; //true = 활성화, false = 비활성화
        private List<VirusCheckerBox> _checkersInGroup;

        public event Action OnClicked;
        
        private void Awake()
        {
            var boxes= GetComponentsInChildren<VirusCheckerBox>();
            _checkersInGroup = new();
            _checkersInGroup = boxes.ToList();
            foreach (var checker in _checkersInGroup)
                checker.OnClicked += CheckState;
            CheckState();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            bool enable = !_currentState;
            foreach (var checker in _checkersInGroup)
                checker.ChangeState(enable);
            CheckState();
        }

        private void CheckState()
        {
            _currentState = _checkersInGroup.Count > 0 &&
                _checkersInGroup.All(checker => checker.IsEssential || checker.CurrentState);
            if (checkImage != null)
                checkImage.enabled = _currentState;
        }

        private void OnDestroy()
        {
            foreach (var checker in _checkersInGroup)
                checker.OnClicked -= CheckState;
        }
    }
}

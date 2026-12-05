using System;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.DownloadPanel
{
    public class VirusCheckerBox : MonoBehaviour, IPointerClickHandler
    {
        [field:SerializeField] public bool IsVirusWhenActivate { get; private set; }
        [field:SerializeField] public bool IsEssential { get;private set; }
        [SerializeField] private Image checkImage;
        [SerializeField] private VirusEnum virusType;
        [SerializeField] private DownloadLoaderData downloadData;
        
        public bool CurrentState { get; private set; } //true = 활성화, false = 비활성화
        public event Action OnClicked;

        private void Start()
        {
            ChangeState(CurrentState);
        }

        public VirusEnum GetVirusState()
        {
            if (!IsEssential && IsVirusWhenActivate == CurrentState)
                return virusType;
            return VirusEnum.None;
        }
        public bool EssentialCheck() => !IsEssential || CurrentState;
        public void OnPointerClick(PointerEventData eventData)
        {
            ChangeState(!CurrentState);
            OnClicked?.Invoke();
        }

        public void ChangeState(bool stateValue)
        {
            if(IsEssential) stateValue = true;
            CurrentState = stateValue;
            checkImage.enabled = CurrentState;
        }

        public bool GetDownloadLoaderData(out DownloadLoaderData data)
        {
            data = downloadData;
            return data != null && data.IsUsing;
        }
        
        
    }
}

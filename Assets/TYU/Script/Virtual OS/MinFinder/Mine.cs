using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.MinFinder
{
    public class Mine : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private TextMeshProUGUI text;
        [SerializeField] private Image flag;
        [SerializeField] private Image bomb;
        private bool _isFlagSet = false;
        private bool _isClicked = false;
        private bool _boomed = false;
        public bool IsBomb { get; private set; }
        public void OnPointerClick(PointerEventData eventData)
        {
            Debug.Log("OnPointerClick");
            switch (eventData.button)
            {
                case PointerEventData.InputButton.Left :
                    ClickAction();
                    break;
                case PointerEventData.InputButton.Right:
                    ChangeFlag();
                    break;
            }
        }

        public void Initialize(bool isBoom)
        {
            EventBus<Boom>.Unsubscribe(Boom);
            IsBomb =  isBoom;
            _isFlagSet = false;
            _isClicked = false;
            flag.gameObject.SetActive(_isFlagSet);
            bomb.gameObject.SetActive(false);
            EventBus<Boom>.Subscribe(Boom);
        }

        private void ChangeFlag()
        {
            if (_isClicked) return;
            _isFlagSet = !_isFlagSet;
            flag.gameObject.SetActive(_isFlagSet);
        }

        private void ClickAction()
        {
            if (_isClicked) return;
            if (_isFlagSet) return;
            if (_boomed) return;
            _isClicked = true;
            if(IsBomb)
            {
                EventBus<Boom>.Publish(new Boom());
                bomb.gameObject.SetActive(true);
                return;
            }
            var list = Physics2D.OverlapCircleAll(transform.position, 0.5f);
            int cnt = 0;
            foreach (var data in list)
            {
                if (!data.TryGetComponent(out Mine mine)) continue;
                if (mine.IsBomb)
                {
                    cnt++;
                }
            }
            text.text = cnt.ToString();
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
        }

        private void Boom(Boom eventData)
        {
            _boomed = true;
            if(IsBomb)
                bomb.gameObject.SetActive(true);
            EventBus<Boom>.Unsubscribe(Boom);
        }
        
    }

    public class Boom
    {
        
    }
}
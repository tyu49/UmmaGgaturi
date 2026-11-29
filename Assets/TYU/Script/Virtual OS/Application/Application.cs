using System;
using SUNFISHH.Scripts;
using TMPro;
using TYU.Script.Virtual_OS.TaskBar;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Application
{
    public class Application : MonoBehaviour, IPointerUpHandler, IPointerMoveHandler, IPointerClickHandler, IPointerDownHandler
    {
        public ApplicationSO myData { get; private set; }
        public RectTransform trm { get; private set; }
        [SerializeField] private Image img;
        [SerializeField] private Image backGround;
        [SerializeField] private TextMeshProUGUI text;
        [SerializeField] private Color selectColor;
        [SerializeField] private Color clickColor;
        
        private AppPoint _curPoint;
        private ApplicationManager _manager;
        private float _clickDelay = 0.6f;
        private float _lastClickTime = 0f;
        private bool _isClicked;
        private ApplicationMover _mover;
        private bool _isDown;
        private bool _openedOnce;
        

        private AbstractWindow _myWindow;
        //대충 여기다가 나중에 추상화 클래스로 창을 프로퍼티로 넣으셈
        //trigger event 써서 Up Down으로 누르고 때고 판단 하면 와! 개쌀먹 ㄴㅇㅅ
        //더블 클릭도 걍 ㅣㅅ간 재서 trigger로 클릭 두번 판단해서 시간 안에 했음녀 창 호출하도록 해야지ㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎ
        // 개쌀먹이다ㅏㅏㅏㅏㅏㅏㅏ
        public void Initialize(ApplicationSO data, AppPoint point, ApplicationManager manager)
        {
            trm = transform as RectTransform;
            _manager = manager;
            _mover = _manager.appMover;
            myData = data;
            img.sprite = data.Icon;
            text.SetText(data.Name);
            gameObject.name = data.Name;
            point.Put(this);
            _curPoint = point;
            IndividualEventBus<ApplicationSO>.Subscribe(myData, ClickEvent);
            EventBus<ClickServerEvent>.Subscribe(ClickServer);
            EventSystem.current.pixelDragThreshold = 2;
            if (myData.LockInTaskBar)
                LockInTaskBar();
        }

        private void LockInTaskBar()
        {
            var window = Instantiate(myData.Window, _manager.WindowCanvas.transform);
            _myWindow = window;
            var tb = _manager.MakeTbApp(myData, _myWindow);
            _myWindow.Init(tb);
            _myWindow.gameObject.SetActive(false);
            _openedOnce = true;
        }

        public void MouseEnter() => backGround.color = selectColor;
        public void MouseExit() => backGround.color = _isClicked ? clickColor : new Color(1, 1, 1, 0);
        
        public void ClickAction()
        {
            if (myData == null) return;
            if(_lastClickTime + _clickDelay > Time.time)
            {
                ClickEvent();
            }
            
            //이때 _myWindow에서 창 호출하는거 하면 됌
            _lastClickTime = Time.time;
        }

        private void ClickEvent()
        {
            if (!_openedOnce)
            {
                var window = Instantiate(myData.Window, _manager.WindowCanvas.transform);
                _myWindow = window;
                var tb = _manager.MakeTbApp(myData, _myWindow);
                _myWindow.Init(tb);
                _openedOnce = true;
            }

            if (!_manager.CheckTbApp(myData))
            {
                var tb = _manager.MakeTbApp(myData, _myWindow);
                _myWindow.Commit(tb);
            }

            _myWindow.OpenWindow();
        }

        private void ClickServer(ClickServerEvent data)
        {
            _isClicked = data.Data == myData;
            if (!_isClicked)
                backGround.color = new Color(1, 1, 1, 0);
        }

        public void TryChangePos(AppPoint point)
        {
            if (!point.Put(this)) return;
            _curPoint.RemoveMyApp();
            _curPoint = point;
        }

        private void OnDestroy()
        {
            if (_manager == null) return;
            EventBus<ClickServerEvent>.Unsubscribe(ClickServer);
            IndividualEventBus<ApplicationSO>.UnSubscribe(myData, ClickEvent);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (myData == null) return;
            if (eventData.button == PointerEventData.InputButton.Left && _isDown)
            {
                _mover.TryMove();
                _isDown = false;
            }
                
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (myData == null) return;
            if (eventData.button == PointerEventData.InputButton.Left && eventData.dragging && _isDown)
                _mover.StartMove(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (myData == null) return;
            ClickAction();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
                
            if (eventData.button != PointerEventData.InputButton.Left) return;
            EventBus<ClickServerEvent>.Publish(new ClickServerEvent(myData));
            _isDown = true;
        }
    }

    public class ClickServerEvent
    {
        public ClickServerEvent(ApplicationSO data = null)
        {
            Data = data;
        }

        public ApplicationSO Data { get; private set; } = null;
    }
}
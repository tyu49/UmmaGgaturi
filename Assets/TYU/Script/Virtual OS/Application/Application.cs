using System;
using PrimeTween;
using SUNFISHH.Scripts;
using TMPro;
using TYU.Script.Module;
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
        

        private AbstractWindow _myWindow;
        //대충 여기다가 나중에 추상화 클래스로 창을 프로퍼티로 넣으셈
        //trigger event 써서 Up Down으로 누르고 때고 판단 하면 와! 개쌀먹 ㄴㅇㅅ
        //더블 클릭도 걍 ㅣㅅ간 재서 trigger로 클릭 두번 판단해서 시간 안에 했음녀 창 호출하도록 해야지ㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎㅎ
        // 개쌀먹이다ㅏㅏㅏㅏㅏㅏㅏ
        public virtual void Initialize(ApplicationSO data, AppPoint point, ApplicationManager manager)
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
            IndividualEventBus<ApplicationSO>.Subscribe(myData, Open);
            EventBus<ClickServerEvent>.Subscribe(ClickServer);
            EventSystem.current.pixelDragThreshold = 2;
            var window = Instantiate(myData.Window, _manager.WindowCanvas.transform);
            _myWindow = window;
            if (_myWindow.GetComponent<WindowCursorConfinement>() == null)
                _myWindow.gameObject.AddComponent<WindowCursorConfinement>();
            _myWindow.Init();
            _myWindow.gameObject.SetActive(false);
            if (myData.LockInTaskBar)
                LockInTaskBar();
        }

        private void LockInTaskBar()
        {
            
            var tb = _manager.MakeTbApp(myData, _myWindow);
            _myWindow.Commit(tb);
            _myWindow.gameObject.SetActive(false);
        }

        public void MouseEnter() => backGround.color = selectColor;
        public void MouseExit() => backGround.color = _isClicked ? clickColor : new Color(1, 1, 1, 0);
        
        public void ClickAction()
        {
            if (myData == null) return;
            if(_lastClickTime + _clickDelay > Time.time)
            {
                Open();
            }
            
            //이때 _myWindow에서 창 호출하는거 하면 됌
            _lastClickTime = Time.time;
        }

        public void Open()
        {
            if (!_manager.CanOpenWindow(_myWindow)) return;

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

        /// <summary>
        /// 런타임에 설치된 앱의 바탕화면 아이콘·포인트 점유·창·작업표시줄 등록을 완전히 제거합니다.
        /// </summary>
        internal void Uninstall()
        {
            if (_curPoint != null)
            {
                if (_curPoint.curApp == this)
                    _curPoint.RemoveMyApp();
                _curPoint = null;
            }

            if (_myWindow != null)
            {
                Tween.StopAll(_myWindow.transform);
                if (_myWindow.IsOpen)
                    _myWindow.CloseWindow();
                Tween.StopAll(_myWindow.transform);
                _myWindow.gameObject.SetActive(false);
                Destroy(_myWindow.gameObject);
                _myWindow = null;
            }

            if (_manager != null && myData != null)
                _manager.RemoveTbApp(myData);

            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        protected virtual void OnDestroy()
        {
            if (_manager == null) return;
            EventBus<ClickServerEvent>.Unsubscribe(ClickServer);
            IndividualEventBus<ApplicationSO>.UnSubscribe(myData, Open);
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

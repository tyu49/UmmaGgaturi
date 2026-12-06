using PrimeTween;
using SUNFISHH.Scripts;
using TYU.Script.Virtual_OS.Application;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.TaskBar
{
    public class TaskBarApplication : MonoBehaviour, IPointerUpHandler, IPointerMoveHandler, IPointerClickHandler, IPointerDownHandler
    {
        [SerializeField] private Image icon;
        [SerializeField] private Image backGround;
        [SerializeField] private TweenSettings<float> setting;
        private TaskBarManager _manager;
        private TaskBarAppMover _mover;
        private RectTransform _rtTrm;
        private Camera _mainCam;
        private Vector3 _beforePos;
        private AbstractWindow _myWindow;
        private WindowLayerReplace _windowReplace;
        public ApplicationSO _myData { get; private set; }
        internal AbstractWindow Window => _myWindow;

        public void Initialize(ApplicationSO data, TaskBarManager manager, Vector2 pos, AbstractWindow window)
        {
            EventSystem.current.pixelDragThreshold = 1;
            _myData = data;
            _manager = manager;
            _rtTrm = transform as RectTransform;
            _mainCam = Camera.main;
            _mover = _manager.AppMover;
            icon.sprite = data.Icon;
            _rtTrm.anchoredPosition = pos;
            _myWindow = window;
            _windowReplace = _myWindow.GetComponent<WindowLayerReplace>();
        }

        public void MoveTo(float xPos)
        {
            setting.startFromCurrent = true;
            setting.endValue = xPos;
            Tween.UIAnchoredPositionX(_rtTrm, setting);
        }

        public void RemoveApp()
        {
            if (_myData.LockInTaskBar) return;
            _manager.RemoveApp(_myData);
        }

        public Vector2 GetPos(Canvas cvs)
        {
            Vector2 scPos = _mainCam.WorldToScreenPoint(transform.position);
            var cvsRt = cvs.transform as RectTransform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(cvsRt, scPos,
                cvs.renderMode == RenderMode.ScreenSpaceCamera ? cvs.worldCamera : null, out var point);
            return point;
        }

        public void ClickApp()
        {
            _myWindow.OpenWindow();
            _windowReplace.Replace();
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _mover.StopMove();
            }
        }
        public void OnPointerMove(PointerEventData eventData)
        {
            if(eventData.dragging)
                _mover.StartMove(this, _beforePos);
        }
        public void OnPointerClick(PointerEventData eventData) => ClickApp();
        public void OnPointerDown(PointerEventData eventData)
        {
            if(eventData.button == PointerEventData.InputButton.Left)
                _beforePos = transform.position;
        }
    }
}

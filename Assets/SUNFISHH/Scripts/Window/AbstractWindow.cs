using System;
using System.Collections.Generic;
using PrimeTween;
using TMPro;
using TYU.Script.Module;
using TYU.Script.Virtual_OS.TaskBar;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SUNFISHH.Scripts
{
    public abstract class AbstractWindow : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("Window Settings")] 
        private Canvas _canvas;
        private TaskBarApplication _taskBarApplication;
        protected bool _isOpen;
        private bool _isMin;
        
        public bool IsOpen => _isOpen;
        public bool IsMax => _isMaxClick;
        
        private static AbstractWindow _maxWindow;
        private static bool HasMaxWindow => _maxWindow != null && _maxWindow.gameObject.activeInHierarchy;
        public static bool IsBlockedBy(AbstractWindow self) => HasMaxWindow && _maxWindow != self;
        public static BoxCollider2D MaxRange => HasMaxWindow ? _maxWindow._range : null;

        private BoxCollider2D _range;
        private Vector2 _rangeSize;
        private Vector2 _rangeOffset;
        // protected RectTransform WindowRect => _rectTransform;
        
        [Header("Drag Settings")]
        // [SerializeField] private Vector2 dragSize;
        [SerializeField] private RectTransform dragRange;
        private UIDragMovementModule _dragMovementModule;
        private readonly List<MonoBehaviour> _disabledChildDragHandlers = new();
        
        [Header("Max Settings")]
        private RectTransform _rectTransform;
        private Image _image;
        private bool _isMaxClick;
        
        private Vector2 _srtSize;
        private Vector2 _curTransform;
        private Vector2 _curRectSize;
        private Vector2 _minPos;
        
        protected virtual bool CanDrag => true;
        
        #region primeTween
        [SerializeField] private float duration = 0.05f;
        
        // 최소화
         private TweenSettings<Vector2> minWin;
         private TweenSettings<Vector2> rtnWin;
        
        // 전체화면
        private TweenSettings<Vector2> openMax;
        private TweenSettings<Vector2> openMin;
        private TweenSettings<Vector2> openPos;
        private TweenSettings<Vector2> openDelta;
        
        private TweenSettings<Vector2> closeMax;
        private TweenSettings<Vector2> closeMin;
        private TweenSettings<Vector2> closePos;
        private TweenSettings<Vector2> closeDelta;

        // 닫기
        private TweenSettings<Vector2> openWin;
        private TweenSettings<Vector2> closeWin;
        [SerializeField] private TweenSettings<float> openWinAlpha;
        [SerializeField] private TweenSettings<float> closeWinAlpha;
        
        #endregion
    
        public event Action OnStateChanged;

        public virtual void OnWindowUpdate() { }
        public virtual void OnOpen() { }

        public virtual void OnClose()
        {
            if(_taskBarApplication == null) return;
            _taskBarApplication.RemoveApp();
        }
        

        private Camera _cam;
        

        public void Init()
        {
            Setting();
        }
        

        public void Commit(TaskBarApplication taskBar)
        {
            _taskBarApplication = taskBar;
        }

        protected virtual void Setting()
        {
            
        }

        public void OpenCheck(bool value)
        {
            _isOpen = value;
        }
        
        protected virtual void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _image = GetComponent<Image>();
            _canvas = GetComponentInParent<Canvas>();

            _dragMovementModule = new UIDragMovementModule(_rectTransform, _canvas);
            
            _srtSize = _rectTransform.sizeDelta;
            
            _cam =  Camera.main;

            foreach (var col in GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (col.gameObject.layer != LayerMask.NameToLayer("Range")) continue;
                _range = col;
                _rangeSize = col.size;
                _rangeOffset = col.offset;
                break;
            }
        }

        private void Update()
        {
            /*if (CanDrag)
            {
                if (Mouse.current.leftButton.wasPressedThisFrame)
                    CheckCanDrag(true);

                if (Mouse.current.leftButton.wasReleasedThisFrame)
                    CheckCanDrag(false);

                _dragMovementModule.UseModule();
            }*/
            
            if (_maxWindow == this)
            {
                KeepFront();
                ExpandRange();
            }
            OnWindowUpdate();
        }

        public void BringToFront() => transform.SetAsLastSibling();
        
        private void ExpandRange()
        {
            if (_range == null || _range.size == _rectTransform.rect.size) return;
            _range.size = _rectTransform.rect.size;
            _range.offset = _rectTransform.rect.center;
        }

        private void ResetRange()
        {
            if (_range == null) return;
            _range.size = _rangeSize;
            _range.offset = _rangeOffset;
        }
        
        private void KeepFront()
        {
            Transform parent = transform.parent;
            if (parent == null) return;

            for (int i = transform.GetSiblingIndex() + 1; i < parent.childCount; ++i)
            {
                if (!parent.GetChild(i).TryGetComponent<AbstractWindow>(out _)) continue;
                transform.SetAsLastSibling();
                return;
            }
        }

        private void CheckCanDrag(bool isClick)
        {
            if (!isClick || !CanDrag || _isMaxClick)
            {
                _dragMovementModule?.StopMove();
                return;
            }

            if (dragRange == null || _canvas == null)
                return;

            var cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            if (RectTransformUtility.RectangleContainsScreenPoint(dragRange, Mouse.current.position.ReadValue(), cam))
            {
                _dragMovementModule?.StartMove();
            }
        }

        private bool CheckConflictWindow()
        {
            if (_cam == null) return false;
            
            int index = _rectTransform.GetSiblingIndex();
            return true;
        }

        #region 최소화
        
        // 작업표시줄 쪽으로 작아지는 애니메이션 만들기 (살려줘)
        // 주의 : _curRectSize만큼 커지기
        public virtual void MinWindow()
        {
            if(_taskBarApplication == null) return;
            var pos = _taskBarApplication.GetPos(_canvas);

            _isOpen = false;
            gameObject.SetActive(false);
            OnStateChanged?.Invoke();
        }

        public virtual void RtnWindow()
        {
            if (IsBlockedBy(this)) return;
            _isOpen = true;
            gameObject.SetActive(true);
            OnStateChanged?.Invoke();
        }

        #endregion
        
        #region 전체화면

        public virtual void MaxWindow()
        {
            _isMaxClick = !_isMaxClick;
            if (_isMaxClick) _maxWindow = this;
            else if (_maxWindow == this) _maxWindow = null;
            
            if (_isMaxClick)
            {
                _dragMovementModule?.StopMove();
                DisableChildDragHandlers();
                if (dragRange != null) dragRange.gameObject.SetActive(false);
                _curRectSize = _rectTransform.sizeDelta;
                _curTransform = _rectTransform.anchoredPosition;

                openMax.settings.duration = openMin.settings.duration = openPos.settings.duration = openDelta.settings.duration = duration;
                
                openMax.startValue = _rectTransform.anchorMax;
                openMin.startValue = _rectTransform.anchorMin;
                openPos.startValue = _curTransform;
                openDelta.startValue = _curRectSize;
                
                openMax.endValue = new Vector2(1f, 1f);
                openMin.endValue = new Vector2(0f, 0f);
                openDelta.endValue = Vector2.zero;
                
                Tween.UIAnchorMax(_rectTransform, openMax);
                Tween.UIAnchorMin(_rectTransform, openMin);
                Tween.UIAnchoredPosition(_rectTransform, openPos);
                Tween.UISizeDelta(_rectTransform, openDelta).OnComplete(() => OnStateChanged?.Invoke());;
            }
            else
            {
                ResetRange();
                closeMax.settings.duration = closeMin.settings.duration = closePos.settings.duration = closeDelta.settings.duration = duration;
                
                closeMax.startValue = _rectTransform.anchorMax;
                closeMin.startValue = _rectTransform.anchorMin;
                closePos.startValue = _curTransform;
                closeDelta.startValue = _curRectSize;
                
                closeMin.endValue = closeMax.endValue = new Vector2(0.5f, 0.5f);
                closePos.endValue = _curTransform;
                closeDelta.endValue = _curRectSize;
                
                Tween.UIAnchorMax(_rectTransform, closeMax);
                Tween.UIAnchorMin(_rectTransform, closeMin);
                Tween.UIAnchoredPosition(_rectTransform, closePos);
                Tween.UISizeDelta(_rectTransform, closeDelta).OnComplete(() => OnStateChanged?.Invoke());;
                
                if (dragRange != null) dragRange.gameObject.SetActive(true);
                RestoreChildDragHandlers();
            }
                
        }

        #endregion
        
        #region 창 열고 닫기

        public virtual void OpenWindow()
        {
            if (IsBlockedBy(this)) return;
            if (_isOpen)
            {
                // transform.SetAsLastSibling();
                return;
            }
            
            _isOpen = true;
            gameObject.SetActive(true);
            if (_isMaxClick)
            {
                _maxWindow = this;
                OnStateChanged?.Invoke();
                OnOpen();
                return;
            }

            _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            
            openWin.settings.duration = openWinAlpha.settings.duration = duration;
            openWin.startValue = new Vector2(_srtSize.x /2, _srtSize.y /2);
            openWin.endValue = _srtSize;

            // 알파값 조정하는거 만들기
            openWinAlpha.startValue = _image.color.a;
            openWinAlpha.endValue = 0f;
            
            Tween.UISizeDelta(_rectTransform, openWin).OnComplete(() => OnStateChanged?.Invoke());
            OnOpen();
        }
        
        public virtual void CloseWindow()
        {
            if (!_isOpen) return;
            
            _isOpen = false;
            if (_maxWindow == this)
            {
                _maxWindow = null;
                _isMaxClick = false;
                ResetRange();
                if (dragRange != null) dragRange.gameObject.SetActive(true);
                RestoreChildDragHandlers();
            }
            Vector2 curSize = _rectTransform.sizeDelta;
            
            closeWin.settings.duration = duration;
            closeWin.startValue = curSize;
            closeWin.endValue = new Vector2(curSize.x /2, curSize.y /2);

            Tween.UISizeDelta(_rectTransform, closeWin).OnComplete(() =>
            {
                gameObject.SetActive(false);
                OnStateChanged?.Invoke();
            });
            
            _rectTransform.position = Vector2.zero;
            OnClose();
        }

        #endregion


        /*private void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(dragTrs.position, dragSize);
        }*/
        
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_isMaxClick)
            {
                _dragMovementModule?.StopMove();
                return;
            }

            CheckCanDrag(true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (CanDrag && !_isMaxClick)
                _dragMovementModule?.UseModule();
            else
                _dragMovementModule?.StopMove();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            CheckCanDrag(false);
        }

        private void DisableChildDragHandlers()
        {
            RestoreChildDragHandlers();
            foreach (var mb in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb == this || !mb.enabled) continue;
                if (mb is IBeginDragHandler || mb is IDragHandler)
                {
                    // ScrollRect 등 내부 스크롤 뷰는 유지하고 창 이동 전용 드래그 핸들러(예: RetroMailTitleDrag)만 비활성화합니다.
                    if (mb is ScrollRect || mb is Slider || mb is Scrollbar) continue;
                    mb.enabled = false;
                    _disabledChildDragHandlers.Add(mb);
                }
            }
        }

        private void RestoreChildDragHandlers()
        {
            for (int i = 0; i < _disabledChildDragHandlers.Count; i++)
            {
                var mb = _disabledChildDragHandlers[i];
                if (mb != null)
                    mb.enabled = true;
            }
            _disabledChildDragHandlers.Clear();
        }
    }
}

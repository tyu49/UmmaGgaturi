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
        [SerializeField] private GameObject revealedBackground;

        private MineFinder _board;
        private int _index;
        private bool _boomed;

        public bool IsBomb { get; private set; }
        internal bool IsFlagged { get; private set; }
        internal bool IsRevealed { get; private set; }

        internal void BindToBoard(MineFinder board, int index)
        {
            _board = board;
            _index = index;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_board != null)
            {
                if (eventData.button == PointerEventData.InputButton.Left)
                    _board.Reveal(_index);
                else if (eventData.button == PointerEventData.InputButton.Right)
                    _board.ToggleFlag(_index);
                return;
            }

            if (eventData.button == PointerEventData.InputButton.Left)
                ClickLegacyCell();
            else if (eventData.button == PointerEventData.InputButton.Right && !IsRevealed)
                SetFlag(!IsFlagged);
        }

        public void Initialize(bool isBomb)
        {
            EventBus<Boom>.Unsubscribe(Boom);
            IsBomb = isBomb;
            IsRevealed = false;
            _boomed = false;
            SetFlag(false);
            bomb.gameObject.SetActive(false);
            if (_board != null)
            {
                revealedBackground.SetActive(false);
                text.gameObject.SetActive(false);
                return;
            }

            EventBus<Boom>.Subscribe(Boom);
        }

        internal void SetFlag(bool value)
        {
            IsFlagged = value;
            flag.gameObject.SetActive(value);
        }

        internal void Reveal(int adjacentMines)
        {
            IsRevealed = true;
            revealedBackground.SetActive(true);
            flag.gameObject.SetActive(false);
            bomb.gameObject.SetActive(IsBomb);
            bool hasNumber = !IsBomb && adjacentMines > 0;
            text.gameObject.SetActive(hasNumber);
            if (hasNumber)
                text.SetText("{0}", adjacentMines);
        }

        private void ClickLegacyCell()
        {
            if (IsRevealed || IsFlagged || _boomed)
                return;

            IsRevealed = true;
            if (IsBomb)
            {
                EventBus<Boom>.Publish(new Boom());
                bomb.gameObject.SetActive(true);
                return;
            }

            int nearby = 0;
            foreach (var hit in Physics2D.OverlapCircleAll(transform.position, 0.5f))
                if (hit.TryGetComponent(out Mine mine) && mine.IsBomb)
                    nearby++;

            text.text = nearby.ToString();
        }

        private void OnDrawGizmos()
        {
            if (_board != null)
                return;

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
        }

        private void OnDestroy() => EventBus<Boom>.Unsubscribe(Boom);

        private void Boom(Boom eventData)
        {
            _boomed = true;
            if (IsBomb)
                bomb.gameObject.SetActive(true);
            EventBus<Boom>.Unsubscribe(Boom);
        }
    }

    public class Boom
    {
    }
}

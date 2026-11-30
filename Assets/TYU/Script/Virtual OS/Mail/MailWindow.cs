using SUNFISHH.Scripts;
using TYU.Script.Virtual_OS.DownloadPanel;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Mail
{
    public sealed class MailWindow : AbstractWindow
    {
        [SerializeField] private RectTransform content;
        [SerializeField] private DownloadLoader downloadLoader;
        [SerializeField] private MailPage inbox;
        [SerializeField] private MailPage sent;
        [SerializeField] private MailPage favorites;
        [SerializeField] private GameObject folderMenu;
        [SerializeField] private Text folderTitle;
        [SerializeField] private MailMessageView message;
        [SerializeField] private GameObject favoriteRow;
        [SerializeField] private GameObject emptyFavorites;

        private Font _font;
        private MailPage _current;

        protected override bool CanDrag => downloadLoader == null || !downloadLoader.IsShowing;

        protected override void Awake()
        {
            base.Awake();
            FitContent();
            _font = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "Noto Sans CJK KR", "Apple SD Gothic Neo", "Arial" }, 24);
            if (_font != null)
                foreach (var label in GetComponentsInChildren<Text>(true))
                    label.font = _font;
        }

        private void OnEnable()
        {
            inbox.OnPageClicked += SelectFolder;
            sent.OnPageClicked += SelectFolder;
            favorites.OnPageClicked += SelectFolder;
            message.StarChanged += UpdateFolder;
            SelectFolder(_current != null ? _current : inbox);
        }

        private void OnDisable()
        {
            inbox.OnPageClicked -= SelectFolder;
            sent.OnPageClicked -= SelectFolder;
            favorites.OnPageClicked -= SelectFolder;
            message.StarChanged -= UpdateFolder;
        }

        private void OnDestroy()
        {
            if (_font != null)
                Destroy(_font);
        }

        private void OnRectTransformDimensionsChange() => FitContent();

        private void FitContent()
        {
            if (content == null || !(content.parent is RectTransform area))
                return;

            Vector2 size = content.sizeDelta;
            if (size.x <= 0f || size.y <= 0f)
                return;

            float scale = Mathf.Min(area.rect.width / size.x, area.rect.height / size.y);
            content.localScale = Vector3.one * Mathf.Max(scale, 0f);
        }

        public void ToggleFolders() => folderMenu.SetActive(!folderMenu.activeSelf);

        public void OpenMessage()
        {
            message.MarkRead();
            UpdateFolder();
        }

        private void SelectFolder(MailPage page)
        {
            _current = page;
            folderTitle.text = page == inbox ? "받은편지함" : page == sent ? "보낸편지함" : "즐겨찾기";
            UpdateFolder();
        }

        private void UpdateFolder()
        {
            var hasFavorite = message.IsStarred;
            favoriteRow.SetActive(hasFavorite);
            emptyFavorites.SetActive(!hasFavorite);
            message.gameObject.SetActive(_current == inbox || (_current == favorites && hasFavorite));
        }
    }
}

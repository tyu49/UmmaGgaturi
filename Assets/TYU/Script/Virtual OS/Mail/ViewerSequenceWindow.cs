    using PrimeTween;
using SUNFISHH.Scripts;
using TYU.Script.Virtual_OS.DownloadPanel;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Mail
{
    [RequireComponent(typeof(RectTransform), typeof(Image))]
    public sealed class ViewerSequenceWindow : AbstractErrorChecker
    {
        public override void OnOpen()
        {
            ((RectTransform)transform).anchoredPosition = Vector2.zero;
        }

        public override void StartDownload()
        {
            GetDataFromCheckers();
            foreach (var virus in _viruses)
            {
                EventBus<ChangeVirusDanger>.Publish(new ChangeVirusDanger(virus, 15));
            }
        }
    }
}

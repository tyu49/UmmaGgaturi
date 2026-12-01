using TMPro;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.BonjiBuddy
{
    public class TextBubble : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI text;
        [SerializeField] private CanvasGroup group;

        public void ChangeState(BuddyData data)
        {
            if (!data.HasText)
            {
                text.text = string.Empty;
                group.alpha = 0;
                group.blocksRaycasts = false;
                group.interactable = false;
                return;
            }

            text.text = data.Text;
            group.alpha = 1;
            group.blocksRaycasts = true;
            group.interactable = true;
        }
    }
}
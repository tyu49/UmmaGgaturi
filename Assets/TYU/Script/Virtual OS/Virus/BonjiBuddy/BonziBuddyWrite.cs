using SUNFISHH.Scripts;
using TMPro;
using TYU.Script;
using TYU.Script.Virtual_OS.Virus.BonjiBuddy;
using UnityEngine;

public class BonziBuddyWrite : AbstractWindow
{
    [SerializeField] private TextMeshProUGUI textArea;
    protected override bool CanDrag => false;

    public void CompleteWriting()
    {
        if (textArea.text == "") return;
        
        EventBus<NextBuddy>.Publish(new  NextBuddy());
        Destroy(gameObject);
        
    }
}

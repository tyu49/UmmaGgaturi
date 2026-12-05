using Latte_Lover.LHS_PackageImport._03._Scripts;
using TMPro;
using UnityEngine;

namespace LatteLover.DesktopKit
{
    // Only for the standalone effects preview scene. No application or combat implementation.
    public sealed class DesktopEffectsPreview : MonoBehaviour
    {
        public EffectManager effectManager;
        public BoxCollider2D floor;
        public InfectionZoneEffect infectionPrefab;
        public GameObject warningPopup;
        public TMP_Text status;
        private int damageTicks;
        public void PlayInversion() => effectManager.PlayScreenInvert(.7f,3f,.7f,1f,true);
        public void StopInversion() => effectManager.StopScreenInvert(.7f);
        public void PlayWarning()
        {
            warningPopup.SetActive(true);
            var animator=warningPopup.GetComponent<Animator>();
            animator.Play("Popup_Open",0,0);animator.Update(0);
        }
        public void HideWarning() => warningPopup.SetActive(false);
        public void PlayInfection()
        {
            if(!infectionPrefab)infectionPrefab=Resources.Load<InfectionZoneEffect>("DesktopKit/Prefab_InfectionZone");
            if(!infectionPrefab||!floor)return;
            var b=floor.bounds;
            Vector3 point=new Vector3(Random.Range(b.min.x+.9f,b.max.x-.9f),Random.Range(b.min.y+.9f,b.max.y-.9f),floor.transform.position.z);
            var zone=Instantiate(infectionPrefab,point,Quaternion.identity);
            zone.Play(.9f,1f,5f,1f,false);
            zone.ConfigureDamage(.5f,5f,LayerMask.GetMask("Player"));
            if(!zone)return;
            damageTicks=0;
            status.text="예고 1초 → 활성 5초 → 페이드 1초";
            zone.onDamageTick.AddListener((target,amount)=> {
                damageTicks++;
                status.text=$"피해 이벤트 : {damageTicks}회 / 전달 수치 : {amount}";
            });
        }
    }
}



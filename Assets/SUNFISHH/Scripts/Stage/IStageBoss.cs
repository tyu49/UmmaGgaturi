using UnityEngine;

namespace SUNFISHH.Scripts.Stage
{
    // 스테이지 보스 공통 (AbstractEnemy에 같이 붙임)
    public interface IStageBoss
    {
        void Begin(StageContext context, BoxCollider2D range);
        void End(); // 패턴 중단 + 생성물 정리
    }
}

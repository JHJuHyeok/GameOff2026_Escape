using UnityEngine;
using Ju.Environment;

namespace Ju.RuleSystem
{
    /// ID로 지정한 컨테이너의 내용을 loot 테이블 기준으로 다시 구성한다.
    /// (ContainerObject.Regenerate() 추가 필요 — 수정된 ContainerObject.cs 포함)
    [CreateAssetMenu(menuName = "Effects/Regenerate Container")]
    public class RegenerateContainerEffect : RuleEffect
    {
        [Tooltip("Interactable ID (1 이상)")]
        public int containerId;

        public override void Apply(RuleContext ctx, RuleEvent trigger)
        {
            bool found = false;
            foreach (var c in Object.FindObjectsOfType<ContainerObject>())
            {
                if (c.Id != containerId || !c.enabled) continue;
                c.Regenerate();
                found = true;
            }
            if (!found) Debug.LogWarning($"[RegenerateContainerEffect] 활성 상태의 컨테이너 ID {containerId}를 찾지 못했습니다.");
        }
    }
}

using UnityEngine;
using Ju.Visual;

namespace Ju.RuleSystem
{
    /// 암전 요청 '하나'만 해제한다. (BlackoutEffect duration 0으로 시작한 암전의 짝)
    /// 다른 규칙이 건 암전은 유지된다. 모두 지우려면 ClearBlackoutEffect.
    [CreateAssetMenu(menuName = "Effects/End Blackout")]
    public class EndBlackoutEffect : RuleEffect
    {
        public float fadeOut = 1f;
        public string worldFlag = "Blackout";

        public override void Apply(RuleContext ctx, RuleEvent trigger)
        {
            var o = BlackoutOverlay.Instance;
            if (o == null) return;
            o.EndBlackout(fadeOut);
            if (!o.IsBlackout && !string.IsNullOrEmpty(worldFlag)) ctx.World.Set(worldFlag, false);
        }
    }
}

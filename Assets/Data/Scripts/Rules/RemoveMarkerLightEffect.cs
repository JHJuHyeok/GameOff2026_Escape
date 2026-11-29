using UnityEngine;
using Ju.Environment;
using Ju.Visual;

namespace Ju.RuleSystem
{
    /// 특정 WorldMarker에 붙은 광원만 끈다. (플레이어의 손전등 등 다른 광원은 유지)
    [CreateAssetMenu(menuName = "Effects/Remove Marker Light")]
    public class RemoveMarkerLightEffect : RuleEffect
    {
        public int markerId;

        public override void Apply(RuleContext ctx, RuleEvent trigger)
        {
            var o = BlackoutOverlay.Instance;
            if (o == null) return;
            if (WorldMarker.TryGet(markerId, out var t, ctx.Room)) o.ReleaseLightsFollowing(t);
        }
    }
}

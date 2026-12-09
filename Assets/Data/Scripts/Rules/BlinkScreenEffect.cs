using UnityEngine;
using Ju.Visual;

namespace Ju.RuleSystem
{
    [CreateAssetMenu(menuName = "Effects/Blink Screen")]
    public class BlinkScreenEffect : RuleEffect
    {
        public float duration = 1.5f;
        public float interval = 0.08f;

        public override void Apply(RuleContext ctx, RuleEvent trigger)
        {
            var o = BlackoutOverlay.Instance;
            if (o != null) o.Blink(duration, interval);
        }
    }
}
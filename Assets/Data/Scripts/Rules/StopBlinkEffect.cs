using UnityEngine;
using Ju.Visual;

namespace Ju.RuleSystem
{
    [CreateAssetMenu(menuName = "Effects/Stop Blink")]
    public class StopBlinkEffect : RuleEffect
    {
        public override void Apply(RuleContext ctx, RuleEvent trigger)
        {
            var o = BlackoutOverlay.Instance;
            if (o != null) o.StopBlink();
        }
    }
}
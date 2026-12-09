using System.Collections;
using UnityEngine;

namespace Ju.RuleSystem
{
    [CreateAssetMenu(menuName = "Effects/Lock Interaction")]
    public class LockInteractionEffect : RuleEffect
    {
        [Min(0.1f)] public float duration = 10f;
        public bool cancleCurrent = true;

        public override void Apply(RuleContext ctx, RuleEvent trigger)
        {
            var p = ctx.Player;
            p.PushInteractionLock();

            if (cancleCurrent)
            {
                if (p.CurrentInteraction != null) p.CurrentInteraction.CancelInteraction();
                if (InventoryPanel.IsContainerOpen) InventoryPanel.Instance.CloseContainer();
            }
            ctx.Runner.StartCoroutine(Release(p));
        }

        private IEnumerator Release(Ju.Player.PlayerController p)
        {
            yield return new WaitForSeconds(duration);
            if (p != null) p.PopInteractionLock();
        }
    }

}
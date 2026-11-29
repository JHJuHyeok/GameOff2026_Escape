using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Ju.Environment;

namespace Ju.RuleSystem
{
    /// delay초 뒤 씬의 무작위 TeleportObject 위치(ArrivalPoint)로 플레이어를 이동시킨다.
    /// 도착 층은 해당 텔레포터가 속한 RoomSpace(부모)의 층을 사용한다.
    [CreateAssetMenu(menuName = "Effects/Teleport To Random Teleporter")]
    public class TeleportToRandomTeleporterEffect : RuleEffect
    {
        [Min(0f)] public float delay = 5f;
        public bool excludeCurrentRoom = true;
        [Tooltip("연결이 끊긴(Unlink) 텔레포터 제외")]
        public bool excludeUnlinked = false;

        public override void Apply(RuleContext ctx, RuleEvent trigger) => ctx.Runner.StartCoroutine(Run(ctx));

        private IEnumerator Run(RuleContext ctx)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            var p = ctx.Player;
            if (p == null || p.IsDead) yield break;

            var current = p.CurrentSpace;
            var candidates = new List<TeleportObject>();
            foreach (var t in Object.FindObjectsOfType<TeleportObject>())
            {
                if (excludeUnlinked && !t.IsLinked) continue;
                if (excludeCurrentRoom && current != null && t.GetComponentInParent<RoomSpace>() == current) continue;
                candidates.Add(t);
            }
            if (candidates.Count == 0) yield break;

            var pick = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            var room = pick.GetComponentInParent<RoomSpace>();
            int floor = room != null ? room.Floor : p.CurrentFloor;

            if (p.CurrentInteraction != null) p.CurrentInteraction.CancelInteraction();
            p.TeleportTo(pick.ArrivalPoint.position, floor);
        }
    }
}

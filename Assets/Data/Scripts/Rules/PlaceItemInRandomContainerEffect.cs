using System.Collections.Generic;
using UnityEngine;
using Ju.Environment;

namespace Ju.RuleSystem
{
    /// 씬의 무작위 ContainerObject에 아이템을 넣는다. (특정 아이템을 '등장'시키는 용도)
    /// 컨테이너 배치/활성 결정(ApplyRandomContainers) 이후에 실행되어야 한다.
    [CreateAssetMenu(menuName = "Effects/Place Item In Random Container")]
    public class PlaceItemInRandomContainerEffect : RuleEffect
    {
        public ItemData item;
        [Min(1)] public int count = 1;
        public bool includeDisabledContainers = false;

        public override void Apply(RuleContext ctx, RuleEvent trigger)
        {
            if (item == null) return;

            var pool = new List<ContainerObject>();
            foreach (var c in Object.FindObjectsOfType<ContainerObject>())
                if (includeDisabledContainers || c.enabled) pool.Add(c);

            for (int n = 0; n < count; n++)
            {
                Shuffle(pool);
                bool placed = false;
                foreach (var c in pool)
                    if (c.Container.TryAutoPlace(new ItemInstance(item))) { placed = true; break; }
                if (!placed) Debug.LogWarning($"[PlaceItemInRandomContainerEffect] '{item.ItemName}'을(를) 넣을 컨테이너가 없습니다.");
            }
        }

        private static void Shuffle(List<ContainerObject> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}

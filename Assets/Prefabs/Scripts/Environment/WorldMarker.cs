using System.Collections.Generic;
using UnityEngine;

namespace Ju.Environment
{
    /// 씬 위의 '특정 위치' 표식. 규칙 효과/조건이 ID로 위치를 찾는다.
    /// 방 프리팹이 여러 번 생성되어 같은 ID의 마커가 여러 개일 수 있으므로, 조회 시 '선호하는 방' 안의 마커를 우선한다.
    public class WorldMarker : MonoBehaviour
    {
        private static readonly Dictionary<int, List<WorldMarker>> registry = new();

        [SerializeField] private int id;
        public int Id => id;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => registry.Clear();

        private void OnEnable()
        {
            if (!registry.TryGetValue(id, out var list)) registry[id] = list = new List<WorldMarker>();
            if (!list.Contains(this)) list.Add(this);
        }

        private void OnDisable()
        {
            if (registry.TryGetValue(id, out var list)) list.Remove(this);
        }

        public static bool TryGet(int id, out Transform t, RoomSpace preferRoom = null)
        {
            t = null;
            if (!registry.TryGetValue(id, out var list)) return false;

            WorldMarker pick = null;
            foreach (var m in list)
            {
                if (m == null) continue;
                if (preferRoom != null && m.GetComponentInParent<RoomSpace>() == preferRoom) { pick = m; break; }
                if (pick == null) pick = m;
            }
            if (pick == null) return false;
            t = pick.transform;
            return true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, 0.25f);
        }
    }
}

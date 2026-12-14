using UnityEngine;
using Ju.Environment;
using Ju.Player;

namespace Ju.CameraSystem
{
    /// <summary>
    /// PlayerController를 따라가되, 플레이어가 속한 RoomSpace의 Size 안으로 카메라 이동을 제한한다.
    /// Orthographic 카메라 전용. Main Camera에 붙여서 사용.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [Header("추적")]
        [SerializeField] private Vector2 offset = Vector2.zero;
        [Tooltip("값이 작을수록 빠르게 따라감. 0이면 즉시 이동.")]
        [SerializeField] private float smoothTime = 0.15f;

        [Header("추적 데드존 (선택)")]
        [Tooltip("이 영역 안에서는 플레이어가 움직여도 카메라가 움직이지 않음. (0,0)이면 비활성.")]
        [SerializeField] private Vector2 followDeadZone = Vector2.zero;

        [Header("방 경계")]
        [Tooltip("방 경계에 추가할 여백. 양수면 방 밖을 더 보여줌.")]
        [SerializeField] private float boundsPadding = 0f;
        [Tooltip("방 이동 시 이 거리 이상 떨어져 있으면 스무딩 없이 즉시 이동 (텔레포트용).")]
        [SerializeField] private float snapDistance = 20f;

        private Camera cam;
        private Vector3 velocity;
        private RoomSpace currentRoom;
        private Vector3 desiredPos;
        private bool initialized;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (!cam.orthographic)
                Debug.LogWarning("RoomCameraFollow: Orthographic 카메라에서만 정상 동작합니다.", this);
        }

        private void LateUpdate()
        {
            var player = PlayerController.Instance;
            if (player == null) return;

            // 방이 바뀌었는지 확인 (CurrentSpace는 트리거 진입 시 갱신됨)
            bool roomChanged = player.CurrentSpace != null && player.CurrentSpace != currentRoom;
            if (roomChanged) currentRoom = player.CurrentSpace;

            Vector3 camPos = transform.position;
            Vector2 target = (Vector2)player.transform.position + offset;

            // 1) 추적 데드존 적용
            Vector2 goal = camPos;
            Vector2 half = followDeadZone * 0.5f;
            float dx = target.x - camPos.x;
            float dy = target.y - camPos.y;
            if (Mathf.Abs(dx) > half.x) goal.x = target.x - Mathf.Sign(dx) * half.x;
            if (Mathf.Abs(dy) > half.y) goal.y = target.y - Mathf.Sign(dy) * half.y;

            // 2) 방 경계로 제한
            if (currentRoom != null) goal = ClampToRoom(goal, currentRoom);

            desiredPos = new Vector3(goal.x, goal.y, camPos.z);

            // 3) 이동
            bool snap = !initialized || (roomChanged && Vector2.Distance(camPos, desiredPos) > snapDistance);
            if (snap || smoothTime <= 0f)
            {
                transform.position = desiredPos;
                velocity = Vector3.zero;
                initialized = true;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(camPos, desiredPos, ref velocity, smoothTime);
            }
        }

        private Vector2 ClampToRoom(Vector2 pos, RoomSpace room)
        {
            Vector2 roomSize = room.Size + Vector2.one * (boundsPadding * 2f);
            Vector2 center = room.WorldCenter;

            float camHalfH = cam.orthographicSize;
            float camHalfW = camHalfH * cam.aspect;

            // 카메라가 방보다 크면 해당 축은 방 중앙에 고정
            float rangeX = roomSize.x * 0.5f - camHalfW;
            float rangeY = roomSize.y * 0.5f - camHalfH;

            pos.x = rangeX > 0f ? Mathf.Clamp(pos.x, center.x - rangeX, center.x + rangeX) : center.x;
            pos.y = rangeY > 0f ? Mathf.Clamp(pos.y, center.y - rangeY, center.y + rangeY) : center.y;
            return pos;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // 추적 데드존
            if (followDeadZone != Vector2.zero)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube(transform.position, followDeadZone);
            }
            // 현재 방 경계
            if (currentRoom != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(currentRoom.WorldCenter, currentRoom.Size + Vector2.one * (boundsPadding * 2f));
            }
        }
#endif
    }
}
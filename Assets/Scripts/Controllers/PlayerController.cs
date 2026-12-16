using System;
using UnityEngine;
using Ju.Environment;
using Ju.RuleSystem;
#if ENABLE_INPUT_SYSTEM
using MainSystem;
#endif
using SH.Project.UI.Checklist;

namespace Ju.Player
{
    public enum PlayerMoveState { Idle, Walk, Sprint, Sit, Back }

    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [SerializeField] private float moveSpeed = 4f;
        [SerializeField] private float sprintMultiplier = 1.5f;
        [SerializeField] private float interactRadius = 1f;
        [SerializeField] private Vector2Int inventorySize = new(10, 10);
        [SerializeField] private float maxWeight = 100f;
        [SerializeField] private bool hardWeightLimit = false;

        private PlayerStats stats;
        private int movingCount;
        private int interactionLockCount;

        private readonly Collider2D[] hitBuffer = new Collider2D[16];
        private ContactFilter2D interactFilter;
        private Interactable focusedInteractable;

        public PlayerMoveState MoveState { get; private set; } = PlayerMoveState.Idle;
        public int FacingDirection { get; private set; } = 1;
        public event Action<PlayerMoveState> MoveStateChanged;
        public int CurrentFloor { get; private set; }
        public RoomSpace CurrentSpace { get; set; }
        public PlayerInventory Inventories { get; private set; }
        public GridInventory Inventory { get; private set; }
        public Interactable CurrentInteraction { get; set; }
        public PlayerEquipment Equipment { get; private set; }
        public PlayerStats Stats => stats;
        public bool IsDead => stats.IsDead;
        public int MovingCount { get => movingCount; set => movingCount = Mathf.Max(0, value); }

        public bool InteractionLocked => interactionLockCount > 0;
        public void PushInteractionLock() => interactionLockCount++;
        public void PopInteractionLock() => interactionLockCount = Mathf.Max(0, interactionLockCount - 1);

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            if (this.TryGetComponent<PlayerStats>(out var st)) stats = st;
            else stats = this.GetComponentInParent<PlayerStats>();
            Inventories = new PlayerInventory(maxWeight, hardWeightLimit);
            Inventory = new GridInventory(inventorySize.x, inventorySize.y, "player");
            Inventories.Add(Inventory);

            interactFilter = new ContactFilter2D { useTriggers = Physics2D.queriesHitTriggers };

            var itemUser = GetComponent<PlayerItemUser>();
            Equipment = new PlayerEquipment(this, itemUser);
            Equipment.Bind(Inventory);
        }

        private void Start()
        {
            stats.BindInventory(Inventories);
            stats.Died += OnDied;
        }

        private void Update()
        {
            if (stats.IsDead) return;

            bool sitting = ReadPressedSit();
            float h = sitting ? 0f : ReadMoveX();
            bool moving = h != 0f;
            bool sprinting = moving && ReadPressedSprint();

            if (moving)
            {
                float speed = moveSpeed * stats.MoveSpeedMultiplier;
                if (sprinting) speed *= sprintMultiplier;
                transform.Translate(Vector3.right * h * speed * Time.deltaTime);
                FacingDirection = h > 0f ? 1 : -1;
            }

            SetMoveState(sitting ? PlayerMoveState.Sit
                : !moving ? PlayerMoveState.Idle
                : sprinting ? PlayerMoveState.Sprint
                : PlayerMoveState.Walk);

            if (ReadInventoryPressed() && InventoryPanel.Instance != null)
                InventoryPanel.Instance.ToggleInventory();

            if (ReadInteractPressed())
            {
                if (CurrentInteraction != null) CurrentInteraction.CancelInteraction();     // 여는 중이면 취소
                else if (InventoryPanel.IsContainerOpen) InventoryPanel.Instance.CloseContainer();
                else TryInteract();
            }

            int equipSlot = ReadEquipSlotPressed();
            if (equipSlot >= 0) Equipment.Toggle(equipSlot);

            if (ReadChecklistPressed() && ChecklistView.Instance != null)
                ChecklistView.Instance.Toggle();

            UpdateInteractionFocus();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Equipment?.Unbind();
            if (stats != null) stats.Died -= OnDied;
        }

        private void OnDisable()
        {
            ClearInteractionFocus();
        }

        // ---------------- 입력 읽기 ----------------
#if ENABLE_INPUT_SYSTEM
        private static float ReadMoveX()
        {
            var input = InputManager.Instance;
            if (input == null)
                Debug.Log("InputManager가 비어있음");
            return input != null ? input.Move.x : 0f;
        }
        private static bool ReadPressedSprint()
        {
            var input = InputManager.Instance;
            return input != null && input.SprintPressed;
        }
        private static bool ReadPressedSit()
        {
            var input = InputManager.Instance;
            return input != null && input.SitPressed;
        }
        private static bool ReadInteractPressed()
        {
            var input = InputManager.Instance;
            return input != null && input.InteractPressed;
        }
        private static bool ReadInventoryPressed()
        {
            var input = InputManager.Instance;
            return input != null && input.InventoryPressed;
        }
        private static int ReadEquipSlotPressed()
        {
            var input = InputManager.Instance;
            return input != null ? input.EquipSlotPressed : -1;
        }
        private static bool ReadChecklistPressed()
        {
            var input = InputManager.Instance;
            return input != null && input.ChecklistPressed;
        }
#else
        // Input System이 비활성 중일 때
        private static float ReadMoveX() => Input.GetAxisRaw("Horizontal");
        private static bool ReadPressedSprint() => Input.GetKey(KeyCode.LeftShift);
        private static bool ReadPressedSit() => Input.GetKey(KeyCode.C);
        private static bool ReadInteractPressed() => Input.GetKeyDown(KeyCode.E);
        private static bool ReadInventoryPressed() => Input.GetKeyDown(KeyCode.Tab);
        private static int ReadEquipSlotPressed()
        {
            for (int i = 0; i < PlayerEquipment.SlotCount; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i;
            return -1;
        }
        private static bool ReadChecklistPressed() => Input.GetKeyDown(KeyCode.I);
#endif

        private void OnDied()
        {
            ClearInteractionFocus();
            Equipment.Deactivate();
            // 입력 차단
            // 사망 UI
            // 게임 오버 처리
        }

        private void SetMoveState(PlayerMoveState next)
        {
            if (MoveState == next) return;
            MoveState = next;
            MoveStateChanged?.Invoke(next);
        }

        // ---------------- 상호작용 ----------------
        private Interactable FindBestInteractable()
        {
            int count = Physics2D.OverlapCircle(transform.position, interactRadius, interactFilter, hitBuffer);

            Interactable best = null;
            float bestSqrDist = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var col = hitBuffer[i];
                if (!col.TryGetComponent(out Interactable it) || !it.CanInteract || !it.isActiveAndEnabled) continue;

                float d = ((Vector2)col.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (d < bestSqrDist) { best = it; bestSqrDist = d; }
            }
            return best;
        }

        private void TryInteract()
        {
            var best = FindBestInteractable();
            if (best == null) return;

            if (best is TeleportObject) movingCount++;
            best.Interact(this);
        }

        private void UpdateInteractionFocus()
        {
            Interactable next = null;

            if (CurrentInteraction == null && !InventoryPanel.IsContainerOpen)
                next = FindBestInteractable();

            if (focusedInteractable != null && focusedInteractable != next)
                focusedInteractable.SetOutline(false);

            focusedInteractable = next;

            if (next != null)
                next.SetOutline(true);
        }

        private void ClearInteractionFocus()
        {
            if (focusedInteractable != null)
                focusedInteractable.SetOutline(false);
            focusedInteractable = null;
        }

        public void TeleportTo(Vector3 position, int floor)
        {
            transform.position = position;
            CurrentFloor = floor;
        }

        /// 규칙 이벤트 발행 단축 메서드
        public static void Emit(ActionType action, ITargetable target, int? floorOverride = null)
        {
            int floor = floorOverride ?? (Instance != null ? Instance.CurrentFloor : 0);
            EventBus<RuleEvent>.Raise(new RuleEvent(action, target, floor));
        }
    }
}

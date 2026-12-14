using System;
using UnityEngine;

namespace Ju.Player
{

    public class PlayerView : MonoBehaviour
    {
        [SerializeField] private PlayerController controller;
        [SerializeField] private SpriteRenderer target;
        [Tooltip("원본 스프라이트가 오른쪽을 보고 있으면 체크")]
        [SerializeField] private bool spriteFacesRight = true;

        [SerializeField] private Sprite idle;
        [SerializeField] private Sprite walk;
        [SerializeField] private Sprite sprint;
        [SerializeField] private Sprite sit;
        [SerializeField] private Sprite back;

        private void Awake()
        {
            if (controller == null) controller = GetComponentInParent<PlayerController>();
            if (target == null) target = GetComponentInChildren<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            target.sprite = controller.MoveState switch
            {
                PlayerMoveState.Walk => walk,
                PlayerMoveState.Sprint => sprint,
                PlayerMoveState.Sit => sit,
                PlayerMoveState.Back => back,
                _ => idle,
            };

            bool faceRight = controller.FacingDirection > 0;
            target.flipX = spriteFacesRight ? !faceRight : faceRight;
        }
    }
}
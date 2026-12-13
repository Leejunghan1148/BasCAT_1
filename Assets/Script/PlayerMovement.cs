using UnityEngine;
using System.Collections;

namespace ProjectName.Controllers
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 5.0f;
        [SerializeField] private float gravity = -9.81f;

        [Header("Jump Settings")]
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float forwardJumpForce = 5.0f;

        [Header("Dash (Pounce) Settings")]
        [SerializeField] private float dashForce = 15.0f;
        [SerializeField] private float groundFriction = 5.0f;

        [Header("Climb Settings")]
        [SerializeField] private float maxClimbDistance = 3.0f;
        [SerializeField] private LayerMask wallMask;
        [SerializeField] private float wallCheckDistance = 0.3f;

        [Header("Climb Speed Decay (새로 추가됨!)")]
        [Tooltip("벽을 처음 타고 올라갈 때의 빠른 속도")]
        [SerializeField] private float initialClimbSpeed = 7.0f;
        [Tooltip("한계 높이에 다다랐을 때의 힘겨운 최소 속도")]
        [SerializeField] private float minClimbSpeed = 0.8f;
        [Tooltip("바구니를 물었을 때 벽타기 전체 속도 감소 배율 (0.5 = 50% 속도)")]
        [SerializeField] private float carryingClimbMultiplier = 0.5f;

        [Header("Wall Slide & Rebound Settings")]
        [Tooltip("벽에서 아래로 천천히 미끄러지는 속도")]
        [SerializeField] private float wallSlideSpeed = 2.0f;
        [Tooltip("벽을 차고 반대 방향으로 튕겨 나가는 힘")]
        [SerializeField] private float wallJumpBackForce = 8.0f;
        [Tooltip("튕겨 나갈 때 위로 살짝 떠오르는 힘")]
        [SerializeField] private float wallJumpUpForce = 4.0f;
        [Tooltip("튕겨 나간 후 다시 벽을 탈 수 있을 때까지의 대기 시간(초)")]
        [SerializeField] private float climbCooldown = 0.5f;

        [Header("Ground Check")]
        [SerializeField] private LayerMask groundMask;

        [Header("Animation Settings")]
        [Tooltip("비워두면 활성화된 자식 고양이 모델의 Animator를 자동 연결")]
        [SerializeField] private Animator catAnimator;

        private CharacterController controller;
        private Vector3 velocity;
        private Vector3 momentum;
        private bool isCharging = false;

        private bool isClimbing = false;
        private bool isWallSliding = false;
        private float currentClimbDistance = 0f;
        private float climbCooldownTimer = 0f;
        private Vector3 lastWallNormal;

        private CatBasketController basketController;
        private PlayerMouseLook mouseLook;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            basketController = GetComponent<CatBasketController>();
            mouseLook = GetComponentInChildren<PlayerMouseLook>();

            if (catAnimator == null)
            {
                // 비활성화된 기존 모델(SM_CartoonAnimal)을 건너뛰고 활성화된 새 고양이 Animator만 탐색
                catAnimator = GetComponentInChildren<Animator>(false);
            }
        }

        private void Update()
        {
            if (climbCooldownTimer > 0)
            {
                climbCooldownTimer -= Time.deltaTime;
            }

            float currentMoveSpeed = moveSpeed;
            float currentJumpHeight = jumpHeight;

            if (basketController != null && basketController.IsCarryingBasket)
            {
                currentMoveSpeed = basketController.currentSpeed;
                currentJumpHeight = basketController.currentJump;
            }

            // 바닥 감지
            Vector3 bottomPoint = transform.position + controller.center - new Vector3(0, controller.height / 2f, 0);
            bool isGrounded = Physics.CheckSphere(bottomPoint, controller.radius * 0.9f, groundMask);

            // 벽 감지
            Vector3 center = transform.position + controller.center;
            bool isTouchingWall = Physics.SphereCast(center, controller.radius, transform.forward, out RaycastHit wallHit, wallCheckDistance, wallMask);

            if (isTouchingWall)
            {
                lastWallNormal = wallHit.normal;
            }

            if (isGrounded)
            {
                currentClimbDistance = 0f;
                isClimbing = false;
                isWallSliding = false;

                if (velocity.y < 0) velocity.y = -2f;

                if (Input.GetKeyDown(KeyCode.LeftShift)) isCharging = true;

                if (Input.GetKeyUp(KeyCode.LeftShift) && isCharging)
                {
                    isCharging = false;
                    momentum = transform.forward * dashForce;
                }

                if (Input.GetKeyDown(KeyCode.Space) && !isCharging)
                {
                    velocity.y = Mathf.Sqrt(currentJumpHeight * -2f * gravity);
                    momentum = transform.forward * forwardJumpForce;
                }

                momentum = Vector3.Lerp(momentum, Vector3.zero, Time.deltaTime * groundFriction);
            }
            else
            {
                isCharging = false;

                bool canWallAction = (climbCooldownTimer <= 0) && isTouchingWall;

                if (canWallAction)
                {
                    if (currentClimbDistance >= maxClimbDistance || isWallSliding)
                    {
                        isClimbing = false;
                        isWallSliding = true;
                        velocity.y = -wallSlideSpeed;
                    }
                    else if (Input.GetAxis("Vertical") > 0)
                    {
                        isClimbing = true;
                        isWallSliding = false;

                        float climbProgress = Mathf.Clamp01(currentClimbDistance / maxClimbDistance);
                        float dynamicClimbSpeed = Mathf.Lerp(initialClimbSpeed, minClimbSpeed, climbProgress);

                        if (basketController != null && basketController.IsCarryingBasket)
                        {
                            dynamicClimbSpeed *= carryingClimbMultiplier;
                        }

                        velocity.y = dynamicClimbSpeed;
                        currentClimbDistance += dynamicClimbSpeed * Time.deltaTime;
                    }
                    else
                    {
                        isClimbing = false;
                        isWallSliding = true;
                        velocity.y = -wallSlideSpeed;
                    }

                    if (Input.GetKeyDown(KeyCode.Space))
                    {
                        PerformWallRebound();
                    }

                    momentum = Vector3.Lerp(momentum, Vector3.zero, Time.deltaTime * 10f);
                }
                else
                {
                    isClimbing = false;
                    isWallSliding = false;
                    momentum = Vector3.Lerp(momentum, Vector3.zero, Time.deltaTime * 2f);
                }
            }

            float x = 0f;
            float z = 0f;

            if (!isCharging)
            {
                x = Input.GetAxis("Horizontal");
                z = Input.GetAxis("Vertical");
            }

            // 이동 키 입력 여부에 따라 걷기 애니메이션 전환
            if (catAnimator != null)
            {
                bool shouldWalk = !isCharging && !isClimbing && !isWallSliding && (new Vector2(x, z).sqrMagnitude > 0.01f);
                catAnimator.SetBool("IsWalking", shouldWalk);
            }

            Vector3 move = transform.right * x + transform.forward * z;

            if (!isClimbing && !isWallSliding)
            {
                velocity.y += gravity * Time.deltaTime;
            }

            Vector3 finalMove = (move * currentMoveSpeed) + momentum + velocity;
            controller.Move(finalMove * Time.deltaTime);
        }

        private void PerformWallRebound()
        {
            isClimbing = false;
            isWallSliding = false;
            climbCooldownTimer = climbCooldown;
            currentClimbDistance = 0f;

            Vector3 pushDirection = (lastWallNormal != Vector3.zero) ? lastWallNormal : -transform.forward;
            pushDirection.y = 0;
            pushDirection.Normalize();

            momentum = pushDirection * wallJumpBackForce;
            velocity.y = wallJumpUpForce;

            if (mouseLook != null)
            {
                mouseLook.AddYRotation(180f);
            }
        }
    }
}
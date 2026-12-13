using UnityEngine;

namespace ProjectName.AI
{
    [RequireComponent(typeof(Rigidbody))]
    public class BirdFlight : MonoBehaviour
    {
        [Header("Health Settings")]
        [Tooltip("기절하기까지 필요한 타격 횟수")]
        [SerializeField] private int maxHealth = 1; // 참새는 체력이 약해 1대 맞으면 기절하도록 기본값 설정

        [Header("Detection Settings")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private float flyAwayDistance = 5.0f;
        [SerializeField] private float returnDistance = 7.0f;

        [Header("Flight Settings")]
        [SerializeField] private float flightHeight = 6.0f;
        [SerializeField] private float flightSpeed = 4.0f;

        [Header("Animation Settings")]
        [Tooltip("비워두면 참새 자신 또는 자식 오브젝트의 Animator를 자동으로 찾습니다.")]
        [SerializeField] private Animator birdAnimator;

        private Vector3 groundPosition;
        private bool isFlying = false;

        private int currentHealth;
        public bool isDead { get; private set; } = false;

        private Rigidbody rb;
        private string originalBiteTag;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            currentHealth = maxHealth;

            if (birdAnimator == null)
            {
                birdAnimator = GetComponentInChildren<Animator>(true);
            }

            // 평소엔 코드로 위치를 이동시키므로 물리엔진 끄기
            rb.isKinematic = true;
            rb.useGravity = false;

            // 시작 시 원래 태그(예: Fish)를 기억하고 물 수 없게 변경
            originalBiteTag = gameObject.tag;
            gameObject.tag = "Untagged";
        }

        private void Start()
        {
            if (playerTransform == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                {
                    playerTransform = playerObj.transform;
                }
            }
            groundPosition = transform.position;
        }

        private void Update()
        {
            if (isDead) return; // 기절하면 비행 중지
            if (playerTransform == null) return;
            if (transform.parent != null) return; // 입에 물려도 중지

            float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

            if (!isFlying && distanceToPlayer <= flyAwayDistance)
            {
                isFlying = true;
            }
            else if (isFlying && distanceToPlayer >= returnDistance)
            {
                isFlying = false;
            }

            Vector3 targetPosition = groundPosition;
            if (isFlying)
            {
                targetPosition = groundPosition + (Vector3.up * flightHeight);
            }

            // 비행 이동
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, flightSpeed * Time.deltaTime);
        }

        // 고양이 앞발에 맞았을 때 호출되는 함수
        public void TakeHit(Vector3 attackerPosition)
        {
            if (isDead) return;

            currentHealth--;

            if (currentHealth <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            isDead = true;
            isFlying = false;

            // 기절 시 애니메이션 즉시 정지
            if (birdAnimator != null)
            {
                birdAnimator.enabled = false;
            }

            // 기절 시 물리 엔진을 켜서 바닥으로 툭 떨어지게 만듦
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }

            // 숨겨두었던 원래 태그로 복구하여 이제 물 수 있게 됨
            gameObject.tag = originalBiteTag;
            Debug.Log("참새가 기절했습니다! 애니메이션이 정지되고 바닥에 떨어져 물 수 있습니다.");
        }
    }
}
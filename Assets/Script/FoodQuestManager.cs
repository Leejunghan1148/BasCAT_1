using UnityEngine;
using UnityEngine.Events;
using TMPro;

namespace ProjectName.Quests
{
    public class FoodQuestManager : MonoBehaviour
    {
        [Header("Quest Target")]
        [Tooltip("바구니에 연결된 BasketSensor")]
        [SerializeField] private BasketSensor basketSensor;
        [Tooltip("퀘스트 클리어에 필요한 음식 개수")]
        [SerializeField] private int targetFoodCount = 5;

        [Header("Clear Condition Options")]
        [Tooltip("체크하면 바구니를 땅에 내려놓은 상태에서만 클리어 판정 (들고 있는 중엔 대기)")]
        [SerializeField] private bool requireBasketOnGround = false;
        [Tooltip("특정 반납 구역(Trigger) 안에 바구니가 있어야 클리어할 경우 할당 (비워두면 어디서든 클리어)")]
        [SerializeField] private Collider deliveryZone;

        [Header("UI References (선택 사항)")]
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private GameObject questClearPanel;

        [Header("Clear Events")]
        [Tooltip("퀘스트 클리어 시 실행할 추가 동작 (효과음 재생, 다음 스테이지 이동 등)")]
        public UnityEvent onQuestCleared;

        public bool IsQuestCleared { get; private set; } = false;

        private void Start()
        {
            if (basketSensor == null)
            {
                basketSensor = FindFirstObjectByType<BasketSensor>();
            }

            if (questClearPanel != null)
            {
                questClearPanel.SetActive(false);
            }

            if (basketSensor != null)
            {
                basketSensor.OnBasketCountChanged += HandleBasketCountChanged;
                UpdateProgressUI(basketSensor.CurrentFoodCount);
            }
        }

        private void OnDestroy()
        {
            if (basketSensor != null)
            {
                basketSensor.OnBasketCountChanged -= HandleBasketCountChanged;
            }
        }

        private void Update()
        {
            // 땅에 내려놓기 조건이나 반납 구역 조건이 켜져 있을 때는 매 프레임 조건 충족 여부 확인
            if (!IsQuestCleared && basketSensor != null && (requireBasketOnGround || deliveryZone != null))
            {
                CheckQuestCompletion(basketSensor.CurrentFoodCount);
            }
        }

        private void HandleBasketCountChanged(int currentCount)
        {
            if (IsQuestCleared) return;

            UpdateProgressUI(currentCount);
            CheckQuestCompletion(currentCount);
        }

        private void CheckQuestCompletion(int currentCount)
        {
            if (currentCount < targetFoodCount) return;

            // 조건 1: 바구니를 내려놓은 상태여야 하는 경우 (Rigidbody.isKinematic이 false일 때)
            if (requireBasketOnGround)
            {
                Rigidbody basketRb = basketSensor.GetComponent<Rigidbody>();
                if (basketRb != null && basketRb.isKinematic) return;
            }

            // 조건 2: 특정 반납 구역(Delivery Zone) 안에 바구니가 있어야 하는 경우
            if (deliveryZone != null)
            {
                if (!deliveryZone.bounds.Contains(basketSensor.transform.position)) return;
            }

            ClearQuest();
        }

        private void ClearQuest()
        {
            IsQuestCleared = true;
            Debug.Log($"🎉 퀘스트 클리어! 바구니에 음식 {targetFoodCount}개를 모두 모았습니다.");

            if (progressText != null)
            {
                progressText.text = $"목표 달성! ({targetFoodCount} / {targetFoodCount})";
            }

            if (questClearPanel != null)
            {
                questClearPanel.SetActive(true);
            }

            // 클리어 UI 버튼 클릭을 위해 마우스 커서 잠금 해제
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            onQuestCleared?.Invoke();
        }

        private void UpdateProgressUI(int currentCount)
        {
            if (progressText != null)
            {
                int clampedCount = Mathf.Min(currentCount, targetFoodCount);
                progressText.text = $"바구니 음식 채우기: {clampedCount} / {targetFoodCount}";
            }
        }
    }
}
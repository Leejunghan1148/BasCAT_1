using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectName.UI
{
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(CanvasGroup))]
    public class CatPawSlapEffect : MonoBehaviour
    {
        [Header("Input & Cooldown")]
        [Tooltip("체크하면 우클릭 시 자동으로 앞발 애니메이션을 실행합니다.")]
        [SerializeField] private bool triggerOnRightClick = true;
        [Tooltip("연속 공격 시 애니메이션 재실행 쿨타임(초)")]
        [SerializeField] private float attackCooldown = 0.35f;

        [Header("Slap Motion Settings")]
        [Tooltip("대기 위치에서 타격 지점까지 이동할 거리 (X: 왼쪽으로, Y: 위로)")]
        [SerializeField] private Vector2 strikeOffset = new Vector2(-180f, 340f);
        [Tooltip("대기 상태의 팔 기울기 각도 (Z축)")]
        [SerializeField] private float restRotationZ = -18f;
        [Tooltip("탁 때리는 순간의 팔 기울기 각도 (Z축)")]
        [SerializeField] private float strikeRotationZ = 10f;
        [Tooltip("탁 때리는 순간 커지는 임팩트 배율")]
        [SerializeField] private float strikeScale = 1.15f;

        [Header("Timing (타격감 조절)")]
        [Tooltip("앞발이 뻗어 나가는 시간 (짧을수록 빠르고 날카로움)")]
        [SerializeField] private float lungeDuration = 0.06f;
        [Tooltip("타격 지점에서 '탁!' 하고 멈추는 시간")]
        [SerializeField] private float hitHoldDuration = 0.06f;
        [Tooltip("원래 위치로 회수되며 사라지는 시간")]
        [SerializeField] private float retractDuration = 0.14f;

        private RectTransform rectTransform;
        private CanvasGroup canvasGroup;

        private Vector2 restAnchoredPos;
        private Vector3 restScale;
        private float lastSlapTime = -10f;
        private Coroutine slapCoroutine;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            canvasGroup = GetComponent<CanvasGroup>();

            restAnchoredPos = rectTransform.anchoredPosition;
            restScale = rectTransform.localScale;

            // 평상시에는 보이지 않고 마우스 클릭도 방해하지 않도록 설정
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        private void Update()
        {
            if (triggerOnRightClick && Input.GetMouseButtonDown(1))
            {
                PlaySlap();
            }
        }

        /// <summary>
        /// 외부 공격 스크립트에서 직접 호출할 수도 있는 앞발 타격 연출 함수
        /// </summary>
        public void PlaySlap()
        {
            if (Time.time - lastSlapTime < attackCooldown) return;
            lastSlapTime = Time.time;

            if (slapCoroutine != null)
            {
                StopCoroutine(slapCoroutine);
            }
            slapCoroutine = StartCoroutine(SlapRoutine());
        }

        private IEnumerator SlapRoutine()
        {
            Vector2 targetPos = restAnchoredPos + strikeOffset;
            Quaternion startRot = Quaternion.Euler(0f, 0f, restRotationZ);
            Quaternion targetRot = Quaternion.Euler(0f, 0f, strikeRotationZ);
            Vector3 targetScale = restScale * strikeScale;

            // 1단계: 아래에서 중앙으로 빠르게 후려치기 (Ease-Out)
            float elapsed = 0f;
            canvasGroup.alpha = 1f;

            while (elapsed < lungeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / lungeDuration);
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);

                rectTransform.anchoredPosition = Vector2.LerpUnclamped(restAnchoredPos, targetPos, easeOut);
                rectTransform.localRotation = Quaternion.SlerpUnclamped(startRot, targetRot, easeOut);
                rectTransform.localScale = Vector3.LerpUnclamped(restScale, targetScale, easeOut);
                yield return null;
            }

            rectTransform.anchoredPosition = targetPos;
            rectTransform.localRotation = targetRot;
            rectTransform.localScale = targetScale;

            // 2단계: 타격 순간 짧은 경직 ('탁!' 하고 꽂히는 느낌)
            yield return new WaitForSeconds(hitHoldDuration);

            // 3단계: 원래 위치로 회수되며 페이드 아웃
            elapsed = 0f;
            while (elapsed < retractDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / retractDuration);
                float easeIn = t * t;

                rectTransform.anchoredPosition = Vector2.Lerp(targetPos, restAnchoredPos, easeIn);
                rectTransform.localRotation = Quaternion.Slerp(targetRot, startRot, easeIn);
                rectTransform.localScale = Vector3.Lerp(targetScale, restScale, easeIn);
                canvasGroup.alpha = 1f - t;
                yield return null;
            }

            rectTransform.anchoredPosition = restAnchoredPos;
            rectTransform.localRotation = startRot;
            rectTransform.localScale = restScale;
            canvasGroup.alpha = 0f;
            slapCoroutine = null;
        }
    }
}
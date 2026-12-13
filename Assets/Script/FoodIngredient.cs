using UnityEngine;
using ProjectName.AI;

namespace ProjectName.Interactables
{
    public class FoodIngredient : MonoBehaviour
    {
        [Header("Ingredient Info")]
        [Tooltip("UI나 로그에 표시할 식재료 이름")]
        [SerializeField] private string ingredientName = "생선";

        [Tooltip("바구니에 넣었을 때 오르는 만족도 점수")]
        [SerializeField] private float satisfactionValue = 25f;

        [Header("Basket Shrink Settings")]
        [Tooltip("바구니 안에 들어갔을 때 줄어들 크기 배율 (예: 0.35 = 원래 크기의 35%)")]
        [Range(0.05f, 1f)]
        [SerializeField] private float basketScaleMultiplier = 0.35f;

        [Tooltip("체크 시 크로우 등에게 도난당할 때 바구니에서 작아진 크기 그대로 들고 갑니다. 해제 시 실제 원본 크기로 돌아갑니다.")]
        [SerializeField] private bool keepShrunkScaleWhenStolen = true;

        private RatAI ratAI;
        private BirdFlight birdFlight;
        private Collider itemCollider;

        private Vector3 originalLocalScale;
        private Vector3 originalWorldScale;
        private bool wasShrunkInBasket = false;

        public string IngredientName => ingredientName;
        public float SatisfactionValue => satisfactionValue;
        public float BasketScaleMultiplier => basketScaleMultiplier;

        /// <summary>
        /// 현재 바구니(basket_01) 내부 자식으로 포함되어 있는지 확인
        /// </summary>
        public bool IsInBasketHierarchy
        {
            get
            {
                if (transform.parent == null) return false;

                if (transform.parent.GetComponentInParent<BasketSatisfactionZone>() != null)
                    return true;

                Transform current = transform.parent;
                while (current != null)
                {
                    if (current.name.ToLower().Contains("basket"))
                        return true;
                    current = current.parent;
                }

                return false;
            }
        }

        /// <summary>
        /// 바구니가 아닌 외부 오브젝트(고양이 입, 크로우 등)에 직접 잡혀 있는지 확인
        /// </summary>
        public bool IsHeldByAnyHolder
        {
            get
            {
                if (transform.parent == null) return false;
                if (IsInBasketHierarchy) return false;
                return true;
            }
        }

        public bool IsHeldByCat => IsHeldByAnyHolder;

        /// <summary>
        /// 현재 바구니 점수로 합산 가능한 상태인지 판별
        /// </summary>
        public bool CanBeScored
        {
            get
            {
                if (!gameObject.activeInHierarchy) return false;
                if (IsHeldByAnyHolder) return false;

                if (!IsInBasketHierarchy && itemCollider != null && !itemCollider.enabled)
                    return false;

                // 쥐 또는 참새인 경우 기절(isDead)한 상태일 때만 점수 인정
                if (ratAI != null && !ratAI.isDead) return false;
                if (birdFlight != null && !birdFlight.isDead) return false;

                return true;
            }
        }

        private void Awake()
        {
            originalLocalScale = transform.localScale;
            originalWorldScale = transform.lossyScale;

            ratAI = GetComponent<RatAI>();
            birdFlight = GetComponent<BirdFlight>();
            itemCollider = GetComponent<Collider>();
            if (itemCollider == null)
            {
                itemCollider = GetComponentInChildren<Collider>();
            }
        }

        private void LateUpdate()
        {
            // 크로우나 고양이에게 잡혀 부모가 바뀐 동안 부모 스케일 때문에 크기가 뻥튀기되지 않도록 매 프레임 보정
            if (IsHeldByAnyHolder)
            {
                if (wasShrunkInBasket && keepShrunkScaleWhenStolen)
                {
                    SetDesiredWorldScale(originalWorldScale * basketScaleMultiplier);
                }
                else
                {
                    SetDesiredWorldScale(originalWorldScale);
                }
            }
        }

        /// <summary>
        /// 바구니 안에 들어왔을 때 설정된 배율만큼 크기를 축소
        /// </summary>
        public void ShrinkForBasket()
        {
            wasShrunkInBasket = true;
            SetDesiredWorldScale(originalWorldScale * basketScaleMultiplier);
        }

        /// <summary>
        /// 바구니 밖으로 나오거나 고양이/크로우에게 잡혔을 때 크기 처리
        /// </summary>
        public void RestoreOriginalScale()
        {
            if (IsHeldByAnyHolder)
            {
                // 크로우 등에게 낚아채인 상태라면 옵션에 따라 작아진 크기 유지 또는 실제 원본 월드 크기 적용
                if (wasShrunkInBasket && keepShrunkScaleWhenStolen)
                {
                    SetDesiredWorldScale(originalWorldScale * basketScaleMultiplier);
                }
                else
                {
                    wasShrunkInBasket = false;
                    SetDesiredWorldScale(originalWorldScale);
                }
                return;
            }

            // 바닥에 완전히 떨어진 경우 원래 로컬 스케일로 복구
            if (wasShrunkInBasket)
            {
                transform.localScale = originalLocalScale;
                wasShrunkInBasket = false;
            }
        }

        /// <summary>
        /// 부모 오브젝트의 스케일(lossyScale)을 역산하여 원하는 실제 월드 크기를 정확히 유지
        /// </summary>
        private void SetDesiredWorldScale(Vector3 desiredWorldScale)
        {
            if (transform.parent == null)
            {
                transform.localScale = desiredWorldScale;
                return;
            }

            Vector3 parentLossy = transform.parent.lossyScale;
            Vector3 adjustedLocal = new Vector3(
                Mathf.Abs(parentLossy.x) > 0.0001f ? desiredWorldScale.x / parentLossy.x : desiredWorldScale.x,
                Mathf.Abs(parentLossy.y) > 0.0001f ? desiredWorldScale.y / parentLossy.y : desiredWorldScale.y,
                Mathf.Abs(parentLossy.z) > 0.0001f ? desiredWorldScale.z / parentLossy.z : desiredWorldScale.z
            );

            if ((transform.localScale - adjustedLocal).sqrMagnitude > 0.00001f)
            {
                transform.localScale = adjustedLocal;
            }
        }
    }
}
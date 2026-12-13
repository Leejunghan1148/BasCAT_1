using System.Collections.Generic;
using UnityEngine;

namespace ProjectName.Interactables
{
    public class BasketSatisfactionZone : MonoBehaviour
    {
        [Tooltip("비워두면 씬의 BasketSatisfactionManager를 자동으로 찾습니다.")]
        [SerializeField] private BasketSatisfactionManager satisfactionManager;

        [Tooltip("바구니 센서 경계에서 이 거리(m) 이상 벗어나면 강제로 빠진 것으로 판정")]
        [SerializeField] private float exitGraceDistance = 0.25f;

        private Collider zoneCollider;
        private Transform basketRoot;
        private readonly HashSet<FoodIngredient> ingredientsInBasket = new HashSet<FoodIngredient>();
        private readonly List<FoodIngredient> cleanupBuffer = new List<FoodIngredient>();

        private bool IsBasketHeldByCat
        {
            get
            {
                if (basketRoot == null) return false;
                if (basketRoot.parent != null) return true;
                if (zoneCollider != null && !zoneCollider.enabled) return true;
                return false;
            }
        }

        private void Awake()
        {
            zoneCollider = GetComponent<Collider>();
            basketRoot = transform.parent != null ? transform.parent : transform;
        }

        private void Start()
        {
            if (satisfactionManager == null)
            {
                satisfactionManager = BasketSatisfactionManager.Instance;
            }
        }

        private void FixedUpdate()
        {
            bool heldByCat = IsBasketHeldByCat;

            if (heldByCat && basketRoot != null)
            {
                FoodIngredient[] childIngredients = basketRoot.GetComponentsInChildren<FoodIngredient>(false);
                bool added = false;
                for (int i = 0; i < childIngredients.Length; i++)
                {
                    if (childIngredients[i] != null && childIngredients[i].CanBeScored)
                    {
                        if (AddIngredientToBasket(childIngredients[i], false))
                        {
                            added = true;
                        }
                    }
                }
                if (added)
                {
                    NotifyManager();
                }
            }

            if (ingredientsInBasket.Count == 0) return;

            bool changed = false;
            cleanupBuffer.Clear();

            foreach (FoodIngredient item in ingredientsInBasket)
            {
                bool outside = !heldByCat && IsOutsideBasketZone(item.transform.position);

                if (item == null || !item.CanBeScored || outside)
                {
                    cleanupBuffer.Add(item);
                    changed = true;
                }
                else
                {
                    // 물기 해제 직후 스케일이 초기화되더라도 바구니 내부에서는 축소 상태 유지
                    item.ShrinkForBasket();
                }
            }

            if (changed)
            {
                for (int i = 0; i < cleanupBuffer.Count; i++)
                {
                    FoodIngredient removed = cleanupBuffer[i];
                    if (removed != null)
                    {
                        removed.RestoreOriginalScale();
                    }
                    ingredientsInBasket.Remove(removed);
                }
                NotifyManager();
            }
        }

        private bool AddIngredientToBasket(FoodIngredient ingredient, bool dampVelocity)
        {
            if (!ingredientsInBasket.Add(ingredient)) return false;

            ingredient.ShrinkForBasket();

            if (dampVelocity)
            {
                Rigidbody itemRb = ingredient.GetComponent<Rigidbody>();
                if (itemRb != null && !itemRb.isKinematic)
                {
                    itemRb.linearVelocity *= 0.2f;
                    itemRb.angularVelocity = Vector3.zero;
                }
            }

            return true;
        }

        private bool IsOutsideBasketZone(Vector3 itemWorldPos)
        {
            if (zoneCollider == null || !zoneCollider.enabled) return false;

            if (zoneCollider is BoxCollider || zoneCollider is SphereCollider || zoneCollider is CapsuleCollider ||
                (zoneCollider is MeshCollider mc && mc.convex))
            {
                Vector3 closest = zoneCollider.ClosestPoint(itemWorldPos);
                return Vector3.Distance(closest, itemWorldPos) > exitGraceDistance;
            }

            Bounds expandedBounds = zoneCollider.bounds;
            expandedBounds.Expand(exitGraceDistance * 2f);
            return !expandedBounds.Contains(itemWorldPos);
        }

        private void OnTriggerEnter(Collider other)
        {
            FoodIngredient ingredient = other.GetComponentInParent<FoodIngredient>();
            if (ingredient == null || !ingredient.CanBeScored) return;

            if (AddIngredientToBasket(ingredient, true))
            {
                Debug.Log($"바구니에 [{ingredient.IngredientName}] 담김 (+{ingredient.SatisfactionValue})");
                NotifyManager();
            }
        }

        private void OnTriggerStay(Collider other)
        {
            FoodIngredient ingredient = other.GetComponentInParent<FoodIngredient>();
            if (ingredient == null || !ingredient.CanBeScored) return;

            if (AddIngredientToBasket(ingredient, true))
            {
                Debug.Log($"바구니에 [{ingredient.IngredientName}] 담김 (+{ingredient.SatisfactionValue})");
                NotifyManager();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsBasketHeldByCat) return;

            FoodIngredient ingredient = other.GetComponentInParent<FoodIngredient>();
            if (ingredient == null) return;

            if (ingredientsInBasket.Remove(ingredient))
            {
                ingredient.RestoreOriginalScale();
                Debug.Log($"바구니에서 [{ingredient.IngredientName}] 빠짐 (-{ingredient.SatisfactionValue})");
                NotifyManager();
            }
        }

        private void NotifyManager()
        {
            if (satisfactionManager == null)
            {
                satisfactionManager = BasketSatisfactionManager.Instance;
            }

            if (satisfactionManager != null)
            {
                satisfactionManager.RecalculateFromIngredients(ingredientsInBasket);
            }
        }
    }
}
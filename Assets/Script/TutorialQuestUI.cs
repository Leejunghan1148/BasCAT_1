using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using ProjectName.Interactables;
using ProjectName.AI;

namespace ProjectName.UI
{
    public class TutorialQuestUI : MonoBehaviour
    {
        [Serializable]
        public class QuestRequirement
        {
            [Tooltip("UI에 표시할 이름 (예: 참새, 생선, 쥐)")]
            public string displayName;
            [Tooltip("수량 단위 (예: 마리, 개)")]
            public string unit = "마리";
            [Tooltip("필요 수량")]
            public int requiredCount = 1;
            [Tooltip("식재료 이름 또는 오브젝트 이름과 비교할 키워드 (소문자 기준)")]
            public string[] matchKeywords;
        }

        [Header("Manager Reference")]
        [SerializeField] private BasketSatisfactionManager satisfactionManager;

        [Header("Quest UI Elements")]
        [SerializeField] private TextMeshProUGUI questTitleText;
        [SerializeField] private TextMeshProUGUI questObjectiveText;
        [SerializeField] private TextMeshProUGUI questHintText;

        [Header("Quest Texts")]
        [SerializeField] private string questTitle = "[튜토리얼] 시장 털기 대작전";
        [SerializeField] private string inProgressHint = "재료를 모아 바구니에 넣으세요! (쥐는 우클릭 공격)";
        [SerializeField] private string completedHint = "모든 재료 수집 완료! 바구니를 물고 탈출하세요!";

        [Header("Tutorial Requirements")]
        [SerializeField]
        private List<QuestRequirement> requirements = new List<QuestRequirement>
        {
            new QuestRequirement
            {
                displayName = "참새",
                unit = "마리",
                requiredCount = 1,
                matchKeywords = new[] { "참새", "sparrow" }
            },
            new QuestRequirement
            {
                displayName = "생선",
                unit = "개",
                requiredCount = 2,
                matchKeywords = new[] { "생선", "fish" }
            },
            new QuestRequirement
            {
                displayName = "쥐",
                unit = "마리",
                requiredCount = 1,
                matchKeywords = new[] { "쥐", "rat" }
            }
        };

        public bool IsAllRequirementsMet { get; private set; } = false;

        private void Start()
        {
            if (satisfactionManager == null)
            {
                satisfactionManager = BasketSatisfactionManager.Instance;
            }

            if (satisfactionManager != null)
            {
                satisfactionManager.OnBasketContentsChanged += HandleBasketChanged;
                RefreshDisplay(satisfactionManager.CurrentIngredients);
            }
            else
            {
                RefreshDisplay(Array.Empty<FoodIngredient>());
            }
        }

        private void OnDestroy()
        {
            if (satisfactionManager != null)
            {
                satisfactionManager.OnBasketContentsChanged -= HandleBasketChanged;
            }
        }

        private void HandleBasketChanged(IReadOnlyList<FoodIngredient> ingredients)
        {
            RefreshDisplay(ingredients);
        }

        private void RefreshDisplay(IReadOnlyList<FoodIngredient> ingredients)
        {
            int[] currentCounts = new int[requirements.Count];

            for (int i = 0; i < ingredients.Count; i++)
            {
                FoodIngredient item = ingredients[i];
                if (item == null || !item.CanBeScored) continue;

                int matchedIndex = FindMatchingRequirementIndex(item);
                if (matchedIndex >= 0)
                {
                    currentCounts[matchedIndex]++;
                }
            }

            bool allCompleted = true;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();

            for (int i = 0; i < requirements.Count; i++)
            {
                QuestRequirement req = requirements[i];
                int count = currentCounts[i];
                bool itemDone = count >= req.requiredCount;

                if (!itemDone)
                {
                    allCompleted = false;
                }

                int shownCount = Mathf.Min(count, req.requiredCount);

                if (itemDone)
                {
                    sb.AppendLine($"<color=#66FF88>[완료] {req.displayName} : {shownCount} / {req.requiredCount}{req.unit}</color>");
                }
                else
                {
                    sb.AppendLine($"· {req.displayName} : {shownCount} / {req.requiredCount}{req.unit}");
                }
            }

            IsAllRequirementsMet = allCompleted;

            if (questTitleText != null)
            {
                questTitleText.text = allCompleted
                    ? $"<color=#66FF88>{questTitle} (완료)</color>"
                    : questTitle;
            }

            if (questObjectiveText != null)
            {
                questObjectiveText.text = sb.ToString().TrimEnd();
            }

            if (questHintText != null)
            {
                questHintText.text = allCompleted ? completedHint : inProgressHint;
            }
        }

        private int FindMatchingRequirementIndex(FoodIngredient item)
        {
            string ingName = string.IsNullOrWhiteSpace(item.IngredientName)
                ? string.Empty
                : item.IngredientName.Trim().ToLower();
            string objName = item.gameObject.name.ToLower();
            bool isRatComponent = item.GetComponent<RatAI>() != null;

            for (int i = 0; i < requirements.Count; i++)
            {
                QuestRequirement req = requirements[i];
                if (req.matchKeywords == null) continue;

                for (int k = 0; k < req.matchKeywords.Length; k++)
                {
                    string kw = req.matchKeywords[k].ToLower();
                    if (string.IsNullOrEmpty(kw)) continue;

                    // 쥐 오브젝트(RatAI 보유)는 생선 키워드와 섞이지 않도록 별도 처리
                    if (isRatComponent && (kw == "쥐" || kw == "rat"))
                        return i;

                    if (!string.IsNullOrEmpty(ingName) && ingName.Contains(kw))
                        return i;

                    if (string.IsNullOrEmpty(ingName) && objName.Contains(kw))
                        return i;
                }
            }

            return -1;
        }
    }
}
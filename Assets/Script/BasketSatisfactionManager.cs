using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

namespace ProjectName.Interactables
{
    public class BasketSatisfactionManager : MonoBehaviour
    {
        public static BasketSatisfactionManager Instance { get; private set; }

        [Header("Goal Settings")]
        [Tooltip("스테이지 클리어에 필요한 목표 만족도 수치")]
        [SerializeField] private float targetSatisfaction = 100f;

        [Header("UI References (선택 사항)")]
        [SerializeField] private Slider satisfactionSlider;
        [SerializeField] private TextMeshProUGUI satisfactionText;
        [SerializeField] private Image gaugeFillImage;
        [SerializeField] private GameObject goalAchievedBanner;

        [Header("Visual Settings")]
        [SerializeField] private Color normalGaugeColor = new Color(1f, 0.78f, 0.2f);
        [SerializeField] private Color completeGaugeColor = new Color(0.3f, 0.85f, 0.4f);
        [SerializeField] private float gaugeSmoothSpeed = 8f;

        [Header("Events")]
        public UnityEvent onGoalReached;
        public UnityEvent onGoalLost;

        private readonly List<FoodIngredient> currentIngredients = new List<FoodIngredient>();

        private float currentSatisfaction = 0f;
        private float displayedSatisfaction = 0f;
        private bool isGoalReached = false;

        public IReadOnlyList<FoodIngredient> CurrentIngredients => currentIngredients;
        public float CurrentSatisfaction => currentSatisfaction;
        public float TargetSatisfaction => targetSatisfaction;
        public bool IsGoalReached => isGoalReached;

        public event Action<IReadOnlyList<FoodIngredient>> OnBasketContentsChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (satisfactionSlider != null)
            {
                satisfactionSlider.minValue = 0f;
                satisfactionSlider.maxValue = targetSatisfaction;
                satisfactionSlider.value = 0f;
            }

            if (goalAchievedBanner != null)
            {
                goalAchievedBanner.SetActive(false);
            }

            UpdateUIImmediate();
        }

        private void Update()
        {
            if (satisfactionSlider != null)
            {
                displayedSatisfaction = Mathf.Lerp(displayedSatisfaction, currentSatisfaction, Time.deltaTime * gaugeSmoothSpeed);
                satisfactionSlider.value = displayedSatisfaction;
            }
        }

        public void RecalculateFromIngredients(IEnumerable<FoodIngredient> ingredients)
        {
            currentIngredients.Clear();
            float total = 0f;

            foreach (FoodIngredient item in ingredients)
            {
                if (item != null && item.CanBeScored)
                {
                    currentIngredients.Add(item);
                    total += item.SatisfactionValue;
                }
            }

            currentSatisfaction = total;
            RefreshStateAndText();
            OnBasketContentsChanged?.Invoke(currentIngredients);
        }

        private void RefreshStateAndText()
        {
            if (satisfactionText != null)
            {
                satisfactionText.text = $"만족도 : {Mathf.RoundToInt(currentSatisfaction)} / {Mathf.RoundToInt(targetSatisfaction)}";
            }

            bool reachedNow = currentSatisfaction >= targetSatisfaction;

            if (gaugeFillImage != null)
            {
                gaugeFillImage.color = reachedNow ? completeGaugeColor : normalGaugeColor;
            }

            if (reachedNow && !isGoalReached)
            {
                isGoalReached = true;
                if (goalAchievedBanner != null) goalAchievedBanner.SetActive(true);
                onGoalReached?.Invoke();
            }
            else if (!reachedNow && isGoalReached)
            {
                isGoalReached = false;
                if (goalAchievedBanner != null) goalAchievedBanner.SetActive(false);
                onGoalLost?.Invoke();
            }
        }

        private void UpdateUIImmediate()
        {
            displayedSatisfaction = currentSatisfaction;
            if (satisfactionSlider != null)
            {
                satisfactionSlider.maxValue = targetSatisfaction;
                satisfactionSlider.value = currentSatisfaction;
            }
            RefreshStateAndText();
        }
    }
}
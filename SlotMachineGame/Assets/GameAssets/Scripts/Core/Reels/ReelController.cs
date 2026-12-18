using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ReelController : MonoBehaviour
{
    [Header("Reel Slots (5 ordered top-to-bottom, index 2 is center)")]
    [SerializeField] private Image[] symbolImages;
    [SerializeField] private float symbolSpacing = 96f;

    [Header("Spin Animation")]
    [SerializeField] private float scrollSpeed = 1450f;
    [SerializeField] private float anticipationOffset = 18f;
    [SerializeField] private float anticipationDuration = 0.08f;
    [SerializeField] private float overshootDistance = 14f;
    [SerializeField] private float settleDuration = 0.18f;

    private RectTransform[] slotRects;
    private int[] slotSymbolIndices;
    private SlotSymbolData[] symbols;
    private int currentCenterSymbolIndex;
    private Coroutine spinCoroutine;
    private Coroutine highlightCoroutine;

    public bool IsSpinning { get; private set; }
    public int CurrentSymbolIndex => currentCenterSymbolIndex;

    public void Initialize(SlotSymbolData[] symbolCatalog, int initialCenterSymbolIndex)
    {
        symbols = symbolCatalog;
        CacheSlots();
        SetInitialDisplay(initialCenterSymbolIndex);
    }

    private void CacheSlots()
    {
        if (symbolImages == null) return;
        int count = symbolImages.Length;
        if (slotRects == null || slotRects.Length != count)
        {
            slotRects = new RectTransform[count];
            slotSymbolIndices = new int[count];
        }

        for (int i = 0; i < count; i++)
        {
            if (symbolImages[i] != null)
            {
                slotRects[i] = symbolImages[i].rectTransform;
                symbolImages[i].preserveAspect = true;
            }
        }
    }

    public void SetInitialDisplay(int centerSymbolIndex)
    {
        if (symbols == null || symbols.Length == 0 || symbolImages == null || symbolImages.Length == 0)
        {
            return;
        }

        CacheSlots();
        StopHighlight();

        int count = symbolImages.Length;
        int middle = count / 2;
        currentCenterSymbolIndex = PositiveMod(centerSymbolIndex, symbols.Length);

        for (int i = 0; i < count; i++)
        {
            int offsetFromCenter = middle - i; // top positive, bottom negative
            int symbolIndex = PositiveMod(currentCenterSymbolIndex + offsetFromCenter, symbols.Length);
            ApplySymbolToSlot(i, symbolIndex);

            if (slotRects[i] != null)
            {
                slotRects[i].anchoredPosition = new Vector2(0f, offsetFromCenter * symbolSpacing);
                slotRects[i].localScale = Vector3.one;
            }
        }
    }

    public void StartSpin(int targetSymbolIndex, float spinDuration, Action onStopped)
    {
        if (symbols == null || symbols.Length == 0 || symbolImages == null || symbolImages.Length == 0)
        {
            onStopped?.Invoke();
            return;
        }

        CacheSlots();
        StopHighlight();

        if (spinCoroutine != null)
        {
            StopCoroutine(spinCoroutine);
        }

        spinCoroutine = StartCoroutine(SpinRoutine(PositiveMod(targetSymbolIndex, symbols.Length), spinDuration, onStopped));
    }

    private IEnumerator SpinRoutine(int targetSymbolIndex, float spinDuration, Action onStopped)
    {
        IsSpinning = true;

        int count = symbolImages.Length;
        int middle = count / 2;
        float totalHeight = count * symbolSpacing;
        float halfHeight = totalHeight * 0.5f;
        float bottomLimit = -halfHeight;

        float[] baseY = new float[count];
        for (int i = 0; i < count; i++)
        {
            baseY[i] = (middle - i) * symbolSpacing;
        }

        // 1. Brief upward anticipation kick
        float elapsed = 0f;
        while (elapsed < anticipationDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / anticipationDuration);
            float offset = Mathf.Sin(t * Mathf.PI * 0.5f) * anticipationOffset;
            for (int i = 0; i < count; i++)
            {
                if (slotRects[i] != null)
                {
                    slotRects[i].anchoredPosition = new Vector2(0f, baseY[i] + offset);
                }
            }
            yield return null;
        }

        // 2. Fast vertical downward loop
        float scrollElapsed = 0f;
        float cyclePosition = anticipationOffset;
        int stepsShifted = 0;
        float nextSymbolStep = symbolSpacing;

        float[] currentY = new float[count];
        for (int i = 0; i < count; i++)
        {
            currentY[i] = baseY[i] + anticipationOffset;
        }

        while (scrollElapsed < spinDuration)
        {
            float dt = Time.deltaTime;
            scrollElapsed += dt;

            // Slight ease-in at start, steady high speed, subtle slow-down near the end
            float speedFactor = 1f;
            if (scrollElapsed < 0.12f)
            {
                speedFactor = Mathf.Lerp(0.45f, 1f, scrollElapsed / 0.12f);
            }
            else if (scrollElapsed > spinDuration - 0.25f)
            {
                float rem = Mathf.Clamp01((spinDuration - scrollElapsed) / 0.25f);
                speedFactor = Mathf.Lerp(0.4f, 1f, rem);
            }

            float deltaY = scrollSpeed * speedFactor * dt;
            cyclePosition += deltaY;

            for (int i = 0; i < count; i++)
            {
                currentY[i] -= deltaY;
                if (currentY[i] < bottomLimit)
                {
                    currentY[i] += totalHeight;
                    // Assign a random symbol as this slot wraps back to the top
                    int randomIndex = UnityEngine.Random.Range(0, symbols.Length);
                    ApplySymbolToSlot(i, randomIndex);
                }

                if (slotRects[i] != null)
                {
                    slotRects[i].anchoredPosition = new Vector2(0f, currentY[i]);
                }
            }

            if (cyclePosition >= nextSymbolStep)
            {
                stepsShifted++;
                nextSymbolStep += symbolSpacing;
            }

            yield return null;
        }

        // 3. Snap slot symbols so the requested target sits dead-center, then bounce-settle from slightly below
        currentCenterSymbolIndex = targetSymbolIndex;
        for (int i = 0; i < count; i++)
        {
            int offsetFromCenter = middle - i;
            int symbolIndex = PositiveMod(targetSymbolIndex + offsetFromCenter, symbols.Length);
            ApplySymbolToSlot(i, symbolIndex);

            if (slotRects[i] != null)
            {
                slotRects[i].anchoredPosition = new Vector2(0f, offsetFromCenter * symbolSpacing - overshootDistance);
            }
        }

        // 4. Crisp overshoot settle back to exact payline (y = 0)
        float settleElapsed = 0f;
        while (settleElapsed < settleDuration)
        {
            settleElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(settleElapsed / settleDuration);
            // Smooth spring-like return from -overshootDistance to 0 with slight rebound
            float offset = Mathf.Lerp(-overshootDistance, 0f, EaseOutBack(t));
            for (int i = 0; i < count; i++)
            {
                if (slotRects[i] != null)
                {
                    slotRects[i].anchoredPosition = new Vector2(0f, baseY[i] + offset);
                }
            }
            yield return null;
        }

        for (int i = 0; i < count; i++)
        {
            if (slotRects[i] != null)
            {
                slotRects[i].anchoredPosition = new Vector2(0f, baseY[i]);
            }
        }

        IsSpinning = false;
        spinCoroutine = null;
        onStopped?.Invoke();
    }

    public void SetHighlight(bool active)
    {
        StopHighlight();
        if (active && symbolImages != null && symbolImages.Length > 0)
        {
            highlightCoroutine = StartCoroutine(PulseCenterSymbol());
        }
    }

    public void StopHighlight()
    {
        if (highlightCoroutine != null)
        {
            StopCoroutine(highlightCoroutine);
            highlightCoroutine = null;
        }

        if (symbolImages == null) return;
        for (int i = 0; i < symbolImages.Length; i++)
        {
            if (symbolImages[i] != null)
            {
                symbolImages[i].rectTransform.localScale = Vector3.one;
                symbolImages[i].color = Color.white;
            }
        }
    }

    private IEnumerator PulseCenterSymbol()
    {
        int middle = symbolImages.Length / 2;
        Image centerImg = symbolImages[middle];
        if (centerImg == null) yield break;

        RectTransform rt = centerImg.rectTransform;
        float t = 0f;
        while (true)
        {
            t += Time.deltaTime * 6f;
            float scale = 1f + Mathf.Abs(Mathf.Sin(t)) * 0.14f;
            rt.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }
    }

    private void ApplySymbolToSlot(int slotIndex, int symbolIndex)
    {
        if (symbolImages[slotIndex] == null || symbols == null || symbolIndex < 0 || symbolIndex >= symbols.Length)
        {
            return;
        }

        slotSymbolIndices[slotIndex] = symbolIndex;
        symbolImages[slotIndex].sprite = symbols[symbolIndex].sprite;
        symbolImages[slotIndex].enabled = symbols[symbolIndex].sprite != null;
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float p = t - 1f;
        return 1f + c3 * p * p * p + c1 * p * p;
    }

    private static int PositiveMod(int value, int mod)
    {
        int result = value % mod;
        return result < 0 ? result + mod : result;
    }
}

using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class SlotMachineController : MonoBehaviour
{
    [Header("Economy & Bets")]
    [SerializeField] private int startingCredits = 500;
    [SerializeField] private int currentBet = 10;
    [SerializeField] private int[] betOptions = { 10, 50, 100 };

    [Header("Symbols (Seven, Cherry, Bell, Triple BAR)")]
    [SerializeField] private SlotSymbolData[] symbols;

    [Header("Reels & Timing")]
    [SerializeField] private ReelController[] reels;
    [SerializeField] private float[] reelStopDelays = { 1.0f, 1.45f, 1.9f };
    [SerializeField] private float leverReturnDelay = 0.25f;

    [Header("UI")]
    [SerializeField] private SlotUIManager uiManager;

    private int currentCredits;
    private int[] lastResult = new int[3];
    private bool isSpinning;
    private int totalWeight;

    public int CurrentCredits => currentCredits;
    public int CurrentBet => currentBet;
    public bool IsSpinning => isSpinning;
    public int[] LastResult => lastResult;

    private void Awake()
    {
        currentCredits = Mathf.Max(0, startingCredits);
        RecalculateTotalWeight();
    }

    private void Start()
    {
        if (reels != null)
        {
            // Match reference initial showcase: Bell / Cherry / Seven staggered cleanly
            int[] initialCenters = { 1, 2, 1 };
            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] != null)
                {
                    int startIdx = i < initialCenters.Length ? initialCenters[i] : 0;
                    reels[i].Initialize(symbols, startIdx);
                }
            }
        }

        if (uiManager != null)
        {
            uiManager.Initialize(this);
            uiManager.UpdateCredits(currentCredits);
            uiManager.UpdateBetSelection(currentBet);
            uiManager.ShowNeutralStatus("SELECT BET & SPIN!");
        }

        Debug.Log($"Slot Machine Ready! Credits: {currentCredits}G, Bet: {currentBet}G");
    }

    private void Update()
    {
        if (uiManager != null && uiManager.IsExitPopupOpen)
        {
            return;
        }

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null &&
            (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
        {
            Spin();
        }
        else if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            uiManager?.ShowExitPopup();
        }
#endif
    }

    public void SelectBet(int amount)
    {
        if (isSpinning) return;

        bool validBet = false;
        if (betOptions != null)
        {
            for (int i = 0; i < betOptions.Length; i++)
            {
                if (betOptions[i] == amount)
                {
                    validBet = true;
                    break;
                }
            }
        }

        if (!validBet) return;

        currentBet = amount;
        if (uiManager != null)
        {
            uiManager.UpdateBetSelection(currentBet);
            uiManager.ShowNeutralStatus($"BET SET TO {currentBet}G");
        }
    }

    public void Spin()
    {
        if (isSpinning) return;
        if (uiManager != null && uiManager.IsExitPopupOpen) return;

        if (symbols == null || symbols.Length == 0 || reels == null || reels.Length < 3)
        {
            Debug.LogError("SlotMachineController is missing symbols or 3 reel references.");
            return;
        }

        if (currentCredits < currentBet)
        {
            uiManager?.ShowInsufficientCredits(currentCredits, currentBet);
            Debug.LogWarning($"Insufficient credits! Have {currentCredits}G, need {currentBet}G.");
            return;
        }

        StartCoroutine(SpinSequence());
    }

    private IEnumerator SpinSequence()
    {
        isSpinning = true;

        // Clear any previous highlights and deduct bet
        for (int i = 0; i < reels.Length; i++)
        {
            reels[i]?.SetHighlight(false);
        }

        currentCredits -= currentBet;
        uiManager?.UpdateCredits(currentCredits);
        uiManager?.UpdateLastWin(0);
        uiManager?.SetControlsInteractable(false);
        uiManager?.SetLeverPulled(true);
        uiManager?.ShowSpinningStatus();

        // Roll final outcome for all 3 reels
        RecalculateTotalWeight();
        for (int i = 0; i < 3; i++)
        {
            lastResult[i] = PickWeightedSymbolIndex();
        }

        // Launch all 3 reels with staggered stop durations
        int reelsFinished = 0;
        for (int i = 0; i < 3; i++)
        {
            float delay = (reelStopDelays != null && i < reelStopDelays.Length)
                ? reelStopDelays[i]
                : 1.0f + i * 0.45f;

            int capturedResult = lastResult[i];
            if (reels[i] != null)
            {
                reels[i].StartSpin(capturedResult, delay, () => reelsFinished++);
            }
            else
            {
                reelsFinished++;
            }
        }

        // Wait a short beat then return lever up while reels continue spinning
        yield return new WaitForSeconds(leverReturnDelay);
        uiManager?.SetLeverPulled(false);

        while (reelsFinished < 3)
        {
            yield return null;
        }

        // Evaluate win/loss & payout
        PayoutResult payout = PayoutCalculator.Evaluate(lastResult, symbols, currentBet);

        Debug.Log($"Result: {symbols[lastResult[0]].displayName} | {symbols[lastResult[1]].displayName} | {symbols[lastResult[2]].displayName} -> {payout.message}");

        if (payout.isWin)
        {
            currentCredits += payout.winAmount;
            uiManager?.UpdateCredits(currentCredits);
            uiManager?.UpdateLastWin(payout.winAmount);
            uiManager?.ShowWinStatus(payout.message, payout.isJackpot);

            for (int i = 0; i < 3; i++)
            {
                if (payout.winningReels[i] && reels[i] != null)
                {
                    reels[i].SetHighlight(true);
                }
            }
        }
        else
        {
            uiManager?.ShowLossStatus(payout.message);
        }

        isSpinning = false;
        uiManager?.SetControlsInteractable(true);
    }

    private void RecalculateTotalWeight()
    {
        totalWeight = 0;
        if (symbols == null) return;
        for (int i = 0; i < symbols.Length; i++)
        {
            if (symbols[i] != null && symbols[i].weight > 0)
            {
                totalWeight += symbols[i].weight;
            }
        }
    }

    private int PickWeightedSymbolIndex()
    {
        if (symbols == null || symbols.Length == 0) return 0;
        if (totalWeight <= 0) return Random.Range(0, symbols.Length);

        int roll = Random.Range(0, totalWeight);
        int cumulative = 0;
        for (int i = 0; i < symbols.Length; i++)
        {
            int w = symbols[i] != null ? Mathf.Max(0, symbols[i].weight) : 0;
            cumulative += w;
            if (roll < cumulative)
            {
                return i;
            }
        }
        return symbols.Length - 1;
    }
}

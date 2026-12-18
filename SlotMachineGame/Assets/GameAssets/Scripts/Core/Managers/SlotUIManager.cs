using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SlotUIManager : MonoBehaviour
{
    [Header("HUD Text")]
    [SerializeField] private Text creditsText;
    [SerializeField] private Text currentBetText;
    [SerializeField] private Text statusText;
    [SerializeField] private Text lastWinText;

    [Header("Action Buttons")]
    [SerializeField] private Button spinButton;
    [SerializeField] private Button leverButton;
    [SerializeField] private Button bet10Button;
    [SerializeField] private Button bet50Button;
    [SerializeField] private Button bet100Button;
    [SerializeField] private Button exitButton;
    [SerializeField] private Button closeXButton;

    [Header("Bet Button Highlights")]
    [SerializeField] private Image bet10Image;
    [SerializeField] private Image bet50Image;
    [SerializeField] private Image bet100Image;
    [SerializeField] private Text bet10Text;
    [SerializeField] private Text bet50Text;
    [SerializeField] private Text bet100Text;
    [SerializeField] private Color selectedBetColor = new Color(1f, 0.78f, 0.12f, 1f);
    [SerializeField] private Color unselectedBetColor = new Color(0.15f, 0.23f, 0.54f, 1f);
    [SerializeField] private Color selectedBetTextColor = new Color(0.06f, 0.04f, 0.15f, 1f);
    [SerializeField] private Color unselectedBetTextColor = Color.white;

    [Header("Lever Visuals")]
    [SerializeField] private GameObject leverUpVisual;
    [SerializeField] private GameObject leverDownVisual;

    [Header("Exit Confirmation Popup")]
    [SerializeField] private GameObject exitPopupPanel;
    [SerializeField] private Button confirmYesButton;
    [SerializeField] private Button confirmNoButton;

    [Header("Status Colors")]
    [SerializeField] private Color neutralColor = new Color(0.95f, 0.95f, 1f, 1f);
    [SerializeField] private Color winColor = new Color(0.35f, 1f, 0.45f, 1f);
    [SerializeField] private Color jackpotColor = new Color(1f, 0.85f, 0.15f, 1f);
    [SerializeField] private Color lossColor = new Color(1f, 0.65f, 0.35f, 1f);
    [SerializeField] private Color warningColor = new Color(1f, 0.32f, 0.32f, 1f);

    private SlotMachineController controller;
    private Coroutine statusPopCoroutine;
    private Coroutine flashCreditsCoroutine;
    private Color defaultCreditsColor = Color.white;

    public bool IsExitPopupOpen => exitPopupPanel != null && exitPopupPanel.activeSelf;

    public void Initialize(SlotMachineController slotController)
    {
        controller = slotController;
        EnsureFontsAssigned();

        if (creditsText != null)
        {
            defaultCreditsColor = creditsText.color;
        }

        UnbindButtons();
        BindButtons();
        SetLeverPulled(false);
        HideExitPopup();
        UpdateLastWin(0);
    }

    private void OnDestroy()
    {
        UnbindButtons();
    }

    private void BindButtons()
    {
        if (spinButton != null) spinButton.onClick.AddListener(HandleSpinClicked);
        if (leverButton != null) leverButton.onClick.AddListener(HandleSpinClicked);
        if (bet10Button != null) bet10Button.onClick.AddListener(HandleBet10Clicked);
        if (bet50Button != null) bet50Button.onClick.AddListener(HandleBet50Clicked);
        if (bet100Button != null) bet100Button.onClick.AddListener(HandleBet100Clicked);
        if (exitButton != null) exitButton.onClick.AddListener(ShowExitPopup);
        if (closeXButton != null) closeXButton.onClick.AddListener(ShowExitPopup);
        if (confirmYesButton != null) confirmYesButton.onClick.AddListener(ConfirmExit);
        if (confirmNoButton != null) confirmNoButton.onClick.AddListener(HideExitPopup);
    }

    private void UnbindButtons()
    {
        if (spinButton != null) spinButton.onClick.RemoveListener(HandleSpinClicked);
        if (leverButton != null) leverButton.onClick.RemoveListener(HandleSpinClicked);
        if (bet10Button != null) bet10Button.onClick.RemoveListener(HandleBet10Clicked);
        if (bet50Button != null) bet50Button.onClick.RemoveListener(HandleBet50Clicked);
        if (bet100Button != null) bet100Button.onClick.RemoveListener(HandleBet100Clicked);
        if (exitButton != null) exitButton.onClick.RemoveListener(ShowExitPopup);
        if (closeXButton != null) closeXButton.onClick.RemoveListener(ShowExitPopup);
        if (confirmYesButton != null) confirmYesButton.onClick.RemoveListener(ConfirmExit);
        if (confirmNoButton != null) confirmNoButton.onClick.RemoveListener(HideExitPopup);
    }

    private void HandleSpinClicked() => controller?.Spin();
    private void HandleBet10Clicked() => controller?.SelectBet(10);
    private void HandleBet50Clicked() => controller?.SelectBet(50);
    private void HandleBet100Clicked() => controller?.SelectBet(100);

    public void UpdateCredits(int credits)
    {
        if (creditsText != null)
        {
            creditsText.text = $"{credits}G";
        }
    }

    public void UpdateBetSelection(int betAmount)
    {
        if (currentBetText != null)
        {
            currentBetText.text = $"BET: {betAmount}G";
        }

        ApplyBetButtonStyle(bet10Image, bet10Text, betAmount == 10);
        ApplyBetButtonStyle(bet50Image, bet50Text, betAmount == 50);
        ApplyBetButtonStyle(bet100Image, bet100Text, betAmount == 100);
    }

    private void ApplyBetButtonStyle(Image fillImage, Text labelText, bool isSelected)
    {
        if (fillImage != null)
        {
            fillImage.color = isSelected ? selectedBetColor : unselectedBetColor;
        }

        if (labelText != null)
        {
            labelText.color = isSelected ? selectedBetTextColor : unselectedBetTextColor;

            // Keep dark text razor-sharp on bright gold (avoid dark outline/shadow haloing)
            Shadow[] effects = labelText.GetComponents<Shadow>();
            for (int i = 0; i < effects.Length; i++)
            {
                effects[i].enabled = !isSelected;
            }
        }
    }

    public void UpdateLastWin(int winAmount)
    {
        if (lastWinText != null)
        {
            lastWinText.text = winAmount > 0 ? $"WIN: +{winAmount}G" : "WIN: 0G";
            lastWinText.color = winAmount > 0 ? jackpotColor : neutralColor;
        }
    }

    public void SetControlsInteractable(bool canSpin)
    {
        if (spinButton != null) spinButton.interactable = canSpin;
        if (leverButton != null) leverButton.interactable = canSpin;
        if (bet10Button != null) bet10Button.interactable = canSpin;
        if (bet50Button != null) bet50Button.interactable = canSpin;
        if (bet100Button != null) bet100Button.interactable = canSpin;
    }

    public void SetLeverPulled(bool pulled)
    {
        if (leverUpVisual != null) leverUpVisual.SetActive(!pulled);
        if (leverDownVisual != null) leverDownVisual.SetActive(pulled);
    }

    public void ShowNeutralStatus(string message)
    {
        ShowStatus(message, neutralColor, false);
    }

    public void ShowSpinningStatus()
    {
        ShowStatus("SPINNING...", neutralColor, false);
    }

    public void ShowWinStatus(string message, bool isJackpot)
    {
        ShowStatus(message, isJackpot ? jackpotColor : winColor, true);
    }

    public void ShowLossStatus(string message)
    {
        ShowStatus(message, lossColor, false);
    }

    public void ShowInsufficientCredits(int currentCredits, int requiredBet)
    {
        ShowStatus($"INSUFFICIENT CREDITS! NEED {requiredBet}G (HAVE {currentCredits}G)", warningColor, true);

        if (creditsText != null)
        {
            if (flashCreditsCoroutine != null)
            {
                StopCoroutine(flashCreditsCoroutine);
            }
            flashCreditsCoroutine = StartCoroutine(FlashCreditsWarning());
        }
    }

    private void ShowStatus(string message, Color color, bool popEffect)
    {
        if (statusText == null) return;

        statusText.text = message;
        statusText.color = color;

        if (statusPopCoroutine != null)
        {
            StopCoroutine(statusPopCoroutine);
            statusText.rectTransform.localScale = Vector3.one;
        }

        if (popEffect)
        {
            statusPopCoroutine = StartCoroutine(PopText(statusText.rectTransform));
        }
    }

    private IEnumerator PopText(RectTransform target)
    {
        float elapsed = 0f;
        const float duration = 0.35f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.18f;
            target.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }
        target.localScale = Vector3.one;
        statusPopCoroutine = null;
    }

    private IEnumerator FlashCreditsWarning()
    {
        for (int i = 0; i < 3; i++)
        {
            creditsText.color = warningColor;
            yield return new WaitForSeconds(0.12f);
            creditsText.color = defaultCreditsColor;
            yield return new WaitForSeconds(0.12f);
        }
        creditsText.color = defaultCreditsColor;
        flashCreditsCoroutine = null;
    }

    public void ShowExitPopup()
    {
        if (exitPopupPanel != null)
        {
            exitPopupPanel.SetActive(true);
        }
    }

    public void HideExitPopup()
    {
        if (exitPopupPanel != null)
        {
            exitPopupPanel.SetActive(false);
        }
    }

    public void ConfirmExit()
    {
        HideExitPopup();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void EnsureFontsAssigned()
    {
        Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (fallback == null) return;

        Text[] allTexts = FindObjectsByType<Text>(FindObjectsInactive.Include);
        for (int i = 0; i < allTexts.Length; i++)
        {
            if (allTexts[i] != null && allTexts[i].font == null)
            {
                allTexts[i].font = fallback;
            }
        }
    }
}

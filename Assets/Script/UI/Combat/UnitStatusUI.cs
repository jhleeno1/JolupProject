using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UnitStatusUI : MonoBehaviour
{
    [Header("References")]
    public Unit targetUnit;
    public TMP_Text statusText;
    public Image hpFillImage;
    public Image hpDamageFillImage;
    public Transform hpPulseTarget;

    [Header("Animation")]
    [SerializeField] private float hpFillLerpDuration = 0.12f;
    [SerializeField] private float hpDamageDelay = 0.18f;
    [SerializeField] private float hpDamageLerpDuration = 0.35f;
    [SerializeField] private float pulseScale = 1.08f;
    [SerializeField] private float pulseDuration = 0.18f;
    [SerializeField] private float deltaDisplayDuration = 0.9f;

    [Header("Colors")]
    [SerializeField] private Color hpHealthyColor = new Color(0.85f, 1f, 0.85f);
    [SerializeField] private Color hpDangerColor = new Color(1f, 0.45f, 0.45f);

    private Unit unit;
    private int lastKnownHp = -1;
    private int transientHpDelta;
    private float hpDeltaHideTime;
    private Coroutine hpFillCoroutine;
    private Coroutine hpDamageFillCoroutine;
    private Coroutine pulseCoroutine;

    private void Start()
    {
        if (unit != null)
        {
            return;
        }

        Unit resolvedUnit = targetUnit != null ? targetUnit : FindUnitInParents();
        BindUnit(resolvedUnit, true);
    }

    private void Update()
    {
        if (transientHpDelta == 0 || Time.unscaledTime < hpDeltaHideTime)
        {
            return;
        }

        transientHpDelta = 0;
        RefreshText();
    }

    private void OnDestroy()
    {
        if (unit != null)
        {
            unit.OnStatusChanged -= UpdateUI;
        }
    }

    public void SetTargetUnit(Unit newTargetUnit)
    {
        BindUnit(newTargetUnit, false);
    }

    private void UpdateUI()
    {
        if (unit == null)
        {
            return;
        }

        if (lastKnownHp < 0)
        {
            lastKnownHp = unit.currentHp;
            SetHpBarsImmediate(unit.currentHp, unit.maxHp);
        }

        if (unit.currentHp != lastKnownHp)
        {
            HandleHpChanged(lastKnownHp, unit.currentHp);
            lastKnownHp = unit.currentHp;
        }

        RefreshText();
    }

    private void HandleHpChanged(int previousHp, int currentHp)
    {
        float targetRatio = GetHpRatio(currentHp, unit.maxHp);

        if (hpFillCoroutine != null)
        {
            StopCoroutine(hpFillCoroutine);
        }

        if (hpDamageFillCoroutine != null)
        {
            StopCoroutine(hpDamageFillCoroutine);
        }

        transientHpDelta = currentHp - previousHp;
        hpDeltaHideTime = Time.unscaledTime + deltaDisplayDuration;

        if (currentHp < previousHp)
        {
            if (hpFillImage != null)
            {
                hpFillCoroutine = StartCoroutine(AnimateFillAmount(hpFillImage, hpFillImage.fillAmount, targetRatio, hpFillLerpDuration));
            }

            if (hpDamageFillImage != null)
            {
                hpDamageFillCoroutine = StartCoroutine(AnimateDelayedFillAmount(hpDamageFillImage, hpDamageFillImage.fillAmount, targetRatio, hpDamageDelay, hpDamageLerpDuration));
            }

            PlayPulse();
            return;
        }

        if (hpDamageFillImage != null)
        {
            hpDamageFillImage.fillAmount = targetRatio;
        }

        if (hpFillImage != null)
        {
            hpFillCoroutine = StartCoroutine(AnimateFillAmount(hpFillImage, hpFillImage.fillAmount, targetRatio, hpFillLerpDuration));
        }
    }

    private void RefreshText()
    {
        if (unit == null || statusText == null)
        {
            return;
        }

        string defendingText = unit.isDefending ? "\n<color=#FFD700>[Defending]</color>" : "";
        string hpColorHex = ColorUtility.ToHtmlStringRGB(Color.Lerp(hpDangerColor, hpHealthyColor, GetHpRatio(unit.currentHp, unit.maxHp)));

        statusText.text =
            $"<color=#{hpColorHex}>HP: {unit.currentHp} / {unit.maxHp}{BuildHpDeltaText()}</color>\n" +
            $"Fatigue: {FatigueDisplayFormatter.FormatTokenValue(unit.currentFatigue)} / {FatigueDisplayFormatter.FormatTokenValue(unit.maxFatigue)}\n" +
            $"Flow: {Mathf.Max(0, unit.currentFlow)}{defendingText}";
    }

    private string BuildHpDeltaText()
    {
        if (transientHpDelta == 0 || Time.unscaledTime >= hpDeltaHideTime)
        {
            return "";
        }

        string deltaColor = transientHpDelta < 0 ? "#FF6B6B" : "#7CFF7C";
        string sign = transientHpDelta > 0 ? "+" : "";
        return $" <color={deltaColor}>({sign}{transientHpDelta})</color>";
    }

    private void SetHpBarsImmediate(int currentHp, int maxHp)
    {
        float ratio = GetHpRatio(currentHp, maxHp);

        if (hpFillImage != null)
        {
            hpFillImage.fillAmount = ratio;
        }

        if (hpDamageFillImage != null)
        {
            hpDamageFillImage.fillAmount = ratio;
        }
    }

    private float GetHpRatio(int currentHp, int maxHp)
    {
        if (maxHp <= 0)
        {
            return 0f;
        }

        return Mathf.Clamp01((float)currentHp / maxHp);
    }

    private Unit FindUnitInParents()
    {
        Unit[] units = GetComponentsInParent<Unit>();
        foreach (Unit candidate in units)
        {
            if (candidate.GetType() != typeof(Unit))
            {
                return candidate;
            }
        }

        return null;
    }

    private void BindUnit(Unit newUnit, bool logWarningIfMissing)
    {
        if (unit == newUnit && unit != null)
        {
            UpdateUI();
            return;
        }

        if (unit != null)
        {
            unit.OnStatusChanged -= UpdateUI;
        }

        unit = newUnit;
        targetUnit = newUnit;
        lastKnownHp = -1;
        transientHpDelta = 0;
        hpDeltaHideTime = 0f;

        if (unit == null)
        {
            if (logWarningIfMissing)
            {
                Debug.LogWarning($"[UnitStatusUI] {gameObject.name} could not find a Unit. Assign Target Unit in the Inspector or place this UI under a Unit_Player/Unit_Enemy object.");
            }

            return;
        }

        SetHpBarsImmediate(unit.currentHp, unit.maxHp);
        unit.OnStatusChanged += UpdateUI;
        UpdateUI();
    }

    private void PlayPulse()
    {
        Transform target = GetPulseTarget();
        if (target == null)
        {
            return;
        }

        if (pulseCoroutine != null)
        {
            StopCoroutine(pulseCoroutine);
        }

        pulseCoroutine = StartCoroutine(PulseCoroutine(target));
    }

    private Transform GetPulseTarget()
    {
        if (hpPulseTarget != null)
        {
            return hpPulseTarget;
        }

        if (statusText != null)
        {
            return statusText.transform;
        }

        return transform;
    }

    private IEnumerator AnimateFillAmount(Image image, float startFill, float targetFill, float duration)
    {
        if (image == null)
        {
            yield break;
        }

        if (duration <= 0f)
        {
            image.fillAmount = targetFill;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            image.fillAmount = Mathf.Lerp(startFill, targetFill, t);
            yield return null;
        }

        image.fillAmount = targetFill;
    }

    private IEnumerator AnimateDelayedFillAmount(Image image, float startFill, float targetFill, float delay, float duration)
    {
        if (image == null)
        {
            yield break;
        }

        if (delay > 0f)
        {
            yield return new WaitForSecondsRealtime(delay);
        }

        yield return AnimateFillAmount(image, startFill, targetFill, duration);
    }

    private IEnumerator PulseCoroutine(Transform target)
    {
        Vector3 baseScale = target.localScale;
        Vector3 peakScale = baseScale * pulseScale;
        float halfDuration = Mathf.Max(0.01f, pulseDuration * 0.5f);
        float elapsed = 0f;

        while (elapsed < halfDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / halfDuration);
            target.localScale = Vector3.Lerp(baseScale, peakScale, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / halfDuration);
            target.localScale = Vector3.Lerp(peakScale, baseScale, t);
            yield return null;
        }

        target.localScale = baseScale;
        pulseCoroutine = null;
    }
}

using System.Collections;
using ProtectThatLetter.Definitions;
using ProtectThatLetter.Managers;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class GuideTextController : MonoBehaviour {
    [Header("Display Settings")]
    [SerializeField] private float fadeDuration = 0.8f; 

    private TextMeshProUGUI textMesh;
    private Coroutine fadeCoroutine;

    private void Awake() {
        textMesh = GetComponent<TextMeshProUGUI>();
    }

    public void ShowGuide() {
        gameObject.SetActive(true);
        Color c = textMesh.color;
        c.a = 1f;
        textMesh.color = c;
    }

    public void ShowGuideWithId(string id)
    {
        gameObject.SetActive(true);

        if (textMesh != null)
        {
            Color startColor = textMesh.color;
            startColor.a = 0f;
            textMesh.color = startColor;
        }

        if (LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.GetLocalizedString(id, (localizedText) =>
            {
                if (textMesh != null)
                {
                    textMesh.text = localizedText;
                }
            });
        }
        else if (textMesh != null)
        {
            textMesh.text = id;
        }

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(RoutineFadeIn());
    }

    public void HideGuideWithFade()
    {
        if (!gameObject.activeInHierarchy) return;

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(RoutineFadeOut());
    }

    private IEnumerator RoutineFadeIn()
    {
        if (textMesh == null) yield break;

        float elapsed = 0f;
        Color color = textMesh.color;
        color.a = 0f;
        textMesh.color = color;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            color.a = Mathf.Clamp01(elapsed / fadeDuration);
            textMesh.color = color;
            yield return null;
        }

        color.a = 1f;
        textMesh.color = color;
        fadeCoroutine = null;
    }

    private IEnumerator RoutineFadeOut()
    {
        if (textMesh == null) yield break;

        float elapsed = 0f;
        Color color = textMesh.color;
        float startAlpha = color.a;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            color.a = Mathf.Lerp(startAlpha, 0f, elapsed / fadeDuration);
            textMesh.color = color;
            yield return null;
        }

        color.a = 0f;
        textMesh.color = color;
        gameObject.SetActive(false);
        fadeCoroutine = null;
    }
}
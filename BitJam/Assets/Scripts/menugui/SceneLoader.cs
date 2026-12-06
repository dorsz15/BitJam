using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }

    [Header("Loading UI")]
    [SerializeField] private GameObject loadingScreenRoot;
    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text progressText;

    [Header("Transition Settings")]
    [SerializeField] private float minDisplayTime = 0.25f;
    [SerializeField] private float barSmoothSpeed = 8f;

    private bool _isLoading;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (loadingScreenRoot != null)
            loadingScreenRoot.SetActive(false);
    }

    public void LoadScene(string sceneName)
    {
        if (_isLoading || string.IsNullOrWhiteSpace(sceneName))
            return;

        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        _isLoading = true;

        if (loadingScreenRoot != null)
            loadingScreenRoot.SetActive(true);

        SetProgressUI(0f);

        float elapsed = 0f;
        float displayedProgress = 0f;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            _isLoading = false;
            if (loadingScreenRoot != null)
                loadingScreenRoot.SetActive(false);
            yield break;
        }

        op.allowSceneActivation = false;

        while (!op.isDone)
        {
            elapsed += Time.unscaledDeltaTime;

            // Unity stops async load progress at 0.9 until scene activation is allowed
            float targetProgress = Mathf.Clamp01(op.progress / 0.9f);
            displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, barSmoothSpeed * Time.unscaledDeltaTime);
            SetProgressUI(displayedProgress);

            if (op.progress >= 0.9f && displayedProgress >= 0.99f && elapsed >= minDisplayTime)
            {
                SetProgressUI(1f);
                op.allowSceneActivation = true;
            }

            yield return null;
        }

        if (loadingScreenRoot != null)
            loadingScreenRoot.SetActive(false);

        _isLoading = false;
    }

    private void SetProgressUI(float value)
    {
        if (progressBar != null)
            progressBar.value = value;

        if (progressText != null)
            progressText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }
}
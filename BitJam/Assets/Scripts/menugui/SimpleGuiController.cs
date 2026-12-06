using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace Game.UI
{
    public class SimpleGuiController : MonoBehaviour // lekki sterownik ekranów GUI, niezależny od logiki gry
    {
        [Header("Scena")]
        [SerializeField] private string gameplaySceneName = "GameScene";

        [Header("Wszystkie ekrany / panele GUI")]
        [SerializeField] private GameObject[] screens; // wrzucasz tu wszystkie panele (Main, Options, Credits itd.)

        [Header("Domyślny ekran na start")]
        [SerializeField] private GameObject initialScreen;

        private const string VolumeKey = "MasterVolume";
        private Slider soundManager; // opcjonalny SoundManager, jeśli masz w scenie obiekt z metodą SetVolume(float)

        private MonoBehaviour SoundManager => soundManager != null ? soundManager.GetComponent<MonoBehaviour>() : null;
        

        private void Awake()
        {
            AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 1f); // wczytuje głośność niezależnie od reszty gry
            OpenScreen(initialScreen != null ? initialScreen : GetFirstScreen());
        }

        public void OpenScreen(GameObject targetScreen) // przełącza aktywny ekran bez ruszania reszty kodu
        {
            if (screens == null) return;

            for (int i = 0; i < screens.Length; i++)
            {
                GameObject screen = screens[i];
                if (screen == null) continue;
                screen.SetActive(screen == targetScreen);
            }
        }

        public void LoadGameplay() // start gry — nie dotyka innych systemów, po prostu ładuje scenę
        {
            if (string.IsNullOrWhiteSpace(gameplaySceneName)) return;
            SceneManager.LoadScene(gameplaySceneName);
        }

        public void SetMasterVolume(float volume) // podpinasz pod OnValueChanged na Sliderze
        {
            float clamped = Mathf.Clamp01(volume);
            AudioListener.volume = clamped;
            PlayerPrefs.SetFloat(VolumeKey, clamped);
        }

        public void QuitApplication() // wyjście z gry
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private GameObject GetFirstScreen()
        {
            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i] != null) return screens[i];
            }
            return null;
        }
        public void OnVolumeChanged(float value)
    {
        float clamped = Mathf.Clamp01(value);
        ApplyVolume(clamped);
        PlayerPrefs.SetFloat(VolumeKey, clamped);
    }

    private void ApplyVolume(float value)
    {
        AudioListener.volume = value;

        if (soundManager != null)
        {
            // jeśli w Twoim SoundManagerze jest metoda SetVolume(float), zawoła ją automatycznie bez błędu gdy jej nie ma
            soundManager.SendMessage("SetVolume", value, SendMessageOptions.DontRequireReceiver);
        }
    }
    }
}
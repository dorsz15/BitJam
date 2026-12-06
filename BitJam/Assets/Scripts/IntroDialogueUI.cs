using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IntroDialogueUI : MonoBehaviour
{
    [Serializable]
    public struct DialogueLine
    {
        public Sprite portraitOrImage;
        public Sprite secondarySprite;
        [TextArea(2, 5)]
        public string text;
    }

    [Header("Ca³y Canvas do ukrycia po zamkniêciu")]
    [SerializeField] private Canvas dialogueCanvas;

    [Header("Elementy UI w chmurce")]
    [SerializeField] private Image secondaryImage;
    [SerializeField] private Image portraitImage;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text nextButtonLabel;
    [Tooltip("Opcjonalny przycisk X do natychmiastowego zamkniêcia ca³ego tutoriala")]
    [SerializeField] private Button closeButton;

    [Header("Rozmowa na start")]
    [SerializeField] private bool showOnStart = true;
    [SerializeField]
    private List<DialogueLine> lines = new List<DialogueLine>
    {
        new DialogueLine
        {
            text = "Poruszasz siê po siatce za pomoc¹ klawiszy W, S, A, D (przód, ty³, lewo, prawo)."
        },
        new DialogueLine
        {
            text = "OdnalejdŸ wyjœcia na mapie, zanim stamina w Unified Bar siê wyczerpie."
        },
        new DialogueLine
        {
            text = "Uwa¿aj na wejœcia na kolce i czarne kafelki."
        },
        new DialogueLine
        {
            text = "Planuj trasê z g³ow¹!"
        }
    };

    private int _index;

    private void Awake()
    {
        if (dialogueCanvas == null)
            dialogueCanvas = GetComponentInParent<Canvas>();

        if (prevButton != null)
            prevButton.onClick.AddListener(PreviousLine);

        if (nextButton != null)
            nextButton.onClick.AddListener(NextOrClose);

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseDialogue);
    }

    private void Start()
    {
        if (showOnStart && lines.Count > 0)
        {
            OpenDialogue(0);
        }
        else
        {
            CloseDialogue();
        }
    }

    public void OpenDialogue(int startIndex = 0)
    {
        if (lines == null || lines.Count == 0)
            return;

        _index = Mathf.Clamp(startIndex, 0, lines.Count - 1);

        if (dialogueCanvas != null)
            dialogueCanvas.gameObject.SetActive(true);

        RefreshUI();
    }

    public void NextOrClose()
    {
        if (_index < lines.Count - 1)
        {
            _index++;
            RefreshUI();
        }
        else
        {
            CloseDialogue();
        }
    }

    public void PreviousLine()
    {
        if (_index > 0)
        {
            _index--;
            RefreshUI();
        }
    }

    public void CloseDialogue()
    {
        if (dialogueCanvas != null)
            dialogueCanvas.gameObject.SetActive(false);
        else
            gameObject.SetActive(false);
    }

    private void RefreshUI()
    {
        DialogueLine current = lines[_index];

        if (dialogueText != null)
            dialogueText.text = current.text;

        if (portraitImage != null)
        {
            if (current.portraitOrImage != null)
                portraitImage.sprite = current.portraitOrImage;

            portraitImage.gameObject.SetActive(portraitImage.sprite != null);
        }

        if (secondaryImage != null)
        {
            if (current.secondarySprite != null)
                secondaryImage.sprite = current.secondarySprite;

            secondaryImage.gameObject.SetActive(secondaryImage.sprite != null);
        }

        if (prevButton != null)
            prevButton.interactable = _index > 0;

        if (nextButtonLabel != null)
            nextButtonLabel.text = _index < lines.Count - 1 ? "Dalej" : "Zamknij";
    }
}
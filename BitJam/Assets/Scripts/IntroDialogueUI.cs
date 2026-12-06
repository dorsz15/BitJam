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
        [TextArea(2, 5)]
        public string text;
    }

    [Header("Elementy UI")]
    [SerializeField] private GameObject dialogueRoot;
    [SerializeField] private Image portraitImage;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text nextButtonLabel;

    [Header("Rozmowa na start")]
    [SerializeField] private bool showOnStart = true;
    [SerializeField] private List<DialogueLine> lines = new List<DialogueLine>();

    private int _index;

    private void Awake()
    {
        if (prevButton != null)
            prevButton.onClick.AddListener(PreviousLine);

        if (nextButton != null)
            nextButton.onClick.AddListener(NextOrClose);
    }

    private void Start()
    {
        if (showOnStart && lines.Count > 0)
        {
            OpenDialogue(0);
        }
        else if (dialogueRoot != null)
        {
            dialogueRoot.SetActive(false);
        }
    }

    public void OpenDialogue(int startIndex = 0)
    {
        if (lines == null || lines.Count == 0)
            return;

        _index = Mathf.Clamp(startIndex, 0, lines.Count - 1);

        if (dialogueRoot != null)
            dialogueRoot.SetActive(true);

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
        if (dialogueRoot != null)
            dialogueRoot.SetActive(false);
    }

    private void RefreshUI()
    {
        DialogueLine current = lines[_index];

        if (dialogueText != null)
            dialogueText.text = current.text;

        if (portraitImage != null)
        {
            portraitImage.sprite = current.portraitOrImage;
            portraitImage.gameObject.SetActive(current.portraitOrImage != null);
        }

        if (prevButton != null)
            prevButton.interactable = _index > 0;

        if (nextButtonLabel != null)
            nextButtonLabel.text = _index < lines.Count - 1 ? "Dalej" : "Zamknij";
    }
}
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class CardSelectionUI : MonoBehaviour
{
    [SerializeField] private CardManager cards;
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Transform cardContainer;
    [SerializeField] private CardView cardViewPrefab;
    [SerializeField] private TMP_Text titleText;

    private readonly List<CardView> views = new();
    private bool isOpen;
    private float previousTimeScale;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    public static int LastSelectionFrame { get; private set; } = -1;

    private void Awake()
    {
        if (cards == null || panelRoot == null || cardContainer == null || cardViewPrefab == null ||
            !cardViewPrefab.IsConfigured || panelRoot == gameObject || transform.IsChildOf(panelRoot.transform))
        {
            Debug.LogError("CardSelectionUI needs its manager, a separate panel, container and configured CardView prefab.", this);
            enabled = false;
            return;
        }
        panelRoot.SetActive(false);
    }

    private void OnEnable()
    {
        if (cards != null) cards.OfferReady += Open;
    }

    private void OnDisable()
    {
        if (cards != null) cards.OfferReady -= Open;
        Close();
    }

    private void Open(IReadOnlyList<CardDefinition> offer)
    {
        foreach (CardView view in views)
        {
            if (view != null) Destroy(view.gameObject);
        }
        views.Clear();

        foreach (CardDefinition card in offer)
        {
            CardView view = Instantiate(cardViewPrefab, cardContainer);
            view.Bind(card, cards.GetStacks(card), Choose);
            views.Add(view);
        }

        if (titleText != null) titleText.text = "Choose a card";
        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        isOpen = true;
        panelRoot.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (EventSystem.current != null && views.Count > 0)
            EventSystem.current.SetSelectedGameObject(views[0].Button.gameObject);
        else if (EventSystem.current == null)
            Debug.LogWarning("Card selection needs an EventSystem for input.", this);
    }

    private void Choose(CardDefinition card)
    {
        if (!isOpen) return;
        foreach (CardView view in views) view.Button.interactable = false;
        LastSelectionFrame = Time.frameCount;
        Close();
        cards.Pick(card);
    }

    private void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        panelRoot.SetActive(false);
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }
}

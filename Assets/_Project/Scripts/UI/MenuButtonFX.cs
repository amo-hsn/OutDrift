using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// =============================================================
// MenuButtonFX
// PURPOSE: The sci-fi look of a Main Menu button. While the button is
//          selected (keyboard / gamepad) or the mouse is over it, its frame
//          turns rose-pink, its label brightens, and a small pointer (a line
//          with a glowing dot) appears on its left, like the menu reference.
//          Hovering with the mouse also selects it, so only one button is
//          ever highlighted.
// ATTACH TO: each button of the Main Menu column (Start, Multiplayer, Shop,
//            Controls, Quit) and the panel buttons (Buy, Back) in MainMenu.
// NEEDS: Button + Image on the same object; a TMP label child.
// =============================================================
[RequireComponent(typeof(Button))]
public class MenuButtonFX : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    [SerializeField] private Image frame;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite selectedSprite;
    [SerializeField] private TMP_Text label;
    [SerializeField] private GameObject pointer;
    [SerializeField] private Color normalText = new Color32(0xE6, 0xE8, 0xF2, 0xFF);
    [SerializeField] private Color selectedText = new Color32(0xFF, 0xF0, 0xF8, 0xFF);

    private Button button;

    void Awake()
    {
        button = GetComponent<Button>();
        Show(false);
    }

    void OnEnable() => Show(EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject);

    public void OnSelect(BaseEventData e)
    {
        // A soft tick when the highlight moves (not on the menu's first automatic selection).
        if (Time.timeSinceLevelLoad > 0.3f) AudioManager.Play(Sfx.UiHover);
        Show(true);
    }
    public void OnDeselect(BaseEventData e) => Show(false);

    public void OnPointerEnter(PointerEventData e)
    {
        if (button.interactable && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    void Show(bool selected)
    {
        if (frame != null) frame.sprite = selected ? selectedSprite : normalSprite;
        if (label != null) label.color = selected ? selectedText : normalText;
        if (pointer != null) pointer.SetActive(selected);
    }
}

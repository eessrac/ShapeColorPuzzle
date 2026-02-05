using UnityEngine;
using UnityEngine.UI;

public class PuzzleItem : MonoBehaviour
{
    public ColorType colorType;
    public ShapeType shapeType;

    [HideInInspector] public int row;
    [HideInInspector] public int col;

    [Header("Refs")]
    public Image backgroundImage;
    public Image shapeImage;

    [Header("Click")]
    public Button button; // PuzzleItem üzerindeki Button

    private GridManager gridManager; // kime haber verecek?

    public void Init(GridManager manager, int r, int c)
    {
        gridManager = manager;
        row = r;
        col = c;

        // Button referansý yoksa otomatik çek
        if (button == null) button = GetComponent<Button>();

        // Güvenli þekilde listener ekle
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnClicked);
        }
    }

    void OnClicked()
    {
        if (gridManager != null)
            gridManager.OnItemClicked(this);
    }

    public void SetVisual(Color bgColor, Sprite shapeSprite, Color shapeColor)
    {
        // Grid’de arka plan butonu gösterilmez
        if (backgroundImage != null)
            backgroundImage.color = new Color(1f, 1f, 1f, 0f); // tamamen þeffaf

        if (shapeImage != null)
        {
            shapeImage.sprite = shapeSprite;
            shapeImage.color = shapeColor;   //  þekil taþýn rengi olacak
            shapeImage.preserveAspect = true;
        }
    }

    public void SetInteractable(bool value)
    {
        if (button == null) button = GetComponent<Button>();
        if (button != null) button.interactable = value;
    }
}
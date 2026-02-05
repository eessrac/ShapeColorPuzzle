using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GridManager : MonoBehaviour
{
    /* UI LAYOUT AYARLARI
       Grid’in kaç satýr-sütun olursa olsun
       belirlenen panel içine sýðmasýný saðlar */

    [Header("UI Layout")]
    public GridLayoutGroup gridLayout;     // GridLayoutGroup bulunan obje (GridParent)
    public RectTransform gridArea;         // Grid'in yerleþeceði alan (BoardArea)
    public Vector2 spacing = new Vector2(10, 10);
    public Vector2 padding = new Vector2(20, 20);

    /* ÞEKÝL SPRITE'LARI
       ShapeType enum'u ile eþleþtirilecek */

    [Header("Shape Sprites")]
    public Sprite squareSprite;
    public Sprite circleSprite;
    public Sprite starSprite;
    public Sprite diamondSprite;
    public Sprite pentagonSprite;

    private Dictionary<ShapeType, Sprite> shapeSpriteMap;

    /* TARGET UI
       Üstte gösterilen hedef renk ve þekil */

    [Header("Target UI")]
    public Image targetColorImage;
    public Image targetShapeImage;

    /* SCORE UI */

    [Header("Score UI")]
    public TMPro.TextMeshProUGUI scoreText;

    [Header("Scoring")]
    public int scorePerCorrect = 10;
    private int score = 0;

    /* HEDEF BÝLGÝLERÝ */

    private ColorType targetColorType;
    private ShapeType targetShapeType;

    /*  GRID AYARLARI
       Inspector’dan deðiþtirilebilir */

    [Header("Grid Settings")]
    public int rows = 3;
    public int cols = 3;

    /* REFERNSLAR */

    [Header("References")]
    public Transform gridParent;            // PuzzleItem’larýn parent’ý
    public PuzzleItem puzzleItemPrefab;

    private Dictionary<ColorType, Color> colorMap;
    private PuzzleItem[,] grid;

    /* 
       AWAKE
       Sabit map’leri burada kuruyorum */

    void Awake()
    {
        // ColorType -- Unity Color eþlemesi
        colorMap = new Dictionary<ColorType, Color>()
        {
            { ColorType.Red, Color.red },
            { ColorType.Yellow, Color.yellow },
            { ColorType.Blue, Color.blue },
            { ColorType.Green, Color.green }
        };

        // ShapeType -- Sprite eþlemesi
        shapeSpriteMap = new Dictionary<ShapeType, Sprite>()
        {
            { ShapeType.Square, squareSprite },
            { ShapeType.Circle, circleSprite },
            { ShapeType.Star, starSprite },
            { ShapeType.Diamond, diamondSprite },
            { ShapeType.Pentagon, pentagonSprite }
        };
    }

    /*
       START
       Oyun baþlangýç akýþý */

    void Start()
    {
        GenerateGrid();            // Grid’i oluþtur
        SetTargetFromTopRow();     // Hedefi üst satýrdan seç (garanti olsun diye)
        UpdateScoreUI();           // Skoru UI’a yaz
    }

    /* 
       SCORE GÜNCELLEME */

    void UpdateScoreUI()
    {
        if (scoreText != null)
            scoreText.text = $"Score: {score}";
    }

    /*
       GRID OLUÞTURMA */

    public void GenerateGrid()
    {
        // Grid boyutuna göre hücreleri otomatik hesaplar
        ApplyGridLayout();

        // Önce eski item’larý temizliyorum
        for (int i = gridParent.childCount - 1; i >= 0; i--)
            Destroy(gridParent.GetChild(i).gameObject);

        grid = new PuzzleItem[rows, cols];

        // Grid’i satýr-sütun mantýðýyla dolduruyorum
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                var item = Instantiate(puzzleItemPrefab, gridParent);

                item.Init(this, r, c);
                item.SetInteractable(r == 0);   // Sadece üst satýr týklanabilir

                item.colorType = RandomColorType();
                item.shapeType = RandomShapeType();

                Color tileColor = colorMap[item.colorType];
                item.SetVisual(tileColor, shapeSpriteMap[item.shapeType], tileColor);

                grid[r, c] = item;
            }
        }

        RebuildLayoutOrder();
    }

    /* 
       ITEM TIKLAMA MANTIÐI */

    public void OnItemClicked(PuzzleItem item)
    {
        // Sadece üst satýr týklanabilir
        if (item == null || item.row != 0)
            return;

        bool colorMatch = item.colorType == targetColorType;
        bool shapeMatch = item.shapeType == targetShapeType;

        // Ne renk ne þekil uyuyorsa iþlem yapmak
        if (!colorMatch && !shapeMatch)
            return;

        score += scorePerCorrect;
        UpdateScoreUI();

        // Sadece renk tuttuysa þekli deðiþtiriyorum
        if (colorMatch && !shapeMatch)
        {
            targetShapeType = item.shapeType;
        }
        // Sadece þekil tuttuysa rengi deðiþtiriyorum
        else if (!colorMatch && shapeMatch)
        {
            targetColorType = item.colorType;
        }
        // Ýkisi de tuttuyorsa tamamen yeni hedef veriyorum
        else
        {
            targetColorType = RandomColorType();
            targetShapeType = RandomShapeType();
        }

        UpdateTargetUI();

        // Týklanan kolon aþaðý doðru kaydýrýlýyor
        HandleColumnAfterRemove(item.row, item.col);

        // deadlock varsa çöz
        ResolveDeadlockIfNeeded();
    }

    /* 
       GRID LAYOUT HESAPLAMA
     */

    void ApplyGridLayout()
    {
        if (gridLayout == null || gridArea == null) return;

        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = cols;

        gridLayout.spacing = spacing;
        gridLayout.padding = new RectOffset(
            Mathf.RoundToInt(padding.x),
            Mathf.RoundToInt(padding.x),
            Mathf.RoundToInt(padding.y),
            Mathf.RoundToInt(padding.y)
        );

        // Grid’in sýðacaðý gerçek alaný hesaplýyorum
        float availableW = gridArea.rect.width
            - gridLayout.padding.left
            - gridLayout.padding.right
            - (spacing.x * (cols - 1));

        float availableH = gridArea.rect.height
            - gridLayout.padding.top
            - gridLayout.padding.bottom
            - (spacing.y * (rows - 1));

        float cellW = availableW / cols;
        float cellH = availableH / rows;

        // Kare hücre istiyorum, o yüzden küçük olaný alýyorum
        float cell = Mathf.Floor(Mathf.Min(cellW, cellH));

        gridLayout.cellSize = new Vector2(cell, cell);
    }

    /* 
       HEDEF SEÇÝMÝ
       ÜST SATIRDAN SEÇEREK
       HER ZAMAN OYNANABÝLÝR YAPI
     */

    void SetTargetFromTopRow()
    {
        int c = Random.Range(0, cols);
        var item = grid[0, c];

        // Nadiren null gelirse diye güvenlik
        int safety = 0;
        while (item == null && safety < 10)
        {
            c = Random.Range(0, cols);
            item = grid[0, c];
            safety++;
        }

        if (item == null)
        {
            SetNewTarget();
            return;
        }

        targetColorType = item.colorType;
        targetShapeType = item.shapeType;

        UpdateTargetUI();
    }

    void SetNewTarget()
    {
        targetColorType = RandomColorType();
        targetShapeType = RandomShapeType();
        UpdateTargetUI();
    }

    void UpdateTargetUI()
    {
        if (targetColorImage != null)
            targetColorImage.color = colorMap[targetColorType];

        if (targetShapeImage != null)
        {
            targetShapeImage.sprite = shapeSpriteMap[targetShapeType];
            targetShapeImage.color = Color.white;
            targetShapeImage.preserveAspect = true;
        }
    }

    /* 
       KOLON KAYDIRMA
     */

    void HandleColumnAfterRemove(int removedRow, int col)
    {
        Destroy(grid[removedRow, col].gameObject);
        grid[removedRow, col] = null;

        // Yukarýdan aþaðý kaydýrma
        for (int r = removedRow; r < rows - 1; r++)
        {
            grid[r, col] = grid[r + 1, col];

            if (grid[r, col] != null)
            {
                grid[r, col].row = r;
                grid[r, col].col = col;
                grid[r, col].SetInteractable(r == 0);
            }
        }

        // En alta yeni taþ ekliyorum
        int bottomRow = rows - 1;
        var newItem = Instantiate(puzzleItemPrefab, gridParent);

        newItem.Init(this, bottomRow, col);
        newItem.SetInteractable(false);

        newItem.colorType = RandomColorType();
        newItem.shapeType = RandomShapeType();

        Color tileColor = colorMap[newItem.colorType];
        newItem.SetVisual(tileColor, shapeSpriteMap[newItem.shapeType], tileColor);

        grid[bottomRow, col] = newItem;

        RebuildLayoutOrder();
    }

    /* 
       UI SIRALAMA
     */

    void RebuildLayoutOrder()
    {
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                if (grid[r, c] != null)
                    grid[r, c].transform.SetAsLastSibling();
            }
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)gridParent);
    }

    /* 
       DEADLOCK KONTROLÜ
     */

    bool HasValidMoveOnTopRow()
    {
        for (int c = 0; c < cols; c++)
        {
            var item = grid[0, c];
            if (item == null) continue;

            if (item.colorType == targetColorType ||
                item.shapeType == targetShapeType)
                return true;
        }
        return false;
    }

    void ShuffleTopRow()
    {
        for (int c = 0; c < cols; c++)
        {
            var item = grid[0, c];
            if (item == null) continue;

            item.colorType = RandomColorType();
            item.shapeType = RandomShapeType();

            Color tileColor = colorMap[item.colorType];
            item.SetVisual(tileColor, shapeSpriteMap[item.shapeType], tileColor);
        }
    }

    void ResolveDeadlockIfNeeded()
    {
        if (HasValidMoveOnTopRow())
            return;

        ShuffleTopRow();

        if (!HasValidMoveOnTopRow())
            SetTargetFromTopRow();

        int safety = 0;
        while (!HasValidMoveOnTopRow() && safety < 10)
        {
            ShuffleTopRow();
            safety++;
        }
    }

    /* 
       RANDOM ENUM SEÇÝMLERÝ
     */

    ColorType RandomColorType()
    {
        return (ColorType)Random.Range(0, System.Enum.GetValues(typeof(ColorType)).Length);
    }

    ShapeType RandomShapeType()
    {
        return (ShapeType)Random.Range(0, System.Enum.GetValues(typeof(ShapeType)).Length);
    }
}
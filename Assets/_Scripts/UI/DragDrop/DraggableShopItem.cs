using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DraggableShopItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public enum AbilityType
    {
        // Phe Lieu
        Slime,
        FiveSlime,
        StickyDrySlime,
        SlowBomb,
        SmallHealingPotion,

        // Common
        LightFlicker,
        Spring,
        Hammer,
        SummoningHorn,
        SlimeCookie,
        ExplosiveSlime,
        Quicksand,
        PoisonSlime,
        SaltWater,
        JingleBell,
        EliteSlime,

        // Kha
        MeteorRain,
        LevelingTalisman,
        RagingPotion,
        SplitSlime,
        SpeeddyBoot,
        KnockbackSlime,
        SauceBomb,
        SlowedTime,
        SlimeBait,
        SlimeSword,

        // Hiem
        KingSlime,
        FrostWand,
        ReviveTalisman,
        ImmortalPotion,
        SlimeRain,
        SoulSuckingSword,
        AncientBook,

        // Tinh Anh
        FireSlime,
        GoliathArmor,
        SlimeCall,
        DestructionWand
    }

    [Header("Rarity Settings")]
    public Rarity itemRarity;
    public enum Rarity { PheLieu, Common, Kha, Hiem, TinhAnh }

    [Header("Rarity Sprites")]
    public Sprite spritePheLieu;
    public Sprite spriteCommon;
    public Sprite spriteKha;
    public Sprite spriteHiem;
    public Sprite spriteTinhAnh;

    [Header("Ability")]
    public AbilityType abilityType;
    private DropAreaReceiver dropArea;

    [Header("Visuals")]
    public LineRenderer lineRenderer;
    public RectTransform arrowhead;
    public int segments = 25;
    public float archHeight = 300f;

    private CanvasGroup canvasGroup;
    private Vector3 startScreenPos;


    [Header("Canvas Elements")]
    private TextMeshProUGUI[] childText;
    void Initialize()
    {
        LayoutElement layout = GetComponent<LayoutElement>() ?? gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = 500;
        layout.preferredHeight = 150;
        layout.minWidth = 500;
        layout.minHeight = 150;

        childText = GetComponentsInChildren<TextMeshProUGUI>();
        foreach (TextMeshProUGUI child in childText)
        {
            child.color = Color.black;
        }

        AssignRarityByAbility();
        ApplyRarityVisuals();
    }
    private void ApplyRarityVisuals()
    {
        switch (itemRarity)
        {
            case Rarity.PheLieu: this.GetComponent<Image>().sprite = spritePheLieu; break;
            case Rarity.Common: this.GetComponent<Image>().sprite = spriteCommon; break;
            case Rarity.Kha: this.GetComponent<Image>().sprite = spriteKha; break;
            case Rarity.Hiem: this.GetComponent<Image>().sprite = spriteHiem; break;
            case Rarity.TinhAnh: this.GetComponent<Image>().sprite = spriteTinhAnh; break;
        }
    }
    private void AssignRarityByAbility()
    {
        switch (abilityType)
        {
            //Phe Lieu
            case AbilityType.Slime:
            case AbilityType.FiveSlime:
            case AbilityType.StickyDrySlime:
            case AbilityType.SlowBomb:
            case AbilityType.SmallHealingPotion:
                itemRarity = Rarity.PheLieu;
                break;

            //Common
            case AbilityType.LightFlicker:
            case AbilityType.Spring:
            case AbilityType.Hammer:
            case AbilityType.SummoningHorn:
            case AbilityType.SlimeCookie:
            case AbilityType.ExplosiveSlime:
            case AbilityType.Quicksand:
            case AbilityType.PoisonSlime:
            case AbilityType.SaltWater:
            case AbilityType.JingleBell:
            case AbilityType.EliteSlime:
                itemRarity = Rarity.Common;
                break;

            //Kha
            case AbilityType.MeteorRain:
            case AbilityType.LevelingTalisman:
            case AbilityType.RagingPotion:
            case AbilityType.SplitSlime:
            case AbilityType.SpeeddyBoot:
            case AbilityType.KnockbackSlime:
            case AbilityType.SauceBomb:
            case AbilityType.SlowedTime:
            case AbilityType.SlimeBait:
            case AbilityType.SlimeSword:
                itemRarity = Rarity.Kha;
                break;

            //Hiem
            case AbilityType.KingSlime:
            case AbilityType.FrostWand:
            case AbilityType.ReviveTalisman:
            case AbilityType.ImmortalPotion:
            case AbilityType.SlimeRain:
            case AbilityType.SoulSuckingSword:
            case AbilityType.AncientBook:
                itemRarity = Rarity.Hiem;
                break;

            //Tinh Anh
            case AbilityType.FireSlime:
            case AbilityType.GoliathArmor:
            case AbilityType.SlimeCall:
            case AbilityType.DestructionWand:
                itemRarity = Rarity.TinhAnh;
                break;

            default:
                itemRarity = Rarity.Common;
                break;
        }
    }
    void Awake()
    {
        Initialize();
        lineRenderer = GetComponent<LineRenderer>();
        canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        if (lineRenderer != null) lineRenderer.enabled = false;
        if (arrowhead != null) arrowhead.gameObject.SetActive(false);
        dropArea = FindAnyObjectByType<DropAreaReceiver>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        startScreenPos = transform.position;
        lineRenderer.enabled = true;
        if (arrowhead != null) arrowhead.gameObject.SetActive(true);
        canvasGroup.alpha = 0.5f;
    }

    public void OnDrag(PointerEventData eventData)
    {
        UpdateTargetingUI(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        lineRenderer.enabled = false;
        if (arrowhead != null) arrowhead.gameObject.SetActive(false);
        canvasGroup.alpha = 1f;

        Vector3 worldPos = Camera.main.ScreenToWorldPoint(new Vector3(eventData.position.x, eventData.position.y, 10f));
        worldPos.z = 0;

        TryExecuteSummonNetworked(worldPos);
    }

    private void TryExecuteSummonNetworked(Vector3 worldPos)
    {
        if (MechanicsTrigger.Instance == null)
        {
            return;
        }

        if (PhotonNetwork.InRoom)
        {
            if (ShopSummonPhotonEventBus.TryRaiseShopSummon(abilityType, worldPos))
            {
                return;
            }

            Debug.LogWarning($"{nameof(DraggableShopItem)}: không gửi được Photon RaiseEvent (shop summon) — chỉ client này spawn.", this);
        }

        MechanicsTrigger.Instance.ExecuteShopAbility(abilityType, worldPos);
    }

    private void UpdateTargetingUI(Vector2 mousePos)
    {
        Vector3[] points = new Vector3[segments];
        Vector2 midPoint = (Vector2)startScreenPos + (mousePos - (Vector2)startScreenPos) / 2f;
        Vector2 controlPoint = midPoint + Vector2.up * archHeight;

        for (int i = 0; i < segments; i++)
        {
            float t = i / (float)(segments - 1);
            Vector2 curvePoint = Vector2.Lerp(Vector2.Lerp(startScreenPos, controlPoint, t), Vector2.Lerp(controlPoint, mousePos, t), t);

            Vector3 worldPoint = Camera.main.ScreenToWorldPoint(new Vector3(curvePoint.x, curvePoint.y, 10f));
            worldPoint.z = 0;
            points[i] = worldPoint;
        }

        lineRenderer.positionCount = segments;
        lineRenderer.SetPositions(points);

        if (arrowhead != null)
        {
            arrowhead.position = mousePos;

            Vector2 lastDirection = mousePos - (Vector2)Camera.main.WorldToScreenPoint(points[segments - 2]);
            float angle = Mathf.Atan2(lastDirection.y, lastDirection.x) * Mathf.Rad2Deg;
            arrowhead.rotation = Quaternion.Euler(0, 0, angle - 90f);
        }
    }
}
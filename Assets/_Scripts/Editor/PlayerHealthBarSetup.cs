#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealthBarSetup
{
    [MenuItem("Tools/UI/Tạo Giao Diện Health Bar")]
    public static void CreateHealthBar()
    {
        // 1. Tìm hoặc tạo Canvas
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        GameObject canvasGo;
        if (canvas == null)
        {
            canvasGo = new GameObject("PlayerUI_Canvas");
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            
            canvasGo.AddComponent<GraphicRaycaster>();
        }
        else
        {
            canvasGo = canvas.gameObject;
        }

        // Đảm bảo có EventSystem
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // 2. Tạo Container chứa HealthBar
        GameObject containerGo = new GameObject("PlayerHealthBar_Container");
        containerGo.transform.SetParent(canvasGo.transform, false);
        RectTransform containerRect = containerGo.AddComponent<RectTransform>();
        
        // Đặt mỏ neo (Anchor) ở góc trên bên trái
        containerRect.anchorMin = new Vector2(0, 1);
        containerRect.anchorMax = new Vector2(0, 1);
        containerRect.pivot = new Vector2(0, 1);
        containerRect.anchoredPosition = new Vector2(50, -50); // Cách góc 50px
        containerRect.sizeDelta = new Vector2(400, 45); // Kích thước thanh máu

        Sprite defaultSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        // 3. Tạo Background (Nền)
        GameObject bgGo = new GameObject("Background");
        bgGo.transform.SetParent(containerGo.transform, false);
        RectTransform bgRect = bgGo.AddComponent<RectTransform>();
        SetStretch(bgRect);
        Image bgImg = bgGo.AddComponent<Image>();
        bgImg.sprite = defaultSprite;
        bgImg.type = Image.Type.Sliced;
        bgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);

        // 4. Tạo DelayFill (Thanh máu tụt trễ)
        GameObject delayGo = new GameObject("DelayFill");
        delayGo.transform.SetParent(containerGo.transform, false);
        RectTransform delayRect = delayGo.AddComponent<RectTransform>();
        SetStretch(delayRect);
        Image delayImg = delayGo.AddComponent<Image>();
        delayImg.sprite = defaultSprite;
        delayImg.color = new Color(1f, 0.7f, 0f, 1f); // Màu cam/vàng
        delayImg.type = Image.Type.Filled;
        delayImg.fillMethod = Image.FillMethod.Horizontal;
        delayImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        delayImg.fillAmount = 1f;

        // 5. Tạo HealthFill (Thanh máu chính)
        GameObject healthGo = new GameObject("HealthFill");
        healthGo.transform.SetParent(containerGo.transform, false);
        RectTransform healthRect = healthGo.AddComponent<RectTransform>();
        SetStretch(healthRect);
        Image healthImg = healthGo.AddComponent<Image>();
        healthImg.sprite = defaultSprite;
        healthImg.color = new Color(0.15f, 0.8f, 0.15f, 1f); // Màu xanh lá
        healthImg.type = Image.Type.Filled;
        healthImg.fillMethod = Image.FillMethod.Horizontal;
        healthImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        healthImg.fillAmount = 1f;

        // 6. Tạo Text (Hiển thị chỉ số máu)
        GameObject textGo = new GameObject("HealthText");
        textGo.transform.SetParent(containerGo.transform, false);
        RectTransform textRect = textGo.AddComponent<RectTransform>();
        SetStretch(textRect);
        Text text = textGo.AddComponent<Text>();
        text.text = "100 / 100";
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); // Font mặc định của Unity
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.fontSize = 24;
        
        // Thêm viền (Outline) cho text dễ nhìn hơn
        Outline outline = textGo.AddComponent<Outline>();
        outline.effectColor = new Color(0, 0, 0, 0.8f);
        outline.effectDistance = new Vector2(1, -1);

        // 7. Gắn script PlayerHealthBar và gán reference
        PlayerHealthBar healthBarScript = containerGo.AddComponent<PlayerHealthBar>();
        
        // Dùng SerializedObject để gán biến private có [SerializeField]
        SerializedObject so = new SerializedObject(healthBarScript);
        so.FindProperty("healthFillImage").objectReferenceValue = healthImg;
        so.FindProperty("delayFillImage").objectReferenceValue = delayImg;
        so.FindProperty("healthText").objectReferenceValue = text;
        so.FindProperty("barContainer").objectReferenceValue = containerGo.transform;
        so.ApplyModifiedProperties();

        // Focus vào object vừa tạo
        Selection.activeGameObject = containerGo;
        EditorGUIUtility.PingObject(containerGo);

        Debug.Log("<color=green>Tạo giao diện Health Bar thành công!</color> Đã tự động gán các References.");
    }

    private static void SetStretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
#endif

using UnityEngine;
using UnityEngine.UI;
using System.Collections;

[DisallowMultipleComponent]
public class PlayerHealthBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerVitality playerVitality;
    [SerializeField] private Image healthFillImage;
    [SerializeField] private Image delayFillImage; // Optional: Ảnh hiển thị phía sau để tạo hiệu ứng giảm từ từ
    [SerializeField] private Text healthText; // Optional: Text hiển thị HP (VD: 100/100)

    [Header("Animation Settings")]
    [SerializeField] private float fillSpeed = 10f; // Tốc độ cập nhật thanh máu chính
    [SerializeField] private float delaySpeed = 2f; // Tốc độ cập nhật thanh delay (thanh tụt sau)
    [SerializeField] private float delayTime = 0.5f; // Thời gian chờ trước khi thanh delay bắt đầu tụt
    
    [Header("Hit Effect Settings")]
    [SerializeField] private Transform barContainer; // Optional: Object chứa toàn bộ thanh máu để làm hiệu ứng rung/scale
    [SerializeField] private float punchScale = 1.1f;
    [SerializeField] private float punchDuration = 0.15f;

    private float _targetFillAmount = 1f;
    private float _delayTimer = 0f;
    private Coroutine _punchCoroutine;
    private Vector3 _originalScale = Vector3.one;

    private float _findTimer = 0f;

    private void Awake()
    {
        if (barContainer != null)
        {
            _originalScale = barContainer.localScale;
        }
        TryFindPlayer();
    }

    private void OnEnable()
    {
        if (playerVitality != null)
        {
            playerVitality.OnHealthChanged += HandleHealthChanged;
            InitializeHealthBar();
        }
    }

    private void OnDisable()
    {
        if (playerVitality != null)
        {
            playerVitality.OnHealthChanged -= HandleHealthChanged;
        }
    }

    private void Update()
    {
        if (playerVitality == null)
        {
            _findTimer -= Time.deltaTime;
            if (_findTimer <= 0f)
            {
                TryFindPlayer();
                _findTimer = 0.5f; // Thử tìm lại mỗi 0.5 giây nếu chưa thấy
            }
            return;
        }

        UpdateHealthVisuals();
    }

    private void TryFindPlayer()
    {
        if (playerVitality == null)
        {
            playerVitality = FindObjectOfType<PlayerVitality>();
            if (playerVitality != null)
            {
                playerVitality.OnHealthChanged += HandleHealthChanged;
                InitializeHealthBar();
            }
        }
    }

    private void InitializeHealthBar()
    {
        if (playerVitality == null) return;

        float currentHealth = playerVitality.CurrentHealth;
        float maxHealth = 100f; // Default fallback
        
        // Thử lấy MaxHealth thông qua PlayerStats nếu có thể
        PlayerStats stats = playerVitality.GetComponent<PlayerStats>();
        if (stats != null)
        {
            maxHealth = stats.GetValue(PlayerStatType.MaxHealth);
        }

        _targetFillAmount = maxHealth > 0f ? currentHealth / maxHealth : 0f;
        
        if (healthFillImage != null) healthFillImage.fillAmount = _targetFillAmount;
        if (delayFillImage != null) delayFillImage.fillAmount = _targetFillAmount;
        
        if (healthText != null)
        {
            healthText.text = $"{Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(maxHealth)}";
        }
    }



    private void HandleHealthChanged(float currentHealth, float maxHealth)
    {
        float newTargetFillAmount = maxHealth > 0f ? currentHealth / maxHealth : 0f;
        
        // Nếu bị mất máu (target mới nhỏ hơn target cũ) -> kích hoạt hiệu ứng
        if (newTargetFillAmount < _targetFillAmount)
        {
            _delayTimer = delayTime; // Đặt lại thời gian delay
            TriggerHitEffect();
        }

        _targetFillAmount = newTargetFillAmount;

        if (healthText != null)
        {
            healthText.text = $"{Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(maxHealth)}";
        }
    }

    private void UpdateHealthVisuals()
    {
        // 1. Cập nhật thanh máu chính mượt mà
        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = Mathf.Lerp(healthFillImage.fillAmount, _targetFillAmount, Time.deltaTime * fillSpeed);
        }

        // 2. Cập nhật thanh delay phía sau
        if (delayFillImage != null)
        {
            if (_delayTimer > 0)
            {
                _delayTimer -= Time.deltaTime;
            }
            else
            {
                delayFillImage.fillAmount = Mathf.Lerp(delayFillImage.fillAmount, _targetFillAmount, Time.deltaTime * delaySpeed);
            }
            
            // Nếu được hồi máu, thanh delay cũng bắt kịp ngay lập tức
            if (delayFillImage.fillAmount < _targetFillAmount)
            {
                delayFillImage.fillAmount = _targetFillAmount;
            }
        }
    }

    private void TriggerHitEffect()
    {
        if (barContainer == null) return;

        if (_punchCoroutine != null)
        {
            StopCoroutine(_punchCoroutine);
        }
        _punchCoroutine = StartCoroutine(PunchScaleRoutine());
    }

    private IEnumerator PunchScaleRoutine()
    {
        float timer = 0f;
        float halfDuration = punchDuration / 2f;

        // Phóng to
        while (timer < halfDuration)
        {
            timer += Time.deltaTime;
            float t = timer / halfDuration;
            barContainer.localScale = Vector3.Lerp(_originalScale, _originalScale * punchScale, t);
            yield return null;
        }

        timer = 0f;
        // Thu nhỏ về bình thường
        while (timer < halfDuration)
        {
            timer += Time.deltaTime;
            float t = timer / halfDuration;
            barContainer.localScale = Vector3.Lerp(_originalScale * punchScale, _originalScale, t);
            yield return null;
        }

        barContainer.localScale = _originalScale;
        _punchCoroutine = null;
    }
}

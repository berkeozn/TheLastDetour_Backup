using UnityEngine;

[RequireComponent(typeof(PlayerHealth))]
public class PlayerDamageEffect : MonoBehaviour
{
    [Header("Damage Effect")]
    [SerializeField] private float damageIntensity = 0.8f;
    [SerializeField] private float fadeSpeed = 1.2f;

    [Header("Low Health Effect")]
    [SerializeField] private int criticalHealth = 50;
    [SerializeField] private float lowHealthIntensity = 0.25f;
    [SerializeField] private float pulseSpeed = 3f;

    private PlayerHealth playerHealth;
    private Texture2D vignetteTexture;

    private int previousHealth;
    private float currentIntensity;

    private void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();

        CreateVignetteTexture();
    }

    private void Start()
    {
        previousHealth = playerHealth.CurrentHealth;
    }

    private void Update()
    {
        int health = playerHealth.CurrentHealth;

        if (playerHealth.IsDead)
        {
            currentIntensity = 0f;
            previousHealth = health;
            return;
        }

        // Hasar alındığında
        if (health < previousHealth)
        {
            currentIntensity = damageIntensity;
        }

        // Can yenilendiğinde
        if (health > previousHealth)
        {
            currentIntensity = 0f;
        }

        previousHealth = health;

        currentIntensity = Mathf.MoveTowards(
            currentIntensity,
            0f,
            fadeSpeed * Time.deltaTime
        );
    }

    private void CreateVignetteTexture()
    {
        int size = 256;

        vignetteTexture = new Texture2D(
            size, size, TextureFormat.RGBA32, false
        );

        vignetteTexture.wrapMode = TextureWrapMode.Clamp;
        vignetteTexture.filterMode = FilterMode.Bilinear;

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;

                float distance = Mathf.Sqrt(nx * nx + ny * ny);

                float alpha = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(0.45f, 1.2f, distance)
                );

                vignetteTexture.SetPixel(
                    x, y, new Color(0.65f, 0f, 0f, alpha)
                );
            }
        }

        vignetteTexture.Apply();
    }

    private void OnGUI()
    {
        if (playerHealth == null || playerHealth.IsDead)
            return;

        float intensity = currentIntensity;

        // Kritik canda nabız efekti
        if (playerHealth.CurrentHealth <= criticalHealth
            && !playerHealth.IsFullHealth)
        {
            float pulse = Mathf.Sin(Time.time * pulseSpeed);

            float lowHealthEffect =
                lowHealthIntensity * (0.75f + pulse * 0.25f);

            intensity = Mathf.Max(intensity, lowHealthEffect);
        }

        if (intensity <= 0f)
            return;

        Color originalColor = GUI.color;

        GUI.color = new Color(1f, 1f, 1f, intensity);

        GUI.DrawTexture(
            new Rect(0, 0, Screen.width, Screen.height),
            vignetteTexture
        );

        GUI.color = originalColor;
    }

    private void OnDestroy()
    {
        if (vignetteTexture != null)
            Destroy(vignetteTexture);
    }
}
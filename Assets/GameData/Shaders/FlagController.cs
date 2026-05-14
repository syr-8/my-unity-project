using UnityEngine;

/// <summary>
/// 旗子控制器 - 用于动态调整旗子飘动参数
/// </summary>
public class FlagController : MonoBehaviour
{
    [Header("材质引用")]
    [Tooltip("旗子的材质（使用FlagWaving或FlagWavingAdvanced Shader）")]
    public Material flagMaterial;

    [Header("波浪参数")]
    [Tooltip("波浪速度")]
    [Range(0, 10)]
    public float waveSpeed = 2.0f;

    [Tooltip("波浪频率")]
    [Range(0, 10)]
    public float waveFrequency = 1.0f;

    [Tooltip("波浪幅度")]
    [Range(0, 5)]
    public float waveAmplitude = 0.5f;

    [Header("风向参数")]
    [Tooltip("风向X")]
    [Range(-1, 1)]
    public float windDirectionX = 1.0f;

    [Tooltip("风向Y")]
    [Range(-1, 1)]
    public float windDirectionY = 0.0f;

    [Tooltip("风力强度")]
    [Range(0, 5)]
    public float windStrength = 1.0f;

    [Header("高级参数（仅FlagWavingAdvanced）")]
    [Tooltip("风力湍流")]
    [Range(0, 2)]
    public float windTurbulence = 0.5f;

    [Tooltip("旗子硬度")]
    [Range(0, 1)]
    public float stiffness = 0.5f;

    [Header("实时调整")]
    [Tooltip("是否在运行时实时更新参数")]
    public bool updateInRuntime = true;

    private void Start()
    {
        // 如果没有指定材质，尝试从Renderer获取
        if (flagMaterial == null)
        {
            Renderer renderer = GetComponent<Renderer>();
            if (renderer != null)
            {
                flagMaterial = renderer.material;
            }
        }

        // 应用初始参数
        UpdateMaterialParameters();
    }

    private void Update()
    {
        if (updateInRuntime && flagMaterial != null)
        {
            UpdateMaterialParameters();
        }
    }

    /// <summary>
    /// 更新材质参数
    /// </summary>
    private void UpdateMaterialParameters()
    {
        if (flagMaterial == null)
            return;

        // 基础参数
        flagMaterial.SetFloat("_WaveSpeed", waveSpeed);
        flagMaterial.SetFloat("_WaveFrequency", waveFrequency);
        flagMaterial.SetFloat("_WaveAmplitude", waveAmplitude);
        flagMaterial.SetVector("_WindDirection", new Vector4(windDirectionX, windDirectionY, 0, 0));
        flagMaterial.SetFloat("_WindStrength", windStrength);

        // 高级参数（如果Shader支持）
        if (flagMaterial.HasProperty("_WindTurbulence"))
        {
            flagMaterial.SetFloat("_WindTurbulence", windTurbulence);
        }

        if (flagMaterial.HasProperty("_Stiffness"))
        {
            flagMaterial.SetFloat("_Stiffness", stiffness);
        }
    }

    /// <summary>
    /// 设置风向
    /// </summary>
    public void SetWindDirection(Vector2 direction)
    {
        windDirectionX = direction.x;
        windDirectionY = direction.y;
        UpdateMaterialParameters();
    }

    /// <summary>
    /// 设置风力强度
    /// </summary>
    public void SetWindStrength(float strength)
    {
        windStrength = Mathf.Clamp(strength, 0, 5);
        UpdateMaterialParameters();
    }

    /// <summary>
    /// 设置波浪参数
    /// </summary>
    public void SetWaveParameters(float speed, float frequency, float amplitude)
    {
        waveSpeed = speed;
        waveFrequency = frequency;
        waveAmplitude = amplitude;
        UpdateMaterialParameters();
    }

    /// <summary>
    /// 随机风向（用于测试）
    /// </summary>
    [ContextMenu("随机风向")]
    public void RandomWind()
    {
        windDirectionX = Random.Range(-1f, 1f);
        windDirectionY = Random.Range(-1f, 1f);
        windStrength = Random.Range(0.5f, 2f);  
        UpdateMaterialParameters();
    }
}


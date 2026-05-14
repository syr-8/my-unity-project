Shader "Custom/FlagWaving"
{
    Properties
    {
        _MainTex ("主纹理", 2D) = "white" {}
        _Color ("颜色", Color) = (1,1,1,1)
        
        _WaveSpeed ("波浪速度", Range(0, 10)) = 2.0
        _WaveFrequency ("波浪频率", Range(0, 10)) = 1.0
        _WaveAmplitude ("波浪幅度", Range(0, 5)) = 0.5
        
        _WindDirection ("风向 (X, Y)", Vector) = (1, 0, 0, 0)
        _WindStrength ("风力强度", Range(0, 5)) = 1.0
        
        _WaveDetail ("波浪细节", Range(1, 10)) = 3.0
        _VerticalWave ("垂直波浪", Range(0, 2)) = 0.3
    }
    
    SubShader
    {
        Tags 
        { 
            "RenderType"="Opaque" 
            "Queue"="Geometry"
        }
        
        LOD 200
        
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert
        #pragma target 3.0
        
        sampler2D _MainTex;
        fixed4 _Color;
        
        float _WaveSpeed;
        float _WaveFrequency;
        float _WaveAmplitude;
        float2 _WindDirection;
        float _WindStrength;
        float _WaveDetail;
        float _VerticalWave;
        
        struct Input
        {
            float2 uv_MainTex;
        };
        
        // 顶点着色器 - 实现旗子飘动效果
        void vert(inout appdata_full v)
        {
            // 获取顶点在模型空间中的位置
            float3 pos = v.vertex.xyz;
            
            // 计算U坐标（从左到右，0到1）
            float u = v.texcoord.x;
            
            // 计算V坐标（从下到上，0到1）
            float vCoord = v.texcoord.y;
            
            // 时间变量
            float time = _Time.y;
            
            // 基础波浪 - 使用U坐标创建水平波浪
            float wave1 = sin(u * _WaveFrequency * _WaveDetail + time * _WaveSpeed) * _WaveAmplitude;
            
            // 叠加多个频率的波浪，增加细节
            float wave2 = sin(u * _WaveFrequency * _WaveDetail * 2.0 + time * _WaveSpeed * 1.3) * _WaveAmplitude * 0.5;
            float wave3 = sin(u * _WaveFrequency * _WaveDetail * 0.5 + time * _WaveSpeed * 0.7) * _WaveAmplitude * 0.3;
            
            // 组合波浪
            float combinedWave = (wave1 + wave2 + wave3) / 1.8;
            
            // 根据V坐标调整幅度（旗子顶部摆动更大）
            float verticalFactor = vCoord * _VerticalWave + (1.0 - _VerticalWave);
            
            // 应用风向
            float2 windEffect = _WindDirection * _WindStrength * combinedWave * verticalFactor;
            
            // 修改顶点位置
            // X方向：根据风向和波浪效果
            pos.x += windEffect.x * verticalFactor;
            
            // Y方向：添加轻微的垂直波动
            pos.y += sin(u * _WaveFrequency * 0.5 + time * _WaveSpeed * 0.5) * _VerticalWave * 0.1 * verticalFactor;
            
            // Z方向：主要的飘动效果（垂直于旗面）
            pos.z += combinedWave * verticalFactor;
            
            // 更新顶点位置
            v.vertex.xyz = pos;
            
            // 可选：添加法线计算，让光照更自然
            // 这里简化处理，如果需要更好的光照效果可以计算新的法线
        }
        
        // 表面着色器
        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = c.a;
        }
        
        ENDCG
    }
    
    FallBack "Diffuse"
}


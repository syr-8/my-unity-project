Shader "Custom/FlagWavingAdvanced"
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
        _WindTurbulence ("风力湍流", Range(0, 2)) = 0.5
        
        _WaveDetail ("波浪细节", Range(1, 10)) = 3.0
        _VerticalWave ("垂直波浪", Range(0, 2)) = 0.3
        _HorizontalWave ("水平波浪", Range(0, 2)) = 0.2
        
        _Gravity ("重力影响", Range(0, 1)) = 0.1
        _Stiffness ("旗子硬度", Range(0, 1)) = 0.5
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
        float _WindTurbulence;
        float _WaveDetail;
        float _VerticalWave;
        float _HorizontalWave;
        float _Gravity;
        float _Stiffness;
        
        struct Input
        {
            float2 uv_MainTex;
        };
        
        // 顶点着色器 - 实现更真实的旗子飘动效果
        void vert(inout appdata_full v)
        {
            float3 pos = v.vertex.xyz;
            float u = v.texcoord.x;  // 水平方向 (0-1)
            float vCoord = v.texcoord.y;  // 垂直方向 (0-1)
            float time = _Time.y;
            
            // 计算到旗杆的距离（假设旗杆在U=0的位置）
            float distanceFromPole = u;
            
            // 基础波浪 - 多个频率叠加
            float wave1 = sin(u * _WaveFrequency * _WaveDetail + time * _WaveSpeed) * _WaveAmplitude;
            float wave2 = sin(u * _WaveFrequency * _WaveDetail * 2.3 + time * _WaveSpeed * 1.4) * _WaveAmplitude * 0.6;
            float wave3 = sin(u * _WaveFrequency * _WaveDetail * 0.7 + time * _WaveSpeed * 0.8) * _WaveAmplitude * 0.4;
            
            // 组合波浪
            float combinedWave = (wave1 + wave2 + wave3) / 2.0;
            
            // 添加湍流效果
            float turbulence = sin(u * _WaveFrequency * 3.7 + time * _WaveSpeed * 2.1) * 
                              cos(vCoord * 2.0 + time * _WaveSpeed * 0.9) * 
                              _WindTurbulence * 0.3;
            
            // 垂直因子 - 旗子顶部摆动更大，底部固定在旗杆上
            float verticalFactor = pow(vCoord, 1.0 - _Stiffness);
            
            // 水平因子 - 距离旗杆越远，摆动越大
            float horizontalFactor = pow(distanceFromPole, 1.5);
            
            // 应用风向和风力
            float2 windEffect = normalize(_WindDirection) * _WindStrength * 
                               (combinedWave + turbulence) * 
                               verticalFactor * horizontalFactor;
            
            // 修改顶点位置
            // X方向：水平飘动
            pos.x += windEffect.x * _HorizontalWave;
            
            // Y方向：垂直波动 + 重力影响
            float verticalWave = sin(u * _WaveFrequency * 0.8 + time * _WaveSpeed * 0.6) * 
                                _VerticalWave * verticalFactor;
            float gravityEffect = -_Gravity * (1.0 - vCoord) * 0.1; // 底部受重力影响更大
            pos.y += verticalWave + gravityEffect;
            
            // Z方向：主要的飘动效果（垂直于旗面）
            pos.z += (combinedWave + turbulence) * verticalFactor * horizontalFactor;
            
            // 更新顶点位置
            v.vertex.xyz = pos;
            
            // 计算新的法线（用于更好的光照效果）
            // 这里简化处理，实际可以计算相邻顶点的位置差来得到法线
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


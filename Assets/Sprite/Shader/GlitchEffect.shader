Shader "Custom/GlitchEffect"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0, 0, 0, 1)
        
        [Header(Glitch Settings)]
        _GlitchIntensity ("Glitch Intensity", Range(0, 1)) = 0.5
        _GlitchSpeed ("Glitch Speed", Range(0, 10)) = 3.0
        _GlitchFrequency ("Glitch Frequency", Range(0, 50)) = 20.0
        _BlockSize ("Block Size", Range(0.01, 0.5)) = 0.1
        
        [Header(Chromatic Aberration)]
        _ChromaticAberration ("Chromatic Aberration", Range(0, 0.1)) = 0.02
        _ChromaColor1 ("Chroma Color 1 (Cyan/Blue)", Color) = (0, 0.8, 1, 1)
        _ChromaColor2 ("Chroma Color 2 (Magenta/Pink)", Color) = (1, 0, 0.8, 1)
        
        [Header(Scan Lines)]
        _ScanLineSpeed ("Scan Line Speed", Range(0, 5)) = 1.0
        _ScanLineWidth ("Scan Line Width", Range(0, 1)) = 0.3
        _ScanLineIntensity ("Scan Line Intensity", Range(0, 1)) = 0.4
        
        [Header(Emission)]
        _EmissionIntensity ("Emission Intensity", Range(0, 5)) = 2.0
        _GlowColor ("Glow Color", Color) = (0.5, 0, 1, 1)
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }
        
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "GlitchPass"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _BaseColor;
                float _GlitchIntensity;
                float _GlitchSpeed;
                float _GlitchFrequency;
                float _BlockSize;
                float _ChromaticAberration;
                float4 _ChromaColor1;
                float4 _ChromaColor2;
                float _ScanLineSpeed;
                float _ScanLineWidth;
                float _ScanLineIntensity;
                float _EmissionIntensity;
                float4 _GlowColor;
            CBUFFER_END

            // ランダム関数
            float rand(float2 co)
            {
                return frac(sin(dot(co.xy, float2(12.9898, 78.233))) * 43758.5453);
            }
            
            // ノイズ関数
            float noise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                float a = rand(i);
                float b = rand(i + float2(1.0, 0.0));
                float c = rand(i + float2(0.0, 1.0));
                float d = rand(i + float2(1.0, 1.0));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(a, b, u.x) + (c - a) * u.y * (1.0 - u.x) + (d - b) * u.x * u.y;
            }

            // ブロックグリッチのUVオフセット計算
            float2 GlitchOffset(float2 uv, float time)
            {
                float blockY = floor(uv.y / _BlockSize) * _BlockSize;
                float timeSlot = floor(time * _GlitchSpeed);
                
                float rng = rand(float2(blockY, timeSlot));
                float rng2 = rand(float2(blockY + 0.1, timeSlot));
                
                // グリッチが発生するブロックをランダムに選択
                float glitchThreshold = 1.0 - _GlitchIntensity;
                float offsetX = 0.0;
                
                if (rng > glitchThreshold)
                {
                    // 水平方向のズレ
                    offsetX = (rng2 - 0.5) * _GlitchIntensity * 0.3;
                    
                    // 時々大きくズレる
                    if (rng > 0.95)
                        offsetX *= 3.0;
                }
                
                return float2(offsetX, 0.0);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                
                float time = _Time.y;
                
                // 頂点レベルのグリッチ変位（オプション）
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                
                // スキャンラインに合わせた頂点ゆがみ
                float scanY = worldPos.y * _GlitchFrequency + time * _GlitchSpeed;
                float blockGlitch = floor(scanY / (_GlitchFrequency * _BlockSize));
                float vertGlitch = rand(float2(blockGlitch, floor(time * _GlitchSpeed))) > (1.0 - _GlitchIntensity * 0.5)
                                   ? (rand(float2(blockGlitch + 1.0, floor(time))) - 0.5) * _GlitchIntensity * 0.05
                                   : 0.0;
                
                input.positionOS.x += vertGlitch;
                
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.worldPos = worldPos;
                output.fogFactor = ComputeFogFactor(output.positionHCS.z);
                
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float time = _Time.y;
                
                // ── グリッチUVオフセット ──────────────────────────────────
                float2 glitchUV = uv + GlitchOffset(uv, time);
                
                // 追加のデジタルノイズ
                float noiseVal = noise(float2(uv.y * _GlitchFrequency, time * _GlitchSpeed));
                float glitchLine = step(1.0 - _GlitchIntensity * 0.3, noiseVal);
                glitchUV.x += glitchLine * (rand(float2(uv.y, time)) - 0.5) * 0.15 * _GlitchIntensity;
                
                // ── 色収差（クロマティックアベレーション）────────────────
                float aberration = _ChromaticAberration * _GlitchIntensity;
                
                // 時間でゆらぎを与える
                float aberrationX = aberration * (1.0 + sin(time * _GlitchSpeed * 0.7) * 0.5);
                float aberrationY = aberration * 0.3 * sin(time * _GlitchSpeed * 1.3);
                
                float2 uvR = glitchUV + float2(aberrationX, aberrationY);
                float2 uvG = glitchUV;
                float2 uvB = glitchUV - float2(aberrationX, aberrationY);
                
                // テクスチャサンプリング（色ごとにずらす）
                float texR = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvR).r;
                float texG = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvG).g;
                float texB = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvB).b;
                float texA = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, glitchUV).a;
                
                float4 texColor = float4(texR, texG, texB, texA);
                
                // ── ベースカラーとの合成 ──────────────────────────────────
                float4 col = lerp(_BaseColor, texColor, texColor.a);
                
                // ── 色収差カラーの加算 ────────────────────────────────────
                // シアン/ブルーとマゼンタ/ピンクのゴーストを加算
                float chromaStrength = aberration * 5.0;
                col.rgb += _ChromaColor1.rgb * texR * chromaStrength;
                col.rgb += _ChromaColor2.rgb * texB * chromaStrength;
                
                // ── スキャンラインエフェクト ──────────────────────────────
                float scanLine = frac(uv.y * _GlitchFrequency * 0.5 - time * _ScanLineSpeed);
                float scanMask = smoothstep(0.0, _ScanLineWidth, scanLine) * 
                                 smoothstep(1.0, 1.0 - _ScanLineWidth, scanLine);
                col.rgb *= (1.0 - _ScanLineIntensity * (1.0 - scanMask));
                
                // ── デジタルノイズ（ランダムピクセル）───────────────────
                float2 pixelUV = floor(uv * _GlitchFrequency) / _GlitchFrequency;
                float digitalNoise = rand(pixelUV + floor(time * _GlitchSpeed * 2.0));
                float noiseMask = step(1.0 - _GlitchIntensity * 0.2, digitalNoise);
                col.rgb += noiseMask * float3(digitalNoise, digitalNoise * 0.5, 1.0) * 0.5;
                
                // ── エミッション（発光）──────────────────────────────────
                float emitStrength = (texColor.r + texColor.g + texColor.b) / 3.0;
                col.rgb += _GlowColor.rgb * emitStrength * _EmissionIntensity;
                
                // グリッチ中は発光を強化
                col.rgb += glitchLine * _GlowColor.rgb * 0.3 * _GlitchIntensity;
                
                // ── フォグ ────────────────────────────────────────────────
                col.rgb = MixFog(col.rgb, input.fogFactor);
                col.a = _BaseColor.a;
                
                return col;
            }
            ENDHLSL
        }
    }
    
    // URP非対応の場合のフォールバック
    FallBack "Hidden/InternalErrorShader"
}

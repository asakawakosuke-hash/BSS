Shader "Custom/TileMapGlitch"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Master)]
        _GlitchIntensity ("Glitch Intensity", Range(0,1)) = 0.6

        [Header(Horizontal Slice Shift)]
        _SliceCount    ("Slice Count",     Range(2, 60))   = 20.0
        _SliceSpeed    ("Slice Speed",     Range(0, 30))   = 8.0
        _SliceShift    ("Slice Shift",     Range(0, 0.5))  = 0.15
        _SliceProb     ("Slice Probability", Range(0,1))   = 0.15

        [Header(RGB Chromatic Aberration)]
        _ChromaAmount  ("Chroma Amount",   Range(0, 0.08)) = 0.025
        _ChromaSpeed   ("Chroma Speed",    Range(0, 20))   = 5.0

        [Header(Glitch Color Bars)]
        _BarDensity    ("Bar Density",     Range(0, 1))    = 0.25
        _BarSpeed      ("Bar Speed",       Range(0, 30))   = 12.0
        _BarThickness  ("Bar Thickness",   Range(0.001, 0.05)) = 0.008

        [Header(Tile Copy Ghost)]
        _GhostStrength ("Ghost Strength",  Range(0, 1))    = 0.4
        _GhostSpeed    ("Ghost Speed",     Range(0, 10))   = 2.0

        [Header(Scanline Flicker)]
        _ScanFreq      ("Scanline Freq",   Range(0, 300))  = 120.0
        _ScanIntensity ("Scanline Intensity", Range(0,0.5)) = 0.12
    }

    SubShader
    {
        Tags
        {
            "Queue"             = "Transparent"
            "RenderType"        = "Transparent"
            "IgnoreProjector"   = "True"
            "PreviewType"       = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   3.0
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4    _MainTex_ST;
            fixed4    _Color;

            float _GlitchIntensity;

            float _SliceCount;
            float _SliceSpeed;
            float _SliceShift;
            float _SliceProb;

            float _ChromaAmount;
            float _ChromaSpeed;

            float _BarDensity;
            float _BarSpeed;
            float _BarThickness;

            float _GhostStrength;
            float _GhostSpeed;

            float _ScanFreq;
            float _ScanIntensity;

            // --------------------------------------------------
            // Utilities
            // --------------------------------------------------
            float hash11(float n)
            {
                return frac(sin(n) * 43758.5453123);
            }
            float hash21(float2 v)
            {
                return frac(sin(dot(v, float2(127.1, 311.7))) * 43758.5453123);
            }
            // 滑らかなステップなしのブロックノイズ
            float blockNoise(float2 uv, float scale, float t)
            {
                float2 id = floor(uv * scale + t);
                return hash21(id);
            }

            // --------------------------------------------------
            // グリッチカラーパレット (明るい原色 / 蛍光系)
            // RGB を加算合成しても映える色だけ
            // --------------------------------------------------
            fixed3 glitchColor(float seed)
            {
                float s = frac(seed);
                // 6色をハッシュで選択
                fixed3 cols[6];
                cols[0] = fixed3(1.0, 0.1, 0.4);  // ホットピンク
                cols[1] = fixed3(0.0, 1.0, 0.9);  // シアン
                cols[2] = fixed3(0.4, 0.0, 1.0);  // 紫
                cols[3] = fixed3(0.0, 1.0, 0.3);  // 緑
                cols[4] = fixed3(1.0, 0.9, 0.0);  // 黄
                cols[5] = fixed3(0.2, 0.5, 1.0);  // 青

                int idx = (int)(s * 6.0) % 6;
                return cols[idx];
            }

            // --------------------------------------------------
            // 頂点シェーダー
            // --------------------------------------------------
            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex   = UnityObjectToClipPos(v.vertex);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color    = v.color * _Color;
                return o;
            }

            // --------------------------------------------------
            // フラグメントシェーダー
            // --------------------------------------------------
            fixed4 frag(v2f i) : SV_Target
            {
                float t  = _Time.y;
                float gi = _GlitchIntensity;
                float2 uv = i.texcoord;

                // ================================================
                // 1. 水平スライスシフト
                //    → UV をまるごと横にジャンプ
                //    → 黒背景でも完全に機能する
                // ================================================
                float sliceRow  = floor(uv.y * _SliceCount);
                float sliceTime = floor(t * _SliceSpeed);
                float sliceRand = hash21(float2(sliceRow, sliceTime));

                float sliceOffset = 0.0;
                if (sliceRand < _SliceProb * gi)
                {
                    sliceOffset = (hash21(float2(sliceRow, sliceTime + 1.0)) - 0.5)
                                  * 2.0 * _SliceShift * gi;
                }
                float2 uvShifted = uv + float2(sliceOffset, 0.0);

                // ================================================
                // 2. RGB 色収差
                //    → 各チャンネルを独立した UV でサンプリング
                //    → 黒(0)の上に加算されるので自然に発光する
                // ================================================
                float chromaT   = floor(t * _ChromaSpeed);
                float chromaRand = hash11(chromaT) - 0.5;
                float chromaAmt  = _ChromaAmount * gi;

                float2 uvR = uvShifted + float2( chromaAmt * chromaRand,  chromaAmt * 0.3);
                float2 uvG = uvShifted + float2(-chromaAmt * 0.2,        -chromaAmt * chromaRand * 0.5);
                float2 uvB = uvShifted + float2(-chromaAmt * chromaRand, -chromaAmt * 0.2);

                float r = tex2D(_MainTex, uvR).r;
                float g = tex2D(_MainTex, uvG).g;
                float b = tex2D(_MainTex, uvB).b;
                float a = tex2D(_MainTex, uvShifted).a;

                fixed4 col = fixed4(r, g, b, a);

                // ================================================
                // 3. グリッチカラーバー (自発光・上書き)
                //    → 黒い部分に蛍光カラーの帯を描画
                //    → 元の色が黒でも確実に見える
                // ================================================
                float barTime   = floor(t * _BarSpeed);
                // 行ごとのランダム値
                float barRow    = floor(uv.y / _BarThickness);
                float barRand   = hash21(float2(barRow, barTime));
                float barRand2  = hash21(float2(barRow, barTime + 17.3));

                if (barRand < _BarDensity * gi)
                {
                    // カラーバーの色と強度
                    fixed3 barCol   = glitchColor(barRand2);
                    float  barAlpha = 0.7 + 0.3 * hash11(barTime + barRow);

                    // 水平オフセットをランダムに (バーが全幅でなく部分的に出る)
                    float barStart = hash21(float2(barRow + 1.0, barTime));
                    float barEnd   = barStart + 0.1 + 0.5 * hash21(float2(barRow + 2.0, barTime));
                    if (uv.x >= barStart && uv.x <= barEnd)
                    {
                        // 元色と max ブレンド → 黒背景なら barCol が勝つ
                        col.rgb = max(col.rgb, barCol * barAlpha);
                    }
                }

                // ================================================
                // 4. タイルゴースト (コピー残像)
                //    → 画像の位置をずらして半透明で加算
                //    → 画像右側の「格子状コピー」表現
                // ================================================
                float ghostTime = floor(t * _GhostSpeed);
                float ghostRand = hash11(ghostTime);

                if (ghostRand < 0.4 * gi)
                {
                    // ゴーストは格子状にタイリングした UV で取る
                    float2 uvGhost = frac(uv * 2.0 + float2(hash11(ghostTime + 1.0) - 0.5,
                                                              hash11(ghostTime + 2.0) - 0.5) * 0.3);
                    fixed4 ghostSample = tex2D(_MainTex, uvGhost);
                    // 黒背景でも映えるよう glitchColor で色付けして加算
                    fixed3 ghostTint = glitchColor(ghostRand + 0.2);
                    col.rgb += ghostSample.r * ghostTint * _GhostStrength * gi;
                }

                // ================================================
                // 5. スキャンライン減光
                // ================================================
                float scan = sin(uv.y * _ScanFreq * UNITY_PI) * 0.5 + 0.5;
                col.rgb   *= 1.0 - scan * _ScanIntensity * gi;

                // ================================================
                // 6. 頂点カラー・アルファ
                // ================================================
                col    *= i.color;
                col.a   = a * i.color.a;

                return col;
            }
            ENDCG
        }
    }

    Fallback "Sprites/Default"
}

// =============================================================================
//  PM_OmbakAir.shader  -  Shader Programming (fitur bonus)
//  Shader HLSL buatan sendiri untuk URP: ombak air beranimasi pada stan
//  Tembak Bebek. Bentuk puncak ombak dibuat di fragment shader (alpha clip),
//  sehingga kubus tipis biasa terlihat seperti ombak yang bergulung.
//
//  Ide utama:
//  - v  = tinggi relatif di object space (positionOS.y + 0.5, rentang 0..1)
//  - z  = posisi sepanjang objek di object space (positionOS.z)
//  - Tinggi puncak h(z,t) = jumlah dua gelombang sinus dengan frekuensi dan
//    arah berbeda (superposisi) -> bentuk ombak tidak terlihat berulang.
//  - Piksel di atas puncak dibuang (clip), pita tipis di bawah puncak = buih.
//  - Vertex shader menggeser seluruh objek naik-turun (ayunan) memakai sinus.
//  - Pencahayaan Lambert sederhana dari cahaya utama (bulan) + ambient SH,
//    ditambah sedikit kilau emisi agar tetap terlihat di malam hari.
// =============================================================================
Shader "PasarMalam/OmbakAir"
{
    Properties
    {
        _WarnaDalam ("Warna Dalam", Color) = (0.05, 0.25, 0.6, 1)
        _WarnaPermukaan ("Warna Permukaan", Color) = (0.3, 0.7, 1, 1)
        _WarnaBuih ("Warna Buih", Color) = (0.95, 0.98, 1, 1)
        _JumlahGelombang ("Jumlah Gelombang", Float) = 6
        _Kecepatan ("Kecepatan", Float) = 0.35
        _Amplitudo ("Amplitudo Puncak", Range(0, 0.3)) = 0.1
        _TinggiDasar ("Tinggi Dasar Air", Range(0.3, 0.95)) = 0.72
        _TebalBuih ("Tebal Buih", Range(0.01, 0.3)) = 0.09
        _Ayun ("Ayunan Naik-Turun", Range(0, 0.2)) = 0.05
        _Kilau ("Kilau Emisi", Range(0, 2)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _WarnaDalam;
            half4 _WarnaPermukaan;
            half4 _WarnaBuih;
            float _JumlahGelombang;
            float _Kecepatan;
            float _Amplitudo;
            float _TinggiDasar;
            float _TebalBuih;
            float _Ayun;
            float _Kilau;
        CBUFFER_END

        float HashPosisi(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.zyx + 31.32);
            return frac((p.x + p.y) * p.z);
        }

        // Fase acak per objek agar tiga baris ombak tidak bergerak seragam
        float FaseObjek()
        {
            float3 pusat = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
            return HashPosisi(pusat * 3.1);
        }

        // Tinggi puncak ombak (0..1) pada posisi z dan waktu t
        float TinggiPuncak(float z, float fase)
        {
            float t = _Time.y * _Kecepatan;
            float g1 = sin(TWO_PI * (z * _JumlahGelombang + t + fase));
            float g2 = sin(TWO_PI * (z * _JumlahGelombang * 2.3 - t * 1.6 + fase * 2.0));
            return _TinggiDasar + _Amplitudo * (g1 + 0.5 * g2);
        }

        // Geser objek naik-turun (dikerjakan di object space)
        float3 Ayunkan(float3 positionOS, float fase)
        {
            positionOS.y += _Ayun * sin(_Time.y * 1.5 + fase * TWO_PI);
            return positionOS;
        }
        ENDHLSL

        Pass
        {
            Name "OmbakAir"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 lokal      : TEXCOORD1;   // x = z object space, y = v (0..1), z = |normal.y|
                float  fase       : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float fase = FaseObjek();
                float3 posisiOS = Ayunkan(IN.positionOS.xyz, fase);
                VertexPositionInputs posisi = GetVertexPositionInputs(posisiOS);

                OUT.positionCS = posisi.positionCS;
                OUT.normalWS   = TransformObjectToWorldNormal(IN.normalOS);
                OUT.lokal      = float3(IN.positionOS.z, IN.positionOS.y + 0.5, abs(IN.normalOS.y));
                OUT.fase       = fase;
                OUT.fogFactor  = ComputeFogFactor(posisi.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                // Sisi atas/bawah kubus dibuang: siluet ombak dibentuk oleh puncak
                clip(0.5 - IN.lokal.z);

                float z = IN.lokal.x;
                float v = IN.lokal.y;
                float h = TinggiPuncak(z, IN.fase);
                clip(h - v);                                   // buang piksel di atas puncak

                // Warna badan air: gradasi dalam -> permukaan + garis arus yang bergerak
                half3 warna = lerp(_WarnaDalam.rgb, _WarnaPermukaan.rgb, saturate(v / max(h, 0.001)));
                float arus = 0.5 + 0.5 * sin(TWO_PI * (z * _JumlahGelombang * 1.5 + v * 3.0 - _Time.y * _Kecepatan * 2.0));
                warna *= 0.85 + 0.15 * arus;

                // Buih putih di dekat puncak
                float buih = smoothstep(h - _TebalBuih, h - _TebalBuih * 0.25, v);
                warna = lerp(warna, _WarnaBuih.rgb, buih);

                // Pencahayaan: Lambert dari cahaya utama + ambient (spherical harmonics)
                float3 n = normalize(IN.normalWS);
                Light utama = GetMainLight();
                half3 cahaya = utama.color * saturate(abs(dot(n, utama.direction))) + SampleSH(n);
                half3 hasil = warna * cahaya + warna * _Kilau * (0.4 + 0.6 * buih);

                hasil = MixFog(hasil, IN.fogFactor);
                return half4(hasil, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma multi_compile_instancing

            struct AttributesDepth
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VaryingsDepth
            {
                float4 positionCS : SV_POSITION;
                float3 lokal      : TEXCOORD0;
                float  fase       : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            VaryingsDepth vertDepth(AttributesDepth IN)
            {
                VaryingsDepth OUT = (VaryingsDepth)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                float fase = FaseObjek();
                OUT.positionCS = TransformObjectToHClip(Ayunkan(IN.positionOS.xyz, fase));
                OUT.lokal = float3(IN.positionOS.z, IN.positionOS.y + 0.5, abs(IN.normalOS.y));
                OUT.fase = fase;
                return OUT;
            }

            half fragDepth(VaryingsDepth IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                clip(0.5 - IN.lokal.z);
                clip(TinggiPuncak(IN.lokal.x, IN.fase) - IN.lokal.y);
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

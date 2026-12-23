// =============================================================================
//  PM_LampuBerjalan.shader  -  Shader Programming (fitur bonus)
//  Shader HLSL buatan sendiri untuk URP: efek "lampu berjalan" (marquee chase)
//  dan kedip acak pada untaian bohlam pasar malam.
//
//  Ide utama:
//  - Setiap bohlam adalah objek terpisah. Posisi pusat objek di world space
//    (kolom translasi matriks Model) dipakai sebagai "nomor urut" bohlam.
//  - Kecerahan = gelombang sinus yang bergerak terhadap waktu (_Time.y),
//    dipertajam dengan pow() sehingga terlihat seperti pulsa cahaya yang berjalan.
//  - Hash dari posisi pusat memberi fase acak -> kedip kecil yang tidak seragam.
//  - Warna emisi HDR (> 1) agar tertangkap efek Bloom di Global Volume.
//  - Seluruh properti ada di CBUFFER UnityPerMaterial -> kompatibel SRP Batcher.
// =============================================================================
Shader "PasarMalam/LampuBerjalan"
{
    Properties
    {
        [HDR] _WarnaEmisi ("Warna Emisi (HDR)", Color) = (4, 3, 1, 1)
        _WarnaDasar ("Warna Dasar", Color) = (1, 0.8, 0.3, 1)
        _Kecepatan ("Kecepatan Berjalan", Float) = 1.2
        _Kerapatan ("Kerapatan Gelombang", Float) = 0.9
        _Ketajaman ("Ketajaman Pulsa", Range(1, 8)) = 3
        _Minimum ("Nyala Minimum", Range(0, 1)) = 0.3
        _Kedip ("Kekuatan Kedip Acak", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _WarnaEmisi;
            half4 _WarnaDasar;
            float _Kecepatan;
            float _Kerapatan;
            float _Ketajaman;
            float _Minimum;
            float _Kedip;
        CBUFFER_END

        // Hash sederhana 3D -> [0,1) untuk fase acak tiap bohlam
        float HashPosisi(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.zyx + 31.32);
            return frac((p.x + p.y) * p.z);
        }
        ENDHLSL

        // ------------------------------------------------------------------
        // Pass utama (warna)
        // ------------------------------------------------------------------
        Pass
        {
            Name "LampuBerjalan"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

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
                float3 viewDirWS  : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                float  intensitas : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                // Transformasi standar: object -> world -> clip
                VertexPositionInputs posisi = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posisi.positionCS;
                OUT.normalWS   = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS  = GetWorldSpaceViewDir(posisi.positionWS);
                OUT.fogFactor  = ComputeFogFactor(posisi.positionCS.z);

                // Pusat bohlam di world space = translasi matriks Model
                float3 pusat = TransformObjectToWorld(float3(0.0, 0.0, 0.0));

                // Gelombang berjalan: s bertambah sepanjang untaian, bergeser terhadap waktu
                float s = dot(pusat, float3(1.0, 0.5, 1.0)) * _Kerapatan - _Time.y * _Kecepatan;
                float gelombang = pow(saturate(0.5 + 0.5 * sin(s * TWO_PI)), _Ketajaman);

                // Kedip acak per bohlam
                float fase  = HashPosisi(pusat * 17.0) * TWO_PI;
                float kedip = 1.0 - _Kedip * (0.5 + 0.5 * sin(_Time.y * 9.0 + fase));

                OUT.intensitas = lerp(_Minimum, 1.0, gelombang) * kedip;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 n = normalize(IN.normalWS);
                float3 v = normalize(IN.viewDirWS);

                // Bagian tengah bohlam (menghadap kamera) lebih terang dari tepinya
                float inti = saturate(dot(n, v));
                half3 warna = _WarnaDasar.rgb * 0.15
                            + _WarnaEmisi.rgb * IN.intensitas * (0.55 + 0.45 * inti);

                warna = MixFog(warna, IN.fogFactor);
                return half4(warna, 1.0);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Pass kedalaman (agar tetap benar saat depth prepass / depth texture)
        // ------------------------------------------------------------------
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VaryingsDepth
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            VaryingsDepth vertDepth(AttributesDepth IN)
            {
                VaryingsDepth OUT = (VaryingsDepth)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half fragDepth(VaryingsDepth IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

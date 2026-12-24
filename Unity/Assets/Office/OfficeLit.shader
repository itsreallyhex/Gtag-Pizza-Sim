// GT's URP renders no realtime lights, so the office lights itself: the mod fills the _Office* globals
// from the office's Light components every frame.
Shader "GtagPizzaSim/OfficeLit"
{
    Properties
    {
        _BaseMap ("Base", 2D) = "white" {}
        _EmissionMap ("Emission", 2D) = "white" {}
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 0)
        _Shine ("Shine", Range(0, 1)) = 0
        [Toggle(_CHARACTER)] _Character ("Character (normal, ORM, fill)", Float) = 0
        [Toggle(_HOLLOW)] _Hollow ("Hollow (thin shell, dark inside)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Normal] _NormalMap ("Normal", 2D) = "bump" {}
        _OrmMap ("AO Rough Metal", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
        #ifdef _CHARACTER
            float4 tangentOS : TANGENT;
        #endif
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        ENDHLSL

        Pass
        {
            Name "OfficeForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _CHARACTER
            #pragma shader_feature_local _HOLLOW
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"

            #define MAX_LIGHTS 8
            float4 _OfficeLightPos[MAX_LIGHTS];    // xyz position, w 1/range^2
            float4 _OfficeLightColor[MAX_LIGHTS];  // rgb colour x intensity, 0 when off
            float4 _OfficeLightDir[MAX_LIGHTS];    // xyz spot direction
            float4 _OfficeLightCone[MAX_LIGHTS];   // cone = saturate(dot * x + y); (0, 1) for point lights
            float _OfficeLightCount;
            float4 _OfficeAmbient;
            float4 _CharacterFill;   // rgb: a soft light from the viewer on characters only; on the room it would light the black walls
            float4 _OfficeGlow;       // the lamp's glow in the haze: xyz its middle, w its radius, 0 for none
            float4 _OfficeGlowColor;

            // The lamp's shadow of an animatronic, drawn by Mods/LampShadow.cs: her distance from the lamp in metres.
            TEXTURE2D(_LampShadowMap);
            float4x4 _LampShadowMatrix;
            float4 _LampShadowPos;      // xyz the lamp, w the tap spread in uv
            float _LampShadowLight;     // the light it belongs to, -1 for none

            // 4 taps for a soft edge; the normal offset and bias stop her shading herself where she is lit
            float LampShadow(float3 p, float3 geoNormal)
            {
                float3 q = p + geoNormal * 0.004;
                float4 c = mul(_LampShadowMatrix, float4(q, 1));
                float2 uv = c.xy / c.w * 0.5 + 0.5;
                if (c.w <= 0 || any(uv < 0) || any(uv > 1)) return 1;
                float d = distance(q, _LampShadowPos.xyz) - 0.006;
                float s = _LampShadowPos.w;
                float lit = step(d, SAMPLE_TEXTURE2D_LOD(_LampShadowMap, sampler_PointClamp, uv + float2(-s, -0.4 * s), 0).r)
                          + step(d, SAMPLE_TEXTURE2D_LOD(_LampShadowMap, sampler_PointClamp, uv + float2(s, 0.4 * s), 0).r)
                          + step(d, SAMPLE_TEXTURE2D_LOD(_LampShadowMap, sampler_PointClamp, uv + float2(-0.4 * s, s), 0).r)
                          + step(d, SAMPLE_TEXTURE2D_LOD(_LampShadowMap, sampler_PointClamp, uv + float2(0.4 * s, -s), 0).r);
                return lit * 0.25;
            }

            // FNAF 6's glow: a ball around the lamp, its falloff and its turn from yellow to orange measured from the footage.
            // Only the part of the ball in front of the surface is added, so whoever stands in it is not washed out.
            float3 Glow(float3 p, float2 pixel)
            {
                float3 eye = GetCameraPositionWS();
                float3 ray = p - eye;
                float len = length(ray);
                ray /= len;
                float3 toLamp = _OfficeGlow.xyz - eye;
                float along = dot(toLamp, ray);
                float h2 = max(dot(toLamp, toLamp) - along * along, 0);
                float r2 = _OfficeGlow.w * _OfficeGlow.w;
                if (h2 >= r2) return 0;
                float s = sqrt(r2 - h2);
                float inFront = smoothstep(-s, s, len - along) - smoothstep(-s, s, -along);
                float k = pow(1 - sqrt(h2 / r2), 2.4) * inFront;
                float3 c = _OfficeGlowColor.rgb * k * float3(1, lerp(0.7, 1, k), 1);
                // a dark gradient shows its 8-bit steps as rings; noise of about one step hides them
                return max(c + (InterleavedGradientNoise(pixel, 0) - 0.5) * 0.0086 * sqrt(c), 0);
            }

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_OrmMap); SAMPLER(sampler_OrmMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _EmissionMap_ST;
                float4 _EmissionColor;
                float _Shine;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            #ifdef _CHARACTER
                float4 tangentWS : TEXCOORD3;
            #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
            #ifdef _CHARACTER
                o.tangentWS = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
            #endif
                return o;
            }

            half4 frag(Varyings i
            #ifdef _HOLLOW
                , FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC
            #endif
                ) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normalWS);
                float3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
            #ifdef _CHARACTER
                // as her Blender material: base x AO, roughness and metal from the ORM, a tangent-space normal map
                float3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv));
                float3 t = normalize(i.tangentWS.xyz);
                n = normalize(bump.x * t + bump.y * cross(n, t) * i.tangentWS.w + bump.z * n);
                float3 orm = SAMPLE_TEXTURE2D(_OrmMap, sampler_OrmMap, i.uv).rgb;
                albedo *= orm.r;
                float3 f0 = lerp(0.04, albedo, orm.b);
                albedo *= 1 - 0.7 * orm.b;   // real metal keeps no colour of its own, but there is nothing here for it to reflect
                float power = exp2(10 * (1 - orm.g) + 1);
                float3 specColor = f0 * (power + 8) / 8;   // normalised Blinn-Phong: rough spreads the highlight, it keeps its energy
                float3 diffuse = (_OfficeAmbient.rgb + _CharacterFill.rgb * saturate(dot(n, normalize(view + float3(0, 0.2, 0)))));
            #else
                float power = 32;
                float3 specColor = _Shine;
                float3 diffuse = _OfficeAmbient.rgb;
            #endif
                float3 spec = 0;
                int count = (int)_OfficeLightCount;
                for (int k = 0; k < MAX_LIGHTS; k++)
                {
                    if (k >= count) break;
                    float3 toLight = _OfficeLightPos[k].xyz - i.positionWS;
                    float d2 = max(dot(toLight, toLight), 1e-4);
                    float3 l = toLight * rsqrt(d2);
                    float fade = saturate(1 - d2 * _OfficeLightPos[k].w);
                    float cone = saturate(dot(-l, _OfficeLightDir[k].xyz) * _OfficeLightCone[k].x + _OfficeLightCone[k].y);
                    float3 c = _OfficeLightColor[k].rgb * (fade * fade * cone * cone / d2);
                #ifdef _CHARACTER
                    if (k == (int)_LampShadowLight) c *= LampShadow(i.positionWS, normalize(i.normalWS));
                #endif
                    float ndl = saturate(dot(n, l));
                    diffuse += c * ndl;
                #ifdef _CHARACTER
                    spec += c * ndl * pow(saturate(dot(n, normalize(l + view))), power) * specColor;
                #else
                    spec += c * pow(saturate(dot(n, normalize(l + view))), power) * specColor;
                #endif
                }
                float3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb * _EmissionColor.rgb;
                float3 color = albedo * diffuse + spec + emission;
            #ifdef _HOLLOW
                color = IS_FRONT_VFACE(face, color, 0.006 * _OfficeAmbient.rgb);
            #endif
                return half4(color + Glow(i.positionWS, i.positionCS.xy), 1);
            }
            ENDHLSL
        }

        // Drawn only by Mods/LampShadow.cs, from the lamp: URP knows no such LightMode, so it never draws this itself.
        Pass
        {
            Name "LampDepth"
            Tags { "LightMode" = "LampDepth" }
            ZWrite On
            Cull Off   // hair strands are thin: either face may be the one nearer the lamp

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 _LampShadowPos;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            float frag(Varyings i) : SV_Target
            {
                return distance(i.positionWS, _LampShadowPos.xyz);
            }
            ENDHLSL
        }

        // URP may draw a depth prepass first; without this pass the office would fail that depth test.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull [_Cull]
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half frag(Varyings i) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}

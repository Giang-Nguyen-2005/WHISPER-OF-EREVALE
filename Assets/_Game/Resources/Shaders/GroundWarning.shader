// Attack warnings, drawn per world pixel (32 per unit) so any radius keeps the pixel size of the ground art
// and the bright edge sits exactly on the damage area. Shapes match GroundShape in CombatTelegraph.cs.
Shader "Erevale/GroundWarning"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _Center ("Centre xy, direction zw", Vector) = (0,0,1,0)
        [HideInInspector] _Shape ("Shape, size a, size b, rounding", Vector) = (0,1,1,0)
        [HideInInspector] _Fan ("Count, spread, weight, impact age (-1 = warning)", Vector) = (1,0,1,-1)
        [HideInInspector] _Progress ("Progress", Float) = 0
        [HideInInspector] _Edge ("Edge", Color) = (1,0.5,0.25,1)
        [HideInInspector] _Fill ("Fill", Color) = (0.85,0.2,0.12,1)
        [HideInInspector] _Clock ("Clock", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; UNITY_SKINNED_VERTEX_INPUTS };
            struct Varyings { COMMON_2D_OUTPUTS half4 color : COLOR; float2 world : TEXCOORD7; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _Edge, _Fill;
                float4 _Center, _Shape, _Fan;
                float _Progress, _Clock;
            CBUFFER_END
            static const float PX = 1.0 / 32.0;

            Varyings Vert(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.world = TransformObjectToWorld(input.positionOS.xyz).xy;
                output.color = input.color;
                return output;
            }
            float Bayer(float2 cell)
            {
                static const float m[16] = { 0,8,2,10, 12,4,14,6, 3,11,1,9, 15,7,13,5 };
                uint2 c = (uint2)(cell + 65536.0) % 4;
                return (m[c.y * 4 + c.x] + 0.5) / 16.0;
            }
            float Hash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
            float2 Turn(float2 v, float a) { float s, c; sincos(a, s, c); return float2(v.x * c - v.y * s, v.x * s + v.y * c); }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 cell = floor(input.world * 32.0);
                float2 p = (cell + 0.5) * PX - _Center.xy;
                float2 dir = _Center.zw;
                float along = dot(p, dir), across = abs(dot(p, float2(-dir.y, dir.x)));
                float d, reach; // signed distance to the edge; how much progress covers this pixel
                float shape = _Shape.x, dither = Bayer(cell);

                if (shape > 2.5) // thin dashed aim lines, one per projectile
                {
                    float best = 1e5, s = 0;
                    for (int i = 0; i < 24; i++)
                    {
                        if (i >= (int)_Fan.x) break;
                        float2 ray = Turn(dir, (i - (_Fan.x - 1.0) * 0.5) * _Fan.y);
                        float t = dot(p, ray), side = abs(dot(p, float2(-ray.y, ray.x)));
                        if (t > 0.35 && t < _Shape.y && side < best) { best = side; s = t; }
                    }
                    if (best > PX * 2.0) return 0;
                    bool dash = frac(s * 2.0 - _Clock * 2.5) < 0.55;
                    bool lit = s < _Shape.y * _Progress;
                    half a = (best < PX ? (lit ? 1.0 : 0.8) : 0.6) * _Fan.z;
                    if (!dash) return 0;
                    return half4(best < PX ? _Edge.rgb : half3(0.07, 0.04, 0.06), a) * half4(1, 1, 1, input.color.a);
                }
                if (shape < 0.5)
                {
                    float k = length(p / _Shape.yz);
                    // Exact for circles; for ellipses the gradient keeps the edge line equally thick all round.
                    float g = length(p / (_Shape.yz * _Shape.yz)) / max(k, 1e-4);
                    d = (k - 1.0) / max(g, 1e-4); reach = k;
                }
                else if (shape < 1.5)
                {
                    d = length(p - dir * clamp(along, 0.0, _Shape.y)) - _Shape.z;
                    reach = (along + _Shape.z) / (_Shape.y + 2.0 * _Shape.z);
                }
                else
                {
                    float angle = atan2(across, along), r = length(p);
                    float2 rim = float2(cos(_Shape.z), sin(_Shape.z));
                    float2 q = float2(along, across);
                    float sideDistance = length(q - rim * clamp(dot(q, rim), 0.0, _Shape.y));
                    d = (angle < _Shape.z ? max(r - _Shape.y, -sideDistance) : sideDistance) - _Shape.w;
                    reach = r / (_Shape.y + _Shape.w);
                }

                if (_Fan.w >= 0.0) // the hit landed: flash, then cracks and dust that fade in steps
                {
                    float age = _Fan.w;
                    if (d > PX * 2.0) return 0;
                    if (age < 0.18) return d > 0.0 ? half4(0.07, 0.04, 0.06, 0.8) : half4(1.0, 0.95, 0.78, dither < 0.8 ? 0.85 : 0.35);
                    float fade = 1.0 - floor((age - 0.18) / 0.82 * 5.0) / 5.0;
                    float r = length(p), size = shape < 0.5 ? _Shape.y : _Shape.z;
                    if (shape < 0.5)
                    {
                        float a = atan2(p.y, p.x) / 6.2831853 + 0.5, count = 7.0 + floor(size * 2.0);
                        float id = floor(a * count), seed = id + floor(_Center.x * 7.0) + floor(_Center.y * 13.0);
                        float bend = (Hash(seed + floor(r * 5.0) * 17.0) - 0.5) * 0.35;
                        float off = abs(frac(a * count) - 0.5 - bend) / count * 6.2831853 * r;
                        if (r < size * (0.45 + 0.5 * Hash(seed + 3.0)) && off < PX * (r < size * 0.45 ? 1.6 : 0.9)) return half4(0.10, 0.06, 0.07, 0.75 * fade);
                    }
                    float dust = 1.0 - smoothstep(0.0, size * 0.35, abs(-d - size * 0.12));
                    if (d < 0.0 && dither < dust * 0.55 * fade) return half4(_Edge.rgb * 0.55 + 0.4, 0.6 * fade);
                    return 0;
                }

                if (d > PX * 2.0) return 0;
                half weight = _Fan.z;
                if (d > 0.0) return half4(0.07, 0.04, 0.06, 0.9 * weight);                      // dark rim, outside the damage area
                if (d > -PX * 2.0) return half4(_Edge.rgb, weight);                              // bright edge, inside it
                if (d > -PX * 3.0) return half4(0.07, 0.04, 0.06, 0.6 * weight);
                bool filled = reach <= _Progress;
                if (filled && reach > _Progress - PX * 2.0 / max(0.3, _Shape.y)) return half4(_Edge.rgb, 0.85 * weight);
                if (shape > 0.5 && shape < 1.5) // chevrons run along the lane towards the target
                {
                    float wave = frac((along + across * 0.8) * 1.1 - _Clock * 2.2);
                    if (wave < 0.16 && across < _Shape.z - PX * 6.0) return half4(_Edge.rgb, 0.7 * weight);
                }
                if (filled) return half4(_Fill.rgb, (dither < 0.5 ? 0.62 : 0.28) * weight);
                return half4(_Fill.rgb, (dither < 0.25 ? 0.38 : 0.12) * weight);
            }
            ENDHLSL
        }
    }
}

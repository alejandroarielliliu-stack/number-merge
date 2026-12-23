Shader "NumberDrop/MascotVectorSDF"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _HaloColor ("Halo Color", Color) = (0.227,0.224,0.220,1)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "MascotVectorSDF"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float2 uv1      : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                float4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float2 uv1           : TEXCOORD1;
                float4 worldPosition : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            fixed4 _HaloColor;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = v.texcoord;
                OUT.uv1 = v.uv1;
                OUT.color = v.color * _Color;
                return OUT;
            }

            float smin(float a, float b, float k)
            {
                if (k <= 0.0001) return min(a, b);
                float h = saturate(0.5 + 0.5 * (b - a) / k);
                return lerp(b, a, h) - k * h * (1.0 - h);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // Normalized mascot coordinate space: face radius = 1.0, +y up, +x right.
                // Head center placed slightly below quad center (0.455) so protruding horns have ample top room.
                float2 p = (IN.texcoord - float2(0.5, 0.455)) * 4.30;
                float aa = max(max(abs(ddx(p.x)), abs(ddy(p.y))), 0.012);

                float t = saturate(IN.uv1.x);
                float u1 = saturate(t * 2.0);           // 0..1 across Easy -> Medium
                float u2 = saturate((t - 0.5) * 2.0);   // 0..1 across Medium -> Hard

                // 1. Base head + single-piece constant-thickness curved horns (emerge smoothly Medium -> Hard)
                float hornEase = u2 * u2 * (3.0 - 2.0 * u2);
                float2 q = float2(abs(p.x), p.y);

                // Circular arc capsule of constant radius 0.30 curving gently upward & outward
                float2 arcCenter = float2(0.12, 1.78);
                float arcRadius = 1.32;
                float aRoot = -1.65;
                float aTip = lerp(-1.14, -0.44, hornEase);
                float aMid = 0.5 * (aRoot + aTip);
                float aHalf = 0.5 * (aTip - aRoot);
                float2 dArc = q - arcCenter;
                float ang = atan2(dArc.y, dArc.x);
                float relAng = atan2(sin(ang - aMid), cos(ang - aMid));
                float clampedAng = aMid + clamp(relAng, -aHalf, aHalf);
                float2 closestHorn = arcCenter + arcRadius * float2(cos(clampedAng), sin(clampedAng));
                float dHornBlack = length(q - closestHorn) - 0.30;

                float dHeadBlack = length(p) - 1.32;
                float dBlack = smin(dHeadBlack, dHornBlack, 0.09 * hornEase);
                float dHalo = dBlack - 0.34;
                float dFace = length(p) - 1.00;

                // 2. Eyes + lower happy cheek arc (Easy) + angled mischievous upper eyelids (Easy -> Hard)
                float2 eyeCenter = float2(0.51, 0.02);
                float dEyeCircle = length(q - eyeCenter) - 0.35;

                // Lower happy cheek lifts the bottom of each eye in Easy and drops cleanly away by t=0.28
                float cheekOut = smoothstep(0.0, 0.28, t);
                float2 cheekCenter = float2(0.51, lerp(-0.54, -0.92, cheekOut));
                float dCheek = length(q - cheekCenter) - 0.43;

                // Upper straight angled eyelid lowers and tilts inward (\  /) smoothly from Easy -> Medium -> Hard
                float lidDropEasyToMed = 1.0 - pow(1.0 - u1, 2.2);
                float lidY = (t <= 0.5)
                    ? lerp(0.44, 0.12, lidDropEasyToMed)
                    : lerp(0.12, 0.04, u2);
                float lidAng = (t <= 0.5)
                    ? (0.26 * u1 * u1)
                    : lerp(0.26, 0.49, u2);

                float2 ep = q - eyeCenter;
                float2 lidN = float2(-sin(lidAng), cos(lidAng));
                float dUpperLid = dot(ep - float2(0.0, lidY), lidN);

                // Visible eye = inside black eye circle, outside lower happy cheek, and below upper angled lid
                float dVisibleEye = max(dEyeCircle, max(-dCheek, dUpperLid));

                // 3. White eye glints slide smoothly horizontally (right -> left) from Easy to Medium,
                //    then tuck cleanly under the steep angled lid from Medium to Hard
                float gSlide = smoothstep(0.0, 0.50, t);
                float gHard = smoothstep(0.50, 1.00, t);
                float2 leftGlintPos = lerp(float2(-0.37, 0.16), float2(-0.50, 0.09), gSlide);
                leftGlintPos = lerp(leftGlintPos, float2(-0.51, 0.07), gHard);
                float2 rightGlintPos = lerp(float2(0.62, 0.16), float2(0.50, 0.09), gSlide);
                rightGlintPos = lerp(rightGlintPos, float2(0.51, 0.07), gHard);

                float dGlint = min(length(p - leftGlintPos), length(p - rightGlintPos)) - 0.125;
                float dVisibleGlint = max(dGlint, dVisibleEye);

                // 4. Progressive circular mouth arc with flat radial ends:
                //    smoothly covers the left side while revealing more of the right side as t goes 0 -> 1
                float2 mp = p - float2(0.0, 0.06);
                float mr = length(mp);
                float mTheta = atan2(mp.x, -mp.y); // 0 = bottom, negative = left, positive = right
                float mStart = lerp(-0.80, -0.14, t);
                float mEnd   = lerp( 0.16,  0.84, t);
                float mMid   = 0.5 * (mStart + mEnd);
                float mHalf  = 0.5 * (mEnd - mStart);
                float dMouthRad = abs(mr - 0.67) - 0.105;
                float dMouthAng = (abs(mTheta - mMid) - mHalf) * max(mr, 0.67);
                float dMouth = max(dMouthRad, dMouthAng);

                // 5. Analytic subpixel-AA compositing
                float haloAlpha  = smoothstep(aa, -aa, dHalo);
                float blackAlpha = smoothstep(aa, -aa, dBlack);
                float faceAlpha  = smoothstep(aa, -aa, dFace);
                float eyeAlpha   = smoothstep(aa, -aa, dVisibleEye) * faceAlpha;
                float glintAlpha = smoothstep(aa, -aa, dVisibleGlint) * faceAlpha;
                float mouthAlpha = smoothstep(aa, -aa, dMouth) * faceAlpha;

                float3 col = _HaloColor.rgb;
                col = lerp(col, float3(0.0, 0.0, 0.0), blackAlpha);
                col = lerp(col, IN.color.rgb, faceAlpha);
                col = lerp(col, float3(0.0, 0.0, 0.0), eyeAlpha);
                col = lerp(col, float3(1.0, 1.0, 1.0), glintAlpha);
                col = lerp(col, float3(0.0, 0.0, 0.0), mouthAlpha);

                fixed4 finalColor = fixed4(col, haloAlpha * IN.color.a);

                #ifdef UNITY_UI_CLIP_RECT
                finalColor.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(finalColor.a - 0.001);
                #endif

                return finalColor;
            }
            ENDCG
        }
    }
}

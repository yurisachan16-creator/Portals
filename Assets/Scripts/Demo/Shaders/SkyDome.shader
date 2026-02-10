/*
 * 文件：SkyDome.shader
 * 功能概述：天空穹顶渐变着色器：根据 UV.y 在 _ColorA/_ColorB/_ColorC 之间插值，生成垂直方向的三段渐变天空。
 * 主要模块说明：
 * - vert：顶点变换与 UV 传递，并启用 Unity Fog 坐标传输。
 * - frag：根据 t=1-uv.y 进行分段 lerp，输出渐变色。
 * 作者信息：未知（仓库未提供）
 * 创建日期：未知
 * 修改日期：2026-02-11
 * 版本记录：
 * - v1.0：创建（日期未知）
 * - v1.1：2026-02-11 统一中文注释与补全说明
 */

Shader "Demo/SkyDome"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _ColorA("ColA", Color) = (1,1,1,1)
        _ColorB("ColB", Color) = (1,1,1,1)
        _ColorC("ColC", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // 启用 Fog 变体编译，使 UNITY_TRANSFER_FOG/UNITY_APPLY_FOG 生效
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _ColorA;
            float4 _ColorB;
            float4 _ColorC;

            // 顶点着色器：输出裁剪空间位置、UV，并传递 Fog 坐标。
            // 参数：v.vertex（模型空间顶点）、v.uv（纹理坐标）。返回：v2f。
            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                UNITY_TRANSFER_FOG(o,o.vertex);
                return o;
            }

            // 像素着色器：根据 UV.y 做三段渐变：
            // - t<0.5：_ColorA -> _ColorB
            // - t>=0.5：_ColorB -> _ColorC
            float4 frag (v2f i) : SV_Target
            {
                float t = 1-i.uv.y;
                if (t < 0.5) {
                    return lerp(_ColorA, _ColorB,t*2);
                }
                 return lerp(_ColorB, _ColorC,(t-0.5)*2);
            }
            ENDCG
        }
    }
}

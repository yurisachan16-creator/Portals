/*
 * 文件：Portal.shader
 * 功能概述：Portal 屏幕着色器，用于在 Portal 的 screen 上显示 _MainTex（RenderTexture）或显示占位颜色 _InactiveColour。
 * 主要模块说明：
 * - displayMask：由脚本控制的整型开关；1 显示 _MainTex，0 显示 _InactiveColour（用于递归渲染时避免自采样）。
 * - vert/frag：将顶点变换到裁剪空间并计算屏幕 UV，随后采样 _MainTex。
 * 作者信息：未知（仓库未提供）
 * 创建日期：未知
 * 修改日期：2026-02-11
 * 版本记录：
 * - v1.0：创建（日期未知）
 * - v1.1：2026-02-11 统一中文注释与补全说明
 */

Shader "Custom/Portal"
{
    Properties
    {
        _InactiveColour ("Inactive Colour", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 screenPos : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _InactiveColour;
            int displayMask; // 1：显示 _MainTex；0：显示 _InactiveColour（脚本通过 Material.SetInt("displayMask", ...) 控制）
            

            // 顶点着色器：输出裁剪空间位置与 screenPos（用于屏幕空间采样）。
            // 参数：v.vertex（模型空间顶点）。返回：v2f（SV_POSITION + screenPos）。
            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.screenPos = ComputeScreenPos(o.vertex);
                return o;
            }

            // 像素着色器：按屏幕 UV 采样 _MainTex，并用 displayMask 在 portalCol 与 _InactiveColour 之间切换。
            // 参数：i.screenPos（裁剪/屏幕坐标）。返回：最终颜色（SV_Target）。
            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.screenPos.xy / i.screenPos.w;
                fixed4 portalCol = tex2D(_MainTex, uv);
                return portalCol * displayMask + _InactiveColour * (1-displayMask);
            }
            ENDCG
        }
    }
    Fallback "Standard" // 仅用于阴影等回退渲染路径（Portal 屏幕通常不依赖 Standard 外观）
}

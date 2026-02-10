/*
 * 文件：Slice.shader
 * 功能概述：支持按平面切割（slice）的 Standard Surface Shader，用于 PortalTraveller 在穿越 Portal 时的“剖切”可视化。
 * 主要模块说明：
 * - sliceNormal/sliceCentre/sliceOffsetDst：由脚本写入的世界空间切片参数。
 * - clip(dot(offsetToSliceCentre, sliceNormal))：通过片元裁剪实现“半空间”隐藏。
 * 作者信息：未知（仓库未提供）
 * 创建日期：未知
 * 修改日期：2026-02-11
 * 版本记录：
 * - v1.0：创建（日期未知）
 * - v1.1：2026-02-11 统一中文注释与补全说明
 */

Shader "Custom/Slice"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0

        sliceNormal("normal", Vector) = (0,0,0,0)
        sliceCentre ("centre", Vector) = (0,0,0,0)
        sliceOffsetDst("offset", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "IgnoreProjector" = "True"  "RenderType"="Geometry" }
        LOD 200

        CGPROGRAM
        // 使用 Standard PBR 光照模型，并为所有光源类型启用阴影
        #pragma surface surf Standard addshadow
        // 目标 Shader Model 3.0，以获得更好的光照效果
        #pragma target 3.0

        sampler2D _MainTex;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
        };

        half _Glossiness;
        half _Metallic;
        fixed4 _Color;

        // 世界空间切片法线：从 sliceCentre 沿该方向的一侧将被裁剪（不可见）
        float3 sliceNormal;
        // 世界空间切片中心
        float3 sliceCentre;
        // 切片偏移距离：增大表示保留更多 mesh，减小表示裁剪更多 mesh
        float sliceOffsetDst;

        // Surface 函数：执行切片裁剪并输出 Standard 材质属性。
        // 参数：IN.worldPos（世界坐标），IN.uv_MainTex（纹理坐标）。
        // 输出：o（SurfaceOutputStandard：Albedo/Metallic/Smoothness/Alpha 等）。
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 adjustedCentre = sliceCentre + sliceNormal * sliceOffsetDst;
            float3 offsetToSliceCentre = adjustedCentre - IN.worldPos;
            // dot>0 时 clip 保留，dot<0 时 clip 丢弃；等价于以 adjustedCentre 为基准的半空间裁剪
            clip (dot(offsetToSliceCentre, sliceNormal));
            
            // Albedo：纹理颜色乘以 _Color
            fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;

            // Metallic/Smoothness：来自属性面板滑条
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "VertexLit"
}

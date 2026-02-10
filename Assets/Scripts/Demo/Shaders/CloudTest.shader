/*
 * 文件：CloudTest.shader
 * 功能概述：云材质示例（Standard Surface Shader），支持自定义 _Color 与 _Emission，并提供可选的顶点形变入口（当前注释掉）。
 * 主要模块说明：
 * - vert：顶点函数（示例），可用于基于 _Time 等做顶点扰动/摆动。
 * - surf：输出 Standard PBR 属性，并写入 Emission。
 * 作者信息：未知（仓库未提供）
 * 创建日期：未知
 * 修改日期：2026-02-11
 * 版本记录：
 * - v1.0：创建（日期未知）
 * - v1.1：2026-02-11 统一中文注释与补全说明
 */

// 升级说明：已将 '_Object2World' 替换为 'unity_ObjectToWorld'

Shader "Demo/CloudTest"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Emission ("Emission", Color) = (1,1,1,1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Transparent" }
        LOD 200

        CGPROGRAM
        // 使用 Standard PBR 光照模型，并为所有光源类型启用阴影
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow

        // 目标 Shader Model 3.0，以获得更好的光照效果
        #pragma target 3.0

        sampler2D _MainTex;

        struct Input
        {
            float2 uv_MainTex;
        };

        // 顶点函数：可选的顶点形变入口（示例实现）。
        // 参数：data.vertex（模型空间顶点）。返回：无（通过 inout 修改 data）。
        void vert(inout appdata_full data){
            float3 worldVert = mul (unity_ObjectToWorld, data.vertex);
            // 示例（未启用）：基于 _Time 与 worldVert 做正弦扰动
            // data.vertex.xyz += sin(_Time.x + data.vertex.xyz + worldVert * .1) * .2;
        }

        half _Glossiness;
        half _Metallic;
        fixed4 _Color;
        fixed4 _Emission;

        // GPU Instancing 支持：使用本 shader 的材质需勾选 “Enable Instancing”。
        // 说明：此处仅保留 Unity 默认模板结构，当前未添加 per-instance 自定义属性。
        // #pragma instancing_options assumeuniformscaling
        UNITY_INSTANCING_BUFFER_START(Props)
            // 可在此添加更多 per-instance 属性
        UNITY_INSTANCING_BUFFER_END(Props)

        // Surface 函数：输出 Standard 材质属性。
        // 参数：IN.uv_MainTex。输出：o（SurfaceOutputStandard）。
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // Albedo：纹理颜色乘以 _Color
            fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            // Metallic/Smoothness：来自属性面板滑条
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Emission = _Emission;
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

/*
 * 文件：CameraUtility.cs
 * 功能概述：提供与 Camera/视锥体相关的通用计算工具，包括 Renderer 可见性判定与 Mesh bounds 的屏幕矩形计算。
 * 主要模块说明：
 * - VisibleFromCamera：基于 GeometryUtility 的视锥体包围盒测试。
 * - BoundsOverlap：判断两个 Mesh 在视口空间的投影矩形是否重叠，用于 Portal 递归渲染的可见性裁剪。
 * - GetScreenRectFromBounds：将 bounds 的 8 个角投影到 viewport 空间，得到 MinMax3D。
 * 作者信息：未知（仓库未提供）
 * 创建日期：未知
 * 修改日期：2026-02-11
 * 版本记录：
 * - v1.0：创建（日期未知）
 * - v1.1：2026-02-11 统一中文注释与补全方法说明
 */

using UnityEngine;

/// <summary>
/// CameraUtility：相机/屏幕空间相关计算工具集合。
/// </summary>
public static class CameraUtility {
    /// <summary>
    /// 立方体 bounds 的 8 个角方向偏移（±1 组合），用于从 bounds.extents 生成 8 个角点。
    /// </summary>
    static readonly Vector3[] cubeCornerOffsets = {
        new Vector3 (1, 1, 1),
        new Vector3 (-1, 1, 1),
        new Vector3 (-1, -1, 1),
        new Vector3 (-1, -1, -1),
        new Vector3 (-1, 1, -1),
        new Vector3 (1, -1, -1),
        new Vector3 (1, 1, -1),
        new Vector3 (1, -1, 1),
    };

    /// <summary>
    /// 判断 renderer 是否在 camera 的视锥体内可见（基于 AABB 与 frustum plane 测试）。
    /// </summary>
    /// <param name="renderer">待测试的 Renderer。</param>
    /// <param name="camera">用于计算视锥体的 Camera。</param>
    /// <returns>可见返回 true，否则返回 false。</returns>
    /// <remarks>
    /// 参考：Unity Wiki IsVisibleFrom（实现思路来源）。
    /// 可能抛出的异常：System.NullReferenceException（renderer 或 camera 为 null 时）。
    /// </remarks>
    public static bool VisibleFromCamera (Renderer renderer, Camera camera) {
        Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes (camera);
        return GeometryUtility.TestPlanesAABB (frustumPlanes, renderer.bounds);
    }

    /// <summary>
    /// 判断 nearObject 与 farObject 在 camera 视口空间的投影矩形是否重叠，并要求 farObject 的 zMax 大于 nearObject 的 zMin（确认为“更远”）。
    /// </summary>
    /// <param name="nearObject">较近的 MeshFilter。</param>
    /// <param name="farObject">较远的 MeshFilter。</param>
    /// <param name="camera">用于投影到视口空间的 Camera。</param>
    /// <returns>满足“更远且重叠”返回 true，否则返回 false。</returns>
    /// <remarks>
    /// 该判定用于 Portal 的递归渲染裁剪：若通过当前 Portal 看不到 linkedPortal，则可以提前停止递归。
    /// 可能抛出的异常：System.NullReferenceException（参数为 null 或 sharedMesh 缺失时）。
    /// </remarks>
    public static bool BoundsOverlap (MeshFilter nearObject, MeshFilter farObject, Camera camera) {

        var near = GetScreenRectFromBounds (nearObject, camera);
        var far = GetScreenRectFromBounds (farObject, camera);

        // 确保 farObject 的投影深度确实“更远”
        if (far.zMax > near.zMin) {
            // X 轴不重叠
            if (far.xMax < near.xMin || far.xMin > near.xMax) {
                return false;
            }
            // Y 轴不重叠
            if (far.yMax < near.yMin || far.yMin > near.yMax) {
                return false;
            }
            // X/Y 都重叠
            return true;
        }
        return false;
    }

    /// <summary>
    /// 将 renderer.sharedMesh.bounds 投影到 viewport 空间，返回覆盖其投影的最小矩形范围（MinMax3D）。
    /// </summary>
    /// <param name="renderer">用于获取 sharedMesh.bounds 的 MeshFilter。</param>
    /// <param name="mainCamera">用于执行 WorldToViewportPoint 的 Camera。</param>
    /// <returns>若至少一个角点在相机前方，返回有效 MinMax3D；否则返回空 MinMax3D。</returns>
    /// <remarks>
    /// 当角点在相机后方时，WorldToViewportPoint 的结果会产生“翻转”，这里将 x/y clamp 到对侧边缘以纠正。
    /// 思路来源参考：turiyaware 关于 WorldToScreenPoint/WorldToViewportPoint 的处理文章。
    /// 可能抛出的异常：System.NullReferenceException（参数为 null 或 sharedMesh 缺失时）。
    /// </remarks>
    public static MinMax3D GetScreenRectFromBounds (MeshFilter renderer, Camera mainCamera) {
        MinMax3D minMax = new MinMax3D (float.MaxValue, float.MinValue);

        Vector3[] screenBoundsExtents = new Vector3[8];
        var localBounds = renderer.sharedMesh.bounds;
        bool anyPointIsInFrontOfCamera = false;

        for (int i = 0; i < 8; i++) {
            Vector3 localSpaceCorner = localBounds.center + Vector3.Scale (localBounds.extents, cubeCornerOffsets[i]);
            Vector3 worldSpaceCorner = renderer.transform.TransformPoint (localSpaceCorner);
            Vector3 viewportSpaceCorner = mainCamera.WorldToViewportPoint (worldSpaceCorner);

            if (viewportSpaceCorner.z > 0) {
                anyPointIsInFrontOfCamera = true;
            } else {
                // 当点在相机后方时，它会被“翻转”到视口的对侧；这里通过 clamp 到对侧边缘进行纠正
                viewportSpaceCorner.x = (viewportSpaceCorner.x <= 0.5f) ? 1 : 0;
                viewportSpaceCorner.y = (viewportSpaceCorner.y <= 0.5f) ? 1 : 0;
            }

            // 用该角点更新 MinMax3D 范围
            minMax.AddPoint (viewportSpaceCorner);
        }

        // 若所有角点都在相机后方，则返回空范围
        if (!anyPointIsInFrontOfCamera) {
            return new MinMax3D ();
        }

        return minMax;
    }

    /// <summary>
    /// 视口空间下的 Min/Max 边界集合（x/y/z）。
    /// </summary>
    public struct MinMax3D {
        /// <summary>最小 x。</summary>
        public float xMin;
        /// <summary>最大 x。</summary>
        public float xMax;
        /// <summary>最小 y。</summary>
        public float yMin;
        /// <summary>最大 y。</summary>
        public float yMax;
        /// <summary>最小 z。</summary>
        public float zMin;
        /// <summary>最大 z。</summary>
        public float zMax;

        /// <summary>
        /// 初始化各轴的 min/max（用于快速设置为 float.MaxValue/float.MinValue 或相同初值）。
        /// </summary>
        /// <param name="min">初始最小值。</param>
        /// <param name="max">初始最大值。</param>
        /// <remarks>
        /// 返回值：无。可能抛出的异常：无（按当前实现）。
        /// </remarks>
        public MinMax3D (float min, float max) {
            this.xMin = min;
            this.xMax = max;
            this.yMin = min;
            this.yMax = max;
            this.zMin = min;
            this.zMax = max;
        }

        /// <summary>
        /// 将 point 合并到当前范围中，更新 x/y/z 的 min/max。
        /// </summary>
        /// <param name="point">需要纳入范围的点（通常为 viewportSpace 坐标）。</param>
        /// <remarks>
        /// 返回值：无。可能抛出的异常：无（按当前实现）。
        /// </remarks>
        public void AddPoint (Vector3 point) {
            xMin = Mathf.Min (xMin, point.x);
            xMax = Mathf.Max (xMax, point.x);
            yMin = Mathf.Min (yMin, point.y);
            yMax = Mathf.Max (yMax, point.y);
            zMin = Mathf.Min (zMin, point.z);
            zMax = Mathf.Max (zMax, point.z);
        }
    }

}

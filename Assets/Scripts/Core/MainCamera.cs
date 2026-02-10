/*
 * 文件：MainCamera.cs
 * 功能概述：在主相机渲染生命周期中驱动所有 Portal 的渲染流程（PrePortalRender/Render/PostPortalRender）。
 * 主要模块说明：
 * - Awake：缓存场景中的 Portal 数组。
 * - OnPreCull：在主相机裁剪前依次调用 Portal 渲染三阶段，确保 RenderTexture 在主相机渲染前就绪。
 * 作者信息：未知（仓库未提供）
 * 创建日期：未知
 * 修改日期：2026-02-11
 * 版本记录：
 * - v1.0：创建（日期未知）
 * - v1.1：2026-02-11 统一中文注释与补全方法说明
 */

using UnityEngine;

/// <summary>
/// MainCamera：挂载到主 Camera 上，用于统一调度 Portal 的渲染时序。
/// </summary>
public class MainCamera : MonoBehaviour {

    /// <summary>
    /// 场景内所有 Portal 缓存列表（Awake 时通过 FindObjectsOfType 获取）。
    /// </summary>
    Portal[] portals;

    /// <summary>
    /// Unity 生命周期：缓存场景中所有 Portal。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：无（按当前实现）。
    /// </remarks>
    void Awake () {
        portals = FindObjectsOfType<Portal> ();
    }

    /// <summary>
    /// Unity 相机回调：在相机执行剔除（culling）之前调用，用于驱动 Portal 的三段式渲染流程。
    /// </summary>
    /// <remarks>
    /// 调用顺序：对所有 Portal 先 PrePortalRender，再 Render，最后 PostPortalRender。
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：无（按当前实现；若 Portal 内部依赖未正确配置可能抛出 NullReferenceException）。
    /// </remarks>
    void OnPreCull () {

        for (int i = 0; i < portals.Length; i++) {
            portals[i].PrePortalRender ();
        }
        for (int i = 0; i < portals.Length; i++) {
            portals[i].Render ();
        }

        for (int i = 0; i < portals.Length; i++) {
            portals[i].PostPortalRender ();
        }

    }

}

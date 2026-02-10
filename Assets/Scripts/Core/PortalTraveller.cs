/*
 * 文件：PortalTraveller.cs
 * 功能概述：定义可穿越 Portal 的对象基类，负责创建/管理 graphicsClone，并提供 Teleport 及切片参数写入能力。
 * 主要模块说明：
 * - Teleport：被 Portal 调用以完成位置/旋转（以及派生类扩展的速度等状态）变换。
 * - EnterPortalThreshold/ExitPortalThreshold：进入/离开 Portal 触发区时创建/激活或隐藏 graphicsClone，并初始化切片相关材质集合。
 * - SetSliceOffsetDst：为原物体或克隆体写入 sliceOffsetDst，用于 shader 切片。
 * 作者信息：未知（仓库未提供）
 * 创建日期：未知
 * 修改日期：2026-02-11
 * 版本记录：
 * - v1.0：创建（日期未知）
 * - v1.1：2026-02-11 统一中文注释与补全方法说明
 */

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// PortalTraveller：可被 Portal 跟踪与传送的对象基类。
/// </summary>
public class PortalTraveller : MonoBehaviour {

    /// <summary>
    /// 代表“可见模型”的根 GameObject（通常为子物体），用于生成 graphicsClone。
    /// </summary>
    public GameObject graphicsObject;
    /// <summary>
    /// graphicsObject 的克隆体；当对象进入 Portal 触发区时创建并用于另一侧可视化。
    /// </summary>
    public GameObject graphicsClone { get; set; }
    /// <summary>
    /// 上一帧相对 Portal 的偏移向量，用于检测是否跨越 Portal 平面。
    /// </summary>
    public Vector3 previousOffsetFromPortal { get; set; }

    /// <summary>
    /// 原物体（graphicsObject）上所有 MeshRenderer 的材质集合，用于写入切片参数。
    /// </summary>
    public Material[] originalMaterials { get; set; }
    /// <summary>
    /// 克隆体（graphicsClone）上所有 MeshRenderer 的材质集合，用于写入切片参数。
    /// </summary>
    public Material[] cloneMaterials { get; set; }

    /// <summary>
    /// 执行传送：默认仅设置 transform.position 与 transform.rotation。
    /// </summary>
    /// <param name="fromPortal">传送前所在的 Portal（源）。</param>
    /// <param name="toPortal">传送后对应的 Portal（目标）。</param>
    /// <param name="pos">传送后的世界坐标位置。</param>
    /// <param name="rot">传送后的世界坐标旋转。</param>
    /// <remarks>
    /// 返回值：无。
    /// 可能抛出的异常：无（按当前实现）。
    /// 派生类可重写以同步 CharacterController 速度、Rigidbody 速度等状态。
    /// </remarks>
    public virtual void Teleport (Transform fromPortal, Transform toPortal, Vector3 pos, Quaternion rot) {
        transform.position = pos;
        transform.rotation = rot;
    }

    /// <summary>
    /// 当首次接触 Portal 触发区时调用：创建或激活 graphicsClone，并缓存原/克隆材质数组。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：
    /// - System.NullReferenceException：graphicsObject 未赋值，或其子层级缺少 MeshRenderer 时（取材质阶段）。
    /// </remarks>
    public virtual void EnterPortalThreshold () {
        if (graphicsClone == null) {
            graphicsClone = Instantiate (graphicsObject);
            graphicsClone.transform.parent = graphicsObject.transform.parent;
            graphicsClone.transform.localScale = graphicsObject.transform.localScale;
            originalMaterials = GetMaterials (graphicsObject);
            cloneMaterials = GetMaterials (graphicsClone);
        } else {
            graphicsClone.SetActive (true);
        }
    }

    /// <summary>
    /// 当不再接触 Portal 触发区时调用（不包含 Teleport 导致的离开）：隐藏 graphicsClone，并关闭切片效果。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：System.NullReferenceException（尚未 EnterPortalThreshold 即调用时）。
    /// </remarks>
    public virtual void ExitPortalThreshold () {
        graphicsClone.SetActive (false);
        // 关闭切片：将 sliceNormal 置为 0，具体效果依赖 shader 实现
        for (int i = 0; i < originalMaterials.Length; i++) {
            originalMaterials[i].SetVector ("sliceNormal", Vector3.zero);
        }
    }

    /// <summary>
    /// 设置切片偏移距离 sliceOffsetDst，用于控制切片平面沿法线方向的偏移。
    /// </summary>
    /// <param name="dst">偏移距离（单位：世界坐标）。</param>
    /// <param name="clone">true 表示写入 cloneMaterials；false 表示写入 originalMaterials。</param>
    /// <remarks>
    /// 返回值：无。可能抛出的异常：System.NullReferenceException（材质数组未初始化时）。
    /// </remarks>
    public void SetSliceOffsetDst (float dst, bool clone) {
        for (int i = 0; i < originalMaterials.Length; i++) {
            if (clone) {
                cloneMaterials[i].SetFloat ("sliceOffsetDst", dst);
            } else {
                originalMaterials[i].SetFloat ("sliceOffsetDst", dst);
            }

        }
    }

    /// <summary>
    /// 收集 g 及其子物体所有 MeshRenderer 的 materials，并扁平化为 Material 数组返回。
    /// </summary>
    /// <param name="g">目标 GameObject。</param>
    /// <returns>按遍历顺序收集到的 Material[]。</returns>
    /// <remarks>
    /// 可能抛出的异常：System.NullReferenceException（g 为 null 时）。
    /// 注意：访问 renderer.materials 会实例化材质（Unity 行为），可能带来额外内存/性能开销。
    /// </remarks>
    Material[] GetMaterials (GameObject g) {
        var renderers = g.GetComponentsInChildren<MeshRenderer> ();
        var matList = new List<Material> ();
        foreach (var renderer in renderers) {
            foreach (var mat in renderer.materials) {
                matList.Add (mat);
            }
        }
        return matList.ToArray ();
    }
}

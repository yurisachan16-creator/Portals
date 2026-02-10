/*
 * 文件：PortalPhysicsObject.cs
 * 功能概述：带 Rigidbody 的 PortalTraveller 示例，实现穿越 Portal 时同步线速度与角速度。
 * 主要模块说明：
 * - Awake：缓存 Rigidbody，并按 colors 循环为物体设置颜色（用于区分实例）。
 * - Teleport：调用基类 Teleport 后，将 rigidbody.velocity/rigidbody.angularVelocity 转换到目标 Portal 坐标系。
 * 作者信息：未知（仓库未提供）
 * 创建日期：未知
 * 修改日期：2026-02-11
 * 版本记录：
 * - v1.0：创建（日期未知）
 * - v1.1：2026-02-11 统一中文注释与补全方法说明
 */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent (typeof (Rigidbody))]
/// <summary>
/// PortalPhysicsObject：Rigidbody 物体的 PortalTraveller 示例实现。
/// </summary>
public class PortalPhysicsObject : PortalTraveller {

    /// <summary>
    /// 示例用力大小（当前脚本未使用，可能用于扩展示例行为）。
    /// </summary>
    public float force = 10;
    /// <summary>
    /// 缓存的 Rigidbody（使用 new 隐藏 MonoBehaviour.rigidbody 旧成员）。
    /// </summary>
    new Rigidbody rigidbody;
    /// <summary>
    /// 颜色列表，用于为不同实例分配不同颜色。
    /// </summary>
    public Color[] colors;
    /// <summary>
    /// 静态索引：用于在所有实例间轮询 colors。
    /// </summary>
    static int i;

    /// <summary>
    /// Unity 生命周期：缓存 Rigidbody，并为 graphicsObject 设置颜色。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：
    /// - System.NullReferenceException：graphicsObject 未赋值，或缺少 MeshRenderer，或 colors 为空时。
    /// - System.IndexOutOfRangeException：colors.Length 为 0 时访问 colors[i]。
    /// </remarks>
    void Awake () {
        rigidbody = GetComponent<Rigidbody> ();
        graphicsObject.GetComponent<MeshRenderer> ().material.color = colors[i];
        i++;
        if (i > colors.Length - 1) {
            i = 0;
        }
    }

    /// <summary>
    /// 穿越 Portal 时的传送处理：在位置/旋转变换后同步 Rigidbody 的线速度与角速度到目标 Portal 坐标系。
    /// </summary>
    /// <param name="fromPortal">源 Portal。</param>
    /// <param name="toPortal">目标 Portal。</param>
    /// <param name="pos">传送后的世界坐标位置。</param>
    /// <param name="rot">传送后的世界坐标旋转。</param>
    /// <remarks>
    /// 返回值：无。
    /// 可能抛出的异常：System.NullReferenceException（rigidbody 未初始化或 Portal 引用为 null 时）。
    /// </remarks>
    public override void Teleport (Transform fromPortal, Transform toPortal, Vector3 pos, Quaternion rot) {
        base.Teleport (fromPortal, toPortal, pos, rot);
        rigidbody.velocity = toPortal.TransformVector (fromPortal.InverseTransformVector (rigidbody.velocity));
        rigidbody.angularVelocity = toPortal.TransformVector (fromPortal.InverseTransformVector (rigidbody.angularVelocity));
    }
}

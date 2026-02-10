/*
 * 文件：CloudCoreTest.cs
 * 功能概述：云团核心示例：提供水平/垂直衰减参数与最大缩放值，并围绕父物体旋转（用于 CloudBehaviorTest 的缩放计算）。
 * 主要模块说明：
 * - 参数：falloffDstHorizontal/falloffVertical/maxScale 用于距离衰减与缩放上限。
 * - 行为：Start 随机旋转速度；Update 围绕父物体旋转。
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

/// <summary>
/// CloudCoreTest：云团核心参数与旋转行为示例（非生产代码）。
/// </summary>
public class CloudCoreTest : MonoBehaviour {

    /// <summary>水平衰减距离（单位：米）。</summary>
    public float falloffDstHorizontal = 3;
    /// <summary>垂直衰减距离（单位：米）。</summary>
    public float falloffVertical = 1.5f;
    /// <summary>云朵缩放的最大值。</summary>
    public float maxScale = 1;

    /// <summary>旋转速度随机范围（度/秒）。</summary>
    public Vector2 rotSpeedMinMax = new Vector2 (10, 20);

    float rotSpeed;

    [HideInInspector]
    /// <summary>
    /// 缓存的 Transform（对外暴露以减少外部 GetComponent/transform 访问开销）。
    /// </summary>
    public Transform myTransform;

    /// <summary>
    /// Unity 生命周期：随机旋转速度并缓存 Transform。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：无（按当前实现）。
    /// </remarks>
    void Start () {
        rotSpeed = Random.Range (rotSpeedMinMax.x, rotSpeedMinMax.y);
        myTransform = transform;
    }

    /// <summary>
    /// Unity 生命周期：围绕父物体旋转。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：System.NullReferenceException（transform.parent 为空时 RotateAround 会报错/异常）。
    /// </remarks>
    void Update () {
        myTransform.RotateAround (transform.parent.position, Vector3.up, Time.deltaTime * rotSpeed);
    }
}

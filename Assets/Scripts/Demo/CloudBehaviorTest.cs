/*
 * 文件：CloudBehaviorTest.cs
 * 功能概述：云朵行为示例：围绕父物体旋转，并根据与多个 CloudCoreTest 的距离衰减计算缩放（模拟云团体积变化）。
 * 主要模块说明：
 * - Start：随机旋转速度，并缓存场景中的 CloudCoreTest 列表与 Transform。
 * - Update：围绕父物体旋转；计算与每个 cloudCentre 的水平/垂直衰减系数，取最大缩放值应用到自身。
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
/// CloudBehaviorTest：云朵个体行为示例（非生产代码）。
/// </summary>
public class CloudBehaviorTest : MonoBehaviour {
    /// <summary>
    /// 旋转速度随机范围（度/秒）。
    /// </summary>
    public Vector2 rotSpeedMinMax = new Vector2 (10, 20);

    float rotSpeed;

    CloudCoreTest[] cloudCentres;
    Transform myTransform;

    /// <summary>
    /// Unity 生命周期：随机旋转速度，并缓存 cloudCentres 与自身 Transform。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：System.NullReferenceException（transform.parent 为空时 Update.RotateAround 会报错/异常）。
    /// </remarks>
    void Start () {
        rotSpeed = Random.Range (rotSpeedMinMax.x, rotSpeedMinMax.y);
        cloudCentres = FindObjectsOfType<CloudCoreTest> ();
        myTransform = transform;
    }

    /// <summary>
    /// Unity 生命周期：围绕父物体旋转，并根据与各个 CloudCoreTest 的距离计算并应用缩放。
    /// </summary>
    /// <remarks>
    /// 参数：无。返回值：无。
    /// 可能抛出的异常：无（按当前实现；若 cloudCentres 为空则 maxScale 保持 0，导致对象缩放为 0）。
    /// 算法说明：
    /// - 水平衰减：tH = 1 - clamp01(sqrDstHorizontal / falloffDstHorizontal²)
    /// - 垂直衰减：tV = 1 - clamp01(sqrDstVertical / falloffVertical²)
    /// - 综合缩放：max(tV * tH * cloudCentre.maxScale)
    /// </remarks>
    void Update () {
        myTransform.RotateAround (transform.parent.position, Vector3.up, Time.deltaTime * rotSpeed);
        float maxScale = 0;
        for (int i = 0; i < cloudCentres.Length; i++) {
            CloudCoreTest cloudCentre = cloudCentres[i];
            Vector3 offset = (myTransform.position - cloudCentre.transform.position);
            float sqrDstHorizontal = offset.x * offset.x + offset.z * offset.z;
            float sqrDstVertical = offset.y * offset.y;
            float tH = 1 - Mathf.Min (1, sqrDstHorizontal / (cloudCentre.falloffDstHorizontal * cloudCentre.falloffDstHorizontal));
            float tV = 1 - Mathf.Min (1, sqrDstVertical / (cloudCentre.falloffVertical * cloudCentre.falloffVertical));
            // 备用思路（未使用）：用总距离 sqrDst 做单一衰减曲线
            // float t = 1 - Mathf.Min(1, sqrDst / (falloffDst * falloffDst));
            maxScale = Mathf.Max (maxScale, tV * tH * cloudCentre.maxScale);
        }
        myTransform.localScale = Vector3.one * maxScale;
    }
}

using PLAYERTWO.PlatformerProject;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class CoolFlash : MonoBehaviour
{
    #region 成员变量
    public Health m_health;

    // 受击闪烁时的颜色
    public Color flashColor = Color.gray;

    [Header("渲染组件")]
    // 需要执行闪烁效果的蒙皮网格渲染器数组
    public SkinnedMeshRenderer[] renderers;

    public float flashSpeed = 8f;            // 闪烁速度（越大越快）

    #endregion

    #region 成员方法
    /// <summary>
    /// 启动闪烁效果。
    /// 会停止当前所有的协程，
    /// 然后对指定的渲染器材质执行闪烁动画。
    /// </summary>
    public virtual void RecoveringFlash()
    {
        #region 第一步：先停止之前可能正在运行的闪烁协程
        StopAllCoroutines();
        #endregion

        if (m_health == null)
        {
            m_health = GetComponent<Health>();
        }

        // 遍历所有需要闪烁的模型渲染器
        foreach (var renderer in renderers)
        {
            // 为每个材质启动一个闪烁协程
            StartCoroutine(InvincibleCoroutine(renderer));
        }
    }

    // 无敌协程（控制无敌时间 + 闪烁）
    IEnumerator InvincibleCoroutine(SkinnedMeshRenderer renderer)
    {
        #region 第一步：初始化变量
        var flashColor = this.flashColor;       // 闪烁目标颜色
        var initialColor = Color.white;      // 材质原始颜色
        #endregion

        float timer = 0;

        // 无敌时间内循环闪烁
        while (m_health.recovering)
        {
            // Lerp 0~1 来回循环，实现平滑呼吸闪烁
            float pingPong = Mathf.PingPong(timer * flashSpeed, 1);

            // 对所有部件 白色 ↔ 无敌色 平滑过渡
            renderer.material.color = Color.Lerp(initialColor, flashColor, pingPong);

            timer += Time.deltaTime;
            yield return null;
        }

        // 无敌结束，强制显示玩家
        renderer.material.color = initialColor;
    }
    #endregion

    #region 生命周期函数
    protected void Awake()
    {
        if(m_health == null)
        {
            m_health = GetComponent<Health>();
        }
    }
    #endregion
}

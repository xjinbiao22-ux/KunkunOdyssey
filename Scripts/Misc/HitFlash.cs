using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PLAYERTWO.PlatformerProject
{
    // 要求该组件必须绑定在一个带有 Health 组件的对象上
    [RequireComponent(typeof(Health))]
    [AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Hit Flash")]
    public class HitFlash : MonoBehaviour
    {
        #region 成员变量/属性

        #region 事件
        public UnityEvent finish_HitFlash;
        #endregion

        #region 渲染器数组
        [Header("Flash Settings")]
        //需要执行闪烁效果的蒙皮网格渲染器数组（该组件会挂载在需要变色的gameObject上，然后在inspector上，把需要变色的渲染器托给renderers）
        public SkinnedMeshRenderer[] renderers;
        #endregion

        #region 受击闪烁时的颜色
        public Color flashColor = Color.red;
        #endregion

        #region 闪烁持续时间
        public float flashDuration = 0.5f;
        #endregion

        #region Health脚本引用
        public Health m_health;
        #endregion

        #endregion

        #region 成员方法

        #region 启动闪烁效果的入口函数
        /// <summary>
        /// 启动闪烁效果。
        /// 会停止当前所有的协程，
        /// 然后对指定的渲染器材质执行闪烁动画。
        /// </summary>
        public virtual void Flash()
        {
            #region 第一步：先停止之前可能正在运行的闪烁协程
            StopAllCoroutines();
            #endregion

            #region 第二步：遍历所有需要闪烁的模型渲染器
            foreach (var renderer in renderers)
            {
                #region 第三步：为每个材质启动一个闪烁协程
                StartCoroutine(FlashRoutine(renderer.material));
                #endregion
            }
            #endregion
        }
        #endregion

        #region 执行具体的闪烁逻辑的协程。
        /// <summary>
        /// 执行具体的闪烁逻辑的协程。
        /// 在 flashDuration 时间内将材质颜色
        /// 从 flashColor 逐渐过渡回原始颜色。
        /// </summary>
        /// <param name="material">要闪烁的材质</param>
        protected virtual IEnumerator FlashRoutine(Material material)
        {
            #region 第一步：初始化变量
            var elapsedTime = 0f;                   // 已经过的时间
            var flashColor = this.flashColor;       // 闪烁目标颜色
            var initialColor = material.color;      // 材质原始颜色
            #endregion

            #region 第二步：在闪烁持续时间内，不断插值改变颜色
            while (elapsedTime < flashDuration)
            {
                #region 1、时间增加
                elapsedTime += Time.deltaTime;
                #endregion

                #region 2、使用 Lerp 从原始颜色过渡闪烁颜色
                material.color = Color.Lerp(flashColor, initialColor, elapsedTime / flashDuration);
                #endregion

                yield return null; // 等待下一帧
            }
            #endregion

            #region 第三步：恢复成初始颜色
            material.color = initialColor;
            #endregion

            #region 第四步：触发 关心 受伤变色协程完成的unityEvent
            if (!m_health.isEmpty)
            {
                finish_HitFlash?.Invoke();
            }
            #endregion
        }
        #endregion

        #region 恢复颜色
        public void ResetColor()
        {
            foreach (Renderer r in renderers)
            {
                if (r != null)
                {
                    // 恢复为白色（原始颜色）
                    r.material.SetColor("_Color", Color.white);
                }
            }
        }
        #endregion

        #endregion

        #region 生命周期函数

        #region start
        /// <summary>
        /// 初始化时绑定 Health 组件，并监听其 onDamage 事件。
        /// 当对象受到伤害时自动触发 Flash 效果。
        /// </summary>
        protected virtual void Start()
        {
            m_health = GetComponent<Health>();
            // 当受到伤害时执行 Flash （HitFlash是一个体系下的，可以直接引用监听)
            m_health.onDamage.AddListener(Flash);

            for( int i = 0; i < renderers.Length; i++  )
            {
                Debug.Log(renderers[i].name);
                Debug.Log(renderers[i].bounds.size);
            }
        }
        #endregion

        #endregion
    }
}
using System.Collections;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /*
     让一个物体上下移动：
            比如：地刺的尖刺上下移动，按钮被踩的上下按动，木桩的上下移动
     */

    // 将该组件添加到 Unity 的菜单中，方便在 Inspector 中添加
    [AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Mover")]
    public class Mover : MonoBehaviour
    {
        #region 成员变量/属性

        #region 初始局部位置
        // 记录物体的初始局部位置
        protected Vector3 m_initialPosition;
        #endregion


        [Header("位移设置")]
        // 偏移量，物体移动后的位置 = 到初始位置 + offset 的位置
        public Vector3 offset;

        // 应用偏移的持续时间（秒）
        public float duration;

        // 复位到初始位置的持续时间（秒）
        public float resetDuration;

        #endregion

        #region 成员方法

        #region 偏移
        /// <summary>
        /// 应用偏移效果：
        /// 将物体从初始位置平滑移动到 (初始位置 + offset)。
        /// </summary>
        public virtual void ApplyOffset()
        {
            // 停止所有正在执行的协程，避免动画冲突
            StopAllCoroutines();
            // 启动偏移动画协程
            StartCoroutine(ApplyOffsetRoutine(m_initialPosition, m_initialPosition + offset, duration));
        }
        #endregion

        #region 恢复
        /// <summary>
        /// 重置物体位置：
        /// 将物体从当前位置平滑移动回初始位置。
        /// </summary>
        public virtual void Reset()
        {
            StopAllCoroutines();
            StartCoroutine(ApplyOffsetRoutine(transform.localPosition, m_initialPosition, resetDuration));
        }
        #endregion

        #region 移动协程
        /// <summary>
        /// 通用的平滑移动协程。
        /// 在给定的时间内，将物体从 from 移动到 to。
        /// </summary>
        /// <param name="from">起始位置</param>
        /// <param name="to">目标位置</param>
        /// <param name="duration">持续时间</param>
        protected virtual IEnumerator ApplyOffsetRoutine(Vector3 from, Vector3 to, float duration)
        {
            var elapsedTime = 0f;

            // 在持续时间内逐帧插值
            while (elapsedTime < duration)
            {
                // 计算插值进度（0~1）
                var t = elapsedTime / duration;

                // 使用线性插值 (Lerp) 计算当前位置（只是tranform偏移，但是其collider碰撞器没有偏移，因为Button的结构设计，就没把中间的button的gameObject没有挂载Mesh Collider）
                transform.localPosition = Vector3.Lerp(from, to, t);

                // 增加已用时间
                elapsedTime += Time.deltaTime;

                // 等待下一帧
                yield return null;
            }

            // 确保最终精确到达目标位置
            transform.localPosition = to;
        }
        #endregion

        #endregion

        #region 生命周期函数
        /// <summary>
        /// 记录初始位置，用于后续的偏移和复位。
        /// </summary>
        protected virtual void Start()
        {
            m_initialPosition = transform.localPosition;
        }
        #endregion
    }
}
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{

    /// <summary>
    /// 路点管理器，用于控制对象沿多个路点移动
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Waypoint/Waypoint Manager")] // 编辑器菜单路径
    public class WaypointManager : MonoBehaviour
    {
        #region 成员方法/属性
        [Header("路点设置")]
        public WaypointMode mode;        // 路点切换模式：PingPong、Loop 或 Once
        public float waitTime;           // 到达路点后的等待时间
        public List<Transform> waypoints; // 路点列表

        protected Transform m_current;   // 当前路点

        protected bool m_pong;           // PingPong 模式下的方向标记
        protected bool m_changing;       // 是否正在切换路点

        #region 当前前往的是那个节点
        /// <summary>
        /// 当前路点实例
        /// </summary>
        public Transform current
        {
            get
            {
                #region 因为一开始 当前节点是空的，所以就赋值第一个节点
                if (!m_current)
                {
                    // 如果当前路点为空，默认为第一个路点
                    m_current = waypoints[0];
                }
                #endregion

                return m_current;
            }
            protected set { m_current = value; }
        }
        #endregion

        #endregion

        #region 成员方法

        #region 获取当前前往得是那个节点的索引
        /// <summary>
        /// 当前路点在列表中的索引
        /// </summary>
        public int index => waypoints.IndexOf(current);
        #endregion

        #region 切换节点

        #region 判断下一个节点是哪个
        /// <summary>
        /// 切换到下一个路点，依据模式不同行为不同
        /// </summary>
        public virtual void Next()
        {
            #region 正在切换中时，不执行
            if (m_changing)
            {
                // 正在切换中时，不执行
                return;
            }
            #endregion

            #region 往返模式
            if (mode == WaypointMode.PingPong)
            {
                #region 第一步：判断是否是：正向走（位置0到位置1到位置2）

                #region 是（正向走）
                if (!m_pong)
                {
                    #region 判断 正向走 接下来是不是反向走
                    //原理：index + 1 是不是超过节点的个数
                    m_pong = (index + 1 == waypoints.Count);
                    #endregion
                }
                #endregion

                #region 不是（反向走）
                else
                {
                    #region 判断 反向走 接下来是不是正向走
                    m_pong = (index - 1 >= 0);
                    #endregion
                }
                #endregion

                #endregion

                #region 第二步：根据方向计算下一个路点索引
                var next = !m_pong ? index + 1 : index - 1;
                #endregion

                StartCoroutine(Change(next));
                
            }
            #endregion

            #region 循环模式
            else if (mode == WaypointMode.Loop)
            {
                #region 判断是否走到终点

                #region 不是 
                if (index + 1 < waypoints.Count)
                {
                    StartCoroutine(Change(index + 1));
                }
                #endregion

                #region 是，就回到起点
                else
                {
                    // 到达末路点时从头开始
                    StartCoroutine(Change(0));
                }
                #endregion

                #endregion
            }
            #endregion

            #region 单次模式
            else if (mode == WaypointMode.Once)
            {
                // Once 模式：到达最后一个路点后停止

                #region 判断是否走到终点

                #region 没有
                if (index + 1 < waypoints.Count)
                {
                    StartCoroutine(Change(index + 1));
                }
                #endregion

                #region 有

                #endregion

                #endregion
            }
            #endregion
        }
        #endregion

        #region 根据判断的判断，切换节点
        /// <summary>
        /// 切换路点协程，等待一段时间后更新当前路点
        /// </summary>
        /// <param name="to">目标路点索引</param>
        protected virtual IEnumerator Change(int to)
        {
            m_changing = true;                 // 标记正在切换
            yield return new WaitForSeconds(waitTime); // 等待指定时间
            current = waypoints[to];           // 更新当前路点
            m_changing = false;                // 切换完成
        }
        #endregion

        #endregion

        #endregion
    }
}

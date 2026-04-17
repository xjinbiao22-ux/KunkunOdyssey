using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using System.Collections;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 水平自动滚动 UI 组件，用于 ScrollRect 内的子元素导航，
    /// 支持手柄或键盘输入平滑滚动到指定子元素
    /// </summary>
    [RequireComponent(typeof(ScrollRect))] // 确保挂载此脚本的 GameObject 有 ScrollRect 组件
    [AddComponentMenu("PLAYER TWO/Platformer Project/UI/UI Horizontal Auto Scroll")] // 编辑器菜单路径
    public class UIHorizontalAutoScroll : MonoBehaviour
    {
        #region 成员变量
        // 滚动动画持续时间
        public float scrollDuration = 0.25f;

        // 当前选中子元素索引
        protected int m_currentChild;
        // ScrollRect 中总子元素数量
        protected int m_totalChildren;

        // 是否正在滚动
        protected bool m_moving;
        // 输入首次触发时间
        protected float m_moveInitTime;
        // 上一次滚动触发时间
        protected float m_moveRepeatTime;
        // 上一次输入值
        protected float m_lastInput;

        // ScrollRect 组件引用
        protected ScrollRect m_scrollRect;
        // 输入模块引用，用于读取手柄/键盘输入
        protected InputSystemUIInputModule m_input;

        // 输入重复滚动的最小间隔时间
        protected const float k_inputRepeatDelay = 0.1f;
        #endregion

        #region 成员方法

        #region 滚动条方法

        #region 开始滚动到当前子元素
        /// <summary>
        /// 开始滚动到当前子元素
        /// </summary>
        protected virtual void Scroll()
        {
            StopAllCoroutines(); // 停止之前的滚动协程
            StartCoroutine(ScrollRoutine());
        }
        #endregion

        #region 滚动协程，实现平滑滚动动画
        /// <summary>
        /// 滚动协程，实现平滑滚动动画
        /// </summary>
        protected virtual IEnumerator ScrollRoutine()
        {
            //因为滚动条的位置是从（0 到 1）

            #region 初始的水平归一化位置（当前水平滚动条的位置）
            var initial = m_scrollRect.horizontalNormalizedPosition;
            #endregion

            #region 目标的水平归一化位置，根据当前子元素索引计算（）
            //第一个卡槽在0               的位置
            //第二个卡槽在“1/(卡槽数-1)”的位置
            //第三个卡槽在“2/(卡槽数-1)”的位置
            var target = m_currentChild / ((float)m_totalChildren - 1);
            #endregion

            var elapsedTime = 0f;

            #region 平滑插值滚动
            while (elapsedTime < scrollDuration)
            {
                elapsedTime += Time.deltaTime;
                m_scrollRect.horizontalNormalizedPosition = Mathf.Lerp(initial, target, elapsedTime / scrollDuration);
                yield return null;
            }
            #endregion

            #region 最终位置校准
            m_scrollRect.horizontalNormalizedPosition = target;
            #endregion
        }
        #endregion

        #endregion

        #endregion

        #region 生命周期函数

        #region Start
        /// <summary>
        /// 初始化组件引用和子元素数量
        /// </summary>
        protected virtual void Start()
        {
            m_scrollRect = GetComponent<ScrollRect>();
            m_input = EventSystem.current.GetComponent<InputSystemUIInputModule>();
            m_totalChildren = m_scrollRect.content.childCount;
        }
        #endregion

        #region Update
        /// <summary>
        /// 每帧更新输入检测，实现自动滚动
        /// </summary>
        protected virtual void Update()
        {
            #region 获取水平输入值
            var horizontal = m_input.move.action.ReadValue<Vector2>().x;
            #endregion

            #region 上一帧没有按下滚动键
            if (horizontal != 0)
            {
                #region 判断是不是在首次滚动的冷却时间内

                #region 不是
                //（m_input.moveRepeatDelay = 0.5）
                /*
                 if (m_moveInitTime + m_input.moveRepeatDelay < Time.time)是处理长按的情况
                 如果一直长按，
                第一帧，①if (m_moveInitTime + m_input.moveRepeatDelay < Time.time)的判断，通过
                        ②if (!m_moving)，因为上一帧没有按下滚动键，if通过判断，
                                          m_moveInitTime = Time.time更新新的触发滚动时间，
                                          m_moving = true标记为是在滚动
                        ③if (m_moveRepeatTime + k_inputRepeatDelay < Time.time)的判断，通过
                        ④m_moveRepeatTime = Time.time;更新上一次滑动时间
                        ⑤m_currentChild = Mathf.Clamp开启协程--------------------------------------------------------------------------第一次真真正正的滑动
                第二帧，①if (m_moveInitTime + m_input.moveRepeatDelay < Time.time)未达到间隔时间是0.5的时间内，就会不通过if判断
                ... ...
                第n帧， ①if(m_moveInitTime + m_input.moveRepeatDelay < Time.time)间隔时间达到了0.5帧，然后判断就会通过
                        ②if (!m_moving)，因为上一帧没有按下滚动键，if通过判断，
                                                            就不会m_moveInitTime填入当前的时间，即之后不会再等待0.5秒
                        ③if (m_moveRepeatTime + k_inputRepeatDelay < Time.time)的判断，通过
                        ④m_moveRepeatTime = Time.time;更新上一次滑动时间
                        ⑤m_currentChild = Mathf.Clamp开启协程--------------------------------------------------------------------------第二次真真正正的滑动
                第n+1帧,①if(m_moveInitTime + m_input.moveRepeatDelay < Time.time)m_moveInitTime未更新，然后判断就会通过
                        ②if (!m_moving)，因为上一帧没有按下滚动键，if通过判断，
                                                            就不会m_moveInitTime填入当前的时间，即之后不会再等待0.5秒
                        ③if (m_moveRepeatTime + k_inputRepeatDelay < Time.time)没通过，因为k_inputRepeatDelay是0.1秒
                第n+x帧,①if(m_moveInitTime + m_input.moveRepeatDelay < Time.time)m_moveInitTime未更新，然后判断就会通过
                        ②if (!m_moving)，因为上一帧没有按下滚动键，if通过判断，
                                                            就不会m_moveInitTime填入当前的时间，即之后不会再等待0.5秒
                        ③if (m_moveRepeatTime + k_inputRepeatDelay < Time.time)通过，因为过了0.1秒
                        ④m_moveRepeatTime = Time.time;更新上一次滑动时间
                        ⑤m_currentChild = Mathf.Clamp开启协程--------------------------------------------------------------------------第三次真真正正的滑动
                        ⑥StopAllCoroutines(); 因为上一次协程没有结束，所以停止之前的滚动协程
                        ⑦StartCoroutine(ScrollRoutine());水平滚动条从当前位置（一般是第一个slot和第二个slot之间）移动，到第三个slot
                 */
                if (m_moveInitTime + m_input.moveRepeatDelay < Time.time)
                {
                    #region 通过上一帧是否有按下滚动键 来判断是否首次滚动

                    #region 是
                    if (!m_moving)
                    {
                        m_moving = true;
                        m_moveInitTime = Time.time;
                    }
                    #endregion

                    #endregion

                    #region 控制连续滚动间隔
                    if (m_moveRepeatTime + k_inputRepeatDelay < Time.time)
                    {
                        #region 判断是往左还是往右
                        if (horizontal > 0)
                        {
                            m_currentChild++; // 向右滚动
                        }
                        else
                        {
                            m_currentChild--; // 向左滚动
                        }
                        #endregion

                        #region 更新连续滚动间隔时间
                        m_moveRepeatTime = Time.time;
                        #endregion

                        #region 限制子元素索引在合法范围
                        m_currentChild = Mathf.Clamp(m_currentChild, 0, m_totalChildren - 1);
                        #endregion

                        #region 执行滚动
                        Scroll();
                        #endregion
                    }
                    #endregion
                }
                #endregion

                #endregion
            }
            #endregion

            #region 上一帧有按下滚动键
            else
            {
                // 无输入时重置状态
                m_moving = false;
                m_moveInitTime = m_moveRepeatTime = 0;
            }
            #endregion
        }
        #endregion

        #endregion
    }
}

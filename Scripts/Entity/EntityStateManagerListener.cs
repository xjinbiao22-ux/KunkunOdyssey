using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PLAYERTWO.PlatformerProject
{
    /*
     该脚本的作用是，监听其挂载的Entity的StateManager，目的就是为了解耦

     当有些逻辑关心Entity的某些状态时

     如果不做解耦就会导致：在各个状态的类里，添加很多变量去调用关心此事件的方法
     使用了这个方法，就降低耦合度

     比如（就比如玩家的旋转状态，进入旋转状态需要激活Spin Hitbox
                                 退出旋转状态需要失活Spin Hitbox
           Spin Hitbox的激活和失活，玩家关心该事件
           就可以在Spin Hitbox其身上挂载该类，在inspector窗口填入关心的状态，然后在inspector窗口填入那个时间段应该触发那些逻辑）
     */

    /*
     通过EntityStateManager订阅关心：onEnter 、onExit时期
                    ↓
     EntityStateManager.onEnter.invoke()
     EntityStateManager.onEnter.onExit()
                    ↓
    EntityStateManagerListener的onEnter函数 → public UnityEvent onEnter;
    EntityStateManagerListener的onEnter函数 → public UnityEvent onExit;
     */

    /// <summary>
    /// 监听实体状态管理器（EntityStateManager）状态切换事件的组件。
    /// 可绑定在实体或其子物体上，监听特定状态的进入和退出事件，并触发对应的 UnityEvent。
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Entity/Entity State Manager Listener")]
    public class EntityStateManagerListener : MonoBehaviour
    {
        #region 成员变量

        #region 存  “关心(订阅) 进入状态该事件”的回调函数 在inspector窗口配置
        /// <summary>
        /// 当进入指定状态时触发的事件，可在 Inspector 中绑定响应动作。
        /// </summary>
        public UnityEvent onEnter;
        #endregion

        #region 存  “关心(订阅) 退出状态该事件”的回调函数 在inspector窗口配置
        /// <summary>
        /// 当退出指定状态时触发的事件，可在 Inspector 中绑定响应动作。
        /// </summary>
        public UnityEvent onExit;
        #endregion

        #region 关心的状态的名称
        /// <summary>
        /// 需要监听的状态名称列表，只监听这些状态的进入和退出。
        /// </summary>
        public List<string> states;
        #endregion

        #region 引用其挂载的gameObject的父对象的EntityStateManager（就是player或enemy身上挂载的EntityStateManager）
        /// <summary>
        /// 持有的状态管理器引用，负责管理实体状态。
        /// 因为状态类不继承MonoBehaviour，所以都是EntityStateManager 在管理，所以要监听关系的状态，只能引用它
        /// </summary>
        protected EntityStateManager m_manager;
        #endregion

        #endregion

        #region OnEnter
        /// <summary>
        /// 当状态管理器触发进入状态事件时调用。
        /// 如果进入的状态名称包含在监听列表中，则触发 onEnter UnityEvent。
        /// </summary>
        /// <param name="state">进入的状态类型。</param>
        protected virtual void OnEnter(Type state)
        {
            if (states.Contains(state.Name))
            {
                onEnter.Invoke();
            }
        }
        #endregion

        #region OnExit
        /// <summary>
        /// 当状态管理器触发退出状态事件时调用。
        /// 如果退出的状态名称包含在监听列表中，则触发 onExit UnityEvent。
        /// </summary>
        /// <param name="state">退出的状态类型。</param>
        protected virtual void OnExit(Type state)
        {
            if (states.Contains(state.Name))
            {
                onExit.Invoke();
            }
        }
        #endregion

        #region 生命周期函数

        #region Start
        /// <summary>
        /// Unity 生命周期方法，启动时获取 EntityStateManager 组件并订阅其事件。
        /// </summary>
        protected virtual void Start()
        {
            // 如果没有手动赋值，则尝试从父物体获取 EntityStateManager 组件
            if (!m_manager)
            {
                m_manager = GetComponentInParent<EntityStateManager>();
            }

            // 订阅状态管理器的状态进入和退出事件，绑定回调方法
            m_manager.events.onEnter.AddListener(OnEnter);
            m_manager.events.onExit.AddListener(OnExit);
        }
        #endregion

        #endregion
    }
}
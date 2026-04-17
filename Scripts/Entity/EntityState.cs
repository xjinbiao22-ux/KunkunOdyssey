using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

namespace PLAYERTWO.PlatformerProject
{
    /*
                                                                     MonoBehaviour
                                                                        ↑
                                                                     EntityBase
                                                                        ↑
								EntityState<T>              where T : Entity<T>
                                状态各个阶段要执行的函数
								↓			        ↓
					EntityState<EnemyState>		    EntityState<Player>
							↓						↓				
						EnemyState				    PlayerState		
	 											   ↓         ↓		
	 							     current(当前状态)        各种状态：
														                AirDivePlayerState
														                BackflipPlayerState
																        ... ...
	 */

    /// <summary>
    /// 泛型抽象类，所有的实体(Entity)的状态机中的状态都要继承该类。
    /// T 是继承自 Entity<T> 的实体类型。
    /// </summary>
    public abstract class EntityState<T> where T : Entity<T>
	{
        #region 成员变量/属性

        #region 进入事件
        /// <summary>
        /// 状态进入时触发的事件，可在外部绑定回调。
        /// </summary>
        public UnityEvent onEnter;
        #endregion

        #region 退出事件
        /// <summary>
        /// 状态退出时触发的事件，可在外部绑定回调。
        /// </summary>
        public UnityEvent onExit;
        #endregion

        #region 在当前状态待了多久的计时器
        /// <summary>
        /// 记录实体进入该状态后经过的时间，单位为秒。
        /// 外部只读，内部或继承类可写。
        /// </summary>
        public float timeSinceEntered { get; protected set; }
        #endregion

        #endregion

        #region 成员方法

        #region 各个阶段

        #region 进入状态阶段
        /// <summary>
        /// 进入该状态时调用，重置计时，触发进入事件，并调用子类实现的 OnEnter。
        /// </summary>
        /// <param name="entity">当前状态所属的实体对象。</param>
        public void Enter(T entity)
		{
            #region 第一步：重置进入该状态的计时记录
            timeSinceEntered = 0;
            #endregion

            #region 第二步：触发外部注册的进入事件回调
            onEnter?.Invoke();
            #endregion

            #region 第三步：调用子类自定义的进入逻辑
            OnEnter(entity);
            #endregion
        }

        /// <summary>
        /// 抽象方法，子类必须实现。
        /// 当状态被激活时调用，用于初始化该状态相关逻辑。
        /// </summary>
        /// <param name="entity">当前状态所属的实体对象。</param>
        protected abstract void OnEnter(T entity);
		#endregion

		#region 执行状态阶段
		/// <summary>
        /// 每帧调用一次，执行状态持续期间的逻辑，并更新状态持续时间。
        /// </summary>
        /// <param name="entity">当前状态所属的实体对象。</param>
        public void Step(T entity)
        {
            #region 第一步：调用子类实现的持续运行逻辑
            OnStep(entity);
            #endregion

            #region 第二步：累计该状态已持续的时间，单位秒
            timeSinceEntered += Time.deltaTime;
            #endregion
        }

        /// <summary>
        /// 抽象方法，子类必须实现。
        /// 每帧调用，用于处理该状态下的持续逻辑。
        /// </summary>
        /// <param name="entity">当前状态所属的实体对象。</param>
        protected abstract void OnStep(T entity);
		#endregion
		
		#region 退出状态阶段
		/// <summary>
		/// 退出该状态时调用，触发退出事件，并调用子类实现的 OnExit。
		/// </summary>
		/// <param name="entity">当前状态所属的实体对象。</param>
		public void Exit(T entity)
		{
            #region 触发外部注册的退出事件回调
            onExit?.Invoke();
            #endregion

            #region 调用子类自定义的退出逻辑
            OnExit(entity);
            #endregion
        }

        /// <summary>
        /// 抽象方法，子类必须实现。
        /// 当状态被切换出去时调用，用于清理该状态相关逻辑。
        /// </summary>
        /// <param name="entity">当前状态所属的实体对象。</param>
        protected abstract void OnExit(T entity);
		#endregion

		#region 碰撞阶段，状态应该做啥
		/// <summary>
		/// 抽象方法，子类必须实现。
		/// 当实体与其他碰撞体接触时调用，用于处理碰撞相关逻辑。
		/// </summary>
		/// <param name="entity">当前状态所属的实体对象。</param>
		/// <param name="other">碰撞到的其他碰撞体。</param>
		public abstract void OnContact(T entity, Collider other);
        #endregion

        #endregion

        #endregion
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /*
												MonoBehaviour
													↓
											EntityStateManager：public EntityStateManagerEvents events;
											作用：因为各种状态不继承MonoBehaviour
												  所以外部逻辑关心该状态进行到哪一步了
													  就可以订阅注册EntityStateManagerEvents里的事件
													↓
											EntityStateManager<T>
											职责：变量：装所有状态实例
														当前是激活那个状态
														上一个是哪个状态
														管理的是那个实例
												  方法：初始化所有状态实例
														状态管理类要管理的所有状态的生命周期事情：
																	
											↓				↓
PlayerStateManager : EntityStateManager<Player>				EnemyStateManager : EntityStateManager<Enemy>
	职责：变量：装player的所有状态名称
		  方法：实现GetStateList()


	然后：
	player和enery类，就可以在onUpdate里调用   1、进入该状态阶段：		 
											  2、执行该状态阶段：		 
											  3、退出该状态阶段：		 
											  4、碰撞阶段，状态应该做啥：

	 */

    /*
	 为什么要有这个管理器类，因为所有的状态都是EntityState<T>的字类，该类不继承MonoBehaviour
	 所以 EntityStateManager 的 OnContact
								
	 */

    #region 每一种实体，其所有状态的管理器的抽象类
    /// <summary>
    /// 抽象基类，用于管理实体状态机，带有事件支持。
    /// </summary>
    public abstract class EntityStateManager : MonoBehaviour
	{
		#region 成员变量（因为所有的状态，都会经历：进入状态、退出状态、状态切换的阶段；所以每一个状态管理类都会因继承该抽象类，有该变量）
		/// <summary>
		/// 状态管理相关事件集合（进入状态、退出状态、状态切换等）。
		/// 具体定义在 EntityStateManagerEvents 中。
		/// </summary>
		public EntityStateManagerEvents events;
		#endregion
	}
	#endregion
	
	/// <summary>
	/// 泛型抽象类，继承自 EntityStateManager，管理特定实体类型 T 的状态机。
	/// T 必须继承自 Entity<T>。
	/// </summary>
	/// <typeparam name="T">实体类型，必须继承自 Entity<T>。</typeparam>
	public abstract class EntityStateManager<T> : EntityStateManager where T : Entity<T>
	{
		#region 成员变量/属性
		
		#region 所有的状态实例，用list装
		/// <summary>
		/// 持有所有状态实例的列表，顺序定义状态管理器的状态顺序。
		/// </summary>
		protected List<EntityState<T>> m_list = new List<EntityState<T>>();
		#endregion

		#region 所有的状态实例，用字典装
		/// <summary>
        /// 状态字典，键为状态类型，值为对应状态实例，方便快速查找。
        /// 因为我们会为状态机的每一个状态，创建一个状态类
        /// 所以：
        ///		假如 现在有一个状态类 EntityState<swing> swing; 
        ///     key：typeof(swing)
        ///		value：swing
        /// </summary>
        protected Dictionary<Type, EntityState<T>> m_states = new Dictionary<Type, EntityState<T>>();
        #endregion

        #region   当前状态

        #region 当前激活的是那个状态的实例化引用
        /// <summary>
        /// 当前激活的状态实例。
        /// </summary>
        public EntityState<T> current { get; protected set; }
        #endregion

		#region 当前状态在状态列表中的索引位置。
		/// <summary>
        /// 当前状态在状态列表中的索引位置。
        /// </summary>
        public int index => m_list.IndexOf(current);
        #endregion

        #endregion

        #region 上一个状态

        #region 上一个状态的实例化引用
        /// <summary>
        /// 上一个状态实例。
        /// </summary>
        public EntityState<T> last { get; protected set; }
        #endregion

		#region 上一个状态在状态列表中的索引位置。
        /// <summary>
        /// 上一个状态在状态列表中的索引位置。
        /// </summary>
        public int lastIndex => m_list.IndexOf(last);
        #endregion

        #endregion

        #region 实例（该状态管理器管理的是那个实例）
        /// <summary>
        /// 该状态管理器关联的实体实例。
        /// </summary>
        public T entity { get; protected set; }
		#endregion

        #endregion

        #region 成员方法

        #region 状态管理类要管理的事情：

        //1、进入该状态阶段：		 调用各种Change方法，最终调用current.Enter，然后invoke EntityStateManagerEvents的onChange)；
        //2、执行该状态阶段：		 调用该状态的Step，
        //3、退出该状态阶段：		 调用该状态的Exit，调用EntityStateManagerEvents的onExit)；
        //4、碰撞阶段，状态应该做啥：调用该状态的OnContact，

        #region 1、进入该状态阶段：
        //切换状态时：（就是进入新的状态阶段时）

        #region 方法1：根据状态列表索引切换当前状态。
        /// <summary>
        /// 根据状态列表索引切换当前状态。
        /// </summary>
        /// <param name="to">目标状态在状态列表中的索引。</param>
        public virtual void Change(int to)
		{
			if (to >= 0 && to < m_list.Count)
			{
				Change(m_list[to]);
			}
		}
		#endregion
		
		#region 方法2：根据状态类型泛型参数切换状态。
		/// <summary>
		/// 根据状态类型泛型参数切换状态。
		/// </summary>
		/// <typeparam name="TState">目标状态类型，必须继承自 EntityState<T>。</typeparam>
		public virtual void Change<TState>() where TState : EntityState<T>
		{
			var type = typeof(TState);

			if (m_states.ContainsKey(type))
			{
				Change(m_states[type]);
			}
		}
		#endregion

		#region 方法3：根据状态实例切换当前状态。
		/// <summary>
		/// 根据状态实例切换当前状态。
		/// 执行状态的退出与进入回调，并触发相关事件。
		/// </summary>
		/// <param name="to">目标状态实例。</param>
		public virtual void Change(EntityState<T> to)
		{
			// 确保目标状态不为空且游戏未暂停（Time.timeScale > 0）
			if (to != null && Time.timeScale > 0)
			{
                #region 如果当前状态不为空，调用退出逻辑并触发退出事件
                if (current != null)
				{
					current.Exit(entity);
					events.onExit.Invoke(current.GetType());
                    last = current;
				}
                #endregion

                // 切换到目标状态，调用进入逻辑并触发进入事件和状态切换事件
                current = to;
				current.Enter(entity);
				events.onEnter?.Invoke(current.GetType());
				events.onChange?.Invoke();
			}
		}
        #endregion

        #endregion

		#region 2、执行该状态阶段：
        /// <summary>
        /// 该状态下时，每一帧要执行的函数，用于更新当前状态的逻辑。
        /// </summary>
        public virtual void Step()
        {
        	// 确保当前状态存在且游戏未暂停
        	if (current != null && Time.timeScale > 0)
        	{
        		current.Step(entity);
        	}
        }
        #endregion

        #region 3、退出该状态阶段：

        #endregion

        #region  4、碰撞阶段，状态应该做啥：
        /// <summary>
        /// 当实体与其他碰撞体接触时调用，将事件传递给当前状态。
        /// </summary>
        /// <param name="other">碰撞到的其他碰撞体。</param>
        public virtual void OnContact(Collider other)
        {
            if (current != null && Time.timeScale > 0)
            {
                current.OnContact(entity, other);
            }
        }
        #endregion

        #endregion

        #region 工具方法

        #region 判断当前状态是否为指定类型。
        /// <summary>
        /// 判断当前状态是否为指定类型。
        /// </summary>
        /// <param name="type">需要比较的状态类型。</param>
        /// <returns>如果当前状态类型等于参数类型返回 true，否则返回 false。</returns>
        public virtual bool IsCurrentOfType(Type type)
        {
        	if (current == null)
        	{
        		return false;
        	}

        	return current.GetType() == type;
        }
		#endregion
		
		#region 判断状态管理器是否包含指定类型的状态。
		/// <summary>
		/// 判断状态管理器是否包含指定类型的状态。
		/// </summary>
		/// <param name="type">状态类型。</param>
		/// <returns>如果包含返回 true，否则 false。</returns>
		public virtual bool ContainsStateOfType(Type type) => m_states.ContainsKey(type);
        #endregion

        #region 外部传入字符串数组，内部就根据名字，批量创建状态实例列表。

        #region 根据字符串数组批量创建状态实例列表
        /// <summary>
        /// 静态方法，根据字符串数组批量创建状态实例列表。
        /// </summary>
        /// <param name="array">包含多个状态类名的字符串数组。</param>
        /// <returns>包含对应状态实例的列表。</returns>
        public static List<EntityState<T>> CreateListFromStringArray<T>(string[] array) where T : Entity<T> 
        {
            #region 第一步：实例化一个EntityState<T>的list
            var list = new List<EntityState<T>>();
            #endregion

            #region 第二步：批量创建状态实例列表。
            foreach (var typeName in array)
            {
                list.Add(CreateFromString<T>(typeName));
            }
            #endregion

            return list;
        }
        #endregion

        #region 工具方法：通过  ”状态类的名字" 来实例化  对应的  状态类。

        /// <summary>
        /// 静态方法，通过类型名称字符串创建对应的状态实例。
        /// 例如传入"PLAYERTWO.PlatformerProject.IdleState" 返回该类型的实例。
        /// </summary>
        /// <param name="typeName">状态类的完全限定名称（就是状态类的类名）。</param>
        /// <returns>对应的状态实例。</returns>
        public static EntityState<T> CreateFromString<T>(string typeName) where T : Entity<T>
        {
            /*
            反射（Reflection）：用反射去实例化一个类
            System.Type.GetType (typeName) :
               去所有已加载的程序集里找,找到 名字叫 PlayerIdle 的类,返回一个 Type 对象(这个类的类型)
            System.Activator.CreateInstance (type) ：
               因为Type类中存着这个类的所有信息，所以CreateInstance 内部会找无参构造函数分配内存调用构造返回实例对象
            (EntityState<T>)：
               因为Activator.CreateInstance 返回的是 object，不是状态类！所以必须强制转换：
            */
            return (EntityState<T>)System.Activator.CreateInstance(System.Type.GetType(typeName));
        }

        #endregion

        #endregion

        #endregion

        #endregion

        #region 生命周期函数

        #region start
        /// <summary>
        /// Unity 生命周期 Start，负责初始化实体和状态。
        /// </summary>
        protected virtual void Start()
		{
			#region 初始化 一种实体 的 状态管理器
			InitializeEntity();
			InitializeStates();
			#endregion
		}

		#region 获得该 GameObject 身上挂载的 “实体脚本Entity<T>”
		/// <summary>
		/// 虚方法，默认实现为从当前 GameObject 获取实体组件 T。
		/// 可以被子类重写自定义实体初始化逻辑。
		/// </summary>
		protected virtual void InitializeEntity() => entity = GetComponent<T>();
        #endregion

        #region 初始化该 实体 的 EntityStateManager 的 状态列表和状态字典 的入口函数
        /// <summary>
        /// 初始化状态列表和状态字典。
        /// 会调用 GetStateList() 获取状态列表，并将状态加入字典以便快速查找。
        /// 同时默认将 current 设为状态列表的第一个状态（如果存在）。
        /// </summary>
        protected virtual void InitializeStates()
        {
            #region 第一步：状态列表
            m_list = GetStateList();
            #endregion

            #region 第二步：根据状态列表初始化状态字典
            foreach (var state in m_list)
            {
                var type = state.GetType();

                // 避免重复添加相同类型的状态
                if (!m_states.ContainsKey(type))
                {
                    m_states.Add(type, state);
                }
            }
            #endregion

            #region 第三步：如果状态列表不为空，默认激活第一个状态
            if (m_list.Count > 0)
            {
                current = m_list[0];
            }
            #endregion
        }
        #endregion

        #region 得到该实体的状态机上所有的状态
        /// <summary>
        /// 抽象方法，必须由子类实现，用于返回所有状态实例的列表。
        /// </summary>
        protected abstract List<EntityState<T>> GetStateList();
        #endregion

        #endregion

        #endregion
    }
}

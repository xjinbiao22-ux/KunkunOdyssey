using UnityEngine;
using UnityEngine.Events;

namespace PLAYERTWO.PlatformerProject
{
	// 要求该对象必须挂载 Collider 和 Rigidbody 组件
	[RequireComponent(typeof(Collider))]
	[RequireComponent(typeof(Rigidbody))]
	[AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Pickable")]
	public class Pickable : MonoBehaviour, IEntityContact
	{
        #region 成员变量

        #region 事件
        /// <summary>
        /// 当物体被拾取时触发
        /// </summary>
        public UnityEvent onPicked;

        /// <summary>
        /// 当物体被释放时触发
        /// </summary>
        public UnityEvent onReleased;

        /// <summary>
        /// 当物体被重生时触发
        /// </summary>
        public UnityEvent onRespawn;
        #endregion

        [Space(15)]

        #region 拾取 和 释放
        [Header("General Settings")]
		public Vector3 offset;                 // 物体被拾取后在玩家手中的位置偏移
		public float releaseOffset = 0.5f;     // 物体被释放时向前偏移的距离

		public bool beingHold { get; protected set; } // 是否当前正被玩家持有

		protected RigidbodyInterpolation m_interpolation; // 保存插值模式（被拾取时关闭）
        #endregion

        #region 重生
        [Header("Respawn Settings")]
		public bool autoRespawn;               // 是否开启自动重生
		public bool respawnOnHitHazards;       // 碰到危险物（Hazard）是否重生
		public float respawnHeightLimit = -100;// 超过某个高度（掉落过深）是否重生
        #endregion

        #region 攻击
        [Header("Attack Settings")]
		public bool attackEnemies = true;      // 是否可以攻击敌人
		public int damage = 1;                 // 对敌人造成的伤害值
		public float minDamageSpeed = 5f;      // 物体速度超过这个阈值时才会造成伤害
        #endregion

        #region 重生
        protected Vector3 m_initialPosition;        // 初始位置（用于重生）
		protected Quaternion m_initialRotation;     // 初始旋转（用于重生）
		protected Transform m_initialParent;        // 初始父物体（用于重生时还原层级）
        #endregion

        protected Collider m_collider;              // 缓存物体的碰撞体
		protected Rigidbody m_rigidBody;            // 缓存物体的刚体

        #endregion

        #region 成员方法

        #region 拾取物体
        /// <summary>
        /// 拾取物体
        /// </summary>
        /// <param name="slot">玩家的拾取槽（玩家拾取物品的点）（Transform）</param>
        public virtual void PickUp(Transform slot)
		{
            #region 第一步：判断是否 现在有拾取物品

            #region 否
            if (!beingHold)
			{
                #region 第二步：标记为 “player现在正在拾取物品”
                beingHold = true;
                #endregion

                #region 第三步：初始化 物品被player拿在手上的状态

                #region 1、parent
                //物体挂到拾取槽下
                transform.parent = slot;
                #endregion

                #region 2、localPosition
				//设置偏移位置
                transform.localPosition = Vector3.zero + offset;
                #endregion

                #region 3、localRotation
                transform.localRotation = Quaternion.identity;    // 重置旋转
                #endregion

                /*
                 ** 因为物体被玩家 “拿在手里” 了，不需要物理系统再帮它平滑位置了！
                    强行开着插值，反而会抖动、飘移、位置错乱！**
                 */

                #region 4、关闭物理模拟
                m_rigidBody.isKinematic = true;
                #endregion

                #region 5、保存插值模式
                m_interpolation = m_rigidBody.interpolation;
                #endregion

                #region 6、临时关闭插值
                m_rigidBody.interpolation = RigidbodyInterpolation.None;
                #endregion

                #region 7、设为触发器避免碰撞（所以你会看到拿着木箱碰到物体会穿模）
                m_collider.isTrigger = true;
                #endregion

                #region 8、触发拾取事件
                onPicked?.Invoke();
                #endregion

                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #region 释放物体
        /// <summary>
        /// 释放物体
        /// </summary>
        /// <param name="direction">释放方向</param>
        /// <param name="force">释放的力度</param>
        public virtual void Release(Vector3 direction, float force)
		{
            #region 第一步：判断是否 现在有拾取物品

            #region 是
            if (beingHold)
			{
                #region 标记为手中无物体
                beingHold = false;
                #endregion

                #region parent
                transform.parent = null;                          // 脱离玩家父物体
                #endregion

                #region position（从哪里被释放）
                transform.position += direction * releaseOffset;  // 稍微往释放方向偏移
                #endregion

                #region velocity（释放速度）
                m_rigidBody.velocity = direction * force;         // 赋予速度
                #endregion

                #region 恢复物理
                m_collider.isTrigger = m_rigidBody.isKinematic = false; 

                m_rigidBody.interpolation = m_interpolation;      // 恢复插值模式
                #endregion

                #region 触发释放事件
                onReleased?.Invoke();
                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #region 重生物体到初始位置
        /// <summary>
        /// 重生物体到初始位置
        /// </summary>
        public virtual void Respawn()
		{
            #region 标记为不是被 player 拿住
            beingHold = false;
            #endregion

            #region velocity清除速度
            m_rigidBody.velocity = Vector3.zero;
            #endregion

            #region parent
            transform.parent = m_initialParent;                        // 恢复初始父物体
            #endregion

            #region Position、Rotation
            //transform.SetPositionAndRotation(m_initialPosition, m_initialRotation); // 恢复位置和旋转
            //当是这个代码是设置世界坐标和世界旋转的
            transform.localPosition = m_initialPosition;
            transform.localRotation = m_initialRotation;
            #endregion

            #region 恢复物理属性
            m_rigidBody.isKinematic = m_collider.isTrigger = false;
            #endregion

            #region 触发重生事件
            onRespawn?.Invoke();
            #endregion
        }
        #endregion

        #region 当物体与实体接触时触发
        /// <summary>
        /// 当物体与实体接触时触发，（当怪物被Pickable砸到的时候，就会调用这个）
        /// </summary>
        public void OnEntityContact(EntityBase entity)
		{
			// 如果允许攻击敌人，
            // 并且接触对象是敌人，
            // 且物体速度大于阈值 -> 造成伤害
			if (attackEnemies 
                && entity is Enemy 
                && m_rigidBody.velocity.magnitude > minDamageSpeed)
			{
				entity.ApplyDamage(damage, transform.position);
			}
		}
        #endregion

        #region 检查是否需要因为碰到危险物体而重生
        /// <summary>
        /// 检查是否需要因为碰到危险物体而重生
        /// </summary>
        protected virtual void EvaluateHazardRespawn(Collider other)
		{
            #region 
            //是否开启自动重生
            //是否碰到危险物（Hazard）是否重生
            //是否碰到的是陷阱
            if (autoRespawn 
                && respawnOnHitHazards 
                && other.CompareTag(GameTags.Hazard))
			{
				Respawn();
			}
            #endregion
        }
        #endregion

        #endregion

        #region 生命周期函数

        #region start
        /// <summary>
        /// 初始化
        /// </summary>
        protected virtual void Start()
		{
			m_collider = GetComponent<Collider>();
			m_rigidBody = GetComponent<Rigidbody>();

            #region 重生
            m_initialPosition = transform.localPosition;   // 记录初始本地坐标
			m_initialRotation = transform.localRotation;   // 记录初始本地旋转
			m_initialParent = transform.parent;            // 记录初始父对象
            #endregion
        }
        #endregion

        #region update
        /// <summary>
        /// 每帧检测是否需要因为掉落过深而自动重生
        /// </summary>
        protected virtual void Update()
		{
			if (autoRespawn && transform.position.y <= respawnHeightLimit)
			{
				Respawn();
			}
		}
        #endregion

        #region OnTriggerEnter
        /// <summary>
        /// 碰到触发器（火焰陷阱）时调用
        /// </summary>
        protected virtual void OnTriggerEnter(Collider other) =>
			EvaluateHazardRespawn(other);
        #endregion

        #region OnCollisionEnter
        /// <summary>
        /// 碰到碰撞体（地刺）时调用
        /// </summary>
        protected virtual void OnCollisionEnter(Collision collision) =>
			EvaluateHazardRespawn(collision.collider);
        #endregion

        #endregion
    }
}

using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

namespace PLAYERTWO.PlatformerProject
{
    //因为Entity的方法HandleContacts每一帧都在
    //

    /*
     受伤过程：
     Enemy的ContactAttack方法
     然后在update中去不断调用ContactAttack()
            ↓
     因为Enemy继承了Entity类，所以有OverlapEntity方法
     所以就回去找有没有重叠的gameObject
            ↓
     有且是player，就调用player的ApplyDamage
            ↓
     然后调用health.Damage
            ↓
     然后因为 HitFlash订阅了onDamage，Damage就Invoke onDamage
            ↓
     然后调用HitFlash订阅时注册的函数：
            ↓
     
     */

    /*
     player处于无敌状态的时候，player接近怪物，因为怪物的预设体的坐标比player能跨过去的最高点低，
     就会出现player处于无敌状态下靠近怪物，反而会跳起来踩死怪物
     */

    /// <summary>
    /// 健康值系统组件
    /// 用于管理游戏对象（如玩家或敌人）的健康值，包括：
    /// - 初始值、最大值
    /// - 受伤和恢复冷却机制
    /// - 健康值改变或受伤时触发的事件回调
    /// 注意：健康值并不在sriptableObject中赋值，而是在inspector中赋值
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Health")]
	public class Health : MonoBehaviour
	{
        #region 成员变量/属性/方法

        #region 健康值

        #region 初始健康值
        /// <summary>
        /// 初始健康值（游戏开始时的健康值）
        /// </summary>
        public int initial = 3;
        #endregion

        #region 最大健康值
        /// <summary>
        /// 最大健康值
        /// </summary>
        public int max = 3;
        #endregion

        #region 当前健康值
        /// <summary>
        /// 当前健康值属性
        /// - 只允许在 [0, max] 范围内
        /// - 发生变化时调用 onChange 事件
        /// </summary>
        public int current
        {
            get { return m_currentHealth; }

            protected set
            {
                #region 第一步：用变量存之前的健康值
                var last = m_currentHealth;
                #endregion

                #region 第二步：判读健康值是否改变
                //只有在值发生改变时才更新

                #region 改变了，“传进来的新的健康值”不等于“之前的健康值” 
                if (value != last)
                {
                    #region 第三步：确保“传进来的新的健康值”不超过最大值，也不小于 0
                    m_currentHealth = Mathf.Clamp(value, 0, max);
                    #endregion

                    #region 第四步：通知所有订阅了 onChange 的事件（比如 UI 刷新）
                    onChange?.Invoke();
                    #endregion
                }
                #endregion

                #endregion
            }
        }

        /// <summary>
        /// 当前的健康值
        /// </summary>
        protected int m_currentHealth;
        #endregion

        #endregion

        #region 上一次受到伤害的时间（用于计算冷却）
        /// <summary>
        /// 上一次受到伤害的时间（用于计算冷却）
        /// </summary>
        protected float m_lastDamageTime;
        #endregion

        #region 受伤冷却时间
        [Header("无敌设置")]
		/// <summary>
		/// 受伤后的冷却时间（在此时间内不会再次受到伤害）
		/// </summary>
		public float coolDown = 2.5f;
        #endregion

        #region 是否处于受伤冷却中（还不能再次受伤）
        /// <summary>
        /// 是否处于受伤冷却中（还不能再次受伤）
        /// </summary>
        public virtual bool recovering => Time.time < m_lastDamageTime + coolDown;
        //public bool recovering = false;
        #endregion

        #region 是否死亡
        /// <summary>
        /// 是否死亡（健康值为 0）
        /// </summary>
        public virtual bool isEmpty => current == 0;
        #endregion

        //#region 引用闪烁组件
        ///// <summary>
        ///// 引用闪烁组件
        ///// </summary>
        //protected HitFlash hitFlash;
        //#endregion

        #region 事件
        /// <summary>
        /// 当健康值变化时调用的事件（比如 UI 更新）
        /// </summary>
        public UnityEvent onChange;

		/// <summary>
		/// 当对象受到伤害时调用的事件（比如播放受伤动画、音效）
		/// </summary>
		public UnityEvent onDamage;

        /// <summary>
        /// 
        /// </summary>
        public UnityEvent onInitialize;
        #endregion

        #endregion

        #region 成员方法

        #region 直接设置健康值
        /// <summary>
        /// 直接设置健康值
        /// </summary>
        /// <param name="amount">目标健康值</param>
        public virtual void Set(int amount)
        {
            current = amount;
        }
        #endregion

        #region 增加健康值
        /// <summary>
        /// 增加健康值（通常用于回血或吃到回复道具）
        /// </summary>
        /// <param name="amount">增加的健康值</param>
        public virtual void Increase(int amount) => current += amount;
        #endregion

        #region 扣减健康值
        /// <summary>
        /// 扣减健康值（受到伤害时调用）
        /// </summary>
        /// <param name="amount">伤害值</param>
        public virtual void Damage(int amount)
		{
            #region 判断是不是在冷却时间内
            if (!recovering) // 如果不在冷却时间内
            {
                // 扣血，取绝对值避免传入负数
                current -= Mathf.Abs(amount);

                // 记录本次受伤的时间
                m_lastDamageTime = Time.time;

                // 通知受伤事件（比如闪红屏幕、播放受伤音效）
                onDamage?.Invoke();
            }
            #endregion
		}
        #endregion

        #region 重置健康值
        /// <summary>
        /// 重置健康值为初始值（常用于角色复活或关卡重置）
        /// </summary>
        public virtual void Reset() => current = initial;
        #endregion

        #endregion

        #region 生命周期函数

        #region Awake
        /// <summary>
        /// 初始化：在 Awake 时将健康值设置为初始值
        /// </summary>
        protected virtual void Awake()
        {
            current = initial;
        }
        #endregion

        #region OnEnable
        protected virtual void OnEnable()
        {
            m_lastDamageTime = Time.time;
            onInitialize?.Invoke();
        }
        #endregion

        #endregion
    }
}

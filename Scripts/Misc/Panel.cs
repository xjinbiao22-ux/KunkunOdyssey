using UnityEngine;
using UnityEngine.Events;

namespace PLAYERTWO.PlatformerProject
{
    /*
     player stomp 或者 踩在其上面时，就会触发Panel里的函数
     */

    // 组件要求：必须挂载 Collider 和 AudioSource
    [RequireComponent(typeof(Collider))]
	[RequireComponent(typeof(AudioSource))]
	[AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Panel")]
	public class Panel : MonoBehaviour, IEntityContact
	{
        #region 成员变量

        #region 事件
        /// <summary>
        /// 当 Panel 被激活时触发的事件（可在 Inspector 中绑定）
        /// </summary>
        public UnityEvent OnActivate;

        /// <summary>
        /// 当 Panel 被取消激活时触发的事件
        /// </summary>
        public UnityEvent OnDeactivate;
        #endregion

        #region 触发条件
        // 是否要求踩踏才能触发（需要实体从上方踩下）
        public bool requireStomp;

		// 是否只允许玩家触发（而不是敌人或其他物体）
		public bool requirePlayer;
        #endregion

        #region 谁触发
        // 被实体（如玩家）激活时的 Collider
        protected Collider m_entityActivator;

		// 被非玩家/实体（如箱子、敌人）激活时的 Collider
		protected Collider m_otherActivator;
        #endregion

        #region 是否按下的标志
        /// <summary>
        /// 当前 Panel 是否处于激活状态
        /// </summary>
        public bool activated { get; protected set; }
        #endregion

        #region 是否松开之后恢复
        // 是否在触发后自动切换状态（松开后是否自动关闭）
        public bool autoToggle;
        #endregion

        #region 音效
        // 激活时播放的音效
        public AudioClip activateClip;

		// 取消激活时播放的音效
		public AudioClip deactivateClip;

		// 音频播放组件
		protected AudioSource m_audio;
        #endregion

		// 本身的 Collider
		protected Collider m_collider;

        #endregion

        #region 成员方法

        #region 当实体碰到（按钮，木桩）时调用
        /// <summary>
        /// 当实体（如玩家或敌人）接触 Panel 时调用
        /// </summary>
        public void OnEntityContact(EntityBase entity)
		{
            #region 第一步：判断是否（y 速度 <= 0） 并且 （player能跨过的最高点高于碰撞器的最高边界）

            #region 是
            if (entity.velocity.y <= 0 && entity.IsPointUnderStep(m_collider.bounds.max))
			{
				// 如果要求是玩家，则必须是 Player
                // 并且
				// 如果要求踩踏，则必须是处于 Stomp 状态的 Player（比如木桩）； 如果不要求踩踏，则任意状态都行（按钮）
				if ((!requirePlayer || entity is Player) 
                    && (!requireStomp || (entity as Player).states.IsCurrentOfType(typeof(StompPlayerState))))
				{
                    #region 记录该实体的 Collider 作为触发器
                    m_entityActivator = entity.controller;
                    #endregion
                }
            }
            #endregion

            #endregion
        }
        #endregion

        #endregion

        #region 生命周期函数

        #region Start
        protected virtual void Start()
		{
			// 设置 Tag，便于识别
			gameObject.tag = GameTags.Panel;

			// 获取自身组件
			m_collider = GetComponent<Collider>();
			m_audio = GetComponent<AudioSource>();
		}
        #endregion

        #region Update
        /*
         当player与按钮、木桩接触了之后，就会在Entity的HandleContacts()中调用Panel的OnEntityContact
         然后就会赋值给m_entityActivator赋值player的collided
         */

        /*
         或者你在按钮上放木箱、被Panel的OnCollisionStay检测到了
         */

        protected virtual void Update()
		{
            #region 第一步：只要有触发器存在（实体（player）或其他物体（箱子））
            if (m_entityActivator || m_otherActivator)
			{
                #region 第二步：计算 延长Bounds的y轴方向上的长度 的碰撞体 的范围

                #region ①：中心点
                var center = m_collider.bounds.center;
                #endregion

                #region ②：延长 Bounds的y轴方向上的长度 的size

                #region 计算 y轴方向上 应该延长的长度
                /*
                 var contactOffset = Physics.defaultContactOffset + 0.1f
                                     ----------------------------
                                     物理碰撞偏移
                                                                    -----
                                                                    中间button的半高
                 */
                var contactOffset = Physics.defaultContactOffset + 0.1f; // 避免浮点误差
                #endregion

                #region 延长y轴方向上后的size
                var size = m_collider.bounds.size + Vector3.up * contactOffset;
                #endregion

                #endregion

                #region ③：根据新size 创建新的bound
                var bounds = new Bounds(center, size);
                #endregion

                #endregion

                #region 第三步：检测实体是否还在接触区域内
                var intersectsEntity = m_entityActivator && bounds.Intersects(m_entityActivator.bounds);
                #endregion

                #region 第四步：检测非实体物体是否还在接触区域内
                var intersectsOther = m_otherActivator && bounds.Intersects(m_otherActivator.bounds);
                #endregion

                #region 第五步：如果仍然有接触，保持激活
                if (intersectsEntity || intersectsOther)
				{
                    #region 触发激活
                    Activate();
                    #endregion
                }
                else
				{
                    #region 如果不再接触，清空触发器引用
                    m_entityActivator = intersectsEntity ? m_entityActivator : null;
					m_otherActivator = intersectsOther ? m_otherActivator : null;
                    #endregion

                    #region 触发松开
                    // 如果启用自动切换，松开后自动关闭
                    if (autoToggle)
					{
						Deactivate();
					}
                    #endregion
                }
                #endregion
            }
            #endregion
        }

        #region 激活面板（按下）
        /// <summary>
        /// 激活面板
        /// </summary>
        public virtual void Activate()
        {
            #region 只有在未激活时才能激活
            if (!activated)
            {
                #region 1、播放激活音效
                if (activateClip)
                {
                    m_audio.PlayOneShot(activateClip);
                }
                #endregion

                #region 2、设置状态为激活，并触发事件
                activated = true;
                #endregion

                #region 3、invoke关心按下的事件的方法
                //（通知Mover中间button要向下了）
                OnActivate?.Invoke();
                #endregion
            }
            #endregion
        }
        #endregion

        #region 取消激活面板（松开）
        /// <summary>
        /// 取消激活面板
        /// </summary>
        public virtual void Deactivate()
        {
            #region 第一步：判断现在是否是按下
            // 只有在激活状态时才能取消
            if (activated)
            {
                // 播放取消音效
                if (deactivateClip)
                {
                    m_audio.PlayOneShot(deactivateClip);
                }

                // 设置状态为未激活，并触发事件
                activated = false;
                OnDeactivate?.Invoke();
            }
            #endregion
        }
        #endregion

        #endregion

        #region OnCollisionStay
        /// <summary>
        /// 当非实体物体与面板保持碰撞时调用
        /// </summary>
        protected virtual void OnCollisionStay(Collision collision)
		{
			// 如果没有特别要求玩家或玩家stomp状态下，那么允许普通物体触发（但忽略玩家本身（防止重复逻辑））
			if (!(requirePlayer || requireStomp) && !collision.collider.CompareTag(GameTags.Player))
			{
                #region 是那个物体按下的
                m_otherActivator = collision.collider;
                #endregion
            }
        }
        #endregion

        #endregion

    }
}

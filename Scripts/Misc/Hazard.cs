using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /*
     
     有两种陷阱：
                1、只能在上方受到伤害：
                   Entity每次都会在 Update()中 调用HandleContacts() 
                   然后 调用 接触到的物体 的 OnEntityContact方法
                   所以 接触到的物体 如果是 TryToApplyDamageTo
                   就会接着调用TryToApplyDamageTo，处理地刺陷阱的逻辑

                2、接触受到伤害：
                    陷阱每帧调用生命周期函数的OnTriggerStay
                   
     */

    // 要求该组件依赖 Collider 组件（没有会自动添加）
    [RequireComponent(typeof(Collider))]
	// 在 Unity 编辑器菜单中的组件路径
	[AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Hazard")]
	// 实现 IEntityContact 接口，表示该物体能与实体交互（通常用于伤害判定）
	public class Hazard : MonoBehaviour, IEntityContact
	{
        #region 成员变量
        // 是否是实心的（true=物理阻挡，false=仅触发伤害）
        public bool isSolid;

		// 是否只能从“上方”对玩家造成伤害
		// （比如尖刺陷阱：从上方踩到会受伤，但从下方或侧面接触则无效）
		public bool damageOnlyFromAbove;

		// 每次碰撞对玩家造成的伤害值
		public int damage = 1;

		// 当前物体的 Collider
		protected Collider m_collider;
        #endregion

        #region 生命周期函数

        #region awake
        /// <summary>
        /// 初始化设置
        /// </summary>
        protected virtual void Awake()
		{
            #region 设置标签为 Hazard（统一标识为陷阱类物体）
            //transform.tag = GameTags.Hazard;
            tag = GameTags.Hazard;
            #endregion

            #region 缓存 Collider
            m_collider = GetComponent<Collider>();
            #endregion

            #region 如果不是实心，则设为 Trigger（不会物理阻挡，只会触发）
            m_collider.isTrigger = !isSolid;
            #endregion
        }
        #endregion

        #region OnTriggerStay（isTrigger勾选了，Collider之间碰撞要发生什么逻辑就要在这里写）
        /// <summary>
        /// 当有 Collider 停留在触发区域中时执行
        /// 这里主要用于非实心陷阱（Trigger），
        /// 比如毒雾、火焰区等持续伤害类效果
        /// </summary>
        protected virtual void OnTriggerStay(Collider other)
        {
            #region 第一步：判断对象是否是玩家
            if (other.CompareTag(GameTags.Player))
            {
                #region 第二步：获取 Player 组件
                if (other.TryGetComponent<Player>(out var player))
                {
                    #region 第三步：尝试对玩家施加伤害
                    TryToApplyDamageTo(player);
                    #endregion
                }
                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #region 成员方法

        #region 尝试对玩家施加伤害
        /// <summary>
        /// 尝试对玩家施加伤害
        /// </summary>
        /// <param name="player">接触到的玩家对象</param>
        protected virtual void TryToApplyDamageTo(Player player)
		{
            // 那么需要满足两个条件之一：
            // 1. 该陷阱不是地刺类的陷阱
            // 2. “玩家竖直速度 <= 0（说明玩家是从上往下落”且“玩家检测到在 Collider 的上边界下方（玩家踩到陷阱顶面）”
            if (!damageOnlyFromAbove || 
				(player.velocity.y <= 0 && player.IsPointUnderStep(m_collider.bounds.max)))
			{
				// 对玩家造成伤害，并传入陷阱位置（用于特效或击退方向计算）
				player.ApplyDamage(damage, transform.position);
			}
        }
        #endregion

        #region IEntityContact 接口实现
        /// <summary>
        /// IEntityContact 接口实现：当实体接触到该物体时触发
        /// </summary>
        /// <param name="entity">接触的实体（玩家或敌人等）</param>
        public virtual void OnEntityContact(EntityBase entity)
		{
            #region 只对 Player 生效
            if (entity is Player player)
			{
				TryToApplyDamageTo(player);
			}
            #endregion
        }
        #endregion

        #endregion
    }
}

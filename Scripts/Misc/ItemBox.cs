using UnityEngine;
using UnityEngine.Events;

namespace PLAYERTWO.PlatformerProject
{
	// 要求必须挂载 BoxCollider 组件
	[RequireComponent(typeof(BoxCollider))]
	[AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Item Box")]
	public class ItemBox : MonoBehaviour, IEntityContact
	{
        #region 成员变量

        #region 事件

        #region 当物品被取走时，触发取走事件
        // 当道具被收集时触发的事件
        //public UnityEvent onCollect;
        #endregion

        #region 当物品被取空时，触发禁用事件
		//当道具箱被禁用时触发的事件
        //public UnityEvent onDisable;
        #endregion

        #endregion

        [Space(15)] //与上一个变量之间隔开15个像素

        #region 道具箱中包含的可取走物品
        //道具箱中包含的可收集物品
        public Collectable[] collectables;
        #endregion

        #region 取空之前的材质
        // 道具箱外观渲染器（用于显示材质变化）
        public MeshRenderer itemBoxRenderer;
        #endregion

        #region 取空之后的材质
        // 道具箱被取空后显示的材质
        public Material emptyItemBoxMaterial;
        #endregion

        #region 当前道具索引（指向 collectables 数组中的元素）
        protected int m_index;
        #endregion

        #region 是否启用（道具箱是否还能使用）
        protected bool m_enabled = true;
        #endregion

		// BoxCollider 引用
		protected BoxCollider m_collider;
        #endregion

        #region 成员方法

        #region 玩家与道具箱发生碰撞
        /// <summary>
        /// 当玩家与道具箱发生碰撞时调用。所有可以与player类发生碰撞事件的物体，都要继承IEntityContact，然后该接口有OnEntityContact方法，当玩家与继承该接口的物体接触的时候，就会调用改方法OnEntityContact方法
        /// 条件：
        /// 1. 必须是 Player
        /// 2. 玩家必须从下方向上碰到箱子（velocity.y > 0 且 玩家 y < 箱子底部 y）
        /// 满足条件则触发 Collect()
        /// </summary>
        public void OnEntityContact(EntityBase entity)
        {
            #region 第一步：判断是否是Player类

            #region 是
            if (entity is Player player)
            {
                #region 是否 player的向上的速度 ＞ 0 && player的坐标 > ItemBox的碰撞盒的最低下边界的y(避免player从上面也可以触发ItemBox)

                #region 是，可以收集物品（调用Collect）
                if (entity.velocity.y > 0 
                    && entity.position.y < m_collider.bounds.min.y)
                {
                    Collect(player);
                }
                #endregion

                #endregion
            }
            #endregion

            #region 不是

            #endregion

            #endregion
        }
        #endregion

        #region 玩家收集道具箱内的物品。
        /// <summary>
        /// 玩家收集道具箱内的物品。
        /// </summary>
        /// <param name="player">触发收集的玩家对象</param>
        public virtual void Collect(Player player)
		{
            #region 第一步：判断Itembox是否激活
            if (m_enabled)
			{
                #region 第二步：还有未收集的物品
                if (m_index < collectables.Length)
				{
                    #region 第三步：判断物品是不是隐藏的

                    #region 如果该物品是隐藏的（装着金币的itemBox"星星箱子"） --> 调用 Collect()，然后再调用，金币就会朝正上方发射
                    if (collectables[m_index].hidden)
					{
						collectables[m_index].Collect(player);
					}
                    #endregion

                    #region           不是隐藏的（装着life和heart的itemBox"星星箱子"）—> 直接调用SetActive(true)，因为在一开始Awake就给heart和life初始化了一个朝上的速度，然后Update的时候，使用这个速度
                    else
                    {
						// 否则 -> 激活该物体显示在场景中
						  collectables[m_index].gameObject.SetActive(true);
					}
                    #endregion

                    #endregion

                    #region 第四步：递增索引，防止越界
                    m_index = Mathf.Clamp(m_index + 1, 0, collectables.Length);
                    #endregion

                    #region 第五步：触发收集事件（比如音效/特效）
                    //onCollect?.Invoke();
                    #endregion
                }
                #endregion

                #region 第六步  如果所有物品都被取完 -> 禁用道具箱
                if (m_index == collectables.Length)
				{
					Disable();
				}
                #endregion
            }
            #endregion
        }
        #endregion

        #region 禁用道具箱（东西都取完了）
        /// <summary>
        /// 禁用道具箱（设置为空材质，并触发事件）。
        /// </summary>
        public virtual void Disable()
		{
            #region 第一步：判断道具箱是不是已经被禁用了

            #region 不是，就去禁用
            if (m_enabled)
			{
                #region 第二步：标识该ItemBox已经禁用了
                m_enabled = false;
                #endregion

                #region 第三步：改用禁用的材质球
                // 修改渲染材质为“空箱材质”
                itemBoxRenderer.sharedMaterial = emptyItemBoxMaterial;
                #endregion

                #region 第四步：触发禁用事件（比如播放空箱音效）
                //onDisable?.Invoke();
                #endregion
            }
            #endregion

            #region 是，跳过

            #endregion

            #endregion
        }
        #endregion

        #endregion

        #region 生命周期函数

        #region start
        /// <summary>
        /// 初始化 BoxCollider，并初始化 Collectables。
        /// </summary>
        protected virtual void Start()
		{
            #region 获得该ItemBox身上挂载的BoxCollider
            m_collider = GetComponent<BoxCollider>();
            #endregion

            #region 初始化itemBox道具箱里的所有Collectable道具
            InitializeCollectables();
            #endregion
        }

        #region 初始化itemBox道具箱里的所有Collectable道具
        /// <summary>
        /// 初始化道具箱中的所有 Collectable。
        /// 如果物品不是隐藏的 -> 先禁用物体，等待触发后再显示。
        /// 如果物品是隐藏的 -> 禁止自动收集，需要手动触发 Collect()。
        /// </summary>
        protected virtual void InitializeCollectables()
        {
            #region 第一步：遍历在inspector窗口配置好的所有Collectable道具
            foreach (var collectable in collectables)
            {
                #region 第二步：是不是隐藏道具

                #region 不是
                if (!collectable.hidden)
                {
                    // 非隐藏道具，先设置为不可见
                    collectable.gameObject.SetActive(false);
                }
                #endregion

                #region 是隐藏道具
                else
                {
                    // 隐藏道具，关闭“接触即收集”功能，等待手动触发
                    collectable.collectOnContact = false;
                }
                #endregion

                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #endregion
    }
}

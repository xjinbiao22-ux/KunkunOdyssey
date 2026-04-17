using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
	// 挂载在物体上时要求必须有 Collider 组件
	[RequireComponent(typeof(Collider))]
	// 在 Unity 菜单中的显示路径
	[AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Falling Platform")]
	public class FallingPlatform : MonoBehaviour, IEntityContact
	{
        #region 成员变量/属性

        #region 恢复
        // 平台是否会在掉落后自动复位
        public bool autoReset = true;
		// 平台掉落后，过多久重新复位
		public float resetDelay = 5f;
        // 平台的初始位置（用于复位时还原）
		protected Vector3 m_initialPosition;
		// 存放重叠检测到的碰撞体
		protected Collider[] m_overlaps = new Collider[32];
        #endregion

        #region 掉落
        // 玩家踩上去后，延迟多久开始掉落
        public float fallDelay = 2f;
        /// <summary>
		/// 平台是否已被激活（玩家踩上触发计时）
		/// </summary>
		public bool activated { get; protected set; }
        /// <summary>
		/// 平台是否处于掉落状态
		/// </summary>
		public bool falling { get; protected set; }

		// 平台下落的重力速度（越大掉得越快）
		public float fallGravity = 40f;
        #endregion

        #region 抖动
        [Header("Shake Setting")] // 在 Inspector 面板中显示标题
		public bool shake = true;  // 是否在掉落前进行“抖动”效果
		public float speed = 45f;  // 抖动的频率
		public float height = 0.1f; // 抖动的幅度（上下偏移量）
        #endregion

        // 平台自身的碰撞器
        protected Collider m_collider;

        #endregion

        #region 成员方法

        //触发OnEntityContact
        //↓
        //开启 平台掉落前的协程逻辑Routine()：（“标记为掉落、while倒计时(三角函数sin抖动)、调用Fall函数（碰撞器变为触发器）”→ “判断是不是下落计时倒了，到了就调用恢复Restart()”→ “当有实体（EntityBase）接触到平台时修正其位置OffsetPlayer”）

        #region 当有实体（EntityBase）接触到平台时触发
        /// <summary>
        /// 当有实体（EntityBase）接触到平台时触发
        /// 因为  FallingPlatform  继承了  IEntityContact，然后又因为Entity<T>继承了EntityBase，player继承了Entity<T>，然后player的update会不断调用HandleContacts()检查碰到的物体是否有IEntityContact
        /// </summary>
        public void OnEntityContact(EntityBase entity)
		{
            #region 第一步：判断是否是player与FallingPlatform接触，并且player能跨过的最高点在平台上分

            #region 是
            //只有玩家并且站在平台上方时才触发
            if (entity is Player && entity.IsPointUnderStep(m_collider.bounds.max))
			{
                #region 第二步：判断是否FallingPlatforms是激活的

                #region 不是
                if (!activated) // 防止重复触发，比如玩家站上去，又下来，又站上去，此时没有这个标识，就会使得StartCoroutine(Routine())触发两次
                {
                    #region 第三步：标记已被激活
                    activated = true;
                    #endregion

                    #region 第四步：开始掉落计时协程
                    StartCoroutine(Routine());
                    #endregion
                }
                #endregion

                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #region 平台掉落前的协程逻辑
        /// <summary>
        /// 平台掉落前的协程逻辑
        /// </summary>
        protected IEnumerator Routine()
		{
            #region 第一步：用变量  装  inspector窗口配置的“要掉落的倒计时时间” （这个变量用来倒计时，避免改变原配置变量）
            var timer = fallDelay;
            #endregion

            #region 第二步：循环倒计时
            while (timer >= 0)
			{
                #region 1、判断是否“允许抖动”&& “剩余时间 < 一半” 
                //后半段时播放“抖动效果”
                if (shake && (timer <= fallDelay / 2f))
				{
                    #region 用三角函数制造浮动
                    /*
                     公式：
                    Mathf.Sin(Time.time * speed) * height
                     speed越大 → 数值增长越快 → Sin() 循环越快 → 抖动频率越高
                     height越大 → 抖动幅度越大
                     */

                    var shake = Mathf.Sin(Time.time * speed) * height;

                    transform.position = m_initialPosition + Vector3.up * shake;
                    #endregion
                }
                #endregion

                #region 2、递减计时
                timer -= Time.deltaTime;
                #endregion

                #region 3、等待下一帧
                yield return null;
                #endregion
            }
            #endregion

            #region 第三步：倒计时结束后掉落
            Fall();
            #endregion

            #region 第四步：自动复位

            #region 第五步：判断是否启动复位

            #region 是
            if (autoReset)
			{
                #region 1、等待复位时间
                yield return new WaitForSeconds(resetDelay);
                #endregion

                #region 2、恢复平台
                Restart();
                #endregion
            }
            #endregion

            #endregion

            #endregion
        }
        #endregion

        #region 改为掉落 和 变为触发器
        /// <summary>
        /// 让平台掉落
        /// </summary>
        public virtual void Fall()
		{
			falling = true;             // 标记为掉落状态
			m_collider.isTrigger = true; // 变为触发器，避免阻挡其他物体
		}
        #endregion

        #region 恢复
        /// <summary>
        /// 复位平台到最初状态
        /// </summary>
        public virtual void Restart()
		{
			activated = falling = false;        // 取消激活和掉落状态
			transform.position = m_initialPosition; // 回到初始位置
			m_collider.isTrigger = false;       // 重新变为实体碰撞器
			OffsetPlayer();                     // 确保玩家不会被卡在平台里面
		}
        #endregion

        #region 防止复位时玩家“卡进”平台，做位置修正
        /// <summary>
        /// 防止复位时玩家“卡进”平台，做位置修正（当复位的时候，万一“复位的位置”与“玩家当前位置”有重合，就可以依靠这个方法避免复位完成后，避免玩家卡在FallingPlatform ）
        /// </summary>
        protected virtual void OffsetPlayer()
		{
            #region 第一步：FallingPlatform恢复后的位置
            var center = m_collider.bounds.center;   // 平台中心
            #endregion

            #region 第二步：FallingPlatform恢复后平台顶部的 y 值
            
            var extents = m_collider.bounds.extents; // FallingPlatform所占的空间bounds

            var maxY = m_collider.bounds.max.y;      // 平台顶部的 y 值

            #endregion

            #region 第三步：修正所有有与之重叠的碰撞体

            #region 1、找出恢复后的FallingPlatform所占的空间范围内，所有有与之重叠的碰撞体
            var overlaps = Physics.OverlapBoxNonAlloc(center, extents, m_overlaps);
            #endregion

            #region 2、遍历所有有与之重叠的碰撞体
            for (int i = 0; i < overlaps; i++)
			{
                #region 如果是玩家
                if (m_overlaps[i].CompareTag(GameTags.Player))
                {
                    // 玩家和平台顶部的距离
                    var distance = maxY - m_overlaps[i].transform.position.y;
                    // 玩家高度
                    var height = m_overlaps[i].GetComponent<Player>().height;
                    // 计算向上的偏移量（确保玩家在平台之上）
                    var offset = Vector3.up * (distance + height * 0.5f);

                    // 修正玩家位置
                    m_overlaps[i].transform.position += offset;
                }
                #endregion

                #region 如果是其他有碰撞体Collider的gameObject
                else if (m_overlaps[i].CompareTag(GameTags.Enemy))
                {
                    // 玩家和平台顶部的距离
                    var distance = maxY - m_overlaps[i].transform.position.y;
                    // 玩家高度
                    var height = m_overlaps[i].GetComponent<Collider>().bounds.extents.y;
                    // 计算向上的偏移量（确保玩家在平台之上）
                    var offset = Vector3.up * (distance + height * 0.5f);

                    // 修正玩家位置
                    m_overlaps[i].transform.position += offset;
                }
                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #endregion

        #region 生命周期函数

        #region start
        /// <summary>
        /// Unity 生命周期：游戏开始时初始化
        /// 最好写在awake中，物体被物体被加载 →立刻执行 Awake()
        ///                            被加载、激活 →立刻执行 Start()、OnEnable()、然后执行 Start ()
        /// </summary>
        protected virtual void Start()
		{
			m_collider = GetComponent<Collider>(); // 获取平台的碰撞器
			m_initialPosition = transform.position; // 记录初始位置
			tag = GameTags.Platform; // 设置标签为 Platform（用于识别）
		}
        #endregion

        #region update
        /// <summary>
        /// Unity 生命周期：每帧更新
        /// </summary>
        protected virtual void Update()
		{
			if (falling)
			{
				// 模拟重力下落效果
				transform.position += fallGravity * Vector3.down * Time.deltaTime;
			}
		}
        #endregion

        #endregion
    }
}

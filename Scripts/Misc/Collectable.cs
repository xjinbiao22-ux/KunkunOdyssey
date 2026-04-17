using System.Collections;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
	// 要求此物体必须有 Collider 组件
	[RequireComponent(typeof(Collider))]
	// 在 Unity 的 AddComponent 菜单中显示路径
	[AddComponentMenu("PLAYER TWO/Platformer Project/Misc/Collectable")]
	public class Collectable : MonoBehaviour
	{
        #region 成员变量
        [Header("General Settings")] // 常规设置
		public bool collectOnContact = true;   // 是否碰到玩家就直接收集
		public int times = 1;                  // 收集时调用次数（可以多次触发奖励/效果）
		public float ghostingDuration = 0.5f;  // “幽灵时间”，刚生成时短暂不可收集
		public GameObject display;             // 用于展示的模型/物体
		public AudioClip clip;                 // 收集音效
		public ParticleSystem particle;        // 收集时播放的粒子效果

		[Header("Visibility Settings")] // 可见性设置
		public bool hidden;                    // 是否初始隐藏（收集时才显示）
		public float quickShowHeight = 2f;     // 隐藏物体被展示时的上升高度
		public float quickShowDuration = 0.25f;// 上升过程持续时间
		public float hideDuration = 0.5f;      // 展示后再隐藏的等待时间

		[Header("Life Time")] // 生命周期
		public bool hasLifeTime;               // 是否有存活时间
		public float lifeTimeDuration = 5f;    // 存活时间（超过后自动消失）

		[Header("Physics Settings")] // 物理相关设置
		public bool usePhysics = true;                // 是否启用物理弹跳效果
		public float minForceToStopPhysics = 3f; // 小于此速度时停止物理效果
		public float collisionRadius = 0.5f;   // 碰撞检测的球体半径
		public float gravity = 15f;            // 重力加速度
		public float bounciness = 0.98f;       // 弹性系数
		public float maxBounceYVelocity = 10f; // 垂直方向最大反弹速度
		public bool randomizeInitialDirection = true; // 是否随机初始发射方向
		public Vector3 initialVelocity = new Vector3(0, 12, 0); // 初始速度
		public AudioClip collisionClip;        // 碰撞时的音效

        #region 事件
        [Space(15)]
		/// <summary>
		/// 当物品被收集时调用的事件。
		/// </summary>
		public PlayerEvent onCollect;
        #endregion

        #region 组件缓存
        protected Collider m_collider;
		protected AudioSource m_audio;
        #endregion

        #region 内部状态
        protected bool m_vanished;             // 是否已经消失
		protected bool m_ghosting = true;      // 是否处于幽灵时间（不可收集）
		protected float m_elapsedLifeTime;     // 清空，存活的时间
        protected float m_elapsedGhostingTime; // 已经过的幽灵时间
		protected Vector3 m_velocity;          // 当前速度（物理模式下使用）
        #endregion

        #region 常量（用于随机旋转初始方向）
        protected const int k_verticalMinRotation = 0;
		protected const int k_verticalMaxRotation = 30;
		protected const int k_horizontalMinRotation = 0;
		protected const int k_horizontalMaxRotation = 360;
        #endregion

        #endregion

        #region 触发收集逻辑。

        /*                      
              collectOnContact                                                                                                   
                                                                                                                 
   ItemBox(heart、life)→→OnEntityContact→→Collect→→setActive(true)→→
                                                                            ↓
        ================================================================================================================================
                                                                            ↓                                                              
                                                                            ↓                                                             
                                                                            ↓                                               →→QuickShowRoutine →→                       
                                                                            ↓                                              ↑                        ↓
                                                                            ↓                                              ↑                         →→Vanish →→→→→
                                                                            ↓                                              ↑                                |            ↓
                                                                             ----被玩家触碰到了OnTriggerStay---- Collect----                                  |        CollectRoutine（收集协程：播放音效，触发事件，可多次执行。)
                                                                                                       |                    |                                 |        
                                                                                                       |                    --------update()-------------------
        ================================================================================================================================
                                                                                                       |
                                                         ItemBox(heart、life)----OnEntityContact----Collect

         */

        #region 所有Collectable道具的被player收集(被player触碰到)入口函数
        /// <summary>
        /// 触发收集逻辑。调用该函数的有三种途经：
        ///                                         一种是直接暴露在外边的 heart life coin star 
        ///                                         另一种是藏在ItemBox里的Collectable，但是被设定为不隐藏，等被player触发了该Itembox，该Collectable就会被激活，然后就会因为初始化设置的速度随机朝上方向发射Collectable，玩家碰撞到了这些Collectable，就会触发该函数Collect
        ///                                         第三种是藏在ItemBox里的Collectable，但是被设定为隐藏，  等被player触发了该Itembox，就会调用Collect函数，Collect函数再调用QuickShowRoutine函数朝正上方发射Collectable，完后再调用CollectRoutine，再调用onCollect
        /// </summary>
        public virtual void Collect(Player player)
        {
            #region 判断是不是 被标记为"消失"和"处于幽灵时间"

            #region 不是
            if (!m_vanished && !m_ghosting)
            {
                #region 不是隐藏的Collectable

                #region 不是
                if (!hidden)
                {
                    #region 隐藏显示物体与碰撞体。
                    Vanish();
                    #endregion

                    #region 查看是否有例子特效

                    #region 有
                    if (particle != null)
                    {
                        particle.Play();
                    }
                    #endregion

                    #region 没有，就跳过

                    #endregion

                    #endregion
                }
                #endregion

                #region 是
                else
                {
                    #region 就开启 “隐藏Collectable道具”自己特有的展示协程
                    StartCoroutine(QuickShowRoutine());
                    #endregion
                }
                #endregion

                #endregion

                #region 调用收集协程
                StartCoroutine(CollectRoutine(player));
                #endregion
            }
            #endregion

            #region 是

            #endregion

            #endregion
        }
        #endregion

        #region 生命到头了，就隐藏显示物体与碰撞体。
        /// <summary>
        /// 消失：隐藏显示物体与碰撞体。
        /// </summary>
        public virtual void Vanish()
        {
            #region 是否已经消失

            #region 是
            if (!m_vanished)
            {
                #region 标记为消失
                m_vanished = true;
                #endregion

                #region 清空，存活的时间
                //已经过的生命周期时间
                m_elapsedLifeTime = 0;
                #endregion

                #region 模型/物体SetActive(false)
                display.SetActive(false);
                #endregion

                #region 碰撞器Collider enable = false
                m_collider.enabled = false;
                #endregion
            }
            #endregion

            #region 不是，就不管

            #endregion

            #endregion
        }
        #endregion

        #region “隐藏Collectable道具”自己特有的展示协程
        /// <summary>
        /// 快速展示协程：隐藏状态下展示 ： 升起 → 等待 → 回到原位 → 消失
        /// </summary>
        protected virtual IEnumerator QuickShowRoutine()
        {
            #region 第一步：初始化

            #region 上升时间
            var elapsedTime = 0f;
            #endregion

            #region 起始位置
            var initialPosition = transform.position;
            #endregion

            #region 终点位置
            var targetPosition = initialPosition + Vector3.up * quickShowHeight;
            #endregion

            #region 激活该Collect物品
            display.SetActive(true);
            #endregion

            #region 碰撞器失活
            m_collider.enabled = false;
            #endregion

            #endregion

            #region 第二步：判断是不是在上升时间内（存活时间内 < 规定的上升时长）//----------------------------------------------------------------------------------------升起
            //   公式：   存活时间 / 规定的上升时长  来进行 Vector3.Lerp
            while (elapsedTime < quickShowDuration)     
            {
                #region 本帧应该走到 几分之几 了
                var t = elapsedTime / quickShowDuration;
                #endregion

                #region 更新本帧位置
                transform.position = Vector3.Lerp(initialPosition, targetPosition, t);
                #endregion

                #region 更新存活时间
                elapsedTime += Time.deltaTime;
                #endregion

                yield return null;
            }
            
            #endregion

            #region 第三步：时间到了，以防万一没到达终点，就赋值终点位置
            transform.position = targetPosition;
            #endregion

            #region 第四步：空中停顿时间内                                       //----------------------------------------------------------------------------------------等待
            yield return new WaitForSeconds(hideDuration);
            #endregion

            #region 第五步：还原到原始位置（可以不用还原到原始位置）             //----------------------------------------------------------------------------------------回到原位
            transform.position = initialPosition;
            #endregion

            #region 第六步：调用消失函数                                         //----------------------------------------------------------------------------------------消失
            Vanish();
            #endregion
        }
        #endregion

        #region 收集协程
        /// <summary>
        /// 收集协程：播放音效，触发事件，可多次执行。
        /// </summary>
        protected virtual IEnumerator CollectRoutine(Player player)
        {
            #region 该Collectable道具是奖励多少分，就循环几次
            for (int i = 0; i < times; i++)
            {
                #region 停下音乐播放组件还在播放的音乐
                m_audio.Stop();
                #endregion

                #region 播放该Collectable道具 的 clip
                m_audio.PlayOneShot(clip);
                #endregion

                #region 触发关心“该Collectable道具被收集的事件”
                onCollect.Invoke(player);
                #endregion

                #region 等待该clip播放完毕
                yield return new WaitForSeconds(0.1f);
                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #region 生命周期函数

        #region Awake
        // Unity 生命周期函数
        protected virtual void Awake()
		{
            #region 得到该gameObject身上挂载的AudioSource音频组件
            InitializeAudio();
            #endregion

            #region 得到该gameObject身上挂载的Collider碰撞组件，并启用Collider碰撞组件
            InitializeCollider();
            #endregion

            #region 物体独立存在，旋转归零
            InitializeTransform();
            #endregion

            #region 初始化显示状态
            InitializeDisplay();
            #endregion

            #region 初始化速度
            InitializeVelocity();
            #endregion
        }

        #region 得到该gameObject身上挂载的AudioSource音频组件
        protected virtual void InitializeAudio()
		{
            #region 第一步：判断是否该脚本身上是否挂载AudioSource音频组件
            if (!TryGetComponent(out m_audio))
			{
                #region 第二步：得到该AudioSource音频组件
                m_audio = gameObject.AddComponent<AudioSource>();
                #endregion
            }
            #endregion
        }
        #endregion

        #region 得到该gameObject身上挂载的Collider碰撞组件，并启用Collider碰撞组件
        protected virtual void InitializeCollider()
        {
            #region 第一步：得到该Collider碰撞组件
            m_collider = GetComponent<Collider>();
            #endregion

            #region 第二步：启用Collider碰撞组件
            m_collider.isTrigger = true;
            #endregion
        }
        #endregion

        #region 物体独立存在，旋转归零
        protected virtual void InitializeTransform()
        {
            #region 第一步：transform的parent为空
            transform.parent = null;
            #endregion

            #region 第二步：transform的旋转
            transform.rotation = Quaternion.identity;
            #endregion
        }
        #endregion

        #region 初始化显示状态
        protected virtual void InitializeDisplay()
        {
            display.SetActive(!hidden);
        }
        #endregion

        #region 初始化速度（可随机方向）
        protected virtual void InitializeVelocity()
        {
            #region 根据一开始赋值的速度变量，获得其单位向量
            var direction = initialVelocity.normalized;
            #endregion

            #region 根据一开始赋值的速度变量，获得其模长
            var force = initialVelocity.magnitude;
            #endregion

            #region 是否随机初始发射方向

            #region 是
            if (randomizeInitialDirection)
            {
                #region 初始化z方向上的旋转角度
                var randomZ = Random.Range(k_verticalMinRotation, k_verticalMaxRotation);
                #endregion

                #region 初始化y方向上的速度角度
                var randomY = Random.Range(k_horizontalMinRotation, k_horizontalMaxRotation);
                #endregion

                direction = Quaternion.Euler(0, 0, randomZ) * direction;
                direction = Quaternion.Euler(0, randomY, 0) * direction;
            }
            #endregion

            #region 不是

            #endregion

            #endregion

            #region 新的发射方向 * 模长
            m_velocity = direction * force;
            #endregion
        }
        #endregion

        #endregion

        #region Update
        protected virtual void Update()
		{
			if (!m_vanished)
			{
                #region 幽灵阶段处理
                HandleGhosting();
                #endregion

                #region 存活阶段处理
                HandleLifeTime();
                #endregion

                //在ItemBox里的coin不会开启usePhysics，飘在空中暴露在地上的life、heart、coin也不启用，在ItemBox里的heart和life这些虽然开启了usePhysics，但是一开始是setActive(false)
                #region 是否开启usePhysics
                if (usePhysics)
				{
                    #region 物理移动处理（重力）
                    HandleMovement();
                    #endregion

                    #region 碰撞检测与反弹
                    HandleSweep();
                    #endregion
                }
                #endregion
            }
        }

        #region 幽灵阶段内 
        //幽灵时间处理
        protected virtual void HandleGhosting()
        {
            #region 第一步：判断是否“在幽灵阶段”内（刚生成时短暂不可收集）

            #region 是
            if (m_ghosting)
            {
                #region 第二步：增加“在幽灵阶段的时间”的计时
                m_elapsedGhostingTime += Time.deltaTime;
                #endregion

                #region 第三步：判断是否“在幽灵阶段的时间”的计时是否到了

                #region 是
                if (m_elapsedGhostingTime >= ghostingDuration)
                {
                    #region 用于计时“在幽灵阶段的时间”的变量 = 0
                    m_elapsedGhostingTime = 0;
                    #endregion

                    #region 标记已过“幽灵阶段”
                    m_ghosting = false;
                    #endregion
                }
                #endregion

                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #region 存活阶段内
        protected virtual void HandleLifeTime()
        {
            #region 第一步：判断是否存活

            #region 是
            if (hasLifeTime)
            {
                #region 第二步：增加“存活时间”的计时
                m_elapsedLifeTime += Time.deltaTime;
                #endregion

                #region 第三步：判断是否 已过“存活时间”

                #region 是
                if (m_elapsedLifeTime >= lifeTimeDuration)
                {
                    Vanish();
                }
                #endregion

                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #region 物理移动处理（重力）
        protected virtual void HandleMovement()
        {
            m_velocity.y -= gravity * Time.deltaTime;
        }
        #endregion

        #region 碰撞检测与反弹
        protected virtual void HandleSweep()
        {
            #region 第一步：当前速度的单位向量
            var direction = m_velocity.normalized;
            #endregion

            #region 第二步：当前速度的模长
            var magnitude = m_velocity.magnitude;
            #endregion

            #region 第三步：预测下一帧是不是有碰撞

            #region 1、一帧移动的位移（用于胶囊射线检测）
            var distance = magnitude * Time.deltaTime;
            #endregion

            #region 2、胶囊射线检测

            #region 有
            if (Physics.SphereCast(transform.position, 
                                   collisionRadius, 
                                   direction,
                                   out var hit, 
                                   distance, 
                                   Physics.DefaultRaycastLayers, 
                                   QueryTriggerInteraction.Ignore))
            {
                #region 第一步：判断是否 碰到的是player

                #region 不是player
                if (!hit.collider.CompareTag(GameTags.Player))
                {
                    #region 第二步：计算反弹方向 （入射方向在法线上的反射）
                    var bounceDirection = Vector3.Reflect(direction, hit.normal);
                    #endregion

                    #region 第三步：计算反弹速度（反弹方向 * 入射速度的模长 * 弹性系数） 
                    m_velocity = bounceDirection * magnitude * bounciness;
                    #endregion

                    #region 第四步：限制反弹速度垂直方向上的速度
                    m_velocity.y = Mathf.Min(m_velocity.y, maxBounceYVelocity);
                    #endregion

                    #region 第五步：停止之前未播放完的音效
                    m_audio.Stop();
                    #endregion

                    #region 第六步：重新播放音效
                    m_audio.PlayOneShot(collisionClip);
                    #endregion

                    #region 第七步：判断是否速度过小，过小则停止物理模式
                    if (m_velocity.y <= minForceToStopPhysics)
                        usePhysics = false;
                    #endregion
                }
                #endregion

                #region 是player，就不管，另一个生命周期函数OnTriggerStay会处理

                #endregion

                #endregion
            }
            #endregion

            #endregion

            #endregion

            #region 第四步：更新位置
            transform.position += m_velocity * Time.deltaTime;
            #endregion
        }
        #endregion

        #endregion

        #region OnTriggerStay (是 Unity 中的物理触发事件之一，当另一个 Collider 持续与当前物体的触发器碰撞器接触时，会在每次物理更新调用一次。)
        // 触发器检测：如果设置了 collectOnContact，玩家碰到就收集
        protected virtual void OnTriggerStay(Collider other)
		{
            #region 是否开启了“碰撞检测” 并且 碰撞到的物体是Player
            if (collectOnContact && other.CompareTag(GameTags.Player))
			{
				if (other.TryGetComponent<Player>(out var player))
				{
					Collect(player);
				}
			}
            #endregion
        }
        #endregion

        #region OnDrawGizmos
        //编辑器调试用：绘制物理检测球体
        protected virtual void OnDrawGizmos()
        {
            if (usePhysics)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, collisionRadius);
            }
        }
        #endregion

        #endregion
    }
}

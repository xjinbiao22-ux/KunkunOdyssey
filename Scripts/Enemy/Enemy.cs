using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{

	// 限制此组件必须挂载的依赖组件
	[RequireComponent(typeof(EnemyStatsManager))]   // 敌人的属性管理器
	[RequireComponent(typeof(EnemyStateManager))]   // 敌人的状态机管理器
	[RequireComponent(typeof(WaypointManager))]     // 路径点管理器（巡逻用）
	[RequireComponent(typeof(Health))]              // 血量组件
	[AddComponentMenu("PLAYER TWO/Platformer Project/Enemy/Enemy")] // 添加到组件菜单
	public class Enemy : Entity<Enemy>
	{
        #region 成员变量/属性
        // 敌人相关的事件（受伤、死亡、发现玩家等）
        public EnemyEvents enemyEvents;

        /// <summary>
        /// 敌人属性管理器实例
        /// </summary>
        public EnemyStatsManager stats { get; protected set; }

        #region 角色控制器（enemy没有控制器）

        #endregion

        #region 地形

        #endregion

        //----------------------------------------------

        #region 血条生命
        /// <summary>
        /// 血量组件实例
        /// </summary>
        public Health health { get; protected set; }
        #endregion

        #region 攻击行为相关
        /// <summary>
        /// 当前被敌人发现的玩家实例
        /// </summary>
        public Player player { get; protected set; }

        // 用于存储接触攻击检测的碰撞体缓存
		protected Collider[] m_contactAttackOverlaps = new Collider[1024];

        // 用于存储视野检测的碰撞体缓存（减少 GC）
        protected Collider[] m_sightOverlaps = new Collider[1024];
        #endregion

        #region 路径点管理器实例
        /// <summary>
        /// 路径点管理器实例
        /// </summary>
        public WaypointManager waypoints { get; protected set; }
        #endregion

        #endregion

        #region 成员方法

        #region 各种状态（怪物有好多状态，但是这些状态没有状态标识符号，只有两个状态标识符号，一个是巡逻，一个是跟踪）

        /*
           Enemy的状态：
                        idle
                        walk
                        die
         */

        #region idle(闲置状态)

        #endregion

        #region walk(行走)

        #endregion

        #region Die(死亡)

        #endregion

        #endregion

        //enemy没有各种地形情况

        //敌人没有血条

        #region 移动

        #region 在指定方向上平滑移动玩家

        #region 按指定加速度和最高速度加速
        /// <summary>
        /// 按指定加速度和最高速度加速
        /// </summary>
        public virtual void Accelerate(Vector3 direction, float acceleration, float topSpeed) => Accelerate(direction, stats.current.turningDrag, acceleration, topSpeed);
        #endregion

        #region 平滑地朝向指定方向旋转
        /// <summary>
        /// 平滑地朝向指定方向旋转
        /// </summary>
        public virtual void FaceDirectionSmooth(Vector3 direction) => FaceDirection(direction, stats.current.rotationSpeed);
        #endregion

        #endregion

        #region 减速

        #region 使用 deceleration 参数减速
        /// <summary>
        /// 按减速度平滑减速（横向速度归零）
        /// </summary>
        public virtual void Decelerate() => Decelerate(stats.current.deceleration);
        #endregion

        #region 使用摩擦力参数 减速
        /// <summary>
        /// 按摩擦力平滑减速
        /// </summary>
        public virtual void Friction() => Decelerate(stats.current.friction);
        #endregion

        #endregion

        #endregion

        #region 重力

        #region 应用重力
        /// <summary>
        /// 应用重力
        /// </summary>
        public virtual void Gravity() => Gravity(stats.current.gravity);
        #endregion

        #region 当在地面上时，施加向下的吸附力（防止悬空）
        /// <summary>
        /// 当在地面上时，施加向下的吸附力（防止悬空）
        /// </summary>
        public virtual void SnapToGround() => SnapToGround(stats.current.snapForce);
        #endregion

        #endregion

        //不需要移动刚体

        //没有存档点

        //没有皮肤

        #region 受到伤害
        /// <summary>
        /// 对敌人造成伤害，并根据血量状态触发相应事件
        /// </summary>
        /// <param name="amount">伤害值</param>
        /// <param name="origin">伤害来源位置</param>
        public override void ApplyDamage(int amount, Vector3 origin)
		{
			if (!health.isEmpty && !health.recovering) // 确保敌人还有血且不在恢复中
			{
				health.Damage(amount); // 扣血
				enemyEvents.OnDamage?.Invoke(); // 触发受伤事件

				if (health.isEmpty) // 血量耗尽
				{
					controller.enabled = false; // 禁用控制器（停止移动）
					enemyEvents.OnDie?.Invoke(); // 触发死亡事件
				}
			}
		}
        #endregion

        #endregion

        #region 生命周期函数

        #region Awake
        /// <summary>
        /// 组件初始化
        /// </summary>
        protected override void Awake()
        {
            base.Awake();
            InitializeTag();              // 设置标签
            InitializeStatsManager();     // 初始化属性管理器
            InitializeWaypointsManager(); // 初始化路径点管理器
            InitializeHealth();           // 初始化血量组件
        }

        // 初始化组件引用
        protected virtual void InitializeStatsManager() => stats = GetComponent<EnemyStatsManager>();
        protected virtual void InitializeWaypointsManager() => waypoints = GetComponent<WaypointManager>();
        protected virtual void InitializeHealth() => health = GetComponent<Health>();
        protected virtual void InitializeTag() => tag = GameTags.Enemy;
        #endregion

        /*
         
        一开始是状态0(就是WaypointEnemyState)
                        ↓
        在Entity的update中，先调用HandleStates()，
                        ↓
        HandleStates调用 状态管理器states 的 Step()方法
                        ↓
        states 的 Step()方法再调用当前状态的OnStep方法（因为现在是WaypointEnemyState状态就会执行巡逻逻辑）
                        ↓
        在Entity的update中，后调用OnUpdate()方法，检测玩家 和 检测接触攻击
                        ↓
        检测到了附近有player，就触发发现玩家事件（就是把状态0 → 1，在inspector窗口配置）
                        ↓

         */

        #region Update
        /// <summary>
        /// 每帧更新逻辑，因为所有状态都要：检测玩家、检测接触攻击
        /// </summary>
        protected override void OnUpdate()
        {
            HandleSight();   // 检测玩家、追踪玩家
            ContactAttack(); // 检测接触攻击
        }

        #region 检测玩家
        /// <summary>
        /// 敌人视野检测与玩家发现逻辑
        /// </summary>
        protected virtual void HandleSight()
        {
            #region 没有锁定玩家（判断是否player为空，为空就代表还没有锁定player）
            if (!player) 
            {
                #region 第二步：检测视野范围内的碰撞体
                /*
                 参数1：其实检测位置
                 参数2：检测半径
                 参数3：通过out来装检测到的所有重叠碰撞体 

                 返回值：返回碰到的碰撞体个数
                 */
                var overlaps = Physics.OverlapSphereNonAlloc(position, 
                                                             stats.current.spotRange, 
                                                             m_sightOverlaps);
                #endregion

                #region 第三步：遍历循环检测到的所有碰撞体
                for (int i = 0; i < overlaps; i++)
                {
                    #region 第四步：判断是不是玩家

                    #region 如果是玩家
                    if (m_sightOverlaps[i].CompareTag(GameTags.Player))
                    {
                        #region 第五步：得到玩家的player脚本
                        if (m_sightOverlaps[i].TryGetComponent<Player>(out var player))
                        {
                            #region 第六步：记录盯住了是那个玩家
                            this.player = player; // 记录玩家引用
                            #endregion

                            #region 第七步：触发发现玩家事件
                            enemyEvents.OnPlayerSpotted?.Invoke();
                            #endregion

                            return;
                        }
                        #endregion
                    }
                    #endregion

                    #endregion
                }
                #endregion
            }
            #endregion

            #region 已经锁定了玩家
            else 
            {
                #region 第二步：计算和玩家的距离
                var distance = Vector3.Distance(position, player.position);
                #endregion

                #region 第三步：如果玩家死亡或超出视野范围
                if ((player.health.current == 0) || (distance > stats.current.viewRange))
                {
                    #region 解除锁定
                    player = null;
                    #endregion

                    #region 触发玩家逃脱事件
                    enemyEvents.OnPlayerScaped?.Invoke();
                    #endregion
                }
                #endregion
            }
            #endregion
        }
        #endregion

        #region 检测接触攻击
        /// <summary>
        /// 接触攻击逻辑（如果敌人支持近身碰撞攻击）
        /// </summary>
        public virtual void ContactAttack()
        {
            if(!health.recovering)
            {
                //检测指定范围内的实体

                #region 第一步：先判断该物体是不是能通过接触攻击玩家

                #region 能
                if (stats.current.canAttackOnContact)
                {
                    #region 第二步：检测与其他实体的重叠
                    var overlaps = OverlapEntity(m_contactAttackOverlaps, stats.current.contactOffset);
                    #endregion

                    #region 第三步：for循环遍历重叠的实体
                    for (int i = 0; i < overlaps; i++)
                    {
                        #region 第四步：判断是否是玩家

                        #region 是
                        if (m_contactAttackOverlaps[i].CompareTag(GameTags.Player) 
                            && m_contactAttackOverlaps[i].TryGetComponent<Player>(out var player))
                        {
                            #region 第五步：计算怪物是否被玩家踩踏（因为有些怪物是可以被踩踏杀死的，所以我们要判断是否可以踩踏攻击）

                            /*
						       如何判定是否可以踩踏攻击：
                                                        1、计算怪物的最高点
													    2、因为“挂载Enemy脚本的gameObject”和“挂载Player脚本的gameObject”的坐标是不断变化的
															    所以我们要判断此时的怪物，他的可以被触发踩踏杀死事件的y轴坐标，是否高于，在此时player类能跳到的最高点的坐标，					
													    3、高于，代表不能被触发踩踏杀死，就要被触发player掉血，player击退的效果
															    不高于，就代表怪物被踩踏而死
						     */

                            #region 1、计算怪物的最高点
                            // controller.bounds.max：这是敌人的碰撞盒（Collider）的最高点坐标，通常是敌人头顶的位置。
                            // Vector3.down * stats.current.contactSteppingTolerance：沿着 Y 轴向下偏移一个很小的距离（contactSteppingTolerance），用来做容差范围。
                            // 合起来，stepping 代表敌人“头顶往下一点点”的位置，作为判断玩家是否站在敌人头上的参考点。
                            var stepping = controller.bounds.max - Vector3.up * stats.current.contactSteppingTolerance;
                            #endregion

                            #region 2、判断是否玩家的踩踏最高点，高于怪物的最高点 

                            #region 不高于
                            //避免玩家从敌人上方踩踏时，被敌人错误判定为接触攻击
                            if (!player.IsPointUnderStep(stepping))
                            {
                                #region 3、如果开启击退效果
                                if (stats.current.contactPushback)
                                {
                                    lateralVelocity = -transform.forward * stats.current.contactPushBackForce;
                                }
                                #endregion

                                #region 4、对玩家造成伤害
                                player.ApplyDamage(stats.current.contactDamage, transform.position);
                                #endregion

                                #region 5、触发接触事件
                                enemyEvents.OnPlayerContact?.Invoke();
                                #endregion
                            }
                            #endregion

                            #region 高于，就不管，（触发踩踏死亡的，是player的脚底下的那个box collided）

                            #endregion

                            #endregion

                            #endregion
                        }
                        #endregion

                        #endregion
                    }
                    #endregion
                }
                #endregion

                #region 不能

                #endregion

                #endregion
            }
        }
        #endregion

        #endregion

        #endregion
    }
}

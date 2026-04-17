using System.Collections;
using System.Drawing;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    // 该组件依赖于以下几个组件，保证挂载 Player 时会自动附加这些必要组件
    [RequireComponent(typeof(PlayerInputManager))]   // 玩家输入管理器（处理按键、手柄等输入）
    [RequireComponent(typeof(PlayerStatsManager))]   // 玩家数值管理器（存储移动速度、跳跃力等数值配置）
    [RequireComponent(typeof(PlayerStateManager))]   // 玩家状态机管理器（Idle、Run、Jump 等状态）
    [RequireComponent(typeof(Health))]               // 血条组件（处理血量、受伤、死亡）
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/Player")] // 添加到 Unity 组件菜单
    public class Player : Entity<Player>              // 继承自通用的 Entity<Player> 基类
    {
        #region 成员变量/属性

        public PlayerEvents playerEvents;  // 玩家事件（受伤、死亡、拾取物品等触发的事件）

        /// <summary> 玩家数值管理器实例 </summary>
        public PlayerStatsManager stats { get; protected set; }

        #region 角色控制器
        /// <summary> 玩家输入管理器实例 </summary>
        public PlayerInputManager inputs { get; protected set; }
        #endregion

        #region 地形

        #region 水中

        #region 变量
        // 玩家从水中出来时的微小偏移
        protected const float k_waterExitOffset = 0.25f;
        #endregion

        #region 属性
        /// <summary> 玩家是否在水中 </summary>
        public bool onWater { get; protected set; }

        /// <summary> 玩家当前所在的水域碰撞体 </summary>
		public Collider water { get; protected set; }
        #endregion

        #endregion

        #region 墙面
        /// <summary> 玩家最后接触到的墙面的法线（用于墙跳等逻辑） </summary>
        public Vector3 lastWallNormal { get; protected set; }
        #endregion

        #region 玩家当前攀爬的 Pole（竿子/杆子）
        /// <summary> 玩家当前攀爬的 Pole（竿子/杆子） </summary>
        public Pole pole { get; protected set; }
        #endregion

        #endregion

        #region player骨骼
        public Transform bone;
        #endregion

        //----------------------------------------------

        #region 血条
        /// <summary> 血条实例 </summary>
        public Health health { get; protected set; }

        /// <summary> 玩家是否存活（血量大于 0） </summary>
        public virtual bool isAlive => !health.isEmpty;
        #endregion

        #region 持有物品 

        #region 变量
        public Transform pickableSlot;     // 玩家手持物品的挂点（物品显示在这里）
        #endregion

        #region 属性

        /// <summary> 玩家是否正在持有物品 </summary>
        public bool holding { get; protected set; }

        /// <summary> 玩家当前持有的可拾取物体实例 </summary>
        public Pickable pickable { get; protected set; }

        #endregion

        #endregion

        #region  存档点要存的数据
        protected Vector3 m_respawnPosition;
        protected Quaternion m_respawnRotation;
        #endregion

        #region 皮肤
        public Transform skin;             // 玩家角色皮肤（外观的 Transform，用于重置姿态）

        // 皮肤初始位置与旋转（用于恢复外观）
        protected Vector3 m_skinInitialPosition;
        protected Quaternion m_skinInitialRotation;
        #endregion

        #region 旋转攻击
        /// <summary> 玩家已进行的空中旋转次数 </summary>
        public int airSpinCounter { get; protected set; }
        #endregion

        #region 冲刺

        /// <summary> 玩家已进行的空中冲刺次数 </summary>
        public int airDashCounter { get; protected set; }

        /// <summary> 上一次冲刺的时间 </summary>
        public float lastDashTime { get; protected set; }

        #endregion

        #region 跳跃次数
        /// <summary> 玩家已跳跃的次数（用于多段跳） </summary>
        public int jumpCounter { get; protected set; }
        #endregion

        #endregion

        #region 成员方法

        #region 玩家各种状态

        /*
         AirDivePlayerState
         BackflipPlayerState
         BrakePlayerState
         CrawlingPlayerState
         CrouchPlayerState
         DashPlayerState
         FallPlayerState
         GlidingPlayerState
         HurtPlayerState
         IdlePlayerState
         LedgeClimbingPlayerState
         LedgeHangingPlayerState
         PoleClimbingPlayerState
         RailGrindPlayerState
         SpinPlayerState
         StompPlayerState
         SwimPlayerState
         WalkPlayerState
         WallDragPlayerState
         */

        #region 0.idle（闲置状态）

        #endregion

        #region 1.walk（行走状态）

        #endregion

        #region 1.Run（奔跑状态）

        #endregion

        #region 2.Brake（刹车状态）

        #endregion

        #region 3.Jump（跳跃状态）
        #region 从高处跳下来

        #region 判断是否可以一段跳，多段跳、土狼跳、持物跳
        /// <summary>
        /// 执行跳跃逻辑（包括多段跳、土狼跳、持物判定）
        /// </summary>
        public virtual void Jump()
        {
            #region 第一步：先判断是不是按下了跳跃键

            #region 是，按下了跳跃键
            if (inputs.GetJumpDown())
            {
                #region 第二步：判断是不是可以跳()

                #region 准备
                //有几种情况不能跳：
                //                 可不可以二段跳、
                //                 掉出悬崖很久，可不可以土狼跳）、
                //                 手里有东西（有些游戏手里有东西允不允许跳）、

                #region 是否可以进行二段 / 多段跳
                var canMultiJump = (jumpCounter > 0) && (jumpCounter < stats.current.multiJumps);
                #endregion

                #region 土狼跳判定（离地一小段时间内仍然可以跳）
                var canCoyoteJump = (jumpCounter == 0) && (Time.time < lastGroundTime + stats.current.coyoteJumpThreshold);
                #endregion

                #region 是否允许在持物状态下跳跃
                var holdJump = !holding || stats.current.canJumpWhileHolding;
                #endregion

                #endregion

                #region 判断情况1：手里有东西的情况（是否 手里有东西 且 允许手里有东西 也可以跳）并且 情况2：再判断手里没有东西的情况（“地面 || 轨道 ||  多段跳 || 土狼跳”条件满足时，才允许跳跃）
                if ((isGrounded || onRails || canMultiJump || canCoyoteJump) && holdJump)
                {
                    Jump(stats.current.maxJumpHeight);
                }
                #endregion

                #endregion
            }
            #endregion

            #region 不是，松开了跳跃键
            else if (inputs.GetJumpUp())
            {
                #region 第二步：再判断是轻按跳跃还是重按跳跃
                //松开跳跃键时，如果还在上升，限制为最小跳跃高度（实现“按得短跳得低”的效果）
                if ((jumpCounter > 0) && (verticalVelocity.y > stats.current.minJumpHeight))
                {
                    verticalVelocity = Vector3.up * stats.current.minJumpHeight;
                }
                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #region 执行一个标准的向上跳跃（水平速度由其他参数决定，这边只执行“一段跳，多段跳、土狼跳、持物跳”的垂直速度）
        /// <summary>
        /// 执行一个标准的向上跳跃
        /// </summary>
        public virtual void Jump(float maxJumpHeight)
        {
            #region 第一步：增加跳跃计数
            jumpCounter++;
            #endregion

            #region 第二步：设置垂直速度
            verticalVelocity = Vector3.up * maxJumpHeight;
            #endregion

            #region  第四步：跳跃后切换到下落状态
            states.Change<FallPlayerState>();       // 切换为下落状态（跳起后最终会落下）
            #endregion

            #region 第五步：触发跳跃事件
            playerEvents.OnJump?.Invoke();          // 触发跳跃事件
            #endregion
        }
        #endregion

        #endregion

        #region 执行带方向的跳跃（比如斜向跳）
        /// <summary>
        /// 执行带方向的跳跃（比如斜向跳），因为再悬崖或者杆子上，player只会背向悬崖或者面向杆子，其他跳的方法都是用ths.tranform.forward
        /// </summary>
        /// <param name="direction">跳的方向</param>
        /// <param name="height">  跳的高度，就是给一个垂直距离，用于初始化垂直方向上的速度</param>
        /// <param name="distance">跳的距离，就是给一个水平距离，用于初始化水平方向上的速度</param>
        public virtual void DirectionalJump(Vector3 direction, float height, float distance)
        {
            #region 第一步：增加跳跃计数
            jumpCounter++;
            Debug.Log(jumpCounter);
            #endregion

            #region 第二步：设置垂直速度
            verticalVelocity = Vector3.up * height; // 垂直上升
            #endregion

            #region 第三步：设置水平速度
            lateralVelocity = direction * distance; // 水平方向的推动
            #endregion

            #region  第四步：跳跃后切换到下落状态
            states.Change<FallPlayerState>();       // 切换为下落状态（跳起后最终会落下）
            #endregion

            #region 第五步：触发跳跃事件
            playerEvents.OnJump?.Invoke();          // 触发跳跃事件
            #endregion
        }
        #endregion
        #endregion

        #region 3.Fall（掉落状态）

        #region 下落 FallPlayerState 

        #region 从高处落下来
        /// <summary>
        /// 如果玩家不在地面上，切换到下落状态
        /// </summary>
        public virtual void Fall()
        {
            #region 判断是否：是否在地板上
            if (!isGrounded)
            {
                #region 初始化

                #endregion

                #region 切换到下落状态
                states.Change<FallPlayerState>();
                #endregion

                #region 触发事件

                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #endregion

        #region 4.Hurt（受伤状态）

        #region 受伤 HurtPlayerState
        /// <summary>
        /// 对玩家造成伤害（带击退与受伤反应）
        /// </summary>
        /// <param name="amount">要扣除的血条值</param>
        /// <param name="origin">伤害来源位置（用于计算击退方向）</param>
        public override void ApplyDamage(int amount, Vector3 origin)
        {
            #region 第一步：先判断是不是死亡 且 不在无敌状态
            if (!health.isEmpty && !health.recovering) // 确保玩家未死亡且不在恢复无敌状态
            {
                #region 第二步：扣血
                health.Damage(amount); // 扣血
                #endregion

                #region 第三步：计算受到攻击的单位方向向量
                var damageDir = origin - transform.position; // 计算受击方向
                damageDir.y = 0; // 忽略垂直方向
                damageDir = damageDir.normalized;
                #endregion

                #region 第四步：面向攻击方向
                FaceDirection(damageDir); // 面向攻击方向
                #endregion

                #region 第五步：受伤时向后击退
                lateralVelocity = -transform.forward * stats.current.hurtBackwardsForce;
                #endregion

                #region 第六步：判断是否：是不是在水中（不是则会被击飞向上并进入受伤状态）
                if (!onWater)
                {
                    #region 初始化
                    verticalVelocity = Vector3.up * stats.current.hurtUpwardForce;
                    #endregion

                    #region 切换到受伤状态
                    states.Change<HurtPlayerState>();
                    #endregion
                }
                #endregion

                #region 第七步：如果血量空了 -> 死亡
                if (health.isEmpty)
                {
                    #region 丢掉物品
                    Throw();
                    #endregion

                    #region 触发死亡事件(判断是不是没有生命次数了，没有就开启游戏结束GameOverRoutine协程)
                    playerEvents.OnDie?.Invoke();
                    #endregion

                    //注意：这里调用了playerEvents.OnDie事件，就不会调用cooldown变色的协程了
                }
                #endregion

                #region 第八步：触发受伤事件
                playerEvents.OnHurt?.Invoke(); // 触发受伤事件
                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #region 5.Die（死亡状态）

        #endregion

        #region 6.WallSlide（滑墙爬行）

        #region 贴墙下滑 WallDragPlayerState

        #region 判断是否可以贴墙滑行
        /// <summary>
        /// 贴墙下滑（Wall Drag）
        /// </summary>
        public virtual void WallDrag(Collider other)
        {
            #region 第一步：判断是否：是不是能贴墙滑行；是不是下落；是不是手里没有物品；是不是能获得到墙的rigibody脚本

            #region 是
            if (stats.current.canWallDrag
                && velocity.y <= 0
                && !holding
                && !other.TryGetComponent<Rigidbody>(out _))
            {
                #region 第二步：判断是否：检测前方是否有可滑的墙体，并且该悬崖已不能抓取
                if (CapsuleCast(transform.forward, 0.25f, out var hit, stats.current.wallDragLayers)
                    && !DetectingLedge(0.25f, height, out _))
                {
                    #region 初始化

                    #region 如果是平台，成为其子物体
                    if (hit.collider.CompareTag(GameTags.Platform))
                        transform.parent = hit.transform;
                    #endregion

                    #region 记录墙面的发现
                    lastWallNormal = hit.normal; // 记录墙面法线
                    #endregion

                    #endregion

                    #region 改变为靠墙滑行状态
                    states.Change<WallDragPlayerState>();
                    #endregion

                    #region 调用事件

                    #endregion
                }
                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #endregion

        #endregion

        #region 7.Climb（爬杆子）

        #region 爬杆子 PoleClimbingPlayerState
        /// <summary>
        /// 抓取竿子（如果可以攀爬且条件满足）
        /// </summary>
        /// <param name="other">检测到的碰撞体</param>
        public virtual void GrabPole(Collider other)
        {
            #region 第一步：判断是否：判断该Entity：①是否能爬杆（Enery类不能爬杆子）；②当前速度的y是否≤0(这样子设计符合不会随随便便的触发抓杆)③player手中正好没有物品④并且pole的脚本存在
            if (stats.current.canPoleClimb
                && velocity.y <= 0
                && !holding
                && other.TryGetComponent(out Pole pole))
            {
                #region 初始化

                #region 第二步：得到pole的脚本
                this.pole = pole;
                #endregion

                #endregion

                #region 第三步：进入爬杆子状态
                states.Change<PoleClimbingPlayerState>(); // 切换到攀爬竿子状态
                #endregion

                #region 调用事件

                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #region 8.swim（游泳）
        //之所以能留在这边的原因是，他是生命周期函数
        #region 游泳 SwimPlayerState

        #region 进入水中时会触发该函数
        /// <summary>
        /// 触发检测（玩家停留在触发器内）
        /// 用于检测是否进入水体或离开水体
        /// </summary>
        protected virtual void OnTriggerStay(Collider other)
        {
            #region 第一步：检测碰撞到的是不是水的Tag
            if (other.CompareTag(GameTags.VolumeWater))
            {
                #region 第二步：判断 当前帧的“是否在水中”的标记是false 但是 player已经在水中（即才刚刚进入水中，未进行进入水的初始化）

                #region 是
                // 如果当前不在水中，但进入了水体包围盒
                //other.bounds指的是包围盒，它是一个轴对齐的立方体（Axis-Aligned Bounding Box，简称 AABB），用来包裹住这个碰撞体（Collider other）的所有点。
                if (!onWater && other.bounds.Contains(unsizedPosition))
                {
                    #region 第三步：调用初始化进入水中的函数
                    EnterWater(other);
                    #endregion
                }
                #endregion

                #region 不是 
                //如果已经在水中，则检测是否离开
                else if (onWater)
                {
                    #region 第三步：找到一个点（该点在player中心位置往下k_waterExitOffset长度）
                    // 计算一个向下偏移点，判断是否离开水面
                    var exitPoint = position + Vector3.down * k_waterExitOffset;
                    #endregion

                    #region 第四步：判断该点是不是在水中
                    if (!other.bounds.Contains(exitPoint))
                    {
                        ExitWater();
                    }
                    #endregion
                }
                #endregion

                #endregion
            }
            #endregion
        }
        #endregion

        #region 进入水中初始化
        /// <summary>
        /// 进入水中（切换到游泳状态）
        /// </summary>
        /// <param name="water">水的碰撞体</param>
        public virtual void EnterWater(Collider water)
        {
            #region 判断是否：先判断是不是在水中 且 不是无血条
            if (!onWater && !health.isEmpty)
            {
                #region 初始化

                #region 丢掉手上的物品
                Throw();
                #endregion

                #region 标记为在水中
                onWater = true;
                #endregion

                #region 获得到水的碰撞体
                this.water = water;
                #endregion

                #endregion

                #region 切换到游泳状态
                states.Change<SwimPlayerState>(); // 切换到游泳状态
                #endregion

                #region 触发旋转事件

                #endregion
            }
            #endregion
        }
        #endregion

        #region 离开水中初始化
        /// <summary>
        /// 离开水域
        /// </summary>
        public virtual void ExitWater()
        {
            #region 第一步：先判断是不是在水中
            if (onWater)
            {
                //离开水，必须要按跳跃，跳跃就会触发，一跳跃就会进入jump姿势
                //然后player一落体，jump姿势就会变成待机姿势

                //离开水面就会触发   Player.OnTriggerStay()
                //然后就接着触发ExitWater()
                //然后onWater = false;

                //所以不需要在ExitWater()中，修改姿势

                #region 标记为不在水中
                onWater = false;
                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #endregion

        #region 9.Crouch（蹲下）

        #endregion

        #region 10.CrawIdle（趴下闲置状态）

        #endregion

        #region 10.Crawl（趴下爬行）

        #endregion

        #region 11.Spin（旋转）

        #region 旋转动作(旋转攻击) SpinPlayerState 

        /// <summary>
        /// 执行旋转动作（Spin）
        /// </summary>
        public virtual void Spin()
        {
            #region 空中旋转条件：允许旋转（地面或者空中） && 空中旋转次数未超过上限
            var canAirSpin = (isGrounded || stats.current.canAirSpin) && airSpinCounter < stats.current.allowedAirSpins;
            #endregion

            #region 判断是否：满足旋转条件 + 没有持物 + 按下旋转键
            if (stats.current.canSpin
                && canAirSpin
                && !holding
                && inputs.GetSpinDown())
            {
                #region 初始化
                if (!isGrounded)
                {
                    airSpinCounter++; // 空中旋转次数 +1
                }
                #endregion

                #region 切换到旋转状态
                states.Change<SpinPlayerState>();
                #endregion

                #region 触发旋转事件
                playerEvents.OnSpin?.Invoke();
                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #region 12.AirDire（空中俯冲）

        #region 空中俯冲 AirDivePlayerState
        /// <summary>
        /// 空中俯冲（下劈攻击）
        /// </summary>
        public virtual void AirDive()
        {
            #region 判断是否：允许空中俯冲，且不在地面上，没有拿物品，按下了空中俯冲按键
            if (stats.current.canAirDive
                && !isGrounded
                && !holding
                && inputs.GetAirDiveDown())
            {
                #region 初始化

                #endregion

                #region 切换到空中俯冲状态
                states.Change<AirDivePlayerState>();
                #endregion

                #region 触发OnAirDive事件（要播放音效）
                playerEvents.OnAirDive?.Invoke();
                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #region 13.Stomp（空中重重下落）

        #region 重重下落压死攻击 StompPlayerState
        /// <summary>
        /// 重重下落（从空中下压死敌人）
        /// </summary>
        public virtual void StompAttack()
        {
            #region 判断是否：在地板，手里有拿东西，是否输入了重压键
            if (!isGrounded
                && !holding
                && stats.current.canStompAttack
                && inputs.GetStompDown())
            {
                #region 初始化

                #endregion

                #region 切换到重重下落状态
                states.Change<StompPlayerState>();
                #endregion

                #region 调用事件

                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #region 14.LedgeHanging（抓住悬崖）

        #region 抓取悬崖 LedgeHangingPlayerState 

        #region 检测悬崖是否可抓取
        /// <summary>
        /// 检测悬崖是否可抓取
        /// </summary>
        /// <param name="forwardDistance">前向最大检测距离（人话：player的手长）</param>
        /// <param name="downwardDistance">下向最大检测距离</param>（人话：用于检测player的脚下有没有悬崖边可以抓取）
        /// <param name="ledgeHit">用来装碰撞到的RaycastHit</param>
        /// <returns></returns>
        protected virtual bool DetectingLedge(float forwardDistance, float downwardDistance, out RaycastHit ledgeHit)
        {
            //唯一能抓住悬崖边的情况：player的胸前前方的          射线检测没有物体(不是悬崖璧)
            //                        player的前方的上面          射线检测没有物体(攀爬上悬崖的时候不会被头顶的东西挡住)
            //                        player的头顶的前面位置的下方射线检测有悬崖面
            #region 第一步：物理接触偏移量
            //Physics.defaultContactOffset：                Unity 物理引擎默认的接触偏移
            //positionDelta：                               角色本帧的移动距离（可以默认为下一帧角色的移动距离也是这么多）
            //Physics.defaultContactOffset + positionDelta：动态的、适配角色移动速度的检测偏移值（有移动的物体都要用动态调整的偏移量）

            //接触偏移量 是 默认接触偏移量 + 每帧位置移动量
            var contactOffset = Physics.defaultContactOffset + positionDelta;
            #endregion

            #region 第二步：计算向上需要检测多长距离

            #region 1、边缘检测的高度偏移（角色半高 + 物理接触偏移，确保检测起点在角色“胸口位置（transform的位置在底部不在中间情况）”或“头顶位置（transform的位置在中间不在底部情况）”）
            //为什么向下移动时，检测上方有没有物体，
            //明明检测上方方向，不在移动的方向上，却要使用contactOffset偏移量呢？
            //我觉得是因为只是想让检测距离长一点，防止上分明明有物体，抓住是可以抓住，但却还是可以攀爬上悬崖穿过头顶物体，会违背常理
            var ledgeHeightOffset = height * 0.5f + contactOffset;
            #endregion

            #region 2、偏移标量 → 向上偏移向量
            var upwardOffset = transform.up * ledgeHeightOffset;
            #endregion

            #endregion

            #region 第三步：计算向前需要检测多长距离

            #region 1、边缘检测的最大前向距离（角色半径 + 传入的前向检测距离“手长”）
            //为什么向前检测不要加物理接触偏移量，
            //因为检测上方有没有物体多检测一端距离没有任何影响，
            //你手能不能抓到悬崖，因为多加了一段距离，明明离得很远，却可以抓住会违背常理
            var ledgeMaxDistance = radius + forwardDistance;
            #endregion

            #region 2、偏移标量 → 向前偏移向量
            var forwardOffset = transform.forward * ledgeMaxDistance;
            #endregion

            #endregion

            #region 第四步：如果上方或前方有遮挡，则不能抓住悬崖
            //这条射线碰到东西 = 玩家头顶正前方【有一堵垂直的墙 / 障碍物】！
            //或者
            //如果 从前面向上发射的射线检测到物体了（说明头顶上有东西挡住了，就不能进行接下来的爬上悬崖的动作）
            if (Physics.Raycast(position + upwardOffset, transform.forward, ledgeMaxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || Physics.Raycast(position + forwardOffset * .01f/*乘以 0.01 的核心原因：避开角色自身碰撞体的 “自遮挡”*/, transform.up, ledgeHeightOffset, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                ledgeHit = new RaycastHit();
                //就不能悬挂
                return false;
            }
            #endregion

            #region 第五步：头顶的前方，有手那么长的位置，向下发射一条射线，“手够得着的范围内”检测是否有可挂的 ledge

            #region 1、得到头顶的前方，有手那么长的位置坐标
            var origin = position + forwardOffset + upwardOffset;
            #endregion

            #region 2、边缘检测的最大向下距离（角色半径 + 传入的前向检测距离）
            //加上动态调整的偏移量，防止
            var distance = downwardDistance + contactOffset;
            #endregion

            #region 3、判断头顶的前方的位置坐标下方有没有物体，有那就是悬崖的面上的一个点
            return Physics.Raycast(origin,
                                   Vector3.down,
                                   out ledgeHit,
                                   distance,
                                   stats.current.ledgeHangingLayers,
                                   QueryTriggerInteraction.Ignore);
            #endregion

            #endregion
        }
        #endregion

        #region 抓住悬崖
        /// <summary>
        /// 抓住悬崖（Ledge Grab）
        /// </summary>
        public virtual void LedgeGrab()
        {
            #region 第一步：判断是否：必须允许挂边(可以挂边的标志为true)，角色正在下落，没有拿东西，并且存在悬挂状态类，同时检测到悬崖
            if (stats.current.canLedgeHang
                && velocity.y < 0
                && !holding
                && states.ContainsStateOfType(typeof(LedgeHangingPlayerState))
                && DetectingLedge(stats.current.ledgeMaxForwardDistance, stats.current.ledgeMaxDownwardDistance, out var hit))
            {
                #region 第二步：判断是否：是否是球体或胶囊体碰撞体
                //（不能抓在这些上面，要滑下去）（避免挂到错误的物体）
                if (!(hit.collider is CapsuleCollider) && !(hit.collider is SphereCollider))
                {
                    #region 初始化

                    //计算角色挂到悬崖的位置

                    #region 第一步：计算正面偏移（计算手长，因为之前是“伸手”去检测碰撞点）

                    //边缘的最大距离 = 角色胶囊体半径 + 最大向前距离(手长)
                    var ledgeDistance = radius + stats.current.ledgeMaxForwardDistance;
                    //侧向（正面）偏移 = 角色面朝向方向，长度为ledgeDistance的向量（因为当时是用“边缘的最大距离”的长度检测到了悬崖面，所以击中点要减去“边缘的最大距离”，得到player的位置）
                    var lateralOffset = transform.forward * ledgeDistance;

                    #endregion

                    #region 第二步：计算垂直偏移(计算身长的一半，再用击中点减去player的身长的一半，就可以得到player挂壁position的高，这样子player的y就比悬崖的面低半个身高，之后好计算出左右偏移时player的y)
                    //纵向偏移 = 向下的方向，长度为身高的一半
                    var verticalOffset = Vector3.down * height * 0.5f - center;
                    #endregion

                    /*
                     假设击中点是：（x,2,z）
                     player身高是：2
                     player 中心无偏移 center 就是 （0,0,0）
                     所以verticalOffset：(0.00, -1.00, 0.00)
                     角色的固定点的位置（xp,yp,zp）= （x,2,z） - (x,0,z) + (x,-1,z) 
                     */

                    #region 第三步：停止角色运动
                    velocity = Vector3.zero;
                    #endregion

                    #region 第四步：如果挂的是平台，角色会成为平台的子物体
                    transform.parent = hit.collider.CompareTag(GameTags.Platform) ? hit.transform : null;
                    #endregion

                    #region 第五步：定位角色到挂边位置
                    transform.position = hit.point - lateralOffset + verticalOffset;
                    #endregion

                    #endregion

                    #region 第六步：切换状态到挂边
                    states.Change<LedgeHangingPlayerState>();
                    #endregion

                    #region 第七步：调用挂边事件
                    playerEvents.OnLedgeGrabbed?.Invoke();
                    #endregion
                }
                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #endregion

        #region 15.LedgeClimbing（爬上悬崖）

        #endregion

        #region 16.Backflip（后空翻）

        #region 后空翻 BackflipPlayerState

        #region 判断是不是可以后空翻
        /// <summary>
        /// 后空翻
        /// </summary>
        public virtual void Backflip(float force)
        {
            #region 判断是否：允许后空翻，手里没有拿东西
            if (stats.current.canBackflip && !holding)
            {
                #region 初始化
                verticalVelocity = Vector3.up * stats.current.backflipJumpHeight; // 上跳力
                lateralVelocity = -transform.forward * force; // 向后推力
                #endregion

                #region 切换到后空翻状态
                states.Change<BackflipPlayerState>();
                #endregion

                #region 触发OnBackflip事件（要播放音效）
                playerEvents.OnBackflip.Invoke();
                #endregion
            }
            #endregion
        }
        #endregion

        #region 执行后空翻
        /// <summary>
        /// 在空翻动作中平滑移动玩家（后空翻参数）
        /// </summary>
        public virtual void BackflipAcceleration()
        {
            #region 方向为输入的方向
            var direction = inputs.GetMovementCameraDirection();
            #endregion

            #region 加速
            Accelerate(direction, stats.current.backflipTurningDrag, stats.current.backflipAirAcceleration, stats.current.backflipTopSpeed);
            #endregion
        }
        #endregion

        #endregion

        #endregion

        #region 17.Gliding（空中滑行）

        #region 滑翔 GlidingPlayerState

        /// <summary>
        /// 滑翔（下落时减缓下落速度）
        /// </summary>
        public virtual void Glide()
        {
            #region 判断是否：是否在地板上，是否输入了滑翔键，是否y轴方向上的速度是0，是否当前状态是可以滑翔
            if (!isGrounded
                && inputs.GetGlide()
                && verticalVelocity.y <= 0
                && stats.current.canGlide)
            {
                #region 初始化

                #endregion

                #region 切换到下落状态
                states.Change<GlidingPlayerState>();
                #endregion

                #region 触发事件

                #endregion
            }
            #endregion
        }

        #endregion

        #endregion

        #region 18.Dash（冲刺）

        #region 冲刺（包括地面冲刺和空中冲刺） DashPlayerState
        /// <summary>
        /// 冲刺（包括地面冲刺和空中冲刺）
        /// </summary>
        public virtual void Dash()
        {
            #region 判断是否：是否按下冲刺键，是否可以空中冲刺，是否可以地面冲刺（冷却结束）
            // 是否可以空中冲刺
            var canAirDash = stats.current.canAirDash
                             && !isGrounded
                             && airDashCounter < stats.current.allowedAirDashes;

            // 是否可以地面冲刺（冷却结束）
            var canGroundDash = stats.current.canGroundDash
                                && isGrounded
                                && Time.time - lastDashTime > stats.current.groundDashCoolDown;

            // 如果按下冲刺键，且符合条件
            if (inputs.GetDashDown() && (canAirDash || canGroundDash))
            {
                #region 初始化
                if (!isGrounded) airDashCounter++; // 空中冲刺计数+1
                lastDashTime = Time.time; // 记录冲刺时间
                #endregion

                #region 切换到冲刺状态
                states.Change<DashPlayerState>(); // 切换到冲刺状态
                #endregion

                #region 触发事件

                #endregion
            }
            #endregion
        }
        #endregion

        #endregion

        #region 19.Grind（滑行）

        #region 开始滑行 RailGrindPlayerState
        /// <summary>
        /// 开始轨道滑行（Rail Grind）
        /// </summary>
        public virtual void StartGrind()
        {
            #region 判断是否：滑行是无条件进入

            #region 初始化

            #endregion

            #region 进入滑行状态
            states.Change<RailGrindPlayerState>();
            #endregion

            #region 调用事件

            #endregion

            #endregion
        }
        #endregion

        #endregion

        #region 持有物品

        #region 判断是拾取还是投掷
        /// <summary>
        /// 拾取或投掷物体（根据当前状态决定是拾取还是丢出）
        /// </summary>
        public virtual void PickAndThrow()
        {
            #region 第一步：判断“是不是当前允许拾取”并且“是不是输入了“拾取/放下”按键”
            if (stats.current.canPickUp && inputs.GetPickAndDropDown())
            {
                #region 第二步：判断当前有没有拿着东西

                #region 有拿东西（就是处理拿起逻辑）
                if (!holding)
                {
                    #region 第三步：在角色前方做一个 CapsuleCast（胶囊体检测），看是否有可拾取物

                    #region 前方有物体
                    if (CapsuleCast(transform.forward,
                                    stats.current.pickDistance,
                                    out var hit))
                    {
                        #region 如果检测到的物体有 Pickable 组件，则执行拾取
                        if (hit.transform.TryGetComponent(out Pickable pickable))
                        {
                            PickUp(pickable);
                        }
                        #endregion
                    }
                    #endregion

                    #region 前方无物体

                    #endregion

                    #endregion
                }
                #endregion

                #region 有拿东西（就是处理投掷逻辑）
                else // 如果当前正在拿着物品，则执行投掷
                {
                    Throw();
                }
                #endregion

                #endregion
            }
            #endregion
        }
        #endregion

        //IEnumerator RotateToTargetY()
        //{
        //    Vector3 transform = pickableSlot - this.r

        //    // 一直旋转，直到角度接近目标
        //    while (Mathf.Abs(bone.transform.localEulerAngles.y - 20f) > 0.1f)
        //    {
        //        // 本地 Y 轴平滑转向目标
        //        float currentY = bone.transform.localEulerAngles.y;
        //        float newY = Mathf.MoveTowardsAngle(currentY, 20f, 90f * Time.deltaTime);

        //        bone.transform.localEulerAngles = new Vector3(
        //            bone.transform.localEulerAngles.x,
        //            newY,
        //            bone.transform.localEulerAngles.z
        //        );

        //        yield return null;
        //    }

        //    // 最后精准对齐
        //    bone.transform.localEulerAngles = new Vector3(
        //        bone.transform.localEulerAngles.x,
        //        20f,
        //        bone.transform.localEulerAngles.z
        //    );
        //}

        #region 拾取物品逻辑
        /// <summary>
        /// 拾取物品逻辑
        /// </summary>
        public virtual void PickUp(Pickable pickable)
        {
            #region 第一步：判断是否“没有拿东西”并且“玩家在地面上或允许空中拾取”
            if (!holding && (isGrounded || stats.current.canPickUpOnAir))
            {
                #region player要初始化的

                #region 第二步：标记正在持有物品----------------------此时就会触发手拿物品的动作
                holding = true;
                #endregion

                #region 第三步：记录被拾取的物品
                this.pickable = pickable;
                #endregion

                #endregion

                #region 物体要初始化的

                #region 第四步：把物品附着到拾取点（手、头顶等）
                pickable.PickUp(pickableSlot);
                #endregion

                #region 第五步：监听物品的重生事件，如果物品重生就清除引用
                //这里可以直接引用，是因为pickable是通过函数传进来的
                pickable.onRespawn.AddListener(RemovePickable);
                #endregion

                #endregion

                #region 第六步：触发拾取事件
                playerEvents.OnPickUp?.Invoke();
                #endregion
            }
            #endregion
        }
        #endregion

        #region 投掷物品逻辑
        /// <summary>
        /// 投掷物品逻辑
        /// </summary>
        public virtual void Throw()
        {
            #region 第一步：判断是不是手里有物品
            if (holding)
            {
                #region 物体要初始化的

                #region 水平速度：投掷力与玩家的水平移动速度相关
                var force = lateralVelocity.magnitude * stats.current.throwVelocityMultiplier;
                #endregion

                #region 按角色前方向丢出
                pickable.Release(transform.forward, force);
                #endregion

                #endregion

                #region player要初始化的

                #region 清除物品引用
                this.pickable = null;
                #endregion

                #region 置空持有状态
                holding = false;
                #endregion

                #endregion

                #region 触发投掷事件
                playerEvents.OnThrow?.Invoke();
                #endregion
            }
            #endregion
        }
        #endregion

        #region 移除手中持有的物品（例如物品消失或重生时）
        /// <summary>
        /// 移除手中持有的物品（例如物品消失或重生时）
        /// </summary>
        public virtual void RemovePickable()
        {
            if (holding)
            {
                pickable = null;
                holding = false;
            }
        }
        #endregion

        #endregion

        #endregion

        #region 处理地形

        #region 着陆
        /// <summary>
        /// 着陆判定：调用基类的判定，并且排除 Spring（弹簧）作为有效地面
        /// </summary>
        protected override bool EvaluateLanding(RaycastHit hit)
        {
            #region 基于父类的EvaluateLandingz，在加上是否Tag是弹簧
            return base.EvaluateLanding(hit) && !hit.collider.CompareTag(GameTags.Spring);
            #endregion
        }
        #endregion

        #region 斜坡
        /// <summary>
        /// 处理斜坡限制：当斜坡过陡时，推动玩家往斜坡下方滑动
        /// </summary>
        protected override void HandleSlopeLimit(RaycastHit hit)
        {
            #region 第一步：判断是否在水中
            if (onWater) return; // 如果在水中则不处理斜坡逻辑
            #endregion

            #region 第二步：得到斜坡下滑的方向
            // 根据法线计算斜坡方向：
            // 知识点1：hit.normal = 碰撞表面法线
            // 知识点2：Vector3.Cross(hit.normal, Vector3.up) = 斜坡的横向向量
            // 斜坡下滑的方向 = Vector3.Cross(hit.normal, 横向向量)
            //                = Vector3.Cross(hit.normal, Vector3.Cross(hit.normal, Vector3.up))
            var slopeDirection = Vector3.Cross(hit.normal, Vector3.Cross(hit.normal, Vector3.up));
            slopeDirection = slopeDirection.normalized;
            #endregion

            #region 第三步：给角色向斜坡下滑的速度
            //按照滑动力 stats.current.slideForce 推动角色沿斜坡下滑
            controller.Move(slopeDirection * stats.current.slideForce * Time.deltaTime * 0.5f);
            #endregion
        }
        #endregion

        #region 上台阶
        /// <summary>
        /// 处理过高的台阶：当撞到高边缘时推动玩家离开
        /// </summary>
        protected override void HandleHighLedge(RaycastHit hit)
        {
            #region 第一步：判断是不是在水中
            if (onWater) return;
            #endregion

            Debug.Log("触发了");

            #region 第二步：计算边缘方向 = 碰撞点 - 玩家位置
            var edgeNormal = hit.point - position;
            #endregion

            #region 第三步：通过 Cross 计算推动方向，让玩家沿边缘推开的方向
            var edgePushDirection = Vector3.Cross(edgeNormal, Vector3.Cross(edgeNormal, Vector3.up));
            #endregion

            #region 第四步：给玩家推动方向的速度
            // 施加一个推力（使用 gravity 值作为强度），让玩家远离过高的边缘
            controller.Move(edgePushDirection * stats.current.gravity * Time.deltaTime);
            #endregion
        }
        #endregion

        #region 是否可以站立
        /// <summary> 玩家是否可以站立（通过 SphereCast 检测头顶是否有障碍物） </summary>
        public virtual bool canStandUp => !SphereCast(Vector3.up, originalHeight);
        #endregion

        #endregion

        #region 血条

        #region 玩家复活
        /// <summary>
        /// 玩家复活：重置血量值、位置、旋转，并切换到 Idle 状态
        /// </summary>
        public virtual void Respawn()
        {
            #region  重置血量
            health.Reset();
            #endregion

            #region 回到存档点
            transform.SetPositionAndRotation(m_respawnPosition, m_respawnRotation);
            #endregion

            #region 状态机切换为待机
            states.Change<IdlePlayerState>();
            #endregion
        }
        #endregion

        #region 玩家死亡
        /// <summary>
        /// 直接杀死玩家（血条设为 0 并触发死亡事件）
        /// </summary>
        public virtual void Die()
        {
            StopAllCoroutines();

            #region 血量设置为0
            health.Set(0);
            #endregion

            #region 调用死亡事件
            playerEvents.OnDie?.Invoke();
            #endregion
        }
        #endregion

        #endregion

        #region 移动

        #region 在指定方向上平滑移动玩家

        #region 陆地上移动

        #region 在指定方向上平滑移动玩家
        /// <summary>
        /// 在指定方向上平滑移动玩家（加速度控制）
        /// </summary>
        public virtual void Accelerate(Vector3 direction)
        {
            #region 第一步：调用Accelerate

            #region 1、准备参数

            #region 转向阻尼

            #region 根据“是否在地板上”并且“判断是不是在奔跑中”决定取不同的转向阻尼
            //如果“是，就是取奔跑中的转向阻力”“不是，就是取平常的转向阻力”
            var turningDrag = isGrounded && inputs.GetRun() ? stats.current.runningTurningDrag : stats.current.turningDrag;
            #endregion

            #endregion

            #region 加速度

            #region 根据“是否在地板上奔跑”“是否在空中”决定取不同的加速度

            #region ①先判断“是否在地板上”并且“是不是在奔跑中”
            //“是，就是取奔跑中的加速度”“不是，就是取平常的加速度”
            var acceleration = isGrounded && inputs.GetRun() ? stats.current.runningAcceleration : stats.current.acceleration;
            #endregion

            #region ②如果“不是在地板上”，那就是在空中
            //“是在地板上，那就是原来的加速度”“不是，那就是取空中的加速度”
            var finalAcceleration = isGrounded ? acceleration : stats.current.airAcceleration; // 空中与地面不同
            #endregion

            #endregion

            #endregion

            #region 最大速度

            #region 判断“是否在地板上”
            //“是，就是取奔跑时的最高速度”“不是，就是取普通最高速度”
            var topSpeed = inputs.GetRun() ? stats.current.runningTopSpeed : stats.current.topSpeed;
            #endregion

            #endregion

            #endregion

            #region 2、调用底层 Accelerate(方向, 转向阻尼, 加速度, 最大速度)
            Accelerate(direction, turningDrag, finalAcceleration, topSpeed);
            #endregion

            #endregion

            #region 第二步：如果刚松开跑步键，就改变最大速度，避免瞬间超速
            if (inputs.GetRunUp())
            {
                lateralVelocity = Vector3.ClampMagnitude(lateralVelocity, topSpeed);
            }
            #endregion
        }
        #endregion

        #region 平滑朝向某个方向旋转
        /// <summary>
        /// 平滑朝向某个方向旋转（陆地旋转速度）（说人话：控制 “角色朝向” 的平滑变化（Accelerate控制转向，速度慢慢拐的同时，FaceDirectionSmooth控制角色模型也慢慢转头看向移动方向））
        /// </summary>
        public virtual void FaceDirectionSmooth(Vector3 direction) => FaceDirection(direction, stats.current.rotationSpeed);
        #endregion

        #endregion

        #region 水中移动

        #region 在指定方向上平滑移动玩家（水下的参数）
        /// <summary>
        /// 在指定方向上平滑移动玩家（水下的参数）
        /// </summary>
        public virtual void WaterAcceleration(Vector3 direction) => Accelerate(direction, stats.current.waterTurningDrag, stats.current.swimAcceleration, stats.current.swimTopSpeed);
        #endregion

        #region 平滑朝向某个方向旋转（水中旋转速度）
        /// <summary>
        /// 平滑朝向某个方向旋转（水中旋转速度）
        /// </summary>
        public virtual void WaterFaceDirection(Vector3 direction) => FaceDirection(direction, stats.current.waterRotationSpeed);
        #endregion

        #endregion

        #region 匍匐状态移动
        /// <summary>
        /// 在指定方向上平滑移动玩家（匍匐状态的参数）匍匐状态移动
        /// </summary>
        public virtual void CrawlingAccelerate(Vector3 direction) => Accelerate(direction, stats.current.crawlingTurningSpeed, stats.current.crawlingAcceleration, stats.current.crawlingTopSpeed);
        #endregion

        #region 根据相机方向来平滑移动玩家
        /// <summary>
        /// 根据相机方向来平滑移动玩家
        /// </summary>
        public virtual void AccelerateToInputDirection()
        {
            var inputDirection = inputs.GetMovementCameraDirection(); // 输入相对于相机的方向，键盘wasd输入的方向都是让相机移动的
            Accelerate(inputDirection);
        }
        #endregion

        #endregion

        #region 上坡下坡移动
        /// <summary>
        /// 应用标准的斜坡修正因子（在上坡 / 下坡时修改移动表现）
        /// </summary>
        public virtual void RegularSlopeFactor()
        {
            #region 先判断是不是要考虑斜坡因子

            #region 是
            if (stats.current.applySlopeFactor)
            {
                SlopeFactor(stats.current.slopeUpwardForce, stats.current.slopeDownwardForce);
            }
            #endregion

            #region 不是

            #endregion

            #endregion
        }
        #endregion

        #region 减速

        #region 使用 deceleration 参数减速
        /// <summary>
        /// 平滑减速（使用 deceleration 参数）
        /// </summary>
        public virtual void Decelerate() => Decelerate(stats.current.deceleration);
        #endregion

        #region 使用摩擦力参数 减速
        /// <summary>
        /// 平滑减速（使用摩擦力参数）
        /// </summary>
        public virtual void Friction()
        {
            if (OnSlopingGround())
                Decelerate(stats.current.slopeFriction); // 在斜坡上使用斜坡摩擦
            else
                Decelerate(stats.current.friction);      // 普通摩擦
        }
        #endregion

        #endregion

        #region 跳跃要初始化的各种参数

        /// <summary>
        /// 重置空中冲刺计数
        /// </summary>
        public virtual void ResetAirDash() => airDashCounter = 0;

        /// <summary>
        /// 重置跳跃计数（回到 0，常用于落地时）
        /// </summary>
        public virtual void ResetJumps() => jumpCounter = 0;

        /// <summary>
        /// 设置跳跃计数为指定值（特殊用途）
        /// </summary>
        public virtual void SetJumps(int amount) => jumpCounter = amount;

        /// <summary>
        /// 重置空中旋转次数（就是旋转攻击的那个旋转）
        /// </summary>
        public virtual void ResetAirSpins() => airSpinCounter = 0;

        #endregion

        #endregion

        #region 重力

        #region 通过 snap 力量强制把玩家贴到地面上
        /// <summary>
        /// 通过 snap 力量强制把玩家贴到地面上
        /// </summary>
        public virtual void SnapToGround()
        {
            SnapToGround(stats.current.snapForce);
        }
        #endregion

        #region 施加重力，使玩家下落
        /// <summary>
        /// 施加重力，使玩家下落
        /// </summary>
        public virtual void Gravity()
        {
            #region 第一步：
            if (!isGrounded && verticalVelocity.y > -stats.current.gravityTopSpeed)
            {
                var speed = verticalVelocity.y;
                // 上升时用普通重力，下落时用更强的下落重力
                var force = verticalVelocity.y > 0 ? stats.current.gravity : stats.current.fallGravity;
                speed -= force * gravityMultiplier * Time.deltaTime;

                // 限制最大下落速度
                speed = Mathf.Max(speed, -stats.current.gravityTopSpeed);
                verticalVelocity = new Vector3(0, speed, 0);
            }
            #endregion
        }
        #endregion

        #endregion

        #region 推动刚体
        /// <summary>
        /// 推动刚体（例如推动箱子）
        /// </summary>
        public virtual void PushRigidbody(Collider other)
        {
            /*
             并不是所有的物体都能被推动：
             玩家在行走的时候，难免会碰到物体，但是有些物体要被考虑推动
                                                   有些物体不要被考虑推动（比如你走路的时候，除非你是在地板上一直摩鞋子走，那你的脚在行走的时候，就一定会跨过一个小石头，而不是去碰撞推动这个小石头）

             只要是player的碰撞器碰到的物体（两个刚体重叠，刚体重叠在一个不是刚体的上面），都会触发碰撞
             */

            #region 第一步：判断碰到的物体“是不是最高点高于玩家能迈过去的高度线的物体”并且“是不是检测目标是刚体”
            if (!IsPointUnderStep(other.bounds.max)
                && other.TryGetComponent(out Rigidbody rigidbody))
            {
                #region 第二步：推动速度（推动力量与玩家的水平速度相关）
                var force = lateralVelocity * stats.current.pushForce;
                #endregion

                #region 第三步：模拟物理推力（推动速度/质量 * deltaTime）
                rigidbody.velocity += force / rigidbody.mass * Time.deltaTime;
                #endregion
            }
            #endregion
        }
        #endregion

        #region 存档点要处理的逻辑
        /// <summary>
        /// 设置下次重生的位置与旋转（区别存档和存档点这两个概念）
        /// </summary>
        public virtual void SetRespawn(Vector3 position, Quaternion rotation)
        {
            m_respawnPosition = position;
            m_respawnRotation = rotation;
        }
        #endregion

        #region 皮肤
        /// <summary>
        /// 设置皮肤模型的父物体（比如挂在某个武器或挂点上）
        /// </summary>
        public virtual void SetSkinParent(Transform parent)
        {
            if (skin)
            {
                skin.parent = parent;
            }
        }

        /// <summary>
        /// 重置皮肤的父物体（回到玩家本体，恢复初始位置和旋转）
        /// </summary>
        public virtual void ResetSkinParent()
        {
            if (skin)
            {
                skin.parent = transform;
                skin.localPosition = m_skinInitialPosition;
                skin.localRotation = m_skinInitialRotation;
            }
        }
        #endregion

        #endregion

        #region 生命周期函数

        #region awake
        /// <summary>
        /// 初始化
        /// </summary>
        protected override void Awake()
        {
            base.Awake();
            InitializeInputs();
            InitializeStats();
            InitializeHealth();
            InitializeTag();
            InitializeRespawn();

            // player继承了EntityBase，所以可以直接引用监听
            // 监听落地事件，重置跳跃/空中技能次数
            entityEvents.OnGroundEnter.AddListener(() =>
            {
                ResetJumps();
                ResetAirSpins();
                ResetAirDash();
            });

            // 监听进入轨道事件，重置空中技能并进入滑轨状态
            entityEvents.OnRailsEnter.AddListener(() =>
            {
                ResetJumps();
                ResetAirSpins();
                ResetAirDash();
                StartGrind();
            });
        }

        #region 初始化
        // 初始化输入
        protected virtual void InitializeInputs() => inputs = GetComponent<PlayerInputManager>();
        // 初始化数值
        protected virtual void InitializeStats() => stats = GetComponent<PlayerStatsManager>();
        // 初始化血条值
        protected virtual void InitializeHealth() => health = GetComponent<Health>();
        // 初始化标签（标记为 Player）
        protected virtual void InitializeTag() => tag = GameTags.Player;
        // 初始化重生点（存档用）
        protected virtual void InitializeRespawn()
        {
            m_respawnPosition = transform.position;
            m_respawnRotation = transform.rotation;
        }
        // 初始化皮肤初始位置与旋转
        protected virtual void InitializeSkin()
        {
            if (skin)
            {
                m_skinInitialPosition = skin.localPosition;
                m_skinInitialRotation = skin.localRotation;
            }
        }
        #endregion

        #endregion

        #region Start
        protected void Start()
        {
            playerEvents.OnEnterScene?.Invoke();
        }
        #endregion

        #region onEnable
        protected void OnEnable()
        {
            
        }
        #endregion

        #region update
        //protected override void OnUpdate()
        //{
        //    //Debug.Log("当前y轴方向上的速度：" + velocity.y);


        //}
        #endregion

        #endregion
    }
}

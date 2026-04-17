using System.Collections.Generic;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /*
		PlayerAnimator这个类有什么作用呢：
						因为：
							在Animator状态机中，Animation之间进行转换，用的是Parameters
							但是一旦该Animator下的Animation多了起来，我们在控制角色的动画转换就困难了起来
							比如：
								代码里 我们已经将player的当前state转化为了目标state
								但是Game窗口里，player还是没有因状态的改变，改为目标state的动画
								接下来，我们就要去用代码去修改动画
								如果Animation多了起来，我们在控制角色的动画转换就困难了起来
								而且还会增加类之间的耦合性
							所以我们就写一个类。来自动更改player的动画
		*/

    /*
		第一步：脚本中
				定义 状态机的强制动画过渡类
				每一个实例化的该类，用来管理，一个挂载的状态机接下来的动画

		第二步：查看Animator的连线设计，是不是AnyState为中心连接各个动画(包括idle)
				是不是默认动画(状态)是idle

		第三步：给每一个动画(状态)设置一个编号，AnyState——>任意一状态  的判断条件，都必须加上 "当前State是否等于每一个动画(状态)的编号"
	            
		第四步：脚本中
					变量：
						1.存该脚本挂载的gameObject，其配对的Animator（该gameObject身上不要挂载Animator脚本，并把其配对的Animator托给它）
						2.Animator的设置参数：①用一个public List装“该状态机中的所有强制动画过渡类的实例化”，然后供Inspector配置
												然后在申明一个Dictionary来装list中的所有变量
											  ②控制动画播放速度的变量
						3.Animator的自定义参数：该Animator的所有自定义参数的参数名字
												然后用将参数名字转换为整数 Hash 值；
						4.Animator里有几个“强制动画过渡类的实例化”都装入字典里
						5.引用玩家对象
					成员方法：
						1.InitializePlayer()：初始化该PlayerAnimator管理的是那个gameObject的animator
											  并 监听该 player 的 切换状态的event 为其添加上HandleForcedTransitions()
						2.InitializeForcedTransitions()：初始化强制过渡字典，避免重复 Key
						3.InitializeParametersHash();这个函数可以优化性能
                        4.InitializeAnimatorTriggers();
                        5.HandleAnimatorParameters()
	*/

    /*
     改变状态的过程：举例idle → jump：
                    第一步：idle下输入了空格，
                    第二步：idle的OnStep中执行player.Jump();方法时
                            Jump()检测到了是输入了跳跃键
                            最终会执行 EntityStateManager 的 Change<FallPlayerState>();方法  
                    第三步：EntityStateManager中最终会调用events.onEnter?.Invoke和events.onChange?
                            会判断是不是要强制执行 和 改变trigger参数
                    第四步：PlayerAnimator在LateUpdate中会改变所有animator参数
                    第五步：animator更具上面的情况改动画
     */

    // 要求当前对象必须挂载 Player 组件
    [RequireComponent(typeof(Player))]
	// 在 Unity 的 "Add Component" 菜单里显示该脚本的路径
	[AddComponentMenu("PLAYER TWO/Platformer Project/Player/Player Animator")]
	public class PlayerAnimator : MonoBehaviour
	{
        #region 状态机的强制动画过渡类（数据结构类）
        /// <summary>
        /// 定义一个强制过渡的类，用于指定从某个玩家状态退出时，
        /// 强制跳转到 Animator 控制器中的某个动画。
        /// </summary>
        [System.Serializable]
		public class ForcedTransition
		{
			[Tooltip("玩家状态机中 'fromStateId' 的状态结束时，强制跳转到某个动画")]
			public int fromStateId;

			[Tooltip("目标动画所在的 Animator 层索引。默认0表示 Base Layer")]
			public int animationLayer;

			[Tooltip("要强制播放的动画状态名")]
			public string toAnimationState;
		}
        #endregion






































        #region 成员变量

        #region 该脚本挂载的gameObject上，他的Animator
        // 角色绑定的 Animator 组件（动画控制器）
        public Animator animator;
        #endregion

        #region Animator的自定义参数

        #region Animator 参数的变量名（可在 Inspector 修改）
        [Header("Parameters Names")] 
		public string stateName = "State";                      // 当前状态
		public string lastStateName = "Last State";             // 上一个状态
		public string lateralSpeedName = "Lateral Speed";       // 横向速度
		public string verticalSpeedName = "Vertical Speed";     // 纵向速度
		public string lateralAnimationSpeedName = "Lateral Animation Speed"; // 横向动画播放速度
        public string healthName = "Health";                    // 血量
        public string jumpCounterName = "Jump Counter";         // 跳跃计数
        public string isGroundedName = "Is Grounded";           // 是否落地
        public string isHoldingName = "Is Holding";             // 是否正在抓取物品
		public string onStateChangedName = "On State Changed";  // 状态切换触发器
        public string lastInputVelocity = "Last Input Velocity";
        #endregion

        #region Animator 参数的 Hash 值，避免字符串查找开销
        // （原理：因为在 Unity 底层并不是以「字符串」形式存储的，而是以唯一的整数哈希值作为标识 
        //				  比如: bool isSave 变量的变量名字在unity底层是“123456”作为标识
        //				  Animator 设置参数时，用 Hash 值比字符串快（字符串每次都要计算哈希，而整数直接匹配），尤其在每帧调用时，能显著提升性能。）
        protected int m_stateHash;
		protected int m_lastStateHash;
		protected int m_lateralSpeedHash;
		protected int m_verticalSpeedHash;
		protected int m_lateralAnimationSpeedHash;
        protected int m_healthHash;
        protected int m_jumpCounterHash;
        protected int m_isGroundedHash;
        protected int m_isHoldingHash;
		protected int m_onStateChangedHash;
        protected int m_lastInputVelocity;
        #endregion

        #endregion

        #region Animator的设置参数
        [Header("Settings")]
		public float minLateralAnimationSpeed = 0.5f; // 横向动画播放的最小速度，防止太慢

        #region Animator里有几个“强制动画过渡类的实例化”都装入字典里
        //当角色的不同状态退出时，需要跳转到不同的目标动画（而非统一回到 idle），Dictionary 就会存储多个 ForcedTransition 成员

        public List<ForcedTransition> forcedTransitions; // 强制过渡的列表

        protected Dictionary<int, ForcedTransition> m_forcedTransitions;// 强制过渡的映射表（通过状态 ID 快速查找）
		#endregion

		#endregion

		#region 引用玩家对象
		protected Player m_player;
        #endregion

        #endregion





































        #region 生命周期函数

        #region start 以及初始化函数

        #region start
        /// <summary>
        /// 脚本启动时初始化所有逻辑
        /// </summary>
        protected virtual void Start()
		{
			InitializePlayer();
			InitializeForcedTransitions();
			InitializeParametersHash();
			InitializeAnimatorTriggers();
		}
        #endregion

        #region InitializePlayer
        /// <summary>
        /// 初始化 Player 引用，并监听状态切换事件（当player切换了状态，都会调用 invoke  切换状态的event）
        /// </summary>
        protected virtual void InitializePlayer()
        {
            m_player = GetComponent<Player>();
            // 当玩家状态发生变化时，执行强制过渡逻辑
            m_player.states.events.onChange.AddListener(HandleForcedTransitions);
        }
        #endregion

        #region HandleForcedTransitions 监听状态变化，判断是不是该状态变化是不是强制动画转变
        /// <summary>
        /// 执行强制过渡逻辑：
        /// 如果上一个状态匹配强制过渡表，则播放对应的动画
        /// </summary>
        protected virtual void HandleForcedTransitions()
        {
            /*
             首先：所有动画的player的起始位置都是（0，0，0）
             因为 “LedgeClimbingPlayerState”动画，会有y轴上的偏移-------->“LedgeClimbingPlayerState动画”的结束时是y轴偏高的idle，其位置是（0，h，0）
                                                                            “IdlePlayerState动画”其位置是（0，0，0）
             所以“LedgeClimbingPlayerState动画的结束位置”——> "IdlePlayerState动画的开始位置"，unity的算法得出来得过度动画，不好看，过度动画是“y轴偏高的idle”闪现“y轴偏低的idle”
             而animator.Play会强制掉过两个状态的中间过渡动画
             所以外部要配置强制过度动画（last：LedgeClimbingPlayerState 15 --> current：IdlePlayerState 0）
             */

            #region 第一步：获取上一次的状态的序号（因为调用HandleForcedTransitions方法的时候，PlayerStateManager的last 和 current已经改好了 ）
            var lastStateIndex = m_player.states.lastIndex;
            #endregion

            #region 第二步：判断上一次的状态的序号是不是inspector注册的关心的状态
            if (m_forcedTransitions.ContainsKey(lastStateIndex))
            {
                #region 获取该状态的层级
                var layer = m_forcedTransitions[lastStateIndex].animationLayer;
                #endregion

                #region 调用animator.Play强制转化状态
                //此时已经在执行该函数之前，已经修改了state的current参数值了，
                //然后再执行该函数的时候，要执行强制过渡方法（对于攀爬动画来说，这里就要animator进行换动画了）
                //然后在laterupdate中执行playeranimator的laterupdate逻辑（修改animator的参数，对于其他动画转化来说，这里从laterupdate中修改了Animator参数的时候开始，animator才知道要换动画）
                animator.Play(m_forcedTransitions[lastStateIndex].toAnimationState, layer);
                #endregion
            }
            #endregion
        }
        #endregion

        #region InitializeForcedTransitions 强制过渡字典
        /// <summary>
        /// 初始化强制过渡字典，避免重复 Key
        /// </summary>
        protected virtual void InitializeForcedTransitions()
        {
            #region 第一步：实例化 “强制过渡的映射字典”
            m_forcedTransitions = new Dictionary<int, ForcedTransition>();
            #endregion

            #region 第二步：将inspector配置到“强制过渡的映射列表”中的数据保存入“强制过渡的映射字典”
            foreach (var transition in forcedTransitions)
            {
                #region 先判断存不存在该状态
                if (!m_forcedTransitions.ContainsKey(transition.fromStateId))
                {
                    m_forcedTransitions.Add(transition.fromStateId, transition);
                }
                #endregion
            }
            #endregion
        }
        #endregion

        #region InitializeParametersHash
        /// <summary>
        /// 把参数名转换为 Hash，提高性能
        /// </summary>
        protected virtual void InitializeParametersHash()
        {
            m_stateHash = Animator.StringToHash(stateName);
            m_lastStateHash = Animator.StringToHash(lastStateName);
            m_lateralSpeedHash = Animator.StringToHash(lateralSpeedName);
            m_verticalSpeedHash = Animator.StringToHash(verticalSpeedName);
            m_lateralAnimationSpeedHash = Animator.StringToHash(lateralAnimationSpeedName);
            m_healthHash = Animator.StringToHash(healthName);
            m_jumpCounterHash = Animator.StringToHash(jumpCounterName);
            m_isGroundedHash = Animator.StringToHash(isGroundedName);
            m_isHoldingHash = Animator.StringToHash(isHoldingName);
            m_onStateChangedHash = Animator.StringToHash(onStateChangedName);
            m_lastInputVelocity = Animator.StringToHash(lastInputVelocity);
        }
        #endregion

        #region InitializeAnimatorTriggers
        /// <summary>
        /// 初始化 Animator 的触发器，当状态切换时触发动画事件
        /// </summary>
        protected virtual void InitializeAnimatorTriggers()
        {
            // PlayerAnimator和m_player一个体系，可以直接引用监听
            // 在状态变化时，我们要切换动画的状态，所以给它加入一个监听函数
            // 在状态变化时，将动画机中的名为“onStateChanged”的trigger类型的变量改变，打到动画切换的目的，用于过渡动画
            m_player.states.events.onChange.AddListener(() => animator.SetTrigger(m_onStateChangedHash));
        }
        #endregion

        #endregion







        #region LateUpdate

        #region LateUpdate
        /// <summary>
        /// 在 LateUpdate 中更新 Animator 参数，
        /// 保证动画在物理和输入计算完成后才同步
        /// </summary>
        protected virtual void LateUpdate() => HandleAnimatorParameters();
        #endregion

        #region HandleAnimatorParameters
        /// <summary>
        /// 每帧更新 Animator 参数，使动画与玩家实际状态同步
        /// </summary>
        protected virtual void HandleAnimatorParameters()
        {
            #region 速度
            var lateralSpeed = m_player.lateralVelocity.magnitude; // 横向速度
            var verticalSpeed = m_player.verticalVelocity.y;       // 纵向速度
                                                                   // 横向动画播放速度 = 横向速度 / 最大速度，保证最小速度不低于 minLateralAnimationSpeed
                                                                   //（为什么要这么做呢？因为Animation本身播放动画，是不会有位移的
                                                                   //  然后我们又要做到起步的时候动画播放很慢，然后速度越快，动作越快的效果
                                                                   //  所以我们要用速度控制：
                                                                   //  但是经过测试，发现动作太快了，但是又不想速度一开始也很慢
                                                                   //  所以我们就设置下限：最慢是0.5倍速度
                                                                   //                      最快是当前横向速度的一半  multiple * inpsector配置的speed
                                                                   //                                                lateralSpeed / m_player.stats.current.topSpeed * inpsector配置的speed
                                                                   //                                                lateralSpeed / 6 * 3
                                                                   //                                                lateralSpeed / 2）
            var lateralAnimationSpeed = Mathf.Max(minLateralAnimationSpeed, lateralSpeed / m_player.stats.current.topSpeed);
            #endregion

            #region 设置 Animator 参数
            //当前处于那个状态（Animator根据该变量就可以控制转换那种状态动画）
            animator.SetInteger(m_stateHash, m_player.states.index);
            //上一个状态（强制过渡动画会需要用他）
            animator.SetInteger(m_lastStateHash, m_player.states.lastIndex);
            //walk，run（能不能转化为这些状态，需要靠这个变量）
            animator.SetFloat(m_lateralSpeedHash, lateralSpeed);
            //jump，Fall(能不能转化为这些状态，需要靠这个变量)
            animator.SetFloat(m_verticalSpeedHash, verticalSpeed);
            //这个参数控制的是Walk，Run的动画播放速度
            //因为我们在Walk动画的inspector窗口中，speed填入了3，Multiplier关联了lateralAnimationSpeedHash参数，勾选了parameter（不勾选 Parameter：
            //                                                                                                                                   Multiplier 是固定值 默认 = 1
            //                                                                                                                                   最终速度 = Speed × 1 = 3 × 1 = 3
            //                                                                                                                   勾选 Parameter：
            //                                                                                                                                   Multiplier 不再是固定数字
            //                                                                                                                                   最终速度 = 3 × 你代码传过来的数值）
            animator.SetFloat(m_lateralAnimationSpeedHash, lateralAnimationSpeed);
            //没有作用，以后可以用作：当前生命值小于最大生命值，就是受伤状态
            animator.SetInteger(m_healthHash, m_player.health.current);
            //没有作用，以后可以用作：如果是第二段跳跃，第二段跳跃的姿势和第一段跳跃的姿势不一样
            animator.SetInteger(m_jumpCounterHash, m_player.jumpCounter);
            //
            animator.SetBool(m_isGroundedHash, m_player.isGrounded);
            //转化hold动作（拿东西的动作是在第二层不是在第一层）
            animator.SetBool(m_isHoldingHash, m_player.holding);

            animator.SetFloat(m_lastInputVelocity, m_player.inputs.GetMovementDirection().magnitude);
            #endregion
        }
        #endregion

        #endregion

        #endregion
    }
}

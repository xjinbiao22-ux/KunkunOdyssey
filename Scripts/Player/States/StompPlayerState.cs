using Unity.VisualScripting.Antlr3.Runtime.Misc;
using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家重击（Stomp）状态
    /// - 玩家在空中蓄力然后快速下落
    /// - 可触发空中计时、下落力、落地事件及落地反弹
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Stomp Player State")]
    public class StompPlayerState : PlayerState
    {
        #region 成员变量

        #region 第一阶段
        //进入第一阶段不需要bool

        // 空中计时器，用于计算蓄力时间
        protected float m_airTimer;
        #endregion

        #region 第二阶段
        // 玩家是否开始下落
        protected bool m_falling;

        //下落阶段不需要计时
        #endregion

        #region 第三阶段
        // 玩家是否已经落地
        protected bool m_landed;
        // 落地计时器，用于控制落地停留时间
        protected float m_groundTimer;
        #endregion

        #endregion

        #region 进入状态阶段
        /// <summary>
        /// 进入重击状态
        /// - 初始化计时器与状态
        /// - 停止玩家速度
        /// - 触发重击开始事件
        /// </summary>
        protected override void OnEnter(Player player)
        {
            #region 第一步：重置 “是否下落”“是否落地” 标记
            m_landed = m_falling = false;
            #endregion

            #region 第二步：重置 “空中蓄力计时器”“躺在地面计时器”
            m_airTimer = m_groundTimer = 0;
            #endregion

            #region 第三步：player速度清零包括重力也清零
            player.velocity = Vector3.zero;
            #endregion

            #region 第四步：Invoke 关心 OnStompStarted 的回调函数 
            player.playerEvents.OnStompStarted?.Invoke();
            #endregion
        }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 离开重击状态
        /// - 触发重击结束事件
        /// </summary>
        protected override void OnExit(Player player)
        {
            player.playerEvents.OnStompEnding?.Invoke();
        }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 每帧更新重击状态逻辑
        /// - 空中计时，达到设定时间后开始下落
        /// - 施加向下的重击力
        /// - 处理落地事件及落地停留时间
        /// - 落地后可触发小跳反弹
        /// </summary>
        protected override void OnStep(Player player)
        {
            #region 本状态

            //该状态在第二阶段有重力

            //该状态在第二阶段有移动

            //摩擦力：空中不使用

            #region 本状态各个阶段

            #region 第一阶段空中翻滚阶段
            if (!m_falling)
            {
                #region 空中计时
                m_airTimer += Time.deltaTime;
                #endregion

                #region 判断是否空中蓄力时间结束，

                #region 是，开始下落
                if (m_airTimer >= player.stats.current.stompAirTime)
                {
                    m_falling = true;
                    player.playerEvents.OnStompFalling.Invoke();
                }
                #endregion

                #endregion
            }
            #endregion

            #region 第二阶段空中下落（可以开始移动（坠落））
            else if (m_falling && !m_landed)
            {
                #region 下落阶段施加向下力
                player.verticalVelocity += Vector3.down * player.stats.current.stompDownwardForce;
                //player.Gravity();//不要用原本的重力方法，因为原本的重力方法，其加速太慢了每次都是*Time.deltaTime，而且下落速度还有上限
                #endregion
            }
            #endregion

            #region 第三阶段落地
            // 玩家落地处理
            if ( player.isGrounded)
            {
                #region 落地阶段 的第一阶段
                if (!m_landed)
                {
                    //第一次落地触发事件
                    m_landed = true;
                    player.playerEvents.OnStompLanding?.Invoke();
                }
                #endregion

                #region 落地阶段 的第二阶段（落地停留时间结束 → 小跳反弹并切换到下落状态）

                #region 判断是否落地停留时间结束

                #region 是
                if (m_groundTimer >= player.stats.current.stompGroundTime)
                {
                    //给向上的速度
                    player.verticalVelocity = Vector3.up * player.stats.current.stompGroundLeapHeight;
                    player.states.Change<FallPlayerState>();
                }
                #endregion

                #region 不是
                else
                {
                    // 继续增加落地计时
                    m_groundTimer += Time.deltaTime;
                }
                #endregion

                #endregion

                #endregion
            }
            #endregion

            #endregion

            #endregion
        }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 碰撞处理
        /// - 重击状态下不处理碰撞
        /// </summary>
        public override void OnContact(Player player, Collider other) { }
        #endregion
        

        
    }
}

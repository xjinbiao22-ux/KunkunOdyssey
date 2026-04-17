using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家旋转状态（Spin）
    /// - 玩家在空中进行旋转动作
    /// - 可在旋转期间进行加速、空中冲刺或踩踏攻击
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Spin Player State")]
    public class SpinPlayerState : PlayerState
    {
        #region 进入状态阶段
        /// <summary>
        /// 进入旋转状态时触发
        /// - 如果玩家在空中，给予一个向上的垂直力，帮助提升旋转动作的高度
        /// </summary>
        protected override void OnEnter(Player player)
        {
            if (!player.isGrounded)
            {
                // 设置玩家向上的速度
                player.verticalVelocity = Vector3.up * player.stats.current.airSpinUpwardForce;
            }
        }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 离开旋转状态时触发（此状态无特殊退出逻辑）
        /// </summary>
        protected override void OnExit(Player player) { }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 每帧更新旋转状态逻辑
        /// - 施加重力
        /// - 修正玩家位置贴地
        /// - 可进行空中冲刺（AirDive）或踩踏攻击（StompAttack）
        /// - 根据输入方向加速
        /// - 判断旋转持续时间，结束旋转并切换到合适状态
        /// </summary>
        protected override void OnStep(Player player)
        {
            #region 本状态

            #region 重力
            player.Gravity();                  // 应用重力
            player.SnapToGround();             // 修正玩家贴地位置
            #endregion

            #region 移动
            player.AccelerateToInputDirection(); // 根据输入方向加速移动
            #endregion

            //摩擦力

            #endregion

            #region 各种状态检查

            #region 通过输入检测状态
            player.AirDive();                  // 空中冲刺
            player.StompAttack();              // 空中踩踏攻击
            #endregion

            #region 通过时长检测状态
            // 如果旋转时间超过设定持续时间
            if (timeSinceEntered >= player.stats.current.spinDuration)
            {
                if (player.isGrounded)
                {
                    // 着地 → 空闲状态
                    player.states.Change<IdlePlayerState>();
                }
                else
                {
                    // 空中 → 下落状态
                    player.states.Change<FallPlayerState>();
                }
            }
            #endregion

            #endregion

        }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 触发碰撞事件
        /// - 旋转状态下不处理碰撞，旋转时碰到那个物体，都是player身上挂载的Spin Hitbox来处理
        /// </summary>
        public override void OnContact(Player player, Collider other) { }
        #endregion

    }
}

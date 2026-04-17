using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家空闲状态
    /// - 当玩家没有输入移动或其他动作时进入
    /// - 空闲状态会处理基础物理和输入检测
    /// - 根据玩家输入切换到走路、下蹲等状态
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Idle Player State")]
    public class IdlePlayerState : PlayerState
    {
        #region 进入状态阶段
        /// <summary>
        /// 进入空闲状态时调用
        /// （此处留空，可用于播放空闲动画/音效）
        /// </summary>
        protected override void OnEnter(Player player) { }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 离开空闲状态时调用
        /// （此处留空，可用于清理空闲状态效果）
        /// </summary>
        protected override void OnExit(Player player) { }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 每帧更新空闲状态逻辑
        /// </summary>
        protected override void OnStep(Player player)
        {
            #region 本状态

            #region 重力
            player.Gravity();               // 应用重力
            player.SnapToGround();          // 保持贴地
            #endregion

            #region 摩擦力

            /*
             应用摩擦力，当角色在斜坡上下滑的时候，就会受到摩檫力
             比如：当player跳上了斜面，就会进入idle，但此时水平速度可能不会0，
             */

            player.Friction();             
            #endregion

            #endregion

            #region 玩家各种状态检查

            #region 通关输入检测状态
            player.Jump();                  // 允许跳跃
            player.Spin();                  // 检测旋转动作
            player.PickAndThrow();          // 检测拾取/投掷
            #endregion

            #region 通关输入的速度检测状态

            #region 如果有移动输入或水平速度 > 0 → 切换到 Walk 状态

            //获取玩家输入的方向（相对于摄像机的方向）
            var inputDirection = player.inputs.GetMovementDirection();

            #region 检测当前是否有速度
            if (inputDirection.sqrMagnitude > 0 || player.lateralVelocity.sqrMagnitude > 0)
            {
                player.states.Change<WalkPlayerState>();
            }
            // 如果按下下蹲/爬行 → 切换到 Crouch 状态
            else if (player.inputs.GetCrouchAndCraw())
            {
                player.states.Change<CrouchPlayerState>();
            }
            #endregion

            #endregion

            #endregion

            #region 通关地形检测状态
            player.Fall();                  // 检测下落
            player.RegularSlopeFactor();    // 处理坡面影响，当角色在斜坡的时候就会受到斜坡向下的力
            #endregion

            #endregion

        }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 碰撞检测逻辑
        /// - 空闲状态通常不需要额外碰撞处理
        /// </summary>
        public override void OnContact(Player player, Collider other) { }
        #endregion

    }
}
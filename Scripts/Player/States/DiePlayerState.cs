using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家死亡状态
    /// - 进入和退出时没有额外逻辑
    /// - 在该状态下，玩家仍会受到重力、摩擦力，并保持贴地
    /// - 一般用于表现角色死亡后的物理行为（例如尸体倒下）
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Die Player State")]
    public class DiePlayerState : PlayerState
    {
        #region 进入状态阶段
        /// <summary>
        /// 进入死亡状态时调用
        /// （此处留空，可用于播放死亡动画、音效、触发事件等）
        /// </summary>
        protected override void OnEnter(Player player) { }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 退出死亡状态时调用
        /// （此处留空，一般角色死亡不会主动退出该状态）
        /// </summary>
        protected override void OnExit(Player player) { }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 死亡状态下每帧调用
        /// - Gravity：应用重力（尸体自然下落）
        /// - Friction：应用摩擦力（避免无限滑动）
        /// - SnapToGround：保持贴合地面（防止悬空）
        /// </summary>
        protected override void OnStep(Player player)
        {
            #region 本状态

            #region 重力
            player.Gravity();      // 受重力影响
            player.SnapToGround(); // 紧贴地面
            #endregion

            #region 移动、摩檫力
            player.Friction();     // 受到摩擦力
            #endregion

            #endregion

            //各种状态检查
        }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 碰撞检测逻辑（此处留空）
        /// 死亡状态通常不会与物体交互
        /// </summary>
        public override void OnContact(Player player, Collider other) { }
        #endregion

    }
}
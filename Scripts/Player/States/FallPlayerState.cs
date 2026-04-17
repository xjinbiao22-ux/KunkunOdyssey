using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家下落状态
    /// - 角色在空中下落时进入该状态
    /// - 可在空中执行跳跃、旋转、抓取、冲刺、滑翔等动作
    /// - 落地时自动切换到 Idle 状态
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Fall Player State")]
    public class FallPlayerState : PlayerState
    {
        #region 进入状态阶段
        /// <summary>
        /// 进入下落状态时调用
        /// （此处没有额外逻辑，可扩展播放下落动画/音效）
        /// </summary>
        protected override void OnEnter(Player player) { }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 离开下落状态时调用
        /// （此处没有额外逻辑）
        /// </summary>
        protected override void OnExit(Player player) { }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 每帧更新下落逻辑
        /// </summary>
        protected override void OnStep(Player player)
        {
            #region 本状态

            #region 重力
            player.Gravity();                     // 应用重力，让角色自然下落
            //player.SnapToGround();                // 吸附地面，防止悬空抖动
            #endregion

            #region 移动
            player.FaceDirectionSmooth(player.lateralVelocity); // 平滑转向，使角色朝向移动方向
            player.AccelerateToInputDirection();  // 根据玩家输入方向加速
            #endregion

            #endregion

            #region 玩家各种状态检查

            /*
             玩家各种状态检查
             重力
             摩檫力
             地形
             移动
             */

            #region 通过输入检测状态
            player.Jump();                        // 空中可跳跃
            player.Spin();                        // 空中旋转动作
            player.PickAndThrow();                // 空中拾取或投掷物体
            player.AirDive();                     // 空中俯冲动作
            player.StompAttack();                 // 空中踩击攻击
            player.Dash();                        // 空中冲刺
            player.Glide();                       // 滑翔动作
            #endregion

            player.LedgeGrab();                   // 抓取悬挂

            #region 通过地形检测状态

            #region 如果落地 → 切换到 Idle 状态
            if (player.isGrounded)
            {
                player.states.Change<IdlePlayerState>();
            }
            #endregion

            #endregion

            #endregion

        }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 碰撞检测逻辑
        /// - 下落状态与物体接触时：
        ///   1. 推动物理刚体
        ///   2. 墙面阻力处理
        ///   3. 抓杆逻辑
        /// </summary>
        public override void OnContact(Player player, Collider other)
        {
            player.PushRigidbody(other);  // 推开刚体
            player.WallDrag(other);       // 墙面摩擦减速
            player.GrabPole(other);       // 抓住杆或绳索
        }
        #endregion

    }
}

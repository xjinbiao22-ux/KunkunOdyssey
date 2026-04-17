using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家墙面拖拽状态
    /// - 玩家在空中靠墙时触发
    /// - 支持墙面下滑、墙面跳跃等操作
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Wall Drag Player State")]
    public class WallDragPlayerState : PlayerState
    {
        #region 进入状态阶段
        /// <summary>
        /// 进入墙面拖拽状态
        /// </summary>
        protected override void OnEnter(Player player)
        {
            #region 重置跳跃、空中旋转、空中冲刺
            player.ResetJumps();
            player.ResetAirSpins();
            player.ResetAirDash();
            #endregion

            #region 清空当前速度
            player.velocity = Vector3.zero;
            #endregion

            #region 根据上一次碰到的墙面法线调整玩家朝向（水平面方向）
            var direction = player.lastWallNormal;
            direction = new Vector3(direction.x, 0, direction.z).normalized;
            player.FaceDirection(direction);
            #endregion

            #region 皮肤偏移，避免模型穿墙
            player.skin.position += player.transform.rotation * player.stats.current.wallDragSkinOffset;
            #endregion
        }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 离开墙面拖拽状态
        /// </summary>
        protected override void OnExit(Player player)
        {
            // 恢复皮肤位置
            player.skin.position -= player.transform.rotation * player.stats.current.wallDragSkinOffset;

            // 如果离开墙面且未着地，解除父子关系
            if (!player.isGrounded && player.transform.parent != null)
                player.transform.parent = null;
        }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 每帧更新墙面拖拽状态逻辑
        /// </summary>
        protected override void OnStep(Player player)
        {
            #region 本状态

            #region 重力
            // 墙面下滑重力
            player.verticalVelocity += Vector3.down * player.stats.current.wallDragGravity * Time.deltaTime;
            #endregion

            //摩擦力

            //移动：贴墙不能左右移动

            #endregion

            #region 各种状态检查

            #region 如果已着地或不再贴墙 → 切换到闲置状态
            if (player.isGrounded || !player.CapsuleCast(-player.transform.forward, player.radius))
            {
                player.states.Change<IdlePlayerState>();
            }
            #endregion

            #region 玩家按下跳跃 → 墙面跳跃
            else if (player.inputs.GetJumpDown())
            {
                #region 如果配置锁定移动方向 → 锁定
                //贴墙跳起来的时候，锁定方向键，让跳起来的时候不能移动
                if (player.stats.current.wallJumpLockMovement)
                {
                    player.inputs.LockMovementDirection();
                }
                #endregion

                #region 墙面方向跳跃
                player.DirectionalJump(
                                        player.transform.forward, 
                                        player.stats.current.wallJumpHeight, 
                                        player.stats.current.wallJumpDistance
                );
                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 碰撞处理
        /// - 墙面拖拽状态不处理碰撞
        /// </summary>
        public override void OnContact(Player player, Collider other) { }
        #endregion

    }
}

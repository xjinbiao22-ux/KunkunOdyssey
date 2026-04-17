using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    // 将该类添加到 Unity 的组件菜单，方便在 Inspector 里挂载
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Brake Player State")]
    public class BrakePlayerState : PlayerState
    {
        #region 进入状态阶段
        /// <summary>
        /// 进入刹车状态时调用（此处无额外逻辑）
        /// </summary>
        protected override void OnEnter(Player player) { }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 离开刹车状态时调用（此处无额外逻辑）
        /// </summary>
        protected override void OnExit(Player player) { }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 每帧更新时调用（刹车逻辑）
        /// </summary>
        protected override void OnStep(Player player)
        {
            #region 玩家各种状态检测

            #region 通过输入检测状态

            #region 第一步：获取玩家输入的方向（相对于摄像机的方向）
            var inputDirection = player.inputs.GetMovementCameraDirection();
            #endregion

            #region 第二步：后空翻
            // 1. 玩家角色的属性允许后空翻 (canBackflip)
            // 2. 输入方向与当前角色forward方向相反（点乘小于 0 表示夹角 > 90°）
            // 3. 玩家按下了跳跃键
            if (player.stats.current.canBackflip 
                && Vector3.Dot(inputDirection, player.transform.forward) < 0 
                && player.inputs.GetJumpDown())
            {
                //执行后空翻动作（传入“反向转身力度”参数）
                player.Backflip(player.stats.current.backflipBackwardTurnForce);
            }
            #endregion

            #endregion

            #endregion

            #region 本状态
            else
            {
                // --- 普通刹车时的逻辑 ---
                #region 本状态

                #region 重力
                player.Gravity();
                //吸附到地面，避免悬空抖动
                player.SnapToGround();
                #endregion

                // 移动

                #region 摩檫力
                // 执行减速逻辑（逐渐降低水平速度，直到停下）
                player.Decelerate();
                #endregion

                #endregion

                #region 各种状态检查

                #region 通过输入检测状态
                // 检查并执行跳跃（如果玩家按下跳跃键）
                player.Jump();
                #endregion

                #region 通过地形检测状态
                //检查是否进入下落状态
                player.Fall();
                #endregion

                #region 通过速度检查状态

                #region 如果玩家的水平速度为 0（完全停下来了）
                if (player.lateralVelocity.sqrMagnitude == 0)
                {
                    // 状态切换为 Idle（待机状态）
                    player.states.Change<IdlePlayerState>();
                }
                #endregion

                #endregion

                #endregion
            }
            #endregion

            
        }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 当处于刹车状态下发生碰撞时调用（此处无逻辑）
        /// </summary>
        public override void OnContact(Player player, Collider other) { }
        #endregion
        
    }
}
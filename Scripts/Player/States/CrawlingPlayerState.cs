using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    // 将该类添加到 Unity 的组件菜单，方便在 Inspector 中挂载
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Crawling Player State")]
    public class CrawlingPlayerState : PlayerState
    {
        #region 进入状态阶段
        /// <summary>
        /// 进入爬行状态时调用
        /// - 调整角色碰撞体高度为“蹲伏高度”
        /// </summary>
        protected override void OnEnter(Player player)
        {
            player.ResizeCollider(player.stats.current.crouchHeight);
        }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 离开爬行状态时调用
        /// - 恢复角色碰撞体高度为原始站立高度
        /// </summary>
        protected override void OnExit(Player player)
        {
            player.ResizeCollider(player.originalHeight);
        }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 每帧更新时调用（爬行逻辑）
        /// </summary>
        protected override void OnStep(Player player)
        {
            // 基础运动逻辑

            #region 本状态

            #region 重力
            player.Gravity();        // 应用重力
            player.SnapToGround();   // 吸附地面，避免悬空抖动
            #endregion

            #region 移动、摩檫力

            //判断是否保持爬行状态：
            /*
             玩家仍然按着“蹲伏 / 爬行”按键
                或者
             或者角色当前不能站起来（头顶有障碍物）
             */
            if (player.inputs.GetCrouchAndCraw() || !player.canStandUp)
            {
                #region 获取输入方向（相对于摄像机的方向）
                var inputDirection = player.inputs.GetMovementCameraDirection();
                #endregion

                #region 判断是否有输入方向

                #region 有
                if (inputDirection.sqrMagnitude > 0)
                {
                    //如果有方向输入 → 爬行移动

                    #region 执行爬行加速度移动
                    player.CrawlingAccelerate(inputDirection);
                    #endregion

                    #region 平滑转向，使角色朝向当前移动方向
                    player.FaceDirectionSmooth(player.lateralVelocity);
                    #endregion
                }
                #endregion

                #region 没有
                else
                {
                    //没有输入时 → 逐渐减速

                    #region 减速（不用摩檫力减速）
                    player.Decelerate(player.stats.current.crawlingFriction);
                    #endregion
                }
                #endregion

                #endregion
            }
            #endregion

            #endregion

            #region 其他状态检测

            #region 通过输入检测状态
            else
            {
                #region 切换状态
                // 如果松开了爬行键，并且角色可以站起来 → 切换为 Idle 状态
                player.states.Change<IdlePlayerState>();
                #endregion
            }

            player.Jump();           // 检查是否执行跳跃

            #endregion

            #region 通关地形检测状态
            player.Fall();           // 检查是否进入下落状态
            #endregion

            #endregion
        }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 爬行状态下发生碰撞时调用（此处无逻辑）
        /// </summary>
        public override void OnContact(Player player, Collider other) { }
        #endregion

    }
}
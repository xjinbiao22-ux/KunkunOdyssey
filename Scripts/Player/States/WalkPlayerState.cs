using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家行走状态
    /// - 玩家在地面上有输入时进入
    /// - 支持行走、减速、刹车、跳跃、下落、旋转、拾取/投掷、冲刺等操作
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Walk Player State")]
    public class WalkPlayerState : PlayerState
    {
        #region 进入状态阶段
        /// <summary>
        /// 进入行走状态
        /// </summary>
        protected override void OnEnter(Player player) { }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 离开行走状态
        /// </summary>
        protected override void OnExit(Player player) { }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 每帧更新行走状态逻辑
        /// </summary>
        protected override void OnStep(Player player)
        {
            #region 本状态

            #region 重力
            // 重力处理
            player.Gravity();

            // 保持贴地
            player.SnapToGround();
            #endregion

            #region 移动和摩檫力

            #region 第一步：获取玩家输入方向（相机方向）
            var inputDirection = player.inputs.GetMovementCameraDirection();
            #endregion

            #region 第二步：判断是否有有效移动输入

            #region 是
            if (inputDirection.sqrMagnitude > 0)
            {
                #region 1、输入方向与当前水平速度的点乘，用于判断刹车阈值
                //向量点乘，结果反映两个向量的 “同向程度”：
                var dot = Vector3.Dot(inputDirection, player.lateralVelocity);
                #endregion

                #region 2、判断方向是不是大致相同（就是低于刹车阈值）

                #region 是
                if (dot >= player.stats.current.brakeThreshold)
                {
                    #region 3、朝相机方向移动

                    #region 3.1朝相机方向加速
                    // 超过刹车阈值 → 正常加速与面向方向
                    player.Accelerate(inputDirection);
                    #endregion

                    #region 3.2平滑的朝向目标方向
                    player.FaceDirectionSmooth(player.lateralVelocity);
                    #endregion

                    #endregion
                }
                #endregion

                #region 不是
                else
                {
                    #region 进入刹车状态
                    player.states.Change<BrakePlayerState>();
                    #endregion
                }
                #endregion

                #endregion
            }
            #endregion

            #region 不是，就靠摩擦力停止
            //（当玩家不在按wasd键了，player就会减速）
            else
            {
                #region 3、没有输入 → 使用摩擦力减速
                player.Friction();
                #endregion

                #region 4、当水平速度为零 → 切换到闲置状态
                if (player.lateralVelocity.sqrMagnitude <= 0)
                {
                    player.states.Change<IdlePlayerState>();
                }
                #endregion
            }
            #endregion

            #endregion

            #endregion

            #region 地形
            // 常规坡面力处理
            player.RegularSlopeFactor();
            #endregion

            #endregion

            #region 玩家各种状态检查

            // 跳跃处理
            player.Jump();

            // 下落处理
            player.Fall();

            // 旋转处理
            player.Spin();

            // 冲刺处理
            player.Dash();

            // 玩家按下蹲或爬行 → 切换到蹲伏状态
            if (player.inputs.GetCrouchAndCraw())
            {
                player.states.Change<CrouchPlayerState>();
            }

            // 拾取或投掷物体处理
            player.PickAndThrow();

            #endregion
        }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 碰撞处理
        /// - 行走状态下推动可移动刚体
        /// </summary>
        public override void OnContact(Player player, Collider other)
        {
            player.PushRigidbody(other);
        }
        #endregion
    }
}

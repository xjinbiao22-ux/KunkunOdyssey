using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家抓杆爬升状态
    /// - 玩家抓住杆子进行上下爬升或左右旋转
    /// - 支持跳离杆子并切换到下落状态
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Pole Climbing Player State")]
    public class PoleClimbingPlayerState : PlayerState
    {
        #region 成员变量
        // 碰撞半径，用于计算玩家与杆子的距离
        protected float m_collisionRadius;

        // 玩家与杆子之间的微小偏移，避免穿透
        protected const float k_poleOffset = 0.01f;
        #endregion

        #region 进入状态阶段
        /*
         当玩家下落的时候，就会在OnContact中检查是否碰到的是杆子
         如果是，就会进入抓杆子状态
         */

        /// <summary>
        /// 进入抓杆爬升状态
        /// - 重置跳跃、空中旋转和冲刺次数
        /// - 清零玩家速度
        /// - 计算玩家到杆子的方向与碰撞半径
        /// - 调整玩家皮肤偏移
        /// </summary>
        protected override void OnEnter(Player player)
        {
            #region 第一步：重置跳跃有关的变量（重置跳跃、空中旋转和冲刺次数）
            player.ResetJumps();       // 重置跳跃次数
            player.ResetAirSpins();    // 重置空中旋转次数
            player.ResetAirDash();     // 重置空中冲刺次数
            #endregion

            #region 第二步：清零玩家速度
            player.velocity = Vector3.zero;
            #endregion

            #region 第三步：获取玩家到杆子的方向并计算碰撞半径
            player.pole.GetDirectionToPole(player.transform, out m_collisionRadius);
            #endregion

            #region 第四步：调整玩家皮肤偏移以贴合杆子

            /*
                因为：player.stats.current.poleClimbSkinOffset 的x y z都是和世界坐标重合
                所以：player.transform.rotation * player.stats.current.poleClimbSkinOffset; 让皮肤偏移的xyz方向和player一样
             */

            /*
             
                因为如果改了柱子的宽度，player抱上柱子，就会导致player的gameObject 要么抱上了悬空 要么抱上了穿模
                所以可以添加一个偏移量，让player去适配改了半径的柱子
             */

            player.skin.position += player.transform.rotation * player.stats.current.poleClimbSkinOffset;
            #endregion
        }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 离开抓杆爬升状态
        /// - 还原皮肤偏移
        /// </summary>
        protected override void OnExit(Player player)
        {
            #region 还原皮肤偏移
            player.skin.position -= player.transform.rotation * player.stats.current.poleClimbSkinOffset;
            #endregion
        }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 每帧更新抓杆爬升逻辑
        /// - 玩家面向杆子方向
        /// - 根据左右输入旋转玩家
        /// - 根据上下输入进行爬升或下降
        /// - 跳跃时离开杆子并切换下落状态
        /// - 确保玩家位置始终贴合杆子
        /// </summary>
        protected override void OnStep(Player player)
        {
            #region 本状态

            #region 移动

            #region 获取玩家输入的方向
            var inputDirection = player.inputs.GetMovementDirection();
            #endregion

            #region 实现左右移动

            #region 获取水平方向上的速度
            player.lateralVelocity = player.transform.right * inputDirection.x * player.stats.current.climbRotationSpeed;
            #endregion

            /*
            “玩家朝杆子方向”和“计算玩家贴杆位置”，使得 左右移动 可以实现绕着杆子转
            */
            #region 获取player到杆子的方向
            var poleDirection = player.pole.GetDirectionToPole(player.transform);
            #endregion

            #region 玩家朝杆子方向
            player.FaceDirection(poleDirection);
            #endregion

            #region 计算玩家贴杆位置

            var center = new Vector3(player.pole.center.x, player.transform.position.y, player.pole.center.z);

            #region 水平方向上的调整
            /*
            皮肤的位置 = center（player tranform的位置）- player面向pole的方向 * 皮肤的tranform偏移距离
             */
            var position = center - poleDirection * m_collisionRadius;
            #endregion

            #region 垂直方向上的调整
            var offset = player.height * 0.5f + player.center.y;

            #region 将玩家位置约束在杆子高度范围内
            player.transform.position = player.pole.ClampPointToPoleHeight(position, offset);
            #endregion

            #endregion

            #endregion

            #endregion

            #region 实现上下移动
            if (inputDirection.z != 0)
            {
                #region 初始化方向
                var direction = inputDirection.z > 0 ? 1 : -1;
                #endregion

                #region 初始化速度
                player.verticalVelocity = Vector3.up * direction * player.stats.current.climbDownSpeed;
                #endregion
            }
            else
            {
                #region 不能让player在杆子上 滑下来
                player.verticalVelocity = Vector3.zero;
                #endregion
            }
            #endregion

            #endregion

            #endregion

            #region 其他状态

            #region 判断是否玩家按下了跳跃键，跳离杆子

            #region 是
            if (player.inputs.GetJumpDown())
            {
                #region 面向相反方向
                player.FaceDirection(-poleDirection);
                #endregion

                #region 调用player的DirectionalJump方法
                player.DirectionalJump(-poleDirection, player.stats.current.poleJumpHeight, player.stats.current.poleJumpDistance);
                #endregion
            }
            #endregion

            #endregion

            #region 判断是否玩家到地面，切换到空闲状态

            /*
             Entity的Update()，在每一帧中都会调用HandleGround();来判断是否角色与地板接触秒如果有就调用EnterGround
             */

            if (player.isGrounded)
            {
                player.states.Change<IdlePlayerState>();
            }
            #endregion

            #endregion
        }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 碰撞处理逻辑
        /// - 抓杆状态通常不处理碰撞
        /// </summary>
        public override void OnContact(Player player, Collider other) { }
        #endregion
    }
}

using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家状态：空中俯冲（Air Dive）。
    /// 
    /// - 进入该状态时，玩家会立即向前加速下冲。
    /// - 在空中时受重力影响，并可与地形交互。
    /// - 落地后会逐渐减速
    /// - 如果在空中俯冲过程中，完全停止空中俯冲，则触发一个反弹跳跃，并切换到坠落状态。
    /// - 若在空中接触到墙或杆，会进入相应的墙壁滑行或爬杆逻辑。
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Player/States/Air Dive Player State")]
	public class AirDivePlayerState : PlayerState
	{
		#region 进入状态阶段
		/// <summary>
		/// 状态进入时调用：
		/// - 清空竖直速度（verticalVelocity = 0）。
		/// - 给予玩家一个沿前方方向的强大水平速度（模拟俯冲动作）。
		/// </summary>
		protected override void OnEnter(Player player)
		{
			player.verticalVelocity = Vector3.zero; // 进入俯冲 → 清空竖直速度
			player.lateralVelocity = player.transform.forward * player.stats.current.airDiveForwardForce; // 向前施加俯冲速度
		}
		#endregion
		
		#region 执行状态阶段
		/// <summary>
		/// 状态更新（每帧执行）。
		/// - 应用重力 & 跳跃检测。
		/// - 如果开启坡度修正，则根据坡度添加额外推力。
		/// - 调整角色朝向以匹配移动方向。
		/// - 落地时，逐渐减速；完全停下后触发反弹跳跃，并切换到下落状态。
		/// </summary>
		protected override void OnStep(Player player)
		{
            #region 本状态

            #region 重力
            // 施加重力
            player.Gravity();
            #endregion

            #region 移动

            #region 朝向移动方向
            player.FaceDirection(player.lateralVelocity);
            #endregion

            #endregion

            //摩擦力：空中不使用

            #endregion

            #region 各种状态检查

            #region 通过输入检测状态
            // 检测跳跃输入（可在空中触发如多段跳）
            player.Jump();
            #endregion

            #region 通关地形检测状态

            #region 落地时状态的处理
            if (player.isGrounded)
			{
                #region 通过速度检查状态

                #region 移动

                #region 第一步：获取玩家输入的向量（基于摄像机）
                var inputDirection = player.inputs.GetMovementCameraDirection();
                #endregion

                #region 第二步：如果在斜坡上，就修改 玩家输入的向量 的方向
                //开启坡度因子修正，则根据坡度调整俯冲推力
                if (player.stats.current.applyDiveSlopeFactor)
			    {
				    player.SlopeFactor(
					    player.stats.current.slopeUpwardForce,
					    player.stats.current.slopeDownwardForce);
			    }
                #endregion

                #region 第三步：落地后会有一段滑铲时间（所以要计算滑铲速度）

                #region 输入的向量 从“世界坐标”转换到“局部坐标系”
                var localInputDirection = player.transform.InverseTransformDirection(inputDirection);
                #endregion

                #region 根据向量，来计算此时应该旋转多少度
                // 公式 = 向量的x方向上的分量 * 配置里的转向角度 * Time.deltaTime
                // 根据横向输入，计算旋转角度（模拟落地后的转向滑动）
                var rotation = localInputDirection.x 
							   * player.stats.current.airDiveRotationSpeed 
							   * Time.deltaTime;
                #endregion

                #region 将旋转应用到当前的水平速度上
                player.lateralVelocity = Quaternion.Euler(0, rotation, 0) 
										 * player.lateralVelocity;
				#endregion

				#endregion

                #endregion

				#region 摩擦力：判断当前应该使用那种摩檫力

				#region 如果在斜坡上，则使用斜坡摩擦力减速
				if (player.OnSlopingGround())
				{
					player.Decelerate(player.stats.current.airDiveSlopeFriction);
				}
                #endregion

                #region 如果地板上，则使用地板的摩檫力减速
                else
                {
                    #region 普通地面时使用普通摩擦力减速
                    player.Decelerate(player.stats.current.airDiveFriction);
                    #endregion
                }
                #endregion

                #endregion

                #region 状态检查
                //判断是不是完全停下（速度为 0）

                /*
				 我这种逻辑（把“判断是不是完全停下”的逻辑 从“如果地板上，则使用地板的摩檫力减速（else中）”的逻辑里，放到外边）这样子逆着斜坡滑行，等速度为0的时候就停下来了
																																								不会速度为0的时候，再顺着斜坡滑行
				 */

                if (player.lateralVelocity.sqrMagnitude == 0)
                {
                    #region 给玩家一个向上的反弹力
                    player.verticalVelocity = Vector3.up * player.stats.current.airDiveGroundLeapHeight;
                    #endregion

                    #region 切换到坠落状态
                    player.states.Change<FallPlayerState>();
                    #endregion
                }
                #endregion

                #endregion
            }
            #endregion

            #endregion

            #endregion
        }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 状态退出时调用，这里未做处理。
        /// </summary>
        protected override void OnExit(Player player) { }
		#endregion

		#region 碰撞阶段，状态应该做啥
		/// <summary>
		/// 与其他碰撞体接触时调用。
		/// - 如果玩家还在空中，检测是否可以进入墙壁滑行或爬杆状态。
		/// </summary>
		public override void OnContact(Player player, Collider other)
		{
			if (!player.isGrounded)
			{
				player.WallDrag(other); // 碰到墙壁 → 可能进入墙壁滑行
				player.GrabPole(other); // 碰到杆子 → 可能进入爬杆
			}
		}
		#endregion
	}
}

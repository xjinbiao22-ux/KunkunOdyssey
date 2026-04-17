using UnityEngine;
using UnityEngine.Splines;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家滑轨磨轨状态
    /// - 玩家沿着轨道进行磨轨动作
    /// - 支持前进/倒退、刹车和磨轨冲刺
    /// </summary>
    public class RailGrindPlayerState : PlayerState
    {
        #region 成员变量
        // 玩家是否沿轨道反向移动
        protected bool m_backwards;

        // 玩家当前沿轨道速度
        protected float m_speed;

        // 上一次磨轨冲刺时间
        protected float m_lastDahTime;
        #endregion

        #region 进入状态阶段
        /// <summary>
        /// 进入磨轨状态
        /// - 确定玩家在轨道上的位置和方向
        /// - 设置初始速度
        /// - 使用自定义碰撞
        /// </summary>
        protected override void OnEnter(Player player)
        {
            #region 计算玩家在轨道上的位置、前进的方向和头朝向
            Evaluate(player, out var point, out var forward, out var upward, out _);
            #endregion

            #region 位置：更新玩家在轨道上的位置
            UpdatePosition(player, point, upward);
            #endregion

            #region 判断玩家移动方向是否与轨道正向相反
            m_backwards = Vector3.Dot(player.transform.forward, forward) < 0;
            #endregion

            #region 速度

            #region 初始速度为玩家：当前速度或最小初始速度
            m_speed = Mathf.Max(player.lateralVelocity.magnitude,
                                player.stats.current.minGrindInitialSpeed);
            #endregion

            #region 清空玩家其他速度
            player.velocity = Vector3.zero;
            #endregion

            #endregion

            #region 启用自定义碰撞
            player.UseCustomCollision(player.stats.current.useCustomCollision);
            #endregion
        }
        #endregion

        #region 退出状态阶段
        /// <summary>
        /// 离开磨轨状态
        /// - 退出轨道
        /// - 关闭自定义碰撞
        /// </summary>
        protected override void OnExit(Player player)
        {
            player.ExitRail();
            player.UseCustomCollision(false);
        }
        #endregion

        #region 执行状态阶段
        /// <summary>
        /// 每帧更新磨轨逻辑
        /// - 支持跳跃
        /// - 沿轨道移动、旋转
        /// - 考虑坡度影响速度
        /// - 刹车和冲刺处理
        /// </summary>
        protected override void OnStep(Player player)
        {
            #region 其他状态
            player.Jump();

            if (!player.onRails)
            {
                #region 离开轨道 → 下落状态
                player.states.Change<FallPlayerState>();
                #endregion
            }
            #endregion

            #region 本状态
            else
            {
                #region 计算当前player的 this.transform.forward(移动的方向)，this.transform.up(player的姿势调整)，在轨道的百分之几的位置，等数据
                Evaluate(player, out var point, out var forward, out var upward, out var t);
                #endregion

                #region 移动的方向要看玩家是否反向，方向就取反
                var direction = m_backwards ? -forward : forward;
                #endregion

                #region 轨道上的速度大小取值

                #region 情况1：刹车处理，控制减速
                HandleDeceleration(player);
                #endregion

                #region 情况2：冲刺处理，控制冲刺
                HandleDash(player);
                #endregion

                #region 情况3：导轨有升高和降低，升高时要加上坡的力，降低时要加下坡的力

                #region 1、计算“前进的方向”和“世界坐标的up方向”是否在同一方向
                var factor = Vector3.Dot(Vector3.up, direction);
                #endregion

                #region 2、如果方向一样，就用上坡力；不一样，就用下坡力
                var multiplier = factor <= 0 ?
                                 player.stats.current.slopeDownwardForce :
                                 player.stats.current.slopeUpwardForce;
                #endregion

                #region 3、如果有应用上下坡要加减速的时候
                if (player.stats.current.applyGrindingSlopeFactor)
                {
                    //公式：是否同方向 * 上坡或下坡的额外推力(上坡或下坡的额外推力都是正数) * Time.deltaTime
                    m_speed -= factor * multiplier * Time.deltaTime;
                }
                #endregion

                #endregion

                #region 限制速度范围（但是不论怎么样上下坡的时候速度不能越界）
                m_speed = Mathf.Clamp(m_speed,
                                      player.stats.current.minGrindSpeed,
                                      player.stats.current.grindTopSpeed);
                #endregion

                #endregion

                #region 应用在轨道上的速度，让玩家沿轨道以m_speed进行移动
                player.velocity = direction * m_speed;
                #endregion

                #region 因为有移动就会有：位置、姿势要调整

                #region 轨道上player姿势调整
                //旋转玩家贴合轨道（人物在轨道上面要调整姿势）
                Rotate(player, direction, upward);
                #endregion

                #region 轨道上player位置调整

                //如果轨道是闭合的，或在非终点范围内，持续更新位置（如果轨道是闭环的，或者t在0~0.9范围内，剩下的“0.9~1”由剩余速度来过渡）

                /*
                 *为什么要留出一点长度“0~0.1”和“0.9~1”，不做“重新设置位置”逻辑处理呢？
                 *
                    因为如果 在0~0.9范围内会一直更新player在轨道的位置， 出轨道的部分还实时更新的话，就会导致player下轨道的时候会停顿卡住一会
                 */

                /*
                 * 为什么要实时更新player在轨道上的位置？
                 * 
                    玩家用物理速度（velocity）移动，走的是直线，
                    轨道是曲线，物理无法完美贴合曲线，player当前在轨道上的点的切线方向不是准确的，会有微小的偏差
                    时间一长，玩家会慢慢偏离轨道、飘出去
                    转弯时偏移更明显
                    所以必须每帧把玩家重新定位到轨道最近点
                 */
                if (player.rails.Spline.Closed || (t > 0 && t < 0.9f))
                {
                    // 重新设置位置，让玩家不要掉下去了
                    UpdatePosition(player, point, upward);
                }
                #endregion

                #endregion
            }
            #endregion
        }
        #endregion

        #region 碰撞阶段，状态应该做啥
        /// <summary>
        /// 碰撞逻辑（磨轨状态通常不处理碰撞）
        /// </summary>
        public override void OnContact(Player player, Collider other) { }
        #endregion

        #region 成员方法

        #region 计算玩家在轨道上的位置、前进的方向和头朝向
        /// <summary>
        /// 计算玩家在轨道上的位置、前向和上向量
        /// </summary>
        protected virtual void Evaluate(Player player, 
                                        out Vector3 point,
                                        out Vector3 forward, 
                                        out Vector3 upward, 
                                        out float t)
        {
            #region 第一步：把 玩家当前位置“从世界坐标系下” 转换到 “轨道坐标系下”
            var origin = player.rails.transform.InverseTransformPoint(player.transform.position);
            #endregion

            #region 第二步：获得滑轨上面离当前player点最近的节点和插值率（t）
            /*
                 SplineUtility.GetNearestPoint(player.rails.Spline, origin, out var nearest, out t);
                 参数1：当前是那个spline对象
                 参数2：当前player在spline上的坐标“轨道坐标系下”
                 参数3：被函数参数out修饰，在GetNearestPoint函数中会被赋值：在轨道上离当前参数2最近的那个点
                 参数4：被函数参数out修饰，在GetNearestPoint函数中会被赋值：在轨道上离当前参数2最近的那个点在spline中处于百分之几的位置      
            
                 综上：计算滑轨上面离输入点最近的点（player离spline上那个点最近），这个获取到的点就是我们在unity里面一个一个加的那个点对应的归一化插值率
             */
            SplineUtility.GetNearestPoint(player.rails.Spline, origin, out var nearest, out t);
            #endregion

            #region 第三步：将刚刚得到的点，转化到世界坐标系下（point）
            //将最近的点的坐标转换到世界坐标系下
            point = player.rails.transform.TransformPoint(nearest);
            #endregion

            #region 第四步：向前的方向就应该是 计算世界空间中样条线（spline）上点t的切向量 所得的方向（forward）
            forward = Vector3.Normalize(player.rails.EvaluateTangent(t));
            #endregion

            #region 第五步：向上的方向就应该是 计算世界空间中样条线上点t的向上向量（upward）
            upward = Vector3.Normalize(player.rails.EvaluateUpVector(t));
            #endregion

            //总之，我们拿到了玩家在轨道上时最近的要去的点，向前的方向，向上的方向，还有这个t
        }
        #endregion

        #region 刹车处理逻辑
        /// <summary>
        /// 刹车处理逻辑（按T键刹车）
        /// </summary>
        protected virtual void HandleDeceleration(Player player)
        {
            #region 如果能刹车 且 检测到玩家按了刹车键
            if (player.stats.current.canGrindBrake && player.inputs.GetGrindBrake())
            {
                #region 每帧刹车减多少速度
                //公式：刹车减速度 * Time.deltaTime
                var decelerationDelta = player.stats.current.grindBrakeDeceleration * Time.deltaTime;
                #endregion

                #region 把速度减下来：
                /*
                 Mathf.MoveTowards(m_speed, 0, decelerationDelta);
                参数1：当前速度
                参数2：目标速度
                参数3：每次减少多少
                 */
                m_speed = Mathf.MoveTowards(m_speed, 0, decelerationDelta);
                #endregion
            }
            #endregion
        }
        #endregion

        #region 磨轨冲刺逻辑
        /// <summary>
        /// 磨轨冲刺逻辑
        /// </summary>
        protected virtual void HandleDash(Player player)
        {
            #region 判断是否能冲刺
            //如果玩家能再导轨上冲刺 且 检测到冲刺按下 且 不在冲刺冷却时间里面
            if (player.stats.current.canGrindDash 
                && player.inputs.GetDashDown() 
                && Time.time >= m_lastDahTime + player.stats.current.grindDashCoolDown)
            {
                //重置冲刺冷却时间，然后冲刺，就是加上冲刺所得的速度
                m_lastDahTime = Time.time;
                m_speed = player.stats.current.grindDashForce;
                player.playerEvents.OnDashStarted.Invoke();
            }
            #endregion
        }
        #endregion

        #region 玩家在轨道上的位置，姿势调整

        #region position
        /// <summary>
        /// 更新玩家在轨道上的位置
        /// </summary>
        protected virtual void UpdatePosition(Player player, Vector3 point, Vector3 upward) =>
            player.transform.position = point + upward * GetDistanceToRail(player);
        #endregion

        #region player在轨道上的姿势调整
        /// <summary>
        /// 根据轨道方向和上向量旋转玩家（只要改变tranform.Forward和transform.Up这两个方向就行）
        /// </summary>
        /// <param name="player"> 要改变rotation的gameObject </param>
        /// <param name="forward"> gameObject的forward，要改变到传入的参数2 </param>
        /// <param name="upward"> gameObject的upward，要改变到传入的参数3 </param>
        protected virtual void Rotate(Player player, Vector3 forward, Vector3 upward)
        {
            /*
             Quaternion.LookRotation方法：这个方法就是把gameObject的forward方向变为目标方向
             参数1：当前player的forward方向（填入的一定是gameObject的forward方向）
             参数2：目标方向
             */

            #region 改变tranform.Forward
            if (forward != Vector3.zero)
                player.transform.rotation = Quaternion.LookRotation(forward, player.transform.up);
            #endregion

            #region 改变tranform.Up
            //player.transform.rotation *= Quaternion.FromToRotation(player.transform.up, upward);不能这么写
            player.transform.rotation = Quaternion.FromToRotation(player.transform.up, upward) * player.transform.rotation;
            #endregion
        }
        #endregion

        #endregion

        #region 获取玩家到轨道的垂直距离（贴合高度）
        /// <summary>
        /// 获取玩家到轨道的垂直距离（贴合高度）
        /// </summary>
        protected virtual float GetDistanceToRail(Player player) =>
            player.originalHeight * 0.5f + player.stats.current.grindRadiusOffset;
        #endregion

        #endregion
    }
}

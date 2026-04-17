using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    // 在 Unity Inspector 菜单中添加一个可选组件
    // 路径：PLAYER TWO/Platformer Project/Enemy/States/Waypoint Enemy State
    // 用于实现“敌人按路线点(waypoint)巡逻”的状态
    [AddComponentMenu("PLAYER TWO/Platformer Project/Enemy/States/Waypoint Enemy State")]
    public class WaypointEnemyState : EnemyState
    {
        /// <summary>
        /// 当敌人进入“Waypoint状态”时调用
        /// （此处未实现任何初始化逻辑）
        /// </summary>
        protected override void OnEnter(Enemy enemy) { }

        /// <summary>
        /// 当敌人退出“Waypoint状态”时调用
        /// （此处未实现任何清理逻辑）
        /// </summary>
        protected override void OnExit(Enemy enemy) { }

        /// <summary>
        /// 每帧执行一次，用于更新敌人在 Waypoint 巡逻状态下的行为
        /// </summary>
        protected override void OnStep(Enemy enemy)
        {
            #region 玩家各种状态检查
            //发现player变到跟踪状态，是在enemy的update中进行检测，然后更换状态
            #endregion

            #region 地形

            #endregion

            // 下面的移动中包含了摩檫力

            #region 移动

            #region 第一步：获取当前巡逻点的目标位置（waypoints.current.position）
            var destination = enemy.waypoints.current.position;
            #endregion

            #region 第二步：只保留水平方向（忽略 Y 轴）
            //保持敌人当前的垂直高度（只移动 X/Z）
            destination = new Vector3(destination.x, enemy.position.y, destination.z);
            #endregion

            #region 准备变量

            #region 第三步：计算向量（计算从敌人当前位置指向目标点的向量）
            var head = destination - enemy.position;
            #endregion

            #region 第四步：计算距离（向量的模长）
            var distance = head.magnitude;
            #endregion

            #region 第五步：单位向量（计算该方向上的单位向量）
            //归一化方向向量
            var direction = head / distance;
            #endregion

            #endregion

            #region 第六步：判断是否到达目标点

            #region 是
            //如果距离小于等于最小到达距离，说明已经到达当前巡逻点
            if (distance <= enemy.stats.current.waypointMinDistance)
            {
                #region 1、减速
                enemy.Decelerate();
                #endregion

                #region 2、切换到下一个巡逻点
                enemy.waypoints.Next();
                #endregion
            }
            #endregion

            #region 不是
            else
            {
                #region 1、向目标方向加速，使用巡逻加速度和最大速度限制
                enemy.Accelerate(
                    direction, 
                    enemy.stats.current.waypointAcceleration, 
                    enemy.stats.current.waypointTopSpeed
                );
                #endregion

                #region 2、判断是否配置要求朝向巡逻点方向
                if (enemy.stats.current.faceWaypoint)
                {
                    // 平滑地转向目标方向
                    enemy.FaceDirectionSmooth(direction);
                }
                #endregion
            }
            #endregion

            #endregion

            #endregion

            #region 重力
            // 应用重力，使敌人受重力影响下落
            enemy.Gravity();
            // 将敌人贴合到地面，避免悬空
            enemy.SnapToGround();
            #endregion
        }

        /// <summary>
        /// 当敌人与其他碰撞体接触时调用
        /// （此处未做额外处理）
        /// </summary>
        public override void OnContact(Enemy enemy, Collider other) { }
    }
}

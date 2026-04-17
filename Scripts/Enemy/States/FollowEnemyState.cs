using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
    // 添加到 Unity 菜单中的组件路径
    [AddComponentMenu("PLAYER TWO/Platformer Project/Enemy/States/Follow Enemy State")]
    public class FollowEnemyState : EnemyState
    {
        // 当进入这个状态时调用（这里没有特殊处理）
        protected override void OnEnter(Enemy enemy) { }

        // 当退出这个状态时调用（这里没有特殊处理）
        protected override void OnExit(Enemy enemy) { }

        // 每帧或固定时间间隔内在此状态下执行的逻辑
        protected override void OnStep(Enemy enemy)
        {
            #region 玩家各种状态检查
            //发现player变到跟踪状态，是在enemy的update中进行检测，然后更换状态
            #endregion

            #region 地形

            #endregion

            //跟随过程中不需要摩檫力

            #region 移动

            #region 第一步：计算敌人到玩家头部的方向向量
            var head = enemy.player.position - enemy.position;
            #endregion

            #region 第二步：只保留水平方向（忽略 Y 轴），并单位化方向向量
            var direction = new Vector3(head.x, 0, head.z).normalized;
            #endregion

            #region 第三步：让敌人朝玩家方向加速
            // followAcceleration：跟随加速度
            // followTopSpeed：跟随时的最大速度
            enemy.Accelerate(direction, enemy.stats.current.followAcceleration, enemy.stats.current.followTopSpeed);
            #endregion

            #region 第四步：平滑地旋转敌人朝向玩家的方向
            enemy.FaceDirectionSmooth(direction);
            #endregion

            #endregion

            #region 重力
            // 应用重力，使敌人受重力影响下落
            enemy.Gravity();
            // 将敌人贴合到地面，避免悬空
            enemy.SnapToGround();
            #endregion
        }

        // 当敌人与其他碰撞体接触时调用（这里没有特殊处理）
        public override void OnContact(Enemy enemy, Collider other) { }
    }
}
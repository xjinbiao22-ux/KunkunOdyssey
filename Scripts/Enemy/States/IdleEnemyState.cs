using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
	[AddComponentMenu("PLAYER TWO/Platformer Project/Enemy/States/Idle Enemy State")]
	public class IdleEnemyState : EnemyState
	{
		protected override void OnEnter(Enemy enemy) { }

		protected override void OnExit(Enemy enemy) { }

		protected override void OnStep(Enemy enemy)
		{
            #region 玩家各种状态检查
            //发现player变到跟踪状态，是在enemy的update中进行检测，然后更换状态
            #endregion

            #region 地形

            #endregion

            #region 摩檫力
            // 在地面时施加摩擦力，逐渐让敌人停止移动
            enemy.Friction();
            #endregion

            //idle没有移动

            #region 重力
            // 应用重力，使敌人受重力影响下落
            enemy.Gravity();
            // 将敌人贴合到地面，避免悬空
            enemy.SnapToGround();
            #endregion
        }

        public override void OnContact(Enemy enemy, Collider other) { }
	}
}

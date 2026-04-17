using UnityEngine;

namespace PLAYERTWO.PlatformerProject
{
	[RequireComponent(typeof(Enemy))]
	[AddComponentMenu("PLAYER TWO/Platformer Project/Enemy/Enemy Audio")]
	public class EnemyAudio : MonoBehaviour
	{
        #region 成员变量/属性

        #region 死亡音效
        [Header("Effects")]
		public AudioClip death;
		#endregion

		#region 敌人(脚本)引用
		protected Enemy m_enemy;
        #endregion

        #region 播放音乐组件
        protected AudioSource m_audio;
        #endregion

        #endregion

        #region start
        protected virtual void Start()
		{
			InitializeEnemy();
			InitializeAudio();
			InitializeCallbacks();
		}

        #region 初始化敌人脚本引用
        protected virtual void InitializeEnemy() => m_enemy = GetComponent<Enemy>();
        #endregion

        #region 初始化音乐脚本引用
        protected virtual void InitializeAudio()
		{
            #region 第一步：先判断该脚本挂载的敌人身上有没有 AudioSource脚本

            #region 没有就去add
            if (!TryGetComponent(out m_audio))
			{
				m_audio = gameObject.AddComponent<AudioSource>();
			}
            #endregion

            #endregion
        }
        #endregion

        #region 监听敌人死亡事件，如果死亡了，就播放死亡音效
        protected virtual void InitializeCallbacks()
		{
			m_enemy.enemyEvents.OnDie.AddListener(() => m_audio.PlayOneShot(death));
		}
        #endregion

        #endregion
    }
}

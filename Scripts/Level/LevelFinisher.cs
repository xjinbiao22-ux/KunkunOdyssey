using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using static Cinemachine.DocumentationSortingAttribute;

namespace PLAYERTWO.PlatformerProject
{
	/// <summary>
	/// 关卡结束管理器（单例）
	/// 用于处理关卡完成或退出时的流程，例如暂停游戏、保存分数、加载下一个场景等。
	/// </summary>
	[AddComponentMenu("PLAYER TWO/Platformer Project/Level/Level Finisher")]
	public class LevelFinisher : Singleton<LevelFinisher>
	{
        #region 成员变量/属性

        #region 关卡结束

        #region 关卡结束时触发的事件
        /// <summary>
        /// 当关卡完成时触发的事件（可在 Inspector 中绑定回调）
        /// </summary>
        public UnityEvent OnFinish;
        #endregion

		#region “是否打到通过本关，解锁下一关”的条件
        /// <summary>
        /// 是否在通关时解锁下一个关卡
        /// </summary>
        public bool unlockNextLevel;
        #endregion

        #region 通关后要加载的下一个场景名
        /// <summary>
        /// 通关后要加载的下一个场景名
        /// </summary>
        public string nextScene;
        #endregion

        #endregion

        #region 退出关卡

        #region 退出关卡时触发的事件
        /// <summary>
        /// 当关卡退出时触发的事件（可在 Inspector 中绑定回调）
        /// </summary>
        public UnityEvent OnExit;
        #endregion

        #region 退出关卡后要加载的场景名
        /// <summary>
        /// 退出关卡后要加载的场景名
        /// </summary>
        public string exitScene;
        #endregion

        #endregion

        #region 加载场景前的延迟时间（秒）
        /// <summary>
        /// 加载场景前的延迟时间（秒）
        /// </summary>
        public float loadingDelay = 1f;
        #endregion

        #region 控制器

        #region 游戏关卡暂停管理器
        protected LevelPauser m_pauser => LevelPauser.instance;
        #endregion

        #region 管理关卡内的player
        //主要是要控制player的输入
		protected Level m_level => Level.instance;
        #endregion

        #region 玩家在该关卡内收集的“星星”“金币”管理器
		protected LevelScore m_score => LevelScore.instance;
        #endregion

        #region 游戏核心管理类
        protected Game m_game => Game.instance;
        #endregion

        #region 游戏场景加载器
		protected GameLoader m_loader => GameLoader.instance;
        #endregion

        #region FaderImage 组件管理器
        //控制Image 组件 从透明度 1 ↔ 0
        protected Fader m_fader => Fader.instance;
        #endregion

        #endregion

        #endregion

        #region 成员方法

        #region 通关
        /// <summary>
		/// 调用通关流程
		/// 会停止当前所有协程并启动 FinishRoutine
		/// </summary>
		public virtual void Finish()
        {
            StopAllCoroutines();
            StartCoroutine(FinishRoutine());
        }

        /// <summary>
        /// 关卡完成的协程流程
        /// 负责：取消暂停、停止计时、禁用玩家输入、延迟加载下一个关卡等
        /// </summary>
        protected virtual IEnumerator FinishRoutine()
		{
            // 停止计时
            m_score.stopTime = true;

            #region 老几样1
            // 取消暂停
            m_pauser.Pause(false);

            // 标记为不能暂停
            m_pauser.canPause = false;

           // 禁用玩家输入
            m_level.player.inputs.enabled = false;

            // 延迟几秒等待通关动画
            // 延迟一段时间（播放动画或特效用）
            yield return new WaitForSeconds(loadingDelay);

            // 解锁鼠标光标
            Game.LockCursor(false);//因为在m_pauser.Pause(false)中就会锁定鼠标
            #endregion

            int starNum = 0;

            for( int i = 0; i < m_score.stars.Length; i++ )
            {
                if (m_score.stars[i])
                {
                    starNum++;
                }
            }

            if(starNum > 0)  
            {
                unlockNextLevel = true;
            }
            else
            {
                unlockNextLevel = false;
            }

            // 如果设置了通关解锁下一关，则解锁
            if (unlockNextLevel)
            {
                m_game.UnlockNextLevel();
            }

            // 保存并合并关卡分数
            m_score.Consolidate();

            #region 老几样2
            // 加载下一个场景
            m_loader.Load(nextScene);

            // 触发通关事件
            OnFinish?.Invoke();
            #endregion
        }
        #endregion

        #region 退出
        /// <summary>
		/// 调用退出流程
		/// 不会保存分数
		/// </summary>
		public virtual void Exit()
		{
			StopAllCoroutines();
			StartCoroutine(ExitRoutine());
		}

        /// <summary>
        /// 关卡退出的协程流程
        /// 不保存分数，只做退出场景切换
        /// </summary>
        protected virtual IEnumerator ExitRoutine()
		{
            #region 老几样1

            m_pauser.Pause(false);

            m_pauser.canPause = false;

			// 禁用玩家输入
			m_level.player.inputs.enabled = false;

			// 延迟一段时间（可用于播放退出动画）
			yield return new WaitForSeconds(loadingDelay);

			// 解锁鼠标光标
			Game.LockCursor(false);

            #endregion

            #region 老几样2
            // 加载退出场景
            m_loader.Load(exitScene);

			// 触发退出事件
			OnExit?.Invoke();
            #endregion
        }
        #endregion

        #endregion
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PLAYERTWO.PlatformerProject
{
	/// <summary>
	/// 关卡内的玩家重置
	/// </summary>
	[AddComponentMenu("PLAYER TWO/Platformer Project/Level/Level Respawner")]
	public class LevelRespawner : Singleton<LevelRespawner>
	{

        /*
         关卡内的玩家重置要管理：
                                场景内的player复活
                                游戏失败
                                重新开始
                                从存档开始
         */

        /*
		 LevelRespawner的逻辑流程
                                    ①“player复活 / 游戏失败 / 重新开始 / 从存档开始”中的“player复活 / 游戏失败”需要判断是不是life是否够，                          所以要引用 游戏管理实例 game
									②“player复活 / 游戏失败 / 重新开始 / 从存档开始”中的“player复活 / 游戏失败”都要游戏暂停，                                      所以要引用 游戏暂停管理实例
									③“player复活 / 游戏失败 / 重新开始 / 从存档开始”中的“player复活 / 游戏失败”这些会改变life值的，外部会关心所以要：              所以要引用 分数管理实例
									④“player复活 / 游戏失败 / 重新开始 / 从存档开始”玩家都不能输入                                                                   所以要引用 管理关卡内的player
                                    ⑤“player复活 / 游戏失败 / 重新开始 / 从存档开始”都要黑屏                                                                         所以要引用 Image 组件
									⑥“player复活 / 游戏失败 / 重新开始 / 从存档开始”中的“player复活 / 重新开始 / 从存档开始”黑屏结束后，要重置 相机 和 player位置，所以要引用跟随player的相机
                                                                                                                                                                        所以要引用 管理关卡内的player
									分数管理实例（通过就暂停计分数）
									游戏管理实例（life减去1）													
		 */


        #region 成员变量

        #region 事件

        #region 场景内的player复活事件
        /// <summary>
        /// 在复活流程结束后调用的事件。
        /// </summary>
        public UnityEvent OnRespawn;
        #endregion

        #region 场景内的player游戏结束事件
        /// <summary>
        /// 在游戏结束（Game Over）流程结束后调用的事件。
        /// </summary>
        public UnityEvent OnGameOver;
        #endregion

        #endregion

        #region ①游戏管理实例
        protected Game m_game => Game.instance;
        #endregion

        #region ②游戏暂停管理实例
        // 快捷访问画面淡入淡出管理实例
        protected LevelPauser m_pauser => LevelPauser.instance;
        #endregion

        #region ③当前关卡分数管理实例
        protected LevelScore m_score => LevelScore.instance;
        #endregion

        #region ④管理关卡内的player
        //快捷访问当前关卡实例（主要是控制player的能不能输入，和Respawn的方法）
        protected Level m_level => Level.instance;
        #endregion

        #region ⑤控制Image 组件 从透明度 1 ↔ 0
        protected Fader m_fader => Fader.instance;

        #region 复活
        // 复活淡出延迟时间（进入黑色前的延迟）
        public float respawnFadeOutDelay = 1f;

        // 复活淡入延迟时间（退出黑色前的延迟）
        public float respawnFadeInDelay = 0.5f;
        #endregion

        #region 游戏失败
        // 游戏结束淡出延迟时间
        public float gameOverFadeOutDelay = 5f;
        // 游戏结束淡入延迟时间
        // 没有 游戏结束淡入延迟时间 因为游戏结束 是退出游戏场景
        #endregion

        #region 重新开始（从头开始，不是从存档开始）
        // 重启淡出延迟时间（退出黑色）
        public float restartFadeOutDelay = 0.5f;
        // 重启淡入延迟时间（退出黑色）
        // 没有 重启淡入延迟时间 因为重新开始 是重新进入游戏场景
        #endregion

        #endregion

        #region ⑥存储场景中的所有玩家摄像机列表
        protected List<PlayerCamera> m_cameras;
        #endregion

        #endregion

        #region 成员方法

        #region “场景内的player复活/从存档开始”或“游戏失败”

        #region “场景内的player复活/从存档开始”或“游戏失败”的入口函数
        /// <summary>
        /// 根据重试次数调用“场景内的player复活/从存档开始”或“游戏失败”流程。
        /// 参数 consumeRetries 指示是否扣除重试次数。
        /// </summary>
        public virtual void Respawn(bool consumeRetries)
        {
            #region 1、关闭该脚本开启的协程
            StopAllCoroutines();
            #endregion

            #region 2、开启“场景内的player复活/从存档开始”或“游戏失败”的协程
            StartCoroutine(Routine(consumeRetries));
            #endregion
        }
        #endregion

        #region “场景内的player复活/从存档开始”或“游戏失败”的前置分流协程：就是判断可以不可以“场景内的player复活/从存档开始”，不行就“游戏失败”
        /// <summary>
        /// 复活/从存档开始 或游戏失败的统一流程。
        /// 如果消耗重试次数且重试次数为0，则进入游戏失败流程。
        /// 否则先等待 复活/从存档开始 淡出延迟，然后播放淡出动画，之后进入复活/从存档开始 流程。
        /// </summary>
        protected virtual IEnumerator Routine(bool consumeRetries)
        {
            #region 第一步：游戏暂停
            m_pauser.Pause(false);
            #endregion

            #region 第二步：标记为：玩家不能暂停（打开暂停面板）
            m_pauser.canPause = false;
            #endregion

            #region 第三步：不能输入
            m_level.player.inputs.enabled = false;
            #endregion

            #region 第四步：判断是不是没有life了，没有life就启动输掉游戏的协程，并退出该协程

            #region 是
            if (consumeRetries && m_game.retries == 0)
            {
                #region 第五步：启动输掉游戏的协程
                StartCoroutine(GameOverRoutine());
                #endregion

                #region 第六步：退出该协程
                yield break;
                #endregion
            }
            #endregion

            #region 不是
            else
            {
                #region 第五步：停顿该协程1秒
                yield return new WaitForSeconds(respawnFadeOutDelay);
                #endregion

                #region 第六步：开启淡出协程（进入黑色），并开启“场景内的player复活/从存档开始”协程
                m_fader.FadeOut(() => StartCoroutine(RespawnRoutine(consumeRetries)));
                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #region“场景内的player复活/从存档开始”的协程流程。

        //有life就可以“场景内的player复活/从存档开始”
        //而且 “场景内的player复活/从存档开始” 都是读取存档，从存档再开始

        /*
         等待0.5秒
                    ↓
         开启淡入（进入黑色）协程
                    ↓
        淡入协程结束，开启输入
                    ↓
         */

        /// <summary>
        /// “场景内的player复活/从存档开始”的协程流程：
        ///                             第一步：如果 consumeRetries 为真，则扣除一次重试机会。
        ///                             第二步：重置玩家状态，
        ///                             第三步：重置分数，
        ///                             第四步：重置摄像机，
        ///                             第五步：触发“场景内的player复活/从存档开始”事件，
        ///                             第六步：播放淡入动画，
        ///                             第七步：恢复玩家控制和允许暂停。
        /// </summary>
        /// <param name="consumeRetries">判定此时“场景内的player复活/从存档开始”，是玩家点击pause面板的Restart Checkpoint Button，还是player血条没有了导致重试（死亡复活）</param>
        /// <returns></returns>
        protected virtual IEnumerator RespawnRoutine(bool consumeRetries)
		{
            #region 第一步：判断是否consumeRetries 为真，为真就是死亡复活

            #region 是，life次数减一
            if (consumeRetries)
			{
				m_game.retries--;
			}
            #endregion

            #region 不是

            #endregion

            #endregion

            #region 第二步：调用player的重试（复活）/重置方法，重置玩家状态
            m_level.player.gameObject.SetActive(false);
            m_level.player.gameObject.SetActive(true);
            m_level.player.Respawn();
            #endregion

            #region 第三步：重置分数
            m_score.coins = 0;
            #endregion

            #region 第四步：重置摄像头
            ResetCameras();
            #endregion

            #region 第五步：播放淡入动画，

            #region 1、暂停该协程0.5s
            yield return new WaitForSeconds(respawnFadeInDelay);
            #endregion

            #region 2、慢慢退出黑屏
            //因为渐变黑的协程时间内，玩家不能输入东西 和 暂停游戏
            //而m_fader.FadeIn -> m_fader.StartCoroutine(FadeInRoutine(onFinished))就会立马从回到Fader回到LevelRespawner，此时渐变黑的协程还没结束
            //所以委托函数不能卸载LevelRespawner
            m_fader.FadeIn(
                            #region 第七步：“恢复游戏”和“恢复玩家可以输入”
                            () =>
			                    {
                                    //游戏可以暂停
				                    m_pauser.canPause = true;
                                    //玩家可以输入
				                    m_level.player.inputs.enabled = true;
			                    }
                            #endregion
                          );
            #endregion

            #endregion

            #region 第六步：激活订阅关心复活事件
            OnRespawn?.Invoke();
            #endregion
        }

        #endregion

        #region “游戏失败”的协程流程。
        /// <summary>
        /// 游戏结束的协程流程:
        ///                     第一步：停止计时，
        ///                     第二步：等待游戏结束淡出延迟，
        ///                     第三步：重新加载场景，
        ///                     第四步：触发游戏结束事件。
        /// </summary>
        protected virtual IEnumerator GameOverRoutine()
		{
            #region 第一步：停止计时
            m_score.stopTime = true;
            #endregion

            #region 第二步：等待游戏结束淡出的延迟（等待五秒后，就会加载新的场景，然后GameLoader.instance.Load在加载新的场景时，会调用load时的ui变化）
            yield return new WaitForSeconds(gameOverFadeOutDelay);
            #endregion

            #region 第三步：重新加载场景
            GameLoader.instance.Load("LevelSelect");
            #endregion

            #region 第四步：触发游戏结束事件
            OnGameOver?.Invoke();
            #endregion
        }
        #endregion

        #endregion

        #region “重新开始”

        #region “重新开始”的入口函数
        /// <summary>
        /// 重新开始当前关卡，重新加载当前场景。
        /// </summary>
        public virtual void Restart()
		{
            #region 1、关闭所有协程
            StopAllCoroutines();
            #endregion

            #region 2、开启“重新开始”的协程
            StartCoroutine(RestartRoutine());
            #endregion
        }
        #endregion

        #region “重新开始”的协程
        /// <summary>
        /// 重新开始关卡的协程流程。
        /// 取消暂停，禁止暂停，禁用玩家输入，等待重启淡出延迟，重新加载当前场景。
        /// </summary>
        protected virtual IEnumerator RestartRoutine()
		{
            #region 第一步：暂停协程：
            //（因为之前是未暂停状态，所以要传入false）
            m_pauser.Pause(false);
            #endregion

            #region 第二步：设置玩家按暂停键没有用
            m_pauser.canPause = false;
            #endregion

            #region 第三步：设置玩家不能输入
            m_level.player.inputs.enabled = false;
            #endregion

            #region 第四步：等待重新开始时间
            yield return new WaitForSeconds(restartFadeOutDelay);
            #endregion

            #region 第五步：重新进入游戏场景
            GameLoader.instance.Reload();
            #endregion
        }
        #endregion

        #endregion

        #region “player复活 / 游戏失败 / 重新开始 / 从存档开始”重置所有摄像机状态
        /// <summary>
        /// 重置所有摄像机状态，调用每个摄像机的 Reset 方法。
        /// </summary>
        protected virtual void ResetCameras()
		{
			foreach (var camera in m_cameras)
			{
				camera.CameraReset();
			}
		}
        #endregion

        #endregion

        #region 生命周期函数
        /// <summary>
        /// 初始化方法，查找场景中所有玩家摄像机（重置位置和旋转角），监听玩家死亡事件自动触发复活。
        /// </summary>
        protected virtual void Start()
		{
            #region 查找场景中所有玩家摄像机（重置位置和旋转角）
            /*
             注意：FindObjectsOfType<PlayerCamera>()返回的是 PlayerCamera[] 数组
                   FindObjectsOfType<PlayerCamera>()返回找到了一堆的PlayerCamera类型的数组

                   而 C# 数组天生就实现了 IEnumerable<T>
                   所以new List<PlayerCamera>(FindObjectsOfType<PlayerCamera>())不会报错
                   
                   GameObject.Find("Player Camera").GetComponent<PlayerCamera>()，是只返回一个
                   所以m_cameras = new List<PlayerCamera>((IEnumerable<PlayerCamera>)GameObject.Find("Player Camera").GetComponent<PlayerCamera>());报错
             */
            //m_cameras = new List<PlayerCamera>(FindObjectsOfType<PlayerCamera>());
            m_cameras = new List<PlayerCamera>() { GameObject.Find("Player Camera").GetComponent<PlayerCamera>() };
            #endregion

            #region 监听玩家死亡事件自动触发复活
            //为什么这里（为什么这里不能像playerEventListener那样，挂载上本类挂载的gameObject上，然后在inspector窗口中配置playerEventListener）
            //因为LevelRespawner是在第二个场景就出现了，而player是在第三个场景在出现，LevelRespawner出现的时候因为player类的实例还没出现，就会报错
            m_level.player.playerEvents.OnDie.AddListener(() => Respawn(true));
            #endregion
        }
        #endregion
    }
}

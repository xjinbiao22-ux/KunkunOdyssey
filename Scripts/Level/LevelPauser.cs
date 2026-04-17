using UnityEngine;
using UnityEngine.Events;

namespace PLAYERTWO.PlatformerProject
{
    // 游戏关卡暂停控制器（单例模式）
    [AddComponentMenu("PLAYER TWO/Platformer Project/Level/Level Pauser")]
    public class LevelPauser : Singleton<LevelPauser>
    {
        #region 成员变量/属性

        #region 外部关心游戏暂停的，    提供给他们订阅游戏暂停的事件变量
        /// <summary>
        /// 当关卡被暂停时触发的事件🎶
        /// </summary>
        public UnityEvent OnPause;
        #endregion

        #region 外部关心游戏取消暂停的，提供给他们订阅游戏取消暂停的事件变量
        /// <summary>
        /// 当关卡被取消暂停时触发的事件🎶
        /// </summary>
        public UnityEvent OnUnpause;
        #endregion

        #region 暂停界面的 UI 动画控制器
        public UIAnimator pauseScreen;
        #endregion

        #region 是否可以暂停，当某些情况时不能暂停，外部就可以调用该变量，设置不能暂停
        /// <summary>
        /// 是否允许暂停关卡
        /// </summary>
        public bool canPause { get; set; }
        #endregion

        #region 是否处于暂停状态
        /// <summary>
        /// 当前关卡是否处于暂停状态
        /// </summary>
        public bool paused { get; protected set; }
        #endregion

        #endregion


        /*
         
        暂停游戏逻辑流程：
                    InputSystem中设置了，检测按下Esc
                                ↓
                    在PlayerInputManager中，用InputAction变量m_pause 装 InputSystem中的"Pause"输入;
                                ↓
                    在PlayerInputManager中，public virtual bool GetPauseDown() => m_pause.WasPressedThisFrame();该方法，外部关心游戏是否暂停的，就可以调用该方法
                                ↓
                    PlayerLevelPause在Update()，不断检测m_player.inputs.GetPauseDown()即是否Esc键被按下
                                ↓
                    Esc键被按下，然后调用 LevelPauser 的 Pause方法
         */

        #region 成员方法
        /// <summary>
        /// 根据传入的值设置暂停状态
        /// </summary>
        /// <param name="value">要设置的暂停状态（true = 暂停, false = 取消暂停）</param>
        public virtual void Pause(bool value)
        {
            #region 第一步：判断状态有没有变化，没有就不执行

            #region 变化了
            if (paused != value)
            {
                #region 第二步：判断之前是不是暂停状态

                #region 之前是未暂停状态
                // 当前是未暂停状态 -> 需要暂停
                if (!paused)
                {
                    //游戏完成
                    //重新开始
                    //复活
                    //游戏失败
                    //这些情况下不允许游戏暂停
                    #region 仅在允许暂停时执行
                    if (canPause)
                    {
                        Game.LockCursor(false);   // 解锁鼠标
                        paused = true;           // 设置为暂停
                        Time.timeScale = 0;      // 游戏时间停止
                        pauseScreen.SetActive(true); // 显示暂停UI界面
                        pauseScreen?.Show();     // 播放显示动画
                        OnPause?.Invoke();       // 触发暂停事件
                    }
                    #endregion
                }
                #endregion

                #region 之前是暂停状态
                // 当前是暂停状态 -> 需要取消暂停
                else
                {
                    Game.LockCursor();          // 锁定鼠标
                    paused = false;             // 设置为非暂停
                    Time.timeScale = 1;         // 游戏时间恢复
                    pauseScreen?.Hide();        // 播放隐藏动画
                    OnUnpause?.Invoke();        // 触发取消暂停事件
                }
                #endregion

                #endregion
            }
            #endregion

            #endregion
        }
        #endregion
    }
}
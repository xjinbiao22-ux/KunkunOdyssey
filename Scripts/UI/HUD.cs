using UnityEngine;
using UnityEngine.UI;
using static Cinemachine.DocumentationSortingAttribute;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 游戏 HUD（Heads-Up Display）管理类（游戏面板）
    /// 显示玩家信息，如重试次数、金币、生命值、计时器和关卡星级
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/UI/HUD")]
    public class HUD : MonoBehaviour
    {
        /*
         游戏面板要管理的东西：
                                UI控件：health 重试次数 爱心图标
                                        life   几条生命
                                        coin   金币
                                        timer  时间
                                        star   星星
         */

        #region 成员变量/属性

        #region 初始化UI控件
        // 字符串格式，用于显示重试次数、金币和生命值

        #region health 重试次数
        public string healthFormat = "0";
        #endregion

        #region life 几条生命
        public string retriesFormat = "00";
        #endregion

        #region coin 金币
        public string coinsFormat = "000";
        #endregion

        #endregion

        #region UI控件
        [Header("UI Elements")]
        // UI 文本组件

        #region health 重试次数
        public Text health;           // 显示玩家生命值
        #endregion

        #region life 几条生命
        public Text retries;          // 显示重试次数
        #endregion

        #region coin   金币
        public Text coins;            // 显示金币数量
        #endregion

        #region timer  时间
        public Text timer;            // 显示关卡计时
        #endregion

        #region star   星星
        public Image[] starsImages;   // 显示关卡获得的星级图标
        #endregion

        #endregion

        #region 赋值UI控件用

        #region 内部引用（需要的控制器）
        protected Game m_game;        // 游戏管理实例------------------------------life

        #region timer  时间
        protected float timerStep;                 // 计时器累加值，用于刷新 UI
        protected static float timerRefreshRate = .1f; // 计时器刷新间隔（秒）
        protected LevelScore m_score; // 当前关卡分数实例--------------------------star、coin、timer
        #endregion

        //protected Player m_player;    // 玩家实例----------------------------------health血条
        protected Level m_level;

        #endregion

        #endregion

        #endregion

        #region 生命周期函数

        #region awake
        /// <summary>
        /// 初始化 HUD，绑定事件监听
        /// </summary>
        protected virtual void Awake()
        {
            #region life   几条生命
            m_game = Game.instance;           // 获取游戏实例--------------------------------------------------life
            #endregion

            #region star、coin、timer
            m_score = LevelScore.instance;    // 当前关卡分数实例----------------------------------------------star、coin、timer
            #endregion

            #region health  血条
            //m_player = GameObject.Find("Lily").GetComponent<Player>(); // 查找场景中的 Player 实例-------------health血条
            m_level = Level.instance;
            #endregion

            // 关卡分数加载完成后绑定 UI 更新事件
            m_score.OnScoreLoaded.AddListener(
                                                () =>
                                                    {
                                                        #region coin
                                                        m_score.OnCoinsSet.AddListener(UpdateCoins);       // 金币更新事件
                                                        #endregion

                                                        #region star
                                                        m_score.OnStarsSet.AddListener(UpdateStars);       // 星级更新事件
                                                        #endregion

                                                        #region life
                                                        m_game.OnRetriesSet.AddListener(UpdateRetries);    // 重试次数更新事件
                                                        #endregion

                                                        #region health
                                                        //m_player.health.onChange.AddListener(UpdateHealth);// 玩家生命值变化事件
                                                        m_level.player.health.onChange.AddListener(UpdateHealth);
                                                        #endregion

                                                        //timer不需要监听

                                                        Refresh();                                        // 初始化刷新 HUD
                                                    }
                                            );
        }

        #region health 重试次数 爱心图标
        /// <summary>
        /// 更新玩家生命值显示
        /// </summary>
        protected virtual void UpdateHealth()
        {
            //health.text = m_player.health.current.ToString(healthFormat);
            health.text = m_level.player.health.current.ToString(healthFormat);
        }
        #endregion

        #region life   几条生命
        /// <summary>
        /// 更新重试次数显示
        /// </summary>
        protected virtual void UpdateRetries(int value)
        {
            retries.text = value.ToString(retriesFormat);
        }
        #endregion

        #region coin   金币
        /// <summary>
        /// 更新金币显示
        /// </summary>
        protected virtual void UpdateCoins(int value)
        {
            coins.text = value.ToString(coinsFormat); // 格式化显示
        }
        #endregion

        #region star   星星
        /// <summary>
        /// 根据布尔数组更新星级显示状态
        /// </summary>
        protected virtual void UpdateStars(bool[] value)
        {
            for (int i = 0; i < starsImages.Length; i++)
            {
                starsImages[i].enabled = value[i]; // true 显示，false 隐藏
            }
        }
        #endregion

        #region 初始化了，刷新
        /// <summary>
        /// 强制刷新 HUD 所有显示
        /// </summary>
        public virtual void Refresh()
        {
            #region coin   金币
            UpdateCoins(m_score.coins);        // 刷新金币
            #endregion

            #region life   几条生命
            UpdateRetries(m_game.retries);      // 刷新重试次数
            #endregion

            #region health 重试次数 爱心图标
            UpdateHealth();                     // 刷新生命值
            #endregion

            #region star   星星
            UpdateStars(m_score.stars);         // 刷新星级
            #endregion

            //timer不需要awake里刷新
        }
        #endregion

        #endregion

        #region Update
        /// <summary>
        /// 每帧更新计时器
        /// </summary>
        protected virtual void Update() => UpdateTimer();

        #region timer  时间
        /// <summary>
        /// 更新关卡计时器显示
        /// </summary>
        protected virtual void UpdateTimer()
        {
            #region 第一步：时间累加
            timerStep += Time.deltaTime; // 累加时间
            #endregion

            #region 第二步：判断是否达到刷性间隔
            if (timerStep >= timerRefreshRate) 
            {
                // 格式化时间显示
                timer.text = GameLevel.FormattedTime(m_score.time);
                timerStep = 0;
            }
            #endregion
        }
        #endregion

        #endregion

        #endregion
    }
}

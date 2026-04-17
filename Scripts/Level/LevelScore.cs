using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

namespace PLAYERTWO.PlatformerProject
{
    /// <summary>
    /// 玩家在该存档内收集的“星星”“金币”管理器
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Level/Level Score")]
	public class LevelScore : Singleton<LevelScore>
	{
        #region 成员变量/属性

        #region 事件
        /// <summary>
        /// 当金币数量发生变化时触发的事件，传递当前金币数量。
        /// </summary>
        public UnityEvent<int> OnCoinsSet;

        /// <summary>
        /// 当已收集的星星数组发生变化时触发的事件，传递当前星星状态数组。
        /// </summary>
        public UnityEvent<bool[]> OnStarsSet;


        /// <summary>
        /// 当关卡数据完全加载后触发的事件。
        /// </summary>
        public UnityEvent OnScoreLoaded;
        #endregion

        #region 当前存档的所有收集的金币
      
        // 当前金币数的私有字段
        protected int m_coins;

        /// <summary>
        /// 当前关卡已收集的金币数量。
        /// </summary>
        public int coins
		{
			get { return m_coins; }
			set
			{
				m_coins = value;
				OnCoinsSet?.Invoke(m_coins); // 更新金币时触发事件通知
			}
		}
        #endregion

        #region 当前存档的所有收集的星星
        // 当前星星收集状态的私有数组
        protected bool[] m_stars = new bool[GameLevel.StarsPerLevel];
        #endregion

        #region 当前存档的time
        /// <summary>
        /// 当前关卡开始以来经过的时间。
        /// </summary>
        public float time { get; protected set; }

		/// <summary>
		/// 控制时间计数器是否暂停更新，默认暂停。
		/// </summary>
		public bool stopTime { get; set; } = true;
        #endregion

        #region 管理器

        #region 游戏实例引用（当前使用的是那个存档）（生命）
        protected Game m_game;
        #endregion

        #region 当前关卡实例引用（当前游玩的是那个关卡）
        protected GameLevel m_level;
        #endregion

        #endregion

        #endregion

        #region 成员方法

        #region 从存档重新开始
        /// <summary>
        /// 重置关卡分数到默认状态（时间归零，金币归零，星星状态从当前关卡复制）。
        /// </summary>
        public virtual void Reset()
		{
            #region 时间归零
            time = 0;
            #endregion

            #region 金币归零
            coins = 0;
            #endregion

            #region 星星
            //星星的数量从当前关卡复制
            if (m_level != null)
			{
				m_stars = (bool[])m_level.stars.Clone();
			}
            #endregion
        }
        #endregion

        #region 星星

        #region 传递出去当前关卡星星收集状况
        /// <summary>
        /// 当前关卡收集的星星数组（返回克隆，防止外部修改原数据）。
        /// </summary>
        public bool[] stars => (bool[])m_stars.Clone();
        #endregion

        #region 收集星星
        /// <summary>
        /// 收集指定索引的星星，更新状态并触发事件通知。
        /// 因为不同的星星是分别对应左中右不同的位置
        /// </summary>
        /// <param name="index">要收集的星星索引</param>
        public virtual void CollectStar(int index)
		{
			m_stars[index] = true;
			OnStarsSet?.Invoke(m_stars);
		}
        #endregion

        #endregion

        #region 更新当前关卡通关记录
        /// <summary>
        /// 将当前关卡分数数据复制回当前关卡实例引用，并请求游戏保存数据。
        /// 会更新时间（如果当前时间更短或未设置），金币（若当前金币更多）和星星状态。
        /// 当前关卡通关，就判断是否更新当前关卡的通关记录
        /// </summary>
        public virtual void Consolidate()
		{
            #region 第一步：判断当前关卡实例引用是否为空

            #region 不是
            if (m_level != null)
			{
                #region 时间
                // 若关卡时间未设置或当前用时更短，更新关卡时间
                if (m_level.time == 0 || time < m_level.time)
				{
					m_level.time = time;
				}
                #endregion

                #region 金币
                // 若当前金币更多，更新关卡金币
                if (coins > m_level.coins)
				{
					m_level.coins = coins;
				}
                #endregion

                #region 星星
                // 更新关卡星星状态
                m_level.stars = (bool[])stars.Clone();
                #endregion

                #region 请求游戏保存数据
                m_game.RequestSaving();
                #endregion
            }
            #endregion

            #endregion
        }
        #endregion

        #endregion

        #region 生命周期函数

        #region Start
        /// <summary>
        /// 初始化方法，获取游戏和当前关卡实例，复制当前关卡星星状态，触发分数加载完成事件。
        /// </summary>
        protected virtual void Start()
		{
            #region 游戏存档(游戏实例)引用实例
            m_game = Game.instance;
            #endregion

            #region 获取当前场景对应的游戏关卡实例（玩家选择了那个关卡）
            m_level = m_game?.GetCurrentLevel();
            #endregion

            #region 获取上次通关记录里 收集完成的星星情况
            if (m_level != null)
			{
				m_stars = (bool[])m_level.stars.Clone();
			}
            #endregion

            #region 通知外部 关卡内外部已经加载完毕
            OnScoreLoaded?.Invoke();
            #endregion
        }
        #endregion

        #region Update
        /// <summary>
        /// 每帧调用，若时间计数未暂停，则累加经过的时间。
        /// </summary>
        protected virtual void Update()
		{
			if (!stopTime)
			{
				time += Time.deltaTime;
			}
		}
        #endregion

        #endregion
    }
}

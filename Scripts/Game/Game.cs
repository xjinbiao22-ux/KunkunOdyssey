using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PLAYERTWO.PlatformerProject
{
    /*
    注意：
           Game是存档管理类，即单例模式，
           进入游戏，一个slot就是一个GameDate
           而Game就要管理GameDate
           所以一开始Game就要获得到GameDate
                Game需要管理：
                    变量：
                            （当前使用的是那个存档：
                                    当前使用的是那个存档
                                    存档建立时间
                                    存档更新时间
                                    存档更新的unityEvent
                             ）
                            （life：
                                    该存档内还剩下几条命
                                    新存档的life初始化配置变量
                                    life变化的unity
                             ）
                            （存档内的关卡信息：
                                    所有关卡列表。
                             ）

                    方法：
                        选存档、
                        选关卡、
                        游戏内鼠标控制           
    */

    /*
     
    所以这个Game是存档管理类，一开始就是空的，等后面选择了存档，才对Game类进行赋值
     
     */

    /*
     
     内存中：       |   存储中：
        GameLevel   |           Level
                    |
     */

    /// <summary>
    /// 游戏核心管理类，单例模式。
    /// 负责游戏的整体状态管理，如关卡列表、重试（复活、重生）次数、保存与加载等。
    /// </summary>
    [AddComponentMenu("PLAYER TWO/Platformer Project/Game/Game")]
	public class Game : Singleton<Game>
	{
        #region 成员变量/属性

        #region 事件

        #region 保存游戏
        /// <summary>
        /// 保存游戏时，通知外部关心此事件的逻辑
        /// </summary>
        public UnityEvent OnSavingRequested;
        #endregion

        #region 重试（复活、重生）
        /// <summary>
        /// 当重试（复活、重生）次数改变时触发，需传入当前重试（复活、重生）次数参数。
        /// </summary>
        public UnityEvent<int> OnRetriesSet;
        #endregion

        #endregion

        #region 保存与加载

        #region 游戏存档创建时间。
        /// <summary>
        /// 游戏存档创建时间。
        /// </summary>
        protected DateTime m_createdAt;
        #endregion

        #region 游戏存档最后更新时间。
        /// <summary>
        /// 游戏存档最后更新时间。
        /// </summary>
        protected DateTime m_updatedAt;
        #endregion

        #region 当前使用的是那个存档数据
        /// <summary>
        /// 当前游戏数据索引，标识加载或保存的存档槽。
        /// </summary>
        protected int m_dataIndex;
        #endregion

        #endregion

        #region life 重试（复活、重生）

        #region 初始化重试（复活、重生）次数的配置变量
        /// <summary>
        /// 初始重试（复活、重生）次数，游戏开始时赋值给 retries。
        /// </summary>
        public int initialRetries = 3;
        #endregion

        #region 重试（复活、重生）次数
        /// <summary>
        /// 当前游戏剩余的重试（复活、重生）次数属性，设置时会触发 OnRetriesSet 事件。
        /// 就比如捡到生命的时候
        /// </summary>
        public int retries
        {
            get { return m_retries; }
            set
            {
                m_retries = value;
                // 通知监听者重试（复活、重生）次数已改变
                OnRetriesSet?.Invoke(m_retries);
            }
        }

        /// <summary>
        /// 当前剩余的重试（复活、重生）次数，封装字段。
        /// </summary>
        protected int m_retries;
        #endregion

        #endregion

        #region 关卡列表
        /// <summary>
        /// 一个存档内，所有关卡的信息（在inspector窗口配置）
        /// GameLevel就是一个关卡的信息
        ///                             如果该存档没有解锁：            就是配置信息：       0星星               0金币               0时间
        ///                             如果该存档解锁但是没有通关记录：就是配置信息：       0星星               0金币               0时间
        ///                             如果该存档有通关过一次：        就是上次通过记录：   上次通过获得的星星，上次通过获得的金币，上次通过记录的时间
        /// </summary>
        public List<GameLevel> gamelevels;
        public List<GameLevel> _gamelevels;
        #endregion

        #endregion

        #region 成员方法

        /*
          游戏内有：选关卡、
                    选存档、
                    游戏内鼠标控制
        */

        #region 保存与加载

        #region 加载
        /// <summary>
        /// 根据给定的存档索引和数据，加载游戏状态。
        /// </summary>
        /// <param name="index">存档索引。slot索引</param>
        /// <param name="data">存档数据对象。</param>
        public virtual void LoadState(int index, GameData data)
		{
            #region ①当前使用的是那个slot
            m_dataIndex = index;
            #endregion

            #region ②读取存档中，life的数据
            m_retries = data.retries;
            #endregion

            #region 存档

            #region ③读取存档中，该存档创建时间
            m_createdAt = DateTime.Parse(data.createdAt);
            #endregion

            #region ④读取存档中，上次存档更新时间
            m_updatedAt = DateTime.Parse(data.updatedAt);
            #endregion

            #endregion

            #region ⑤依次读取存档中，各关卡加载对应的数据
            for (int i = 0; i < data.levels.Length; i++)
			{
                _gamelevels[i].LoadState(data.levels[i]);
			}
            #endregion
        }
        #endregion

        #region 保存
        /// <summary>
        /// 请求保存当前游戏数据，调用保存系统并触发保存事件。
        /// </summary>
        public virtual void RequestSaving()
		{
            #region 第一步：调用GameSaver中的Save方法
            GameSaver.instance.Save(ToData(), m_dataIndex);
            #endregion

            #region 第二步：Invoke 外部逻辑关心保存的逻辑
            OnSavingRequested?.Invoke();
            #endregion
        }

        #region 将当前游戏状态转换为可保存的 GameData 对象。
        /// <summary>
        /// 将当前游戏状态转换为可保存的 GameData 对象。
        /// </summary>
        /// <returns>表示当前游戏状态的数据对象。</returns>
        public virtual GameData ToData()
		{
			return new GameData()
			{
				retries = m_retries,
				levels = LevelsData(),
				createdAt = m_createdAt.ToString(),
				updatedAt = DateTime.UtcNow.ToString()
            };
		}
        #endregion

        #endregion

        #endregion

        //life的变化，独立出来了写在了GameController中

        #region 关卡列表

        #region 关卡的信息

        #region 获取当前所有关卡的信息
        /// <summary>
        /// 获取当前游戏所有关卡数据的数组，用于保存。
        /// </summary>
        /// <returns>关卡数据数组。</returns>
        public virtual LevelData[] LevelsData()
		{
            // 通过 LINQ 将每个关卡转换成 LevelData 类型数组
            /*return levels.Select(MyFun).ToArray();*/
            return _gamelevels.Select(_gamelevel => _gamelevel.ToData()).ToArray();
        }
        #endregion

        #endregion

        #region 获取当前场景对应的游戏关卡实例
        /// <summary>
        /// 获取当前场景对应的游戏关卡实例，如果当前场景不是关卡，返回 null。
        /// </summary>
        /// <returns>当前关卡对象或 null。</returns>
        public virtual GameLevel GetCurrentLevel()
		{
			var scene = GameLoader.instance.currentScene;
			return gamelevels.Find((level) => level.scene == scene);
		}
        #endregion

        #region 获取当前场景对应的关卡在关卡列表中的索引。
        /// <summary>
        /// 获取当前场景对应的关卡在关卡列表中的索引。
        /// </summary>
        /// <returns>当前关卡索引，找不到返回 -1。</returns>
        public virtual int GetCurrentLevelIndex()
		{
			var scene = GameLoader.instance.currentScene;
			return gamelevels.FindIndex((level) => level.scene == scene);
		}
        #endregion

        #region 解锁下一个关卡，使其可进入。
        /// <summary>
        /// 解锁下一个关卡，使其可进入。
        /// </summary>
        public virtual void UnlockNextLevel()
		{
			var index = GetCurrentLevelIndex() + 1;

			if (index >= 0 && index < gamelevels.Count)
			{
                _gamelevels[index].locked = false;
			}
		}
        #endregion

        #endregion

        #region 设置鼠标指针的隐藏和显示
        /// <summary>
        /// 设置鼠标指针的锁定和显示状态。
        /// 仅在 Standalone 和 WebGL 平台生效。
        /// </summary>
        /// <param name="value">为 true 时  隐藏并锁定光标，为 false 时  显示并释放锁定。</param>
        public static void LockCursor(bool value = true)
        {
#if UNITY_STANDALONE || UNITY_WEBGL //只在 PC 端（Windows/macOS/Linux） 和 网页端（WebGL） 生效
            #region 1. 设置鼠标是否可见
            Cursor.visible = value;
            #endregion

            #region 2. 设置鼠标锁定状态
            // value=true → 锁定鼠标到游戏窗口中心（无法移出）
            // value=false → 解锁鼠标（可以自由移动）
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
            #endregion
#endif
        }
        #endregion

        #endregion

        #region 生命周期

        #region awake
        /// <summary>
        /// Unity 生命周期 Awake，初始化单例和默认重试（复活、重生）次数，防止游戏对象销毁。
        /// </summary>
        protected override void Awake()
		{
			base.Awake();
			retries = initialRetries;
			DontDestroyOnLoad(gameObject);

            _gamelevels = new List<GameLevel>();

            for ( int i = 0; i < gamelevels.Count; i++ )
            {
                _gamelevels.Add(new GameLevel());
                _gamelevels[i] = new GameLevel();
                _gamelevels[i].locked = gamelevels[i].locked;
                _gamelevels[i].scene = gamelevels[i].scene;
                _gamelevels[i].name = gamelevels[i].name;
                _gamelevels[i].description = gamelevels[i].description;
                _gamelevels[i].image = gamelevels[i].image;
            }
        }
        #endregion

        #endregion
    }
}
